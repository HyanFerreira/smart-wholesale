using System.Globalization;
using System.Collections.Generic;

namespace SmartWholesale;

// Detached value: no native wrappers survive a sample or a session reset.
internal readonly struct WarehouseStock
{
    public bool Available { get; }
    public long Boxes { get; }
    public long Capacity { get; }
    public bool IsEmpty => Available && Boxes == 0;
    public string Text => Available
        ? "(" + Boxes.ToString(CultureInfo.InvariantCulture) + "/" + Capacity.ToString(CultureInfo.InvariantCulture) + ")"
        : "—";

    private WarehouseStock(long boxes, long capacity)
    { Available = true; Boxes = boxes; Capacity = capacity; }

    public static WarehouseStock From(WarehouseAudit.Candidate candidate) =>
        candidate.IsConsistent && candidate.AssignedSlots > 0
            ? new WarehouseStock(candidate.Boxes, candidate.Capacity) : default;

    public bool SameAs(WarehouseStock other) => Available == other.Available &&
        Boxes == other.Boxes && Capacity == other.Capacity;
}

// Transient projection only. Retain runs before the polling gate; Clear runs on failure/session reset.
internal sealed class WarehouseStockCache
{
    private readonly Dictionary<int, WarehouseStock> _values = new();
    private readonly HashSet<int> _wanted = new();
    private readonly List<int> _removed = new();
    public WarehouseStock Get(int id) => _values.TryGetValue(id, out var value) ? value : default;
    public void Set(int id, WarehouseStock stock) => _values[id] = stock;
    public void Clear() { _values.Clear(); _wanted.Clear(); _removed.Clear(); }
    public void Retain(CartSnapshot cart)
    {
        _wanted.Clear();
        foreach (var row in cart.Rows) _wanted.Add(row.ProductId);
        _removed.Clear();
        foreach (int id in _values.Keys) if (!_wanted.Contains(id)) _removed.Add(id);
        foreach (int id in _removed) _values.Remove(id);
    }
}
