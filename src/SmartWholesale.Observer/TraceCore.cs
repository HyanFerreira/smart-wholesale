using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SmartWholesale.Observer;

internal sealed record TraceCall(string SessionId, long CallId, long ParentId, long AttemptId, int Epoch,
    int Thread, int Frame, double StartedMs, int Depth, string Method, bool ScopeReset)
{
    public string Correlation => AttemptId == 0 ? "NAO_IDENTIFICADO" : "INFERIDO";
}

internal sealed class TraceCore
{
    public const string PurchaseConclusion = "NAO_IDENTIFICADO";
    public string SessionId { get; } = Guid.NewGuid().ToString("N");
    private readonly object _gate = new();
    private readonly Dictionary<int, Stack<TraceCall>> _threads = new();
    private long _sequence;
    public int Epoch { get; private set; }
    public long NextSequence() { lock (_gate) return ++_sequence; }
    public void Reset() { lock (_gate) { Epoch++; _threads.Clear(); } }
    public TraceCall Begin(int thread, int frame, double ms, string method, bool purchase)
    {
        lock (_gate)
        {
            bool threadReset = false;
            if (!_threads.TryGetValue(thread, out var stack))
            {
                // Bound thread bookkeeping; this is diagnostic, never an authoritative receipt.
                if (_threads.Count >= 64) { _threads.Clear(); threadReset = true; }
                _threads.Add(thread, stack = new Stack<TraceCall>());
            }
            bool reset = threadReset || stack.Count >= 32;
            if (stack.Count > 0)
            {
                var root = stack.Last();
                reset |= (frame >= 0 && root.Frame != frame) || ms - root.StartedMs > 5000;
            }
            if (reset) stack.Clear();
            var parent = stack.Count > 0 ? stack.Peek() : null;
            long id = ++_sequence;
            var call = new TraceCall(SessionId, id, parent?.CallId ?? 0, purchase ? id : parent?.AttemptId ?? 0,
                Epoch, thread, frame, ms, stack.Count + 1, method, reset);
            stack.Push(call);
            return call;
        }
    }
    public bool End(TraceCall call, int thread, int frame, double ms)
    {
        lock (_gate)
        {
            if (call.SessionId != SessionId || call.Epoch != Epoch || !_threads.TryGetValue(thread, out var stack)) return false;
            if (!stack.Any(item => item.CallId == call.CallId)) return false;
            bool valid = thread == call.Thread && (frame < 0 || frame == call.Frame) &&
                ms - call.StartedMs <= 5000 && stack.Count > 0 && stack.Peek().CallId == call.CallId;
            if (valid) stack.Pop(); else stack.Clear();
            return valid;
        }
    }
}

internal sealed class BoxLinks
{
    private readonly int _limit;
    private int _epoch = -1;
    private readonly Dictionary<int, (int Product, long Pointer, int? View)> _uids = new();
    private readonly Dictionary<int, int> _views = new();
    public string Reason { get; private set; } = "none";
    public BoxLinks(int limit) { _limit = limit; }
    public string Observe(int epoch, int? product, int? uid, int? view, long pointer)
    {
        if (_epoch != epoch) { _epoch = epoch; _uids.Clear(); _views.Clear(); }
        Reason = "identity_missing_or_not_ready";
        if (!product.HasValue || !uid.HasValue || uid <= 0 || pointer == 0) return "NAO_IDENTIFICADO";
        if (_uids.TryGetValue(uid.Value, out var old))
        {
            if (old.Product != product || old.Pointer != pointer || (old.View > 0 && view > 0 && old.View != view))
            { Reason = "uid_fields_conflict"; return "INCONSISTENTE"; }
        }
        else if (_uids.Count >= _limit) { Reason = "identity_budget"; return "NAO_IDENTIFICADO"; }
        if (view > 0 && _views.TryGetValue(view.Value, out int previousUid) && previousUid != uid)
        { Reason = "view_uid_conflict"; return "INCONSISTENTE"; }
        Reason = _uids.ContainsKey(uid.Value) ? "identity_seen_again_not_another_purchase" : "identity_first_observed";
        _uids[uid.Value] = (product.Value, pointer, view > 0 ? view : old.View);
        if (view > 0) _views[view.Value] = uid.Value;
        return "CONFIRMADO"; // Identity fields agree locally; NEVER purchase validity.
    }
}

internal readonly record struct CartPair(int Record, int FirstId, int ProductId, int Quantity);
internal sealed class CartTrace
{
    private readonly int _limit;
    public List<CartPair> Pairs { get; } = new();
    public bool Complete { get; private set; } = true;
    public string Reason { get; private set; } = "none";
    public long Identity { get; set; }
    public CartTrace(int limit) { _limit = limit; }
    public void Fail(string reason) { Complete = false; Reason = reason; }
    public bool Add(int record, int firstId, int productId, int quantity)
    {
        if (Pairs.Count >= _limit) { Fail("pair_budget"); return false; }
        Pairs.Add(new CartPair(record, firstId, productId, quantity)); return true;
    }
    public Dictionary<int, long> Totals()
    {
        var totals = new Dictionary<int, long>();
        foreach (var pair in Pairs)
        { totals.TryGetValue(pair.ProductId, out long n); totals[pair.ProductId] = checked(n + pair.Quantity); }
        return totals;
    }
    public string Text => "data=" + Identity.ToString("X", CultureInfo.InvariantCulture) + ",complete=" + Complete +
        ",reason=" + Reason + ",pairs=[" + string.Join(";", Pairs.Select(p =>
            $"r{p.Record}:first={p.FirstId},id={p.ProductId},q={p.Quantity}")) + "]";
    public static string Delta(CartTrace before, CartTrace after)
    {
        if (!before.Complete || !after.Complete || before.Identity != after.Identity) return "NAO_IDENTIFICADO";
        var a = before.Totals(); var b = after.Totals();
        return string.Join(",", a.Keys.Union(b.Keys).OrderBy(id => id).Select(id => {
            a.TryGetValue(id, out long x); b.TryGetValue(id, out long y); return (id, delta: y - x);
        }).Where(p => p.delta != 0).Select(p => p.id + ":" + p.delta.ToString(CultureInfo.InvariantCulture)));
    }
}

internal static class TraceText
{
    public static string Safe(string text) => text.Replace('\r', ' ').Replace('\n', ' ').Replace('|', '/');
    public static string Limit(string text, int max)
    {
        const string suffix = "|messageTruncated=true";
        return text.Length <= max ? text : text.Substring(0, max - suffix.Length) + suffix;
    }
}

internal sealed class TraceBudget
{
    private readonly int _limit;
    private readonly object _gate = new();
    private double _window;
    private int _used;
    private long _dropped;
    public TraceBudget(int limit) { _limit = limit; }
    public bool TryTake(double nowMs, out long dropped)
    {
        lock (_gate)
        {
            dropped = 0;
            if (nowMs >= _window + 1000) { _window = nowMs; _used = 0; }
            if (_used >= _limit) { _dropped++; dropped = _dropped; return false; }
            _used++; dropped = _dropped; _dropped = 0; return true;
        }
    }
}
