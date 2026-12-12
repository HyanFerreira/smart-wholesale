using System.Reflection;

namespace SmartWholesale.Observer;

// All prefixes/postfixes return void. Only observer-owned __state is passed by reference.
// __result and __runOriginal are read by VALUE; no __args, transpilers or finalizers.
internal static class Hooks
{
    public static void ProductPrefix(MethodBase __originalMethod, PurchasableProduct __instance,
        IPurchaser __0, out Observation? __state) =>
        __state = ObserverRuntime.Enter(__originalMethod, () => NativeRead.Product(__instance, __0));
    public static void GatePostfix(bool __result, bool __runOriginal, Observation? __state) =>
        ObserverRuntime.Exit(__state, __runOriginal, "gate=" + __result + "_gate_only_not_receipt");
    public static void Postfix(bool __runOriginal, Observation? __state) => ObserverRuntime.Exit(__state, __runOriginal);
    public static void LifecyclePostfix(bool __runOriginal, Observation? __state)
    {
        ObserverRuntime.Exit(__state, __runOriginal);
        PatchInventory.DumpRelevant();
    }
    public static void SpawnPrefix(MethodBase __originalMethod, ProductSO __0, out Observation? __state) =>
        __state = ObserverRuntime.Enter(__originalMethod, () => NativeRead.SpawnProduct(__0));
    public static void SpawnPostfix(Box __result, bool __runOriginal, Observation? __state) =>
        ObserverRuntime.Exit(__state, __runOriginal, "box_return_not_receipt", () => NativeRead.Box(__result));
    public static void MoneyPrefix(MethodBase __originalMethod, PlayerPurchaser __instance, float __0,
        out Observation? __state) => __state = ObserverRuntime.Enter(__originalMethod,
            () => NativeRead.Purchaser(__instance), () => NativeRead.Amount(__0), scalarArguments: true);
    public static void SetupPrefix(MethodBase __originalMethod, NetworkBox __instance, int __0, bool __1,
        out Observation? __state) => __state = ObserverRuntime.Enter(__originalMethod,
            () => NativeRead.Setup(__instance, __0), () => "setupProduct=" + __0 + "|newBox=" + __1, scalarArguments: true);
    public static void SetupPostfix(NetworkBox __instance, bool __runOriginal, Observation? __state) =>
        ObserverRuntime.Exit(__state, __runOriginal, "setup_return_not_receipt", () => NativeRead.Setup(__instance, __state?.Info.Product ?? -1));
    public static void InteractionPrefix(MethodBase __originalMethod, PlayerInteraction __instance,
        bool __0, bool __1, out Observation? __state) => __state = ObserverRuntime.Enter(__originalMethod,
            () => NativeRead.Interaction(__instance), () => "hold=" + __0 + "|custom=" + __1, scalarArguments: true);
    public static void InteractionPostfix(PlayerInteraction __instance, bool __runOriginal, Observation? __state) =>
        ObserverRuntime.Exit(__state, __runOriginal, "interact_return_not_purchase", () => NativeRead.Interaction(__instance));
    public static void CartItemPrefix(MethodBase __originalMethod, ItemQuantity __0, SalesType __1,
        out Observation? __state) => __state = ObserverRuntime.Enter(__originalMethod,
            arguments: () => "salesType=" + (int)__1 + "|" + NativeRead.Item(__0));
    public static void CountPrefix(MethodBase __originalMethod, int __0, int __1, out Observation? __state) =>
        __state = ObserverRuntime.Enter(__originalMethod, arguments: () => "amount=" + __0 + "|productArg=" + __1, scalarArguments: true);
    public static void TabletPrefix(MethodBase __originalMethod, bool __0, out Observation? __state) =>
        __state = ObserverRuntime.Enter(__originalMethod, arguments: () => "fromTablet=" + __0 + "|flow=cart_delivery_not_physical", scalarArguments: true);
    public static void Prefix(MethodBase __originalMethod, out Observation? __state) =>
        __state = ObserverRuntime.Enter(__originalMethod); // Sync JSON and user IDs deliberately not read/logged.
}
