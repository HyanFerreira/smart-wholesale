using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using BepInEx;
using HarmonyLib;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SmartWholesale;

internal static class WholesaleSyncRuntime
{
    internal const string Owner="smartwholesale.sync.localmarket.v040";
    internal static WholesaleSyncCore Core { get; private set; }=new();
    private static Harmony? _harmony;
    private static readonly List<MethodBase> Methods=new();
    private static readonly object Gate=new();
    private static int _thread,_scene;
    private static long _player;
    private static volatile bool _active;
    private static double _nextWarning;
    private static double Now=>Time.realtimeSinceStartupAsDouble;
    private static bool MainThread=>Thread.CurrentThread.ManagedThreadId==_thread;
    internal static void Start()
    {
        _thread=Thread.CurrentThread.ManagedThreadId;_scene=SceneManager.GetActiveScene().handle;_player=0;
        Core=new WholesaleSyncCore();
        Core.Notice=message=>Plugin.Instance.Log.LogInfo("[Wholesale Sync]|session="+Core.SessionId+"|"+message);
        try
        {
            // Version gate is read-only and runs once, never per frame or per purchase.
            RequireHash(Path.Combine(Paths.GameRootPath,"GameAssembly.dll"),"B24E369FFE86433C198672A5E7A856D7C993BD941D5DB0F8EEDBFD2A4B66DC45");
            RequireHash(Path.Combine(Paths.BepInExRootPath,"interop","Assembly-CSharp.dll"),"7B02586E028541DB4A793D22C8C82246831A644BC7A34253B85E42300951BA33");
            _harmony=new Harmony(Owner);Methods.Clear();
            foreach(var target in Targets())
            {
                var method=target.Type.GetMethod(target.Name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static,null,target.Args,null)
                    ?? throw new MissingMethodException(target.Type.Name,target.Name);
                _harmony.Patch(method,new HarmonyMethod(typeof(WholesaleSyncHooks).GetMethod(target.Prefix)!){priority=Priority.First},
                    new HarmonyMethod(typeof(WholesaleSyncHooks).GetMethod(target.Postfix)!){priority=Priority.Last});
                Methods.Add(method);
            }
            CheckPatches();_active=true;
            Plugin.Instance.Log.LogInfo("Wholesale Sync ready: physical offline acquisitions only; runtime validation pending; no delivery/scanner/network compensation.");
        }
        catch(Exception e)
        {
            Core.Disable("startup_"+e.GetType().Name);_active=false;
            try{_harmony?.UnpatchSelf();}catch(Exception){}
            Plugin.Instance.Log.LogWarning("Wholesale Sync unavailable; HUD preserved: "+e.Message);
        }
    }
    private static void RequireHash(string path,string expected)
    {
        using var input=File.OpenRead(path);using var algorithm=SHA256.Create();
        if(Convert.ToHexString(algorithm.ComputeHash(input))!=expected)throw new InvalidOperationException("unsupported game fingerprint");
    }
    private static void CheckPatches()
    {
        foreach(var method in Methods)
        {
            var info=Harmony.GetPatchInfo(method)??throw new InvalidOperationException("hook missing");
            if(info.Transpilers.Count>0 || info.Finalizers.Count>0)throw new InvalidOperationException("unreviewed patch kind");
            foreach(var group in new[]{info.Prefixes,info.Postfixes})foreach(var patch in group)
            {
                var name=patch.PatchMethod.DeclaringType?.Assembly.GetName().Name;
                if(name!="SmartWholesale" && name!="SmartWholesale.Observer" && name!="LocalMarketLoadingService" &&
                    name!="ScannableLocalMarketProducts" && name!="SmartScanner" && name!="CustomerCounter" && name!="Notepad")
                    throw new InvalidOperationException("unreviewed hook owner: "+patch.owner);
            }
            if(!info.Prefixes.Any(p=>p.owner==Owner) || !info.Postfixes.Any(p=>p.owner==Owner))throw new InvalidOperationException("own hook missing");
        }
    }
    internal static void Stop()
    {
        _active=false;
        Core.RequestCancellation("unload requested");
        lock(Gate)StopLocked();
    }
    private static void StopLocked()
    {
        _active=false;Core.Suspend("unload");try{_harmony?.UnpatchSelf();}catch(Exception e){Plugin.Instance.Log.LogWarning("Sync unpatch failed: "+e.Message);}
        _harmony=null;Methods.Clear();
    }
    internal static void ConfigurationChanged(bool enabled)
    {
        // No Gate wait in the config callback: native dispatch can hold it and wait on
        // another thread. Generation invalidation needs no Unity access or collection edits.
        if(!enabled)Core.RequestCancellation("disabled in own config");
    }
    internal static long Enter(SyncKind kind,Func<SyncFacts> read,bool root=false)
    {
        lock(Gate)return EnterLocked(kind,read,root);
    }
    private static long EnterLocked(SyncKind kind,Func<SyncFacts> read,bool root)
    {
        if(!_active)return 0;
        if(!MainThread){Core.Suspend("off Unity thread");return 0;}
        try
        {
            if(!WholesaleSyncConfiguration.Allow(Core,Plugin.Instance.SyncEnabled.Value))return 0;
            if(!root && !Core.HasContext)return 0;
            WholesaleSyncNative.RequireOffline();
            SyncCart? cart=null;
            var facts=read();
            if(root && !Core.HasContext)
            {
                if(!facts.Eligible)return 0;
                long player=WholesaleSyncNative.Pointer(WholesaleSyncNative.LocalPlayer());
                if(_player!=0 && player!=_player)Core.Suspend("local player changed");
                _player=player;
                if(_scene!=SceneManager.GetActiveScene().handle){Core.Suspend("scene changed");_scene=SceneManager.GetActiveScene().handle;}
                CheckPatches();cart=WholesaleSyncNative.ReadCart();
            }
            return Core.Enter(kind,facts,Time.frameCount,Now,cart);
        }
        catch(Exception e){Failure(e);return 0;}
    }
    internal static void Exit(long token,bool ran,bool result=true,Func<SyncFacts>? read=null)
    {
        lock(Gate)ExitLocked(token,ran,result,read);
    }
    private static void ExitLocked(long token,bool ran,bool result,Func<SyncFacts>? read)
    {
        if(!_active || token==0)return;
        if(!MainThread){Core.Suspend("off Unity thread");return;}
        try
        {
            if(!WholesaleSyncConfiguration.Allow(Core,Plugin.Instance.SyncEnabled.Value))return;
            WholesaleSyncNative.RequireOffline();
            if(_player!=WholesaleSyncNative.Pointer(WholesaleSyncNative.LocalPlayer())){Core.Suspend("player changed during acquisition");return;}
            Core.Exit(token,ran,result,read?.Invoke());
        }
        catch(Exception e){Failure(e);}
    }
    internal static void Mutation(MethodBase method,ItemQuantity? item=null,SalesType salesType=SalesType.PRODUCT)
    {
        lock(Gate)MutationLocked(method,item,salesType);
    }
    private static void MutationLocked(MethodBase method,ItemQuantity? item,SalesType salesType)
    {
        if(!_active)return;
        if(!MainThread){Core.ExternalMutation();Core.Suspend("mutation off Unity thread");return;}
        try{Core.ObserveMutation(method.DeclaringType!.Name+"."+method.Name,item?.FirstItemID??0,WholesaleSyncNative.Pointer(item),(int)salesType);}
        catch(Exception e){Core.ExternalMutation();Failure(e);}
    }
    internal static void Lifecycle(bool world)
    {
        lock(Gate)
        {
            if(!_active)return;
            if(world)Core.ResetWorld();else{Core.ExternalMutation();Core.Suspend("cart lifecycle");}
        }
    }
    private static void Failure(Exception e)
    {
        Core.Suspend("capture_"+e.GetType().Name);
        try
        {
            if(MainThread && Now>=_nextWarning){_nextWarning=Now+30;Plugin.Instance.Log.LogWarning("Wholesale Sync capture unavailable; candidate blocked: "+e.Message);}
        }
        catch(Exception) { /* Diagnostics must not affect original game control flow. */ }
    }
    internal static void Tick()
    {
        lock(Gate)TickLocked();
    }
    private static void TickLocked()
    {
        Core.ApplyCancellation();
        if(!_active || !MainThread || !Core.HasWork)return;
        try
        {
            if(!WholesaleSyncConfiguration.Allow(Core,Plugin.Instance.SyncEnabled.Value) || _scene!=SceneManager.GetActiveScene().handle ||
                _player!=WholesaleSyncNative.Pointer(WholesaleSyncNative.LocalPlayer()) || !WholesaleSyncNative.ContextClear())
            {Core.Suspend("context changed before dispatch");return;}
            CheckPatches();
            // Any unclosed synchronous hook cannot cross a Unity frame.
            Core.Expire(Time.frameCount,Now);
            Core.Flush(Time.frameCount,Now,WholesaleSyncNative.ReadCart,WholesaleSyncNative.Reduce,
                ()=>_active && Plugin.Instance.SyncEnabled.Value);
        }
        catch(Exception e){Failure(e);}
    }
    internal sealed record Target(Type Type,string Name,Type[] Args,string Prefix,string Postfix="Postfix");
    internal static IEnumerable<Target> Targets()
    {
        yield return new(typeof(PlayerInteraction),"Interact",new[]{typeof(bool),typeof(bool)},"InteractionPrefix");
        yield return new(typeof(PurchasableProduct),"HoldingInteract",Type.EmptyTypes,"HoldingPrefix","BoolPostfix");
        yield return new(typeof(PurchasableProduct),"Purchase",new[]{typeof(IPurchaser)},"PurchasePrefix");
        yield return new(typeof(PurchasableProduct),"CanBePurchased",new[]{typeof(IPurchaser)},"GatePrefix","BoolPostfix");
        yield return new(typeof(PlayerPurchaser),"Spend",new[]{typeof(float)},"SpendPrefix");
        yield return new(typeof(PlayerPurchaser),"ApplyTransaction",new[]{typeof(float)},"ApplyPrefix","ApplyPostfix");
        yield return new(typeof(MoneyManager),"MoneyTransition",new[]{typeof(float),typeof(MoneyManager.TransitionType),typeof(bool)},"MoneyPrefix");
        yield return new(typeof(BoxGenerator),"SpawnBoxLocalMarket",new[]{typeof(ProductSO),typeof(Vector3),typeof(Quaternion)},"SpawnPrefix","SpawnPostfix");
        foreach(string name in new[]{"AddCart","ReduceCart"})yield return new(typeof(CartManager),name,new[]{typeof(ItemQuantity),typeof(SalesType)},"ItemMutationPrefix","MutationPostfix");
        foreach(string name in new[]{"TryAddProduct","AddProduct","AddProductNetwork","ReduceProduct","ReduceProductNetwork","RemoveProduct","RemoveProductNetwork"})
            yield return new(typeof(MarketShoppingCart),name,new[]{typeof(ItemQuantity),typeof(SalesType)},"ItemMutationPrefix","MutationPostfix");
        foreach(string name in new[]{"Purchase","PurchaseNetwork"})yield return new(typeof(MarketShoppingCart),name,new[]{typeof(bool)},"MutationPrefix","MutationPostfix");
        foreach(string name in new[]{"OnItemCountChangedByButtons","OnItemCountChangedByButtonsNetwork","SetItemCountNetwork"})
            yield return new(typeof(MarketShoppingCart),name,new[]{typeof(int),typeof(int)},"MutationPrefix","MutationPostfix");
        yield return new(typeof(MarketShoppingCart),"RemoveDisabledProductFromCart",new[]{typeof(int)},"MutationPrefix","MutationPostfix");
        yield return new(typeof(MarketShoppingCart),"CleanCart",Type.EmptyTypes,"MutationPrefix","MutationPostfix");
        yield return new(typeof(CartManager),"SyncCartData_RPC",new[]{typeof(string)},"MutationPrefix","MutationPostfix");
        yield return new(typeof(CartManager),"Initialize",Type.EmptyTypes,"CartLifecyclePrefix","MutationPostfix");
        foreach(string name in new[]{"Clear","ApplySaveData"})yield return new(typeof(SaveManager),name,Type.EmptyTypes,"WorldPrefix","MutationPostfix");
        foreach(string name in new[]{"OnItemCountChangedByButtons","OnItemCountChangedByButtonsNetwork","SetItemCountNetwork"})
            yield return new(typeof(CartItem),name,new[]{typeof(int)},"MutationPrefix","MutationPostfix");
        foreach(string name in new[]{"OnItemCountChangedSingle","OnItemCountChangedByInput"})yield return new(typeof(CartItem),name,new[]{typeof(string)},"MutationPrefix","MutationPostfix");
        yield return new(typeof(CartItem),"RemoveProductFromCart",Type.EmptyTypes,"MutationPrefix","MutationPostfix");
    }
}

public sealed class WholesaleSyncBehaviour:MonoBehaviour
{
    public WholesaleSyncBehaviour(IntPtr pointer):base(pointer){}
    public void Update()=>WholesaleSyncRuntime.Tick();
    [HideFromIl2Cpp] public void Shutdown()=>WholesaleSyncRuntime.Stop();
}
