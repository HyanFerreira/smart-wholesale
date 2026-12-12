using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace SmartWholesale.Observer;

[BepInPlugin(Guid, "Smart Wholesale Observer", "0.1.0")]
public sealed class Plugin : BasePlugin
{
    public const string Guid = "smartwholesale.observer.phase051";
    private Harmony? _harmony;
    public override void Load()
    {
        ObserverRuntime.Start(Log);
        try
        {
            _harmony = new Harmony(Guid);
            foreach (var target in Targets.All())
            {
                try
                {
                    var method = target.Resolve();
                    if (method == null) { ObserverRuntime.Notice("SKIPPED", "evidence=NAO_IDENTIFICADO|method=" + target.Name + "|reason=signature_not_found"); continue; }
                    PatchInventory.Dump(method, "before");
                    _harmony.Patch(method, prefix: new HarmonyMethod(typeof(Hooks).GetMethod(target.Prefix)!),
                        postfix: new HarmonyMethod(typeof(Hooks).GetMethod(target.Postfix)!));
                    PatchInventory.Dump(method, "after");
                    ObserverRuntime.Notice("REGISTERED", "evidence=CONFIRMADO|method=" + target.Name +
                        "|meaning=registration_only_runtime_behavior_unverified");
                }
                catch (Exception e)
                {
                    // Pair installation may fail partially. Remove only this observer on this target.
                    try { var method = target.Resolve(); if (method != null) _harmony.Unpatch(method, HarmonyPatchType.All, Guid); }
                    catch (Exception) { }
                    ObserverRuntime.Notice("SKIPPED", "evidence=NAO_IDENTIFICADO|method=" + target.Name + "|reason=" + e.GetType().Name);
                }
            }
            PatchInventory.DumpRelevant();
            ObserverRuntime.Notice("CALLBACK_LIMITATION", "evidence=NAO_IDENTIFICADO|subscribers_and_invocation_sites=not_observed" +
                "|reason=field_backed_il2cpp_delegates_have_no_safe_native_method_target|no_delegate_subscription=true");
        }
        catch (Exception e)
        {
            try { _harmony?.UnpatchSelf(); } catch (Exception) { }
            ObserverRuntime.Notice("LOAD_FAILED", "evidence=NAO_IDENTIFICADO|reason=" + e.GetType().Name);
            ObserverRuntime.Stop();
        }
    }
    public override bool Unload()
    {
        ObserverRuntime.Notice("STOP", "evidence=CONFIRMADO|unpatchScope=own_owner_requested");
        ObserverRuntime.Stop();
        try { _harmony?.UnpatchSelf(); ObserverRuntime.Notice("UNPATCH_RETURNED", "evidence=CONFIRMADO|scope=own_owner|meaning=call_returned"); }
        catch (Exception e) { ObserverRuntime.Notice("UNPATCH_FAILED", "evidence=NAO_IDENTIFICADO|reason=" + e.GetType().Name); }
        _harmony = null;
        return true;
    }
}

internal sealed record Target(Type Type, string Method, Type[] Arguments, string Prefix, string Postfix)
{
    public string Name => Type.FullName + "." + Method;
    public MethodInfo? Resolve() => Type.GetMethod(Method, BindingFlags.Public | BindingFlags.NonPublic |
        BindingFlags.Instance | BindingFlags.Static, null, Arguments, null);
}

internal static class Targets
{
    // Explicit overloads; no speculative fallback or calls to target methods.
    public static IEnumerable<Target> All()
    {
        yield return new(typeof(PurchasableProduct), "CanBePurchased", new[] { typeof(IPurchaser) }, nameof(Hooks.ProductPrefix), nameof(Hooks.GatePostfix));
        yield return new(typeof(PurchasableProduct), "Purchase", new[] { typeof(IPurchaser) }, nameof(Hooks.ProductPrefix), nameof(Hooks.Postfix));
        yield return new(typeof(BoxGenerator), "SpawnBoxLocalMarket", new[] { typeof(ProductSO), typeof(UnityEngine.Vector3), typeof(UnityEngine.Quaternion) }, nameof(Hooks.SpawnPrefix), nameof(Hooks.SpawnPostfix));
        foreach (string name in new[] { "Spend", "ApplyTransaction", "RequestPurhcase_RPC" })
            yield return new(typeof(PlayerPurchaser), name, new[] { typeof(float) }, nameof(Hooks.MoneyPrefix), nameof(Hooks.Postfix));
        yield return new(typeof(NetworkBox), "Setup_Broadcast", new[] { typeof(int), typeof(bool) }, nameof(Hooks.SetupPrefix), nameof(Hooks.SetupPostfix));
        yield return new(typeof(PlayerInteraction), "Interact", new[] { typeof(bool), typeof(bool) }, nameof(Hooks.InteractionPrefix), nameof(Hooks.InteractionPostfix));
        foreach (string name in new[] { "AddCart", "ReduceCart" })
            yield return new(typeof(CartManager), name, new[] { typeof(ItemQuantity), typeof(SalesType) }, nameof(Hooks.CartItemPrefix), nameof(Hooks.Postfix));
        foreach (string name in new[] { "ReduceProduct", "ReduceProductNetwork", "RemoveProduct", "RemoveProductNetwork" })
            yield return new(typeof(MarketShoppingCart), name, new[] { typeof(ItemQuantity), typeof(SalesType) }, nameof(Hooks.CartItemPrefix), nameof(Hooks.Postfix));
        yield return new(typeof(MarketShoppingCart), "SetItemCountNetwork", new[] { typeof(int), typeof(int) }, nameof(Hooks.CountPrefix), nameof(Hooks.Postfix));
        yield return new(typeof(MarketShoppingCart), "Purchase", new[] { typeof(bool) }, nameof(Hooks.TabletPrefix), nameof(Hooks.Postfix));
        yield return new(typeof(MarketShoppingCart), "CleanCart", Type.EmptyTypes, nameof(Hooks.Prefix), nameof(Hooks.Postfix));
        yield return new(typeof(CartManager), "SyncCartData_RPC", new[] { typeof(string) }, nameof(Hooks.Prefix), nameof(Hooks.Postfix));
        yield return new(typeof(CartManager), "Initialize", Type.EmptyTypes, nameof(Hooks.Prefix), nameof(Hooks.LifecyclePostfix));
        foreach (string name in new[] { "Clear", "ApplySaveData" })
            yield return new(typeof(SaveManager), name, Type.EmptyTypes, nameof(Hooks.Prefix), nameof(Hooks.LifecyclePostfix));
    }
}

internal static class PatchInventory
{
    public static void Dump(MethodBase method, string stage)
    {
        try
        {
            var info = Harmony.GetPatchInfo(method);
            if (info == null) { ObserverRuntime.Notice("PATCH_INFO", "method=" + method.DeclaringType?.FullName + "." + method.Name + "|stage=" + stage + "|patches=none"); return; }
            foreach (var group in new[] { ("prefix", info.Prefixes), ("postfix", info.Postfixes), ("transpiler", info.Transpilers), ("finalizer", info.Finalizers) })
            foreach (var patch in group.Item2)
                ObserverRuntime.Notice("PATCH_INFO", "evidence=CONFIRMADO|stage=" + stage + "|method=" + method.DeclaringType?.FullName + "." + method.Name +
                    "|kind=" + group.Item1 + "|owner=" + TraceText.Safe(patch.owner) + "|priority=" + patch.priority +
                    "|before=" + TraceText.Safe(string.Join(",", patch.before)) + "|after=" + TraceText.Safe(string.Join(",", patch.after)) +
                    "|patch=" + patch.PatchMethod.DeclaringType?.FullName + "." + patch.PatchMethod.Name);
        }
        catch (Exception e) { ObserverRuntime.Notice("PATCH_INFO_UNAVAILABLE", "evidence=NAO_IDENTIFICADO|reason=" + e.GetType().Name); }
    }
    public static void DumpRelevant()
    {
        try
        {
            string[] names = { "LocalMarketLoadingService", "ScannableLocalMarketProducts", "SmartScanner", "Notepad", "CustomerCounter" };
            int count = 0;
            foreach (var method in Harmony.GetAllPatchedMethods())
            {
                if (++count > 512) { ObserverRuntime.Notice("PATCH_INFO_TRUNCATED", "limit=512|evidence=NAO_IDENTIFICADO"); break; }
                var info = Harmony.GetPatchInfo(method);
                if (info == null) continue;
                if (info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Concat(info.Finalizers)
                    .Any(p => names.Contains(p.PatchMethod.DeclaringType?.Assembly.GetName().Name))) Dump(method, "session_inventory");
            }
        }
        catch (Exception e) { ObserverRuntime.Notice("PATCH_INVENTORY_UNAVAILABLE", "evidence=NAO_IDENTIFICADO|reason=" + e.GetType().Name); }
    }
}
