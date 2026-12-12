using System;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Threading;
using BepInEx.Logging;
using UnityEngine;

namespace SmartWholesale.Observer;

internal sealed record Observation(TraceCall Call, CartTrace Before, NativeInfo Info, string Arguments, bool Captured);

internal static class ObserverRuntime
{
    internal static TraceCore Core { get; private set; } = new();
    private static readonly TraceBudget Budget = new(40);
    private static readonly TraceBudget MetadataBudget = new(256);
    private static readonly TraceBudget CaptureBudget = new(20);
    private static readonly TraceBudget GateCaptureBudget = new(4);
    private static BoxLinks Boxes = new(512);
    private static readonly object Gate = new();
    private static ManualLogSource? _log;
    private static int _mainThread;
    private static long _cartIdentity;
    private static volatile bool _active;
    [ThreadStatic] private static bool _insideObserver;
    private static double Now => Stopwatch.GetTimestamp() * 1000d / Stopwatch.Frequency;
    private static bool MainThread => Thread.CurrentThread.ManagedThreadId == _mainThread;
    private static int Frame => MainThread ? Time.frameCount : -1;

    public static void Start(ManualLogSource log)
    {
        Core = new TraceCore(); Boxes = new BoxLinks(512); _cartIdentity = 0;
        _log = log; _mainThread = Thread.CurrentThread.ManagedThreadId; _active = true;
        Notice("START", "limits=40_event_messages_per_second,256_metadata_per_second,20_captures_per_second,4_gate_captures_per_second,9000_chars,64_pairs,128_records,32_depth,512_identities" +
            "|correlation=INFERIDO|purchaseConclusion=NAO_IDENTIFICADO|no_finalizers=true");
    }
    public static void Stop() { _active = false; Core.Reset(); }
    public static void Notice(string name, string detail, bool eventRecord = false)
    {
        try
        {
            double now = Now;
            long dropped = 0;
            if (!eventRecord && !MetadataBudget.TryTake(now, out dropped)) { RateNotice("metadata", dropped); return; }
            string line = "[SW-OBSERVER]|session=" + Core.SessionId + "|epoch=" + Core.Epoch +
                "|seq=" + Core.NextSequence() + "|monoMs=" + now.ToString("F3", CultureInfo.InvariantCulture) +
                "|thread=" + Thread.CurrentThread.ManagedThreadId + "|event=" + TraceText.Safe(name) +
                "|suppressedSinceLastLog=" + dropped + "|" + detail;
            _log?.LogInfo(TraceText.Limit(line, 9000));
        }
        catch (Exception) { /* Logging must not affect native control flow. */ }
    }
    private static void RateNotice(string kind, long dropped)
    {
        if (dropped != 1) return;
        try { _log?.LogWarning("[SW-OBSERVER]|session=" + Core.SessionId + "|seq=" + Core.NextSequence() +
            "|event=RATE_LIMIT|kind=" + kind + "|captureIncomplete=true|evidence=NAO_IDENTIFICADO"); }
        catch (Exception) { }
    }
    public static Observation? Enter(MethodBase method, Func<NativeInfo>? read = null,
        Func<string>? arguments = null, bool scalarArguments = false)
    {
        if (!_active || _insideObserver) return null;
        _insideObserver = true;
        TraceCall? call = null;
        try
        {
            lock (Gate)
            {
                bool main = MainThread;
                bool sampled = (method.Name == "CanBePurchased" ? GateCaptureBudget : CaptureBudget).TryTake(Now, out _);
                bool captured = main && sampled;
                var before = captured ? NativeRead.Cart() : MissingCart(main ? "capture_budget" : "off_main_thread");
                bool boundary = method.DeclaringType == typeof(SaveManager) ||
                    (method.DeclaringType == typeof(CartManager) && method.Name == "Initialize");
                if ((main && boundary) || (captured && before.Identity != _cartIdentity))
                {
                    Core.Reset(); _cartIdentity = before.Identity;
                    Notice("CONTEXT_RESET", "evidence=CONFIRMADO|reason=save_cart_lifecycle_or_identity_change");
                }
                int frame = Frame;
                bool purchase = method.DeclaringType == typeof(PurchasableProduct) && method.Name == "Purchase";
                call = Core.Begin(Thread.CurrentThread.ManagedThreadId, frame, Now,
                    method.DeclaringType?.FullName + "." + method.Name, purchase);
                var info = SafeRead(captured, read);
                string args = captured || scalarArguments ? SafeArguments(arguments) : "arguments=NAO_IDENTIFICADO_capture_omitted";
                var state = new Observation(call, before, info, args, captured);
                Write(state, "Prefix", info, before, "originalRan=not_yet_known");
                if (purchase && captured)
                {
                    try { Notice("CALLBACK_FIELDS", "evidence=CONFIRMADO|attempt=" + call.AttemptId + "|" + NativeRead.Callbacks()); }
                    catch (Exception e) { Notice("CALLBACK_UNAVAILABLE", "evidence=NAO_IDENTIFICADO|reason=" + e.GetType().Name); }
                }
                return state;
            }
        }
        catch (Exception e)
        {
            if (call != null) Core.End(call, Thread.CurrentThread.ManagedThreadId, -1, Now);
            Notice("OBSERVER_FAILURE", "evidence=NAO_IDENTIFICADO|stage=Prefix|reason=" + e.GetType().Name);
            return null;
        }
        finally { _insideObserver = false; }
    }
    public static void Exit(Observation? state, bool originalRan, string result = "void_normal_return_not_receipt",
        Func<NativeInfo>? read = null)
    {
        if (!_active || state == null || _insideObserver) return;
        _insideObserver = true;
        try
        {
            lock (Gate)
            {
                var after = MainThread && state.Captured ? NativeRead.Cart() : MissingCart("capture_omitted");
                bool valid = Core.End(state.Call, Thread.CurrentThread.ManagedThreadId, Frame, Now);
                var info = read == null ? state.Info : SafeRead(MainThread && state.Captured, read);
                info = info with { Product = info.Product ?? state.Info.Product };
                Write(state, "Postfix", info, after,
                    "originalRan=" + originalRan + "|observedResult=" + TraceText.Safe(result) +
                    "|scopeConsistent=" + valid + "|delta=" + CartTrace.Delta(state.Before, after), valid);
            }
        }
        catch (Exception e)
        { Notice("OBSERVER_FAILURE", "evidence=NAO_IDENTIFICADO|stage=Postfix|reason=" + e.GetType().Name); }
        finally { _insideObserver = false; }
    }
    private static CartTrace MissingCart(string reason) { var c = new CartTrace(64); c.Fail(reason); return c; }
    private static NativeInfo SafeRead(bool main, Func<NativeInfo>? read)
    {
        if (!main) return new NativeInfo(0, Note: "native_reads_skipped_thread_or_capture_budget");
        try { return read == null ? new NativeInfo(0, Note: "not_applicable") : read(); }
        catch (Exception e) { return new NativeInfo(0, Note: "unavailable_" + e.GetType().Name); }
    }
    private static string SafeArguments(Func<string>? read)
    {
        try { return read?.Invoke() ?? "arguments=not_collected"; }
        catch (Exception e) { return "arguments=unavailable_" + e.GetType().Name; }
    }
    private static void Write(Observation state, string stage, NativeInfo info, CartTrace cart,
        string detail, bool consistent = true)
    {
        var c = state.Call;
        if (!Budget.TryTake(Now, out long dropped)) { RateNotice("events", dropped); return; }
        bool currentScope = consistent && c.SessionId == Core.SessionId && c.Epoch == Core.Epoch;
        string identity = currentScope
            ? Boxes.Observe(c.Epoch, info.BoxProduct, info.Uid, info.ViewId, info.Box) : "NAO_IDENTIFICADO";
        if (info.Product.HasValue && info.BoxProduct.HasValue && info.Product != info.BoxProduct) identity = "INCONSISTENTE";
        string role;
        try { role = MainThread && state.Captured ? NativeRead.Role() : "role=NAO_IDENTIFICADO_capture_omitted"; }
        catch (Exception) { role = "role=NAO_IDENTIFICADO_read_failed"; }
        Notice(c.Method, "evidence=" + (consistent ? "CONFIRMADO" : "INCONSISTENTE") +
            "|stage=" + stage + "|call=" + c.CallId + "|parent=" + c.ParentId + "|attempt=" + c.AttemptId +
            "|callEpoch=" + c.Epoch + "|frame=" + Frame + "|entryFrame=" + c.Frame + "|depth=" + c.Depth + "|scopeReset=" + c.ScopeReset +
            "|correlation=" + c.Correlation + "|purchaseConclusion=" + TraceCore.PurchaseConclusion +
            "|capture=" + state.Captured + "|suppressedEvents=" + dropped + "|identityEvidence=" + identity +
            "|identityReason=" + (currentScope ? Boxes.Reason : "invalid_scope") +
            "|identityMeaning=local_fields_only_not_receipt|" + info.Text +
            "|" + role + "|" + state.Arguments + "|before=" + state.Before.Text +
            (stage == "Postfix" ? "|after=" + cart.Text : "") + "|" + detail, eventRecord: true);
    }
}
