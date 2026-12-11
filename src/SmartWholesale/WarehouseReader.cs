using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SmartWholesale;

// Read-only physical rack sampling; optional diagnostics do not control stock updates.
internal sealed class WarehouseReader
{
    private const int MaxRacks = 256;
    private const int MaxSlots = 2048;
    private const int MaxBoxes = 8192;
    private const int MaxDetailsPerProduct = 12;
    private readonly WarehouseAudit _audit = new();
    private readonly List<WarehouseAudit.StoredBox> _boxes = new();
    private readonly HashSet<long> _seenRacks = new();
    private readonly HashSet<long> _seenSlots = new();
    private readonly HashSet<long> _seenSlotData = new();
    private readonly HashSet<long> _indexSlots = new();
    private readonly HashSet<int> _heldUids = new();
    private readonly Dictionary<int, HashSet<long>> _assignedSlots = new();
    private readonly WarehouseStockCache _stock = new();
    private readonly HashSet<int> _relevant = new();
    private readonly Dictionary<int, StringBuilder> _details = new();
    private readonly Dictionary<int, int> _detailCounts = new();
    private readonly Dictionary<int, string> _previous = new();
    private readonly StringBuilder _boxDetails = new();
    private float _nextSample;
    private float _nextWarning;

    public WarehouseStock Get(int productId) => _stock.Get(productId);

    public void Clear()
    {
        _nextSample = 0;
        _stock.Clear();
        _assignedSlots.Clear();
        _previous.Clear();
        _details.Clear();
        _detailCounts.Clear();
        _boxes.Clear();
        _seenRacks.Clear();
        _seenSlots.Clear();
        _seenSlotData.Clear();
    }

    public void Tick(CartSnapshot cart)
    {
        // Removed/re-added IDs must not recover values from an older cart projection.
        _stock.Retain(cart);
        if (cart.Rows.Count == 0)
        {
            Clear();
            return;
        }
        if (Time.unscaledTime < _nextSample) return;
        _nextSample = Time.unscaledTime + 2;
        try { Sample(cart); }
        catch (Exception exception)
        {
            _stock.Clear(); // Never leave an earlier successful sample visible after a failed read.
            if (Time.unscaledTime >= _nextWarning)
            {
                _nextWarning = Time.unscaledTime + 30;
                Plugin.Instance.Log.LogWarning("Warehouse unavailable; stock cleared: " + exception.Message);
            }
        }
    }

    private void Sample(CartSnapshot cart)
    {
        if (!NoktaSingleton<RackManager>.HasInstance || !NoktaSingleton<InventoryManager>.HasInstance)
            throw new InvalidOperationException("RackManager/InventoryManager not ready.");
        var manager = NoktaSingleton<RackManager>.Instance;
        var inventory = NoktaSingleton<InventoryManager>.Instance;
        var racks = manager.m_Racks;
        if (racks == null) throw new InvalidOperationException("Native rack list is null.");
        int rackCount = racks.Count;
        if (rackCount > MaxRacks) throw new InvalidOperationException("Rack audit budget exceeded.");
        _audit.Reset(cart);
        _seenRacks.Clear();
        _seenSlots.Clear();
        _seenSlotData.Clear();
        _assignedSlots.Clear();
        ReadHeldBoxes();
        foreach (var row in cart.Rows)
        {
            if (!_details.TryGetValue(row.ProductId, out var text))
                _details.Add(row.ProductId, text = new StringBuilder());
            text.Clear();
            _detailCounts[row.ProductId] = 0;
            _assignedSlots.Add(row.ProductId, new HashSet<long>());
        }
        int visitedSlots = 0;
        int visitedBoxes = 0;
        for (int r = 0; r < rackCount; r++)
        {
            var rack = racks[r];
            if (rack == null) { _audit.MarkIncomplete(); continue; }
            if (!_seenRacks.Add(rack.Pointer.ToInt64())) continue;
            if (!rack.gameObject.activeInHierarchy || rack.IsPlacingMode) continue;
            var slots = rack.RackSlots;
            if (slots == null) { _audit.MarkIncomplete(); continue; }
            int slotCount = slots.Count;
            if (slotCount > MaxSlots - visitedSlots) throw new InvalidOperationException("Slot audit budget exceeded.");
            visitedSlots += slotCount;
            for (int s = 0; s < slotCount; s++)
            {
                var slot = slots[s];
                if (slot == null) { _audit.MarkIncomplete(); continue; }
                if (!_seenSlots.Add(slot.Pointer.ToInt64())) continue;
                if (!slot.gameObject.activeInHierarchy) continue;
                var owner = slot.OwnRack;
                var data = slot.Data;
                if (owner == null || owner.Pointer != rack.Pointer || data == null)
                { _audit.MarkIncomplete(); continue; }
                if (!_seenSlotData.Add(data.Pointer.ToInt64())) { _audit.MarkIncomplete(); continue; }
                bool labelled = slot.HasLabel;
                int productId = data.ProductID;
                int? assigned = labelled ? productId : null;
                int? capacity = null;
                string capacityError = "";
                if (labelled && _audit.Contains(productId))
                {
                    _assignedSlots[productId].Add(slot.Pointer.ToInt64());
                    try { capacity = inventory.GetSlotBoxCapacity(slot, productId); }
                    catch (Exception exception) { capacityError = exception.GetType().Name; }
                }
                var records = data.RackedBoxDatas;
                if (records == null)
                {
                    _audit.AddSlot(data.Pointer.ToInt64(), assigned, null, capacity, null);
                    if (labelled && _audit.Contains(productId))
                    {
                        int count = _detailCounts[productId];
                        _detailCounts[productId] = count + 1;
                        if (count < MaxDetailsPerProduct)
                            _details[productId].Append("\n  rack=").Append(r).Append(" slot=").Append(s)
                                .Append(" HasLabel=true ProductID=").Append(productId)
                                .Append(" BoxCount=not-read RackedBoxDatas=null GetSlotBoxCapacity=")
                                .Append(capacity.HasValue ? capacity.Value.ToString() : "not-read")
                                .Append(capacityError.Length == 0 ? "" : " error=" + capacityError);
                    }
                    continue;
                }
                int recordCount = records.Count;
                if (recordCount > MaxBoxes - visitedBoxes) throw new InvalidOperationException("Box audit budget exceeded.");
                visitedBoxes += recordCount;
                _boxes.Clear();
                _relevant.Clear();
                _boxDetails.Clear();
                if (labelled && _audit.Contains(productId)) _relevant.Add(productId);
                for (int b = 0; b < recordCount; b++)
                {
                    var box = records[b];
                    if (box == null)
                    {
                        if (assigned.HasValue) _audit.Mark(assigned, WarehouseAudit.Problem.IncompleteRead);
                        else _audit.MarkIncomplete();
                        continue;
                    }
                    int boxId = box.ProductID;
                    int uid = box.UID;
                    if (_heldUids.Contains(uid))
                    {
                        _audit.Mark(boxId, WarehouseAudit.Problem.OutsideRack);
                        _audit.Mark(assigned, WarehouseAudit.Problem.OutsideRack);
                        continue;
                    }
                    _boxes.Add(new WarehouseAudit.StoredBox(box.Pointer.ToInt64(), uid, boxId));
                    if (_audit.Contains(boxId)) _relevant.Add(boxId);
                    if (b < 8) _boxDetails.Append(" [uid=").Append(uid).Append(" product=").Append(boxId).Append(']');
                }
                int boxCount = data.BoxCount;
                _audit.AddSlot(data.Pointer.ToInt64(), assigned, boxCount, capacity, _boxes);
                foreach (int id in _relevant)
                {
                    int count = _detailCounts[id];
                    _detailCounts[id] = count + 1;
                    if (count >= MaxDetailsPerProduct) continue;
                    _details[id].Append("\n  rack=").Append(r).Append(" slot=").Append(s)
                        .Append(" HasLabel=").Append(labelled).Append(" ProductID=").Append(productId)
                        .Append(" BoxCount=").Append(boxCount).Append(" RackedBoxDatas.Count=").Append(recordCount)
                        .Append(" GetSlotBoxCapacity=").Append(capacity.HasValue ? capacity.Value.ToString() : "not-read")
                        .Append(capacityError.Length == 0 ? "" : " error=" + capacityError).Append(_boxDetails);
                    if (recordCount > 8) _details[id].Append(" [box details truncated]");
                }
            }
        }
        foreach (var row in cart.Rows)
        {
            int id = row.ProductId;
            var candidate = _audit.Get(id);
            try
            {
                var labelledSlots = manager.GetAllRackslotsWithLabel(id);
                _indexSlots.Clear();
                if (labelledSlots != null)
                {
                    int count = labelledSlots.Count;
                    if (count > MaxSlots) throw new InvalidOperationException("Label index audit budget exceeded.");
                    for (int i = 0; i < count; i++)
                    {
                        var slot = labelledSlots[i];
                        if (slot == null) _audit.Mark(id, WarehouseAudit.Problem.IndexMismatch);
                        else _indexSlots.Add(slot.Pointer.ToInt64());
                    }
                }
                if (labelledSlots == null || !_indexSlots.SetEquals(_assignedSlots[id]))
                    _audit.Mark(id, WarehouseAudit.Problem.IndexMismatch);
                int indexed = -1;
                var index = manager.RackSlots;
                _indexSlots.Clear();
                if (index != null && index.ContainsKey(id))
                {
                    var entries = index[id];
                    if (entries != null)
                    {
                        indexed = entries.Count;
                        if (indexed > MaxSlots) throw new InvalidOperationException("RackSlots index budget exceeded.");
                        for (int i = 0; i < indexed; i++)
                        {
                            var entry = entries[i];
                            if (entry == null) _audit.Mark(id, WarehouseAudit.Problem.IndexMismatch);
                            else _indexSlots.Add(entry.Pointer.ToInt64());
                        }
                    }
                    else _audit.Mark(id, WarehouseAudit.Problem.IndexMismatch);
                }
                if (index == null || !_indexSlots.SetEquals(_assignedSlots[id]))
                    _audit.Mark(id, WarehouseAudit.Problem.IndexMismatch);
                string category = "unknown";
                if (NoktaSingleton<IDManager>.HasInstance)
                {
                    var product = NoktaSingleton<IDManager>.Instance.ProductSO(id);
                    if (product != null)
                    {
                        var frozen = manager.m_FrozenBakeryProductIds;
                        category = "bakery=" + product.IsBakeryProduct + "; frozenIndex=" + (frozen == null ? "null" : "available");
                        if (product.IsBakeryProduct || frozen == null || frozen.Contains(id))
                            _audit.Mark(id, WarehouseAudit.Problem.UnsupportedCategory);
                    }
                    else _audit.Mark(id, WarehouseAudit.Problem.UnsupportedCategory);
                }
                else _audit.Mark(id, WarehouseAudit.Problem.UnsupportedCategory);
                var stock = WarehouseStock.From(candidate);
                _stock.Set(id, stock);
                string report = $"[Warehouse] product={id} " +
                    $"category={category}; candidateBoxes={candidate.Boxes}; candidateCapacity={candidate.Capacity}; " +
                    $"assignedSlots={candidate.AssignedSlots}; unlabelledBoxes={candidate.UnlabelledBoxes}; " +
                    $"problems={candidate.Problems}; noAssignment={candidate.AssignedSlots == 0}; excess={candidate.Boxes > candidate.Capacity}; " +
                    $"RackSlotsIndexRaw={indexed}; HUD={stock.Text}" +
                    (Plugin.Instance.WarehouseDiagnosticsEnabled.Value ? _details[id].ToString() : "");
                if (!_previous.TryGetValue(id, out string? previous) || previous != report)
                {
                    if (!stock.Available || candidate.Boxes > candidate.Capacity) Plugin.Instance.Log.LogWarning(report);
                    else if (Plugin.Instance.WarehouseDiagnosticsEnabled.Value) Plugin.Instance.Log.LogInfo(report);
                    _previous[id] = report;
                }
            }
            catch (Exception exception)
            {
                _stock.Set(id, default);
                string report = "[Warehouse] product=" + id + " HUD=— read failed: " + exception.Message;
                if (!_previous.TryGetValue(id, out var previous) || previous != report)
                    Plugin.Instance.Log.LogWarning(report);
                _previous[id] = report;
            }
        }
    }

    private void ReadHeldBoxes()
    {
        _heldUids.Clear();
        if (!NoktaSingleton<PlayerManager>.HasInstance) throw new InvalidOperationException("Players not ready.");
        var players = NoktaSingleton<PlayerManager>.Instance.PlayerInstances;
        if (players == null || players.Count == 0 || players.Count > 128)
            throw new InvalidOperationException("Player list unavailable.");
        for (int i = 0; i < players.Count; i++)
        {
            var player = players[i];
            if (player == null || player.PlayerObjectHolder == null)
                throw new InvalidOperationException("Player holder unavailable.");
            var held = player.PlayerObjectHolder.CurrentObject;
            if (held == null) continue;
            var box = held.GetComponent<Box>();
            if (box == null) continue;
            var data = box.Data;
            if (data == null || data.UID <= 0) throw new InvalidOperationException("Held box identity unavailable.");
            _heldUids.Add(data.UID);
        }
    }
}
