using System;
using System.Collections.Generic;

namespace SmartWholesale;

// Disposable projection for drawing, never an authoritative shopping list.
internal sealed class CartSnapshot
{
    internal readonly struct Line
    {
        public int ProductId { get; }
        public long Boxes { get; }
        public Line(int productId, long boxes) { ProductId = productId; Boxes = boxes; }
    }

    private readonly Dictionary<int, long> _counts = new();
    public List<Line> Rows { get; } = new();
    public long Total { get; private set; }

    public void Reset()
    {
        _counts.Clear();
        Rows.Clear();
        Total = 0;
    }

    public void Add(int productId, int count)
    {
        if (count <= 0) return;
        _counts.TryGetValue(productId, out long previous);
        _counts[productId] = checked(previous + count);
        Total = checked(Total + count);
    }

    public void Complete()
    {
        Rows.Clear();
        foreach (var pair in _counts) Rows.Add(new Line(pair.Key, pair.Value));
        Rows.Sort(static (a, b) => a.ProductId.CompareTo(b.ProductId));
    }

    public bool SameAs(CartSnapshot other)
    {
        if (Rows.Count != other.Rows.Count || Total != other.Total) return false;
        for (int i = 0; i < Rows.Count; i++)
            if (Rows[i].ProductId != other.Rows[i].ProductId || Rows[i].Boxes != other.Rows[i].Boxes)
                return false;
        return true;
    }
}
