using SmartWholesale.Observer;
int passed = 0;
void Check(string name, Action action) { action(); Console.WriteLine("PASS " + name); passed++; }
void Equal<T>(T expected, T actual) { if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}"); }
Check("log budget stops bursts and reports suppressed events on next window", () => {
    var budget = new TraceBudget(2);
    Equal(true, budget.TryTake(0, out _)); Equal(true, budget.TryTake(0, out _));
    Equal(false, budget.TryTake(0, out _));
    Equal(true, budget.TryTake(1000, out long dropped)); Equal(1L, dropped);
});
Check("nested native methods share a diagnostic attempt, never a receipt", () => {
    var core = new TraceCore(); var p = core.Begin(1, 10, 0, "Purchase", true);
    var s = core.Begin(1, 10, 1, "Spend", false);
    Equal(p.AttemptId, s.AttemptId); Equal(2, s.Depth); Equal(p.CallId, s.ParentId);
    Equal("INFERIDO", s.Correlation); Equal("NAO_IDENTIFICADO", TraceCore.PurchaseConclusion);
    Equal(true, core.End(s, 1, 10, 2)); Equal(true, core.End(p, 1, 10, 3));
    Equal(0L, core.Begin(1, 10, 4, "Interact", false).AttemptId);
});
Check("independent threads and remote RPCs never inherit local attempts", () => {
    var core = new TraceCore(); core.Begin(1, 10, 0, "Purchase", true);
    Equal(0L, core.Begin(2, -1, 1, "RPC", false).AttemptId);
});
Check("nested purchase obtains its own attempt and restores parent on return", () => {
    var core = new TraceCore(); var a = core.Begin(1, 10, 0, "Purchase", true);
    var b = core.Begin(1, 10, 1, "Purchase", true); Equal(false, a.AttemptId == b.AttemptId);
    Equal(true, core.End(b, 1, 10, 2)); Equal(a.AttemptId, core.Begin(1, 10, 3, "Spawn", false).AttemptId);
});
Check("missing postfix expires on a new frame", () => {
    var core = new TraceCore(); core.Begin(1, 10, 0, "Purchase", true);
    var next = core.Begin(1, 11, 1, "Spawn", false);
    Equal(0L, next.AttemptId); Equal(true, next.ScopeReset);
});
Check("missing postfix expires without Unity frame information", () => {
    var core = new TraceCore(); core.Begin(1, -1, 0, "Purchase", true);
    Equal(true, core.Begin(1, -1, 5001, "Spawn", false).ScopeReset);
});
Check("out of order postfix invalidates the scope", () => {
    var core = new TraceCore(); var p = core.Begin(1, 10, 0, "Purchase", true);
    core.Begin(1, 10, 1, "Spend", false); Equal(false, core.End(p, 1, 10, 2));
    Equal(0L, core.Begin(1, 10, 3, "Spawn", false).AttemptId);
});
Check("save epoch reset rejects old postfix without clearing new contexts", () => {
    var core = new TraceCore(); var old = core.Begin(1, 10, 0, "Purchase", true); core.Reset();
    var current = core.Begin(1, 10, 1, "Purchase", true); Equal(false, core.End(old, 1, 10, 2));
    Equal(current.AttemptId, core.Begin(1, 10, 3, "Spawn", false).AttemptId);
});
Check("depth is bounded and sequence IDs remain unique across threads", () => {
    var core = new TraceCore(); TraceCall? last = null;
    for (int i=0;i<33;i++) last = core.Begin(1, 10, i, "Nested", false);
    Equal(1, last!.Depth); Equal(true, last.ScopeReset);
    var ids = new System.Collections.Concurrent.ConcurrentBag<long>();
    Parallel.For(1, 50, i => ids.Add(core.Begin(i, 10, 40, "Call", false).CallId));
    Equal(49, ids.Distinct().Count());
});
Check("UID and ViewId remain separate identities; repeats are not suppressed", () => {
    var boxes = new BoxLinks(4);
    Equal("CONFIRMADO", boxes.Observe(1, 187, 36, 80, 101));
    Equal("CONFIRMADO", boxes.Observe(1, 187, 36, 80, 101));
    Equal("CONFIRMADO", boxes.Observe(1, 187, 80, 36, 102));
    Equal("INCONSISTENTE", boxes.Observe(1, 9, 36, 80, 101));
});
Check("invalid or saturated identity data never becomes an acquisition", () => {
    var boxes = new BoxLinks(1);
    Equal("NAO_IDENTIFICADO", boxes.Observe(1, 7, 0, null, 101));
    Equal("CONFIRMADO", boxes.Observe(1, 7, 1, null, 101));
    Equal("NAO_IDENTIFICADO", boxes.Observe(1, 7, 2, null, 102));
    Equal("CONFIRMADO", boxes.Observe(2, 7, 2, null, 102));
});
Check("same ViewId cannot silently identify two UIDs", () => {
    var boxes = new BoxLinks(4); boxes.Observe(1,7,1,80,101);
    Equal("INCONSISTENTE", boxes.Observe(1,7,2,80,102));
});
Check("cart records preserve every pair including multi-key records", () => {
    var snapshot = new CartTrace(4); snapshot.Add(0, 7, 7, 9); snapshot.Add(0, 7, 8, 3); snapshot.Add(1, 7, 7, 2);
    Equal(3, snapshot.Pairs.Count); Equal(11L, snapshot.Totals()[7]); Equal(3L, snapshot.Totals()[8]);
    Equal(7, snapshot.Pairs[1].FirstId); Equal(8, snapshot.Pairs[1].ProductId);
});
Check("truncated or failed snapshot is explicitly incomplete", () => {
    var snapshot = new CartTrace(1); Equal(true, snapshot.Add(0, 7, 7, 1));
    Equal(false, snapshot.Add(0, 7, 8, 9)); Equal(false, snapshot.Complete);
    Equal("pair_budget", snapshot.Reason);
});
Check("quantity differences are evidence of values, not a causal receipt", () => {
    var before = new CartTrace(4); before.Add(0,7,7,9);
    var after = new CartTrace(4); after.Add(0,7,7,8);
    Equal("7:-1", CartTrace.Delta(before, after)); after.Fail("native_read");
    Equal("NAO_IDENTIFICADO", CartTrace.Delta(before,after));
});
Check("line formatting prevents injection and declares truncation", () => {
    Equal(false, TraceText.Safe("one\r\ntwo|three").Contains('\n'));
    Equal(false, TraceText.Safe("one|two").Contains('|'));
    var line = TraceText.Limit(new string('a',100),60);
    Equal(true, line.EndsWith("messageTruncated=true")); Equal(true,line.Length<=60);
});
Check("late postfix cannot clear a new same-epoch frame scope", () => {
    var core = new TraceCore(); var old = core.Begin(1,10,0,"Purchase",true);
    var current = core.Begin(1,11,1,"Purchase",true); Equal(false,core.End(old,1,11,2));
    Equal(current.AttemptId,core.Begin(1,11,3,"Spawn",false).AttemptId);
});
Check("another observer execution cannot finish a previous session call", () => {
    var a=new TraceCore(); var old=a.Begin(1,10,0,"Purchase",true);
    var b=new TraceCore(); var current=b.Begin(1,10,0,"Purchase",true);
    Equal(false,b.End(old,1,10,1)); Equal(current.AttemptId,b.Begin(1,10,2,"Spawn",false).AttemptId);
});
Check("identity limit and repeated observations have explicit diagnostic reasons", () => {
    var links=new BoxLinks(1); links.Observe(1,7,1,80,101); links.Observe(1,7,1,80,101);
    Equal("identity_seen_again_not_another_purchase",links.Reason);
    links.Observe(1,7,2,81,102); Equal("identity_budget",links.Reason);
});
Check("cart identity changes prevent misleading quantity deltas", () => {
    var a=new CartTrace(4){Identity=101}; a.Add(0,7,7,9);
    var b=new CartTrace(4){Identity=102}; b.Add(0,7,7,8);
    Equal("NAO_IDENTIFICADO",CartTrace.Delta(a,b));
});
Check("cart totals preserve negative raw values and avoid Int32 overflow", () => {
    var a=new CartTrace(4);a.Add(0,7,7,int.MaxValue);a.Add(1,7,7,int.MaxValue);a.Add(2,8,8,-2);
    Equal(4294967294L,a.Totals()[7]);Equal(-2L,a.Totals()[8]);
});
Check("thread bookkeeping limit explicitly marks lost scope coverage", () => {
    var core=new TraceCore();for(int i=1;i<=64;i++)core.Begin(i,-1,0,"Call",false);
    Equal(true,core.Begin(65,-1,1,"Call",false).ScopeReset);
});
Console.WriteLine($"{passed} observer checks passed.");
