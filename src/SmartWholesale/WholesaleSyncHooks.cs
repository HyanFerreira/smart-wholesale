using System.Reflection;
namespace SmartWholesale;

// No return false, ref native arguments, delegate replacement, transpiler or finalizer.
internal static class WholesaleSyncHooks
{
    public static void InteractionPrefix(PlayerInteraction __instance,bool __0,bool __1,out long __state)=>
        __state=WholesaleSyncRuntime.Enter(SyncKind.Interact,()=>WholesaleSyncNative.Interaction(__instance,__0,__1,!WholesaleSyncRuntime.Core.HasContext),true);
    public static void HoldingPrefix(PurchasableProduct __instance,out long __state)=>
        __state=WholesaleSyncRuntime.Enter(SyncKind.Holding,()=>WholesaleSyncNative.Product(__instance));
    public static void PurchasePrefix(PurchasableProduct __instance,IPurchaser __0,out long __state)=>
        __state=WholesaleSyncRuntime.Enter(SyncKind.Purchase,()=>WholesaleSyncNative.Product(__instance,__0));
    public static void GatePrefix(PurchasableProduct __instance,IPurchaser __0,out long __state)=>
        __state=WholesaleSyncRuntime.Enter(SyncKind.Gate,()=>WholesaleSyncNative.Product(__instance,__0));
    public static void SpendPrefix(PlayerPurchaser __instance,float __0,out long __state)=>
        __state=WholesaleSyncRuntime.Enter(SyncKind.Spend,()=>WholesaleSyncNative.Money(__instance,__0,false));
    public static void ApplyPrefix(PlayerPurchaser __instance,float __0,out long __state)=>
        __state=WholesaleSyncRuntime.Enter(SyncKind.Apply,()=>WholesaleSyncNative.Money(__instance,__0,true));
    public static void ApplyPostfix(PlayerPurchaser __instance,float __0,bool __runOriginal,long __state)=>
        WholesaleSyncRuntime.Exit(__state,__runOriginal,read:()=>WholesaleSyncNative.Money(__instance,__0,true));
    public static void MoneyPrefix(MoneyManager __instance,float __0,MoneyManager.TransitionType __1,out long __state)=>
        __state=WholesaleSyncRuntime.Enter(SyncKind.Money,()=>new SyncFacts(WholesaleSyncNative.Pointer(__instance),Cost:__0,Transition:(int)__1));
    public static void SpawnPrefix(ProductSO __0,out long __state)=>
        __state=WholesaleSyncRuntime.Enter(SyncKind.Spawn,()=>new SyncFacts(Product:__0.ID));
    public static void SpawnPostfix(Box __result,bool __runOriginal,long __state)=>
        WholesaleSyncRuntime.Exit(__state,__runOriginal,read:()=>WholesaleSyncNative.Box(__result));
    public static void Postfix(bool __runOriginal,long __state)=>WholesaleSyncRuntime.Exit(__state,__runOriginal);
    public static void BoolPostfix(bool __result,bool __runOriginal,long __state)=>WholesaleSyncRuntime.Exit(__state,__runOriginal,__result);
    public static void ItemMutationPrefix(MethodBase __originalMethod,ItemQuantity __0,SalesType __1)=>WholesaleSyncRuntime.Mutation(__originalMethod,__0,__1);
    public static void MutationPrefix(MethodBase __originalMethod)=>WholesaleSyncRuntime.Mutation(__originalMethod);
    public static void MutationPostfix(){} // No attempt state on mutation hooks; entry invalidation is sufficient.
    public static void CartLifecyclePrefix()=>WholesaleSyncRuntime.Lifecycle(false);
    public static void WorldPrefix()=>WholesaleSyncRuntime.Lifecycle(true);
}
