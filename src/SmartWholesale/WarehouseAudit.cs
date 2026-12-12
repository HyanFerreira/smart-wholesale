using System;
using System.Collections.Generic;

namespace SmartWholesale;

// Counts identities, never box contents. Runtime consistency is separate from physical validation.
internal sealed class WarehouseAudit
{
    [Flags]
    public enum Problem
    {
        None = 0,
        CountMismatch = 1,
        CapacityUnavailable = 2,
        MissingBoxIdentity = 4,
        AssignmentMismatch = 8,
        IncompleteRead = 16,
        IdentityConflict = 32,
        DuplicateBox = 64,
        UnlabelledStock = 128,
        IndexMismatch = 256,
        UnsupportedCategory = 512,
        OutsideRack = 1024
    }

    public readonly struct StoredBox
    {
        public long Pointer { get; }
        public int Uid { get; }
        public int ProductId { get; }
        public StoredBox(long pointer, int uid, int productId)
        { Pointer = pointer; Uid = uid; ProductId = productId; }
    }

    public sealed class Candidate
    {
        internal readonly Dictionary<long, bool> CanOmitFromOperationalIndex = new();
        public long Boxes { get; internal set; }
        public long Capacity { get; internal set; }
        public long UnlabelledBoxes { get; internal set; }
        public int AssignedSlots { get; internal set; }
        public Problem Problems { get; internal set; }
        public bool IsConsistent => Problems == Problem.None;
    }

    private readonly Dictionary<int, Candidate> _products = new();
    private readonly HashSet<long> _slots = new();
    private readonly HashSet<long> _indexSlots = new();
    private readonly Dictionary<long, StoredBox> _boxPointers = new();
    private readonly Dictionary<int, StoredBox> _boxUids = new();

    public void Reset(CartSnapshot cart)
    {
        Clear();
        foreach (var row in cart.Rows) _products.Add(row.ProductId, new Candidate());
    }

    public void Clear()
    {
        _products.Clear();
        _slots.Clear();
        _indexSlots.Clear();
        _boxPointers.Clear();
        _boxUids.Clear();
    }

    public bool Contains(int productId) => _products.ContainsKey(productId);
    public Candidate Get(int productId) => _products[productId];

    public void MarkIncomplete()
    {
        foreach (var candidate in _products.Values) candidate.Problems |= Problem.IncompleteRead;
    }

    public void Mark(int? productId, Problem problem)
    {
        if (productId.HasValue && _products.TryGetValue(productId.Value, out var candidate))
            candidate.Problems |= problem;
    }

    public void ValidateSlotIndex(int productId, IReadOnlyList<long>? entries, bool allowMissingEmptySlots)
    {
        var candidate = Get(productId);
        var assigned = candidate.CanOmitFromOperationalIndex;
        _indexSlots.Clear();
        if (entries == null)
        {
            candidate.Problems |= Problem.IndexMismatch;
            return;
        }
        foreach (long slot in entries)
        {
            if (!assigned.ContainsKey(slot) || !_indexSlots.Add(slot))
                candidate.Problems |= Problem.IndexMismatch;
        }
        if (_indexSlots.Count == assigned.Count) return;
        foreach (var slot in assigned)
        {
            if (_indexSlots.Contains(slot.Key) || (allowMissingEmptySlots && slot.Value)) continue;
            candidate.Problems |= Problem.IndexMismatch;
            return;
        }
    }

    public void AddSlot(long slotIdentity, int? assignedProductId, int? nativeBoxCount, int? capacity,
        IReadOnlyList<StoredBox>? boxes, int? nativeRecordCount = null)
    {
        if (slotIdentity == 0) { MarkIncomplete(); return; }
        if (!_slots.Add(slotIdentity)) return;
        if (assignedProductId.HasValue && _products.TryGetValue(assignedProductId.Value, out var assigned))
        {
            assigned.AssignedSlots++;
            // Removing the last box can remove the slot from RackSlots and leave its label intact.
            bool verifiedEmpty = nativeBoxCount == 0 && boxes is { Count: 0 } &&
                nativeRecordCount == 0 && capacity is >= 0;
            assigned.CanOmitFromOperationalIndex.Add(slotIdentity, verifiedEmpty);
            if (!capacity.HasValue || capacity.Value < 0) assigned.Problems |= Problem.CapacityUnavailable;
            else assigned.Capacity = checked(assigned.Capacity + capacity.Value);
        }
        if (boxes == null || !nativeBoxCount.HasValue)
        {
            if (assignedProductId.HasValue) Mark(assignedProductId, Problem.IncompleteRead);
            else MarkIncomplete();
            return;
        }
        bool matchesCount = nativeBoxCount.Value >= 0 && nativeBoxCount.Value == boxes.Count;
        if (!matchesCount) Mark(assignedProductId, Problem.CountMismatch);
        foreach (var box in boxes)
        {
            if (!matchesCount) Mark(box.ProductId, Problem.CountMismatch);
            if (!assignedProductId.HasValue) Mark(box.ProductId, Problem.UnlabelledStock);
            if (box.Pointer == 0 || box.Uid <= 0) Mark(box.ProductId, Problem.MissingBoxIdentity);
            if (assignedProductId.HasValue && assignedProductId.Value != box.ProductId)
            {
                Mark(assignedProductId, Problem.AssignmentMismatch);
                Mark(box.ProductId, Problem.AssignmentMismatch);
            }
            // Track identities even for products outside the cart; no stock can add a cart row.
            if (box.Pointer == 0) continue;
            if (_boxPointers.TryGetValue(box.Pointer, out var previousPointer))
            {
                Mark(previousPointer.ProductId, Problem.DuplicateBox);
                Mark(box.ProductId, Problem.DuplicateBox);
                if (previousPointer.Uid != box.Uid || previousPointer.ProductId != box.ProductId)
                {
                    Mark(previousPointer.ProductId, Problem.IdentityConflict);
                    Mark(box.ProductId, Problem.IdentityConflict);
                }
                continue; // Do not reserve a UID from a rejected conflicting pointer.
            }
            _boxPointers.Add(box.Pointer, box);
            if (box.Uid > 0 && _boxUids.TryGetValue(box.Uid, out var previousUid))
            {
                Mark(previousUid.ProductId, Problem.DuplicateBox);
                Mark(box.ProductId, Problem.DuplicateBox);
                if (previousUid.ProductId != box.ProductId)
                {
                    Mark(previousUid.ProductId, Problem.IdentityConflict);
                    Mark(box.ProductId, Problem.IdentityConflict);
                }
                continue;
            }
            if (box.Uid > 0) _boxUids.Add(box.Uid, box);
            if (!_products.TryGetValue(box.ProductId, out var candidate)) continue;
            candidate.Boxes = checked(candidate.Boxes + 1);
            if (!assignedProductId.HasValue) candidate.UnlabelledBoxes++;
        }
    }
}
