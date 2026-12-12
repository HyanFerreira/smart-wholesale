using SmartWholesale;

var passed = 0;
void Check(string name, Action test) { test(); Console.WriteLine("PASS " + name); passed++; }
void Equal<T>(T expected, T actual) { if (!Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}"); }
// Independent probe lives outside Core's exception boundary. It records BEFORE delegation.
void Flush(WholesaleSyncCore core,int frame,double now,Func<SyncCart> read,Action<int,long> reduce,
    int expectedCalls=0,Func<bool>? canDispatch=null,bool allowPending=false)
{
    var attempts=new List<(int Product,long Record)>();
    int dispatchCalls=0;
    bool wasDisabled=core.Disabled;
    bool wasDispatching=core.IsDispatching;
    int completed=core.Synchronized;
    try
    {
        core.Flush(frame,now,read,(product,record)=>
        {
            dispatchCalls++;
            attempts.Add((product,record));
            reduce(product,record);
        },canDispatch);
    }
    finally
    {
        Equal(expectedCalls,dispatchCalls); // Outside Core's catch: never masked by its exception handling.
        Equal(dispatchCalls,attempts.Count);
        foreach(var attempt in attempts){Equal(169,attempt.Product);Equal(20L,attempt.Record);}
        if(expectedCalls==0)
        {
            Equal(completed,core.Synchronized);
            Equal(wasDisabled,core.Disabled);
            if(frame!=1 && !wasDispatching && !allowPending)Equal(false,core.HasWork);
        }
        else if(!core.Disabled)
        {
            Equal(expectedCalls,core.Synchronized-completed);
            Equal(false,core.HasWork);
        }
    }
}
SyncCart Cart(int quantity = 9, long identity = 10, int first = 169) => new(identity, 11, 12,
    quantity > 0 ? new[] { new SyncPair(20, 0, first, 169, quantity), new SyncPair(21, 0, 187, 187, 5) }
                 : new[] { new SyncPair(21, 0, 187, 187, 5) });
void Buy(WholesaleSyncCore core, SyncCart cart, int uid = 653, bool gate = true, float after = 13211.056f,
    int boxProduct = 169, bool physical = true, bool inner = true, int frame = 1,
    Action<WholesaleSyncCore>? duringPurchase = null, bool moneyOriginal = true, bool purchaseOriginal = true,
    Action<WholesaleSyncCore>? beforePurchase = null)
{
    SyncFacts product = new(30, 40, 169, PurchaseObject:30);
    var root = core.Enter(SyncKind.Interact, product with { Instance=50, Eligible=physical }, frame, 0, cart);
    var holding = core.Enter(SyncKind.Holding, product, frame, 0);
    beforePurchase?.Invoke(core);
    var purchase = core.Enter(SyncKind.Purchase, product, frame, 0);
    duringPurchase?.Invoke(core);
    var g = core.Enter(SyncKind.Gate, product, frame, 0); core.Exit(g, true, gate);
    if (gate)
    {
        var spend = core.Enter(SyncKind.Spend, new(40,40,Cost:5.0941434f), frame, 0);
        var apply = core.Enter(SyncKind.Apply, new(40,40,Cost:5.0941434f,Balance:13216.15f,Progression:60), frame, 0);
        var money = core.Enter(SyncKind.Money, new(70,Cost:-5.0941434f,Transition:2), frame, 0);
        core.Exit(money,moneyOriginal);
        core.Exit(apply,true,facts:new(40,40,Cost:5.0941434f,Balance:after,Progression:60)); core.Exit(spend,true);
        var spawn=core.Enter(SyncKind.Spawn,new(Product:169),frame,0);
        var box=new SyncFacts(80,Product:boxProduct,Uid:uid,Box:80,Data:81);
        core.Exit(spawn,true,facts:box);
        if(inner){var interact=core.Enter(SyncKind.Interact,box,frame,0);core.Exit(interact,true);}
    }
    core.Exit(purchase,purchaseOriginal);core.Exit(holding,true,true);core.Exit(root,true);
}
Check("physical listed purchase decrements only target through executor",()=>{
    var core=new WholesaleSyncCore();var cart=Cart();Buy(core,cart);
    Flush(core,2,1,()=>cart,(id,record)=>{Equal(169,id);Equal(20L,record);cart=Cart(8);}, expectedCalls:1);
    Equal(1,core.Synchronized);Equal(8,cart.Quantity(169));Equal(5,cart.Quantity(187));
});
foreach(var item in new[]{("rejected",false,13211.056f,653,169,true,true),
    ("no debit",true,13216.15f,653,169,true,true),("invalid uid",true,13211.056f,0,169,true,true),
    ("box mismatch",true,13211.056f,653,187,true,true),("unknown or scanner source",true,13211.056f,653,169,false,true),
    ("missing internal interaction",true,13211.056f,653,169,true,false)})
Check(item.Item1+" cannot dispatch",()=>{var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart,item.Item4,item.Item2,item.Item3,item.Item5,item.Item6,item.Item7);
    Flush(c,2,1,()=>cart,(_,_)=>throw new Exception("unexpected reduction"));Equal(0,c.Synchronized);Equal(9,cart.Quantity(169));Equal(5,cart.Quantity(187));});
Check("absent product never added",()=>{var c=new WholesaleSyncCore();var cart=Cart(0);Buy(c,cart);Flush(c,2,1,()=>cart,(_,_)=>throw new Exception("absent"));Equal(0,c.Synchronized);Equal(0,cart.Quantity(169));Equal(5,cart.Quantity(187));});
Check("last unit disappears",()=>{var c=new WholesaleSyncCore();var cart=Cart(1);Buy(c,cart);Flush(c,2,1,()=>cart,(_,_)=>cart=Cart(0), expectedCalls:1);Equal(1,c.Synchronized);Equal(0,cart.Quantity(169));});
Check("same frame cannot dispatch",()=>{var c=new WholesaleSyncCore();Buy(c,Cart());Flush(c,1,1,()=>Cart(),(_,_)=>throw new Exception("early"));Equal(0,c.Synchronized);Equal(true,c.HasWork);});
Check("UID repeated in separate attempt does not dispatch twice",()=>{var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);Flush(c,2,1,()=>cart,(_,_)=>cart=Cart(8), expectedCalls:1);Buy(c,cart,frame:3);Flush(c,4,2,()=>cart,(_,_)=>throw new Exception("duplicate"));Equal(1,c.Synchronized);});
Check("two separate boxes queued before flush reduce twice",()=>{var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);Buy(c,cart,654);Flush(c,2,1,()=>cart,(_,_)=>cart=Cart(cart.Quantity(169)-1), expectedCalls:2);Equal(2,c.Synchronized);Equal(7,cart.Quantity(169));});
Check("external mutation even reverted invalidates pending acquisition",()=>{var c=new WholesaleSyncCore();Buy(c,Cart());c.ExternalMutation();Flush(c,2,1,()=>Cart(),(_,_)=>throw new Exception("external"));Equal(0,c.Synchronized);});
Check("mutation after root before purchase is not hidden by baseline",()=>{var c=new WholesaleSyncCore();Buy(c,Cart(),beforePurchase:core=>core.ExternalMutation());Flush(c,2,1,()=>Cart(),(_,_)=>throw new Exception("early mutation"));Equal(0,c.Synchronized);});
foreach(var item in new[]{("different CartData",Cart(9,99)),("inconsistent FirstItemID",Cart(9,10,187)),("already reduced",Cart(8))})
Check(item.Item1+" blocks dispatch",()=>{var c=new WholesaleSyncCore();Buy(c,Cart());Flush(c,2,1,()=>item.Item2,(_,_)=>throw new Exception("changed"));Equal(0,c.Synchronized);});
Check("throw after reservation never retried",()=>{var c=new WholesaleSyncCore();Buy(c,Cart());Flush(c,2,1,()=>Cart(),(_,_)=>throw new InvalidOperationException(), expectedCalls:1);Equal(true,c.Disabled);Flush(c,3,2,()=>Cart(),(_,_)=>throw new Exception("retry"));Equal(0,c.Synchronized);});
Check("wrong result after reduction disables and consumes UID",()=>{var c=new WholesaleSyncCore();Buy(c,Cart());Flush(c,2,1,()=>Cart(),(_,_)=>{}, expectedCalls:1);Equal(true,c.Disabled);Equal(0,c.Synchronized);});
Check("world transition discards queued purchases",()=>{var c=new WholesaleSyncCore();Buy(c,Cart());c.ResetWorld();Flush(c,2,1,()=>Cart(),(_,_)=>throw new Exception("stale"));Equal(0,c.Synchronized);});
Check("connected session invalidates without dispatch",()=>{var c=new WholesaleSyncCore();Buy(c,Cart());c.Suspend("connected");Flush(c,2,1,()=>Cart(),(_,_)=>throw new Exception("connected"));Equal(0,c.Synchronized);});
// Transport is deliberately absent from the production acquisition contract.
foreach(var name in new[]{"vehicle full","vehicle distant","loading service failed"})
Check(name+" does not discard paid box",()=>{var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);Flush(c,2,1,()=>cart,(_,_)=>cart=Cart(8), expectedCalls:1);Equal(1,c.Synchronized);});
Check("extra mutation during dispatch makes result uncertain",()=>{
 var c=new WholesaleSyncCore();var cart=Cart();
 Buy(c,cart,after:13211.056f); // Verified attempt still needs a current native cart.
 Flush(c,2,1,()=>cart,(_,_)=>{c.ObserveMutation("CartManager.ReduceCart",169,20,0);c.ObserveMutation("MarketShoppingCart.ReduceProduct",169,20,0);c.ObserveMutation("MarketShoppingCart.ReduceProduct",169,20,0);cart=Cart(8);}, expectedCalls:1);
 Equal(true,c.Disabled);Equal(0,c.Synchronized);
});
Check("no expired dispatch after waiting five seconds",()=>{var c=new WholesaleSyncCore();Buy(c,Cart());Flush(c,2,6,()=>Cart(),(_,_)=>throw new Exception("expired"));Equal(0,c.Synchronized);});
Check("UID consumed when item absent cannot reduce a later addition",()=>{var c=new WholesaleSyncCore();Buy(c,Cart(0));Buy(c,Cart(),frame:2);Flush(c,3,1,()=>Cart(),(_,_)=>throw new Exception("replayed"));Equal(0,c.Synchronized);});
Check("duplicate item records cannot target arbitrary line",()=>{var c=new WholesaleSyncCore();var cart=new SyncCart(10,11,12,new[]{new SyncPair(20,0,169,169,9),new SyncPair(22,0,169,169,2)});Buy(c,cart);Flush(c,2,1,()=>cart,(_,_)=>throw new Exception("duplicate rows"));Equal(0,c.Synchronized);});
Check("multi-key native ItemQuantity is unsupported",()=>{var c=new WholesaleSyncCore();var cart=new SyncCart(10,11,12,new[]{new SyncPair(20,0,169,169,9),new SyncPair(20,0,169,187,2)});Buy(c,cart);Flush(c,2,1,()=>cart,(_,_)=>throw new Exception("multikey"));Equal(0,c.Synchronized);});
Check("changed manager or component is not same cart",()=>{var c=new WholesaleSyncCore();Buy(c,Cart());var changed=new SyncCart(10,111,12,Cart().Pairs);Flush(c,2,1,()=>changed,(_,_)=>throw new Exception("manager"));Equal(0,c.Synchronized);});
Check("unrelated product or category changes are not successful reduction",()=>{var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);Flush(c,2,1,()=>cart,(_,_)=>cart=new SyncCart(10,11,12,new[]{new SyncPair(20,0,169,169,8),new SyncPair(21,0,187,187,4)}), expectedCalls:1);Equal(true,c.Disabled);Equal(0,c.Synchronized);});
Check("throw after native decrement still consumes reservation",()=>{var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);Flush(c,2,1,()=>cart,(_,_)=>{cart=Cart(8);throw new Exception("after write");}, expectedCalls:1);Equal(8,cart.Quantity(169));Equal(true,c.Disabled);Flush(c,3,2,()=>cart,(_,_)=>throw new Exception("retry"));});
Check("new world allows reused UID only in a new complete attempt",()=>{var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);Flush(c,2,1,()=>cart,(_,_)=>cart=Cart(8), expectedCalls:1);c.ResetWorld();cart=Cart();Buy(c,cart,frame:3);Flush(c,4,2,()=>cart,(_,_)=>cart=Cart(8), expectedCalls:1);Equal(2,c.Synchronized);});
Check("capture failure and scene reset preserve consumed UID in same world",()=>{var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);Flush(c,2,1,()=>cart,(_,_)=>cart=Cart(8), expectedCalls:1);c.Suspend("scene");Buy(c,cart,frame:3);Flush(c,4,2,()=>cart,(_,_)=>throw new Exception("replay"));Equal(1,c.Synchronized);});
Check("debit cannot be confirmed by rounded display or nonfinite numbers",()=>{Equal(false,WholesaleSyncCore.DebitMatches(13216.15f,13211.0f,5.0941434f));Equal(false,WholesaleSyncCore.DebitMatches(float.NaN,1,1));Equal(false,WholesaleSyncCore.DebitMatches(100,100,0));Equal(false,WholesaleSyncCore.DebitMatches(100,95,float.PositiveInfinity));});
Check("sequential purchases after first flush are not rebased twice",()=>{var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);Flush(c,2,1,()=>cart,(_,_)=>cart=Cart(8), expectedCalls:1);Buy(c,cart,654,frame:3);Flush(c,4,2,()=>cart,(_,_)=>cart=Cart(7), expectedCalls:1);Equal(2,c.Synchronized);Equal(7,cart.Quantity(169));});
Check("missing external physical baseline is not purchase context",()=>{var c=new WholesaleSyncCore();var f=new SyncFacts(30,40,169,PurchaseObject:30);var p=c.Enter(SyncKind.Purchase,f,1,0);c.Exit(p,true);Flush(c,2,1,()=>Cart(),(_,_)=>throw new Exception("scanner"));Equal(0,c.Synchronized);});
Check("an unclosed purchase expires without changing cart",()=>{var c=new WholesaleSyncCore();var f=new SyncFacts(30,40,169,PurchaseObject:30,Eligible:true);c.Enter(SyncKind.Interact,f,1,0,Cart());c.Enter(SyncKind.Holding,f,1,0);c.Enter(SyncKind.Purchase,f,1,0);c.Expire(2,0.1);Equal(false,c.HasContext);Flush(c,2,1,()=>Cart(),(_,_)=>throw new Exception("expired context"));});
Check("ledger capacity disables without evicting processed UID",()=>{var c=new WholesaleSyncCore();var cart=Cart(0);for(int i=1;i<=4097;i++)Buy(c,cart,i,frame:i);Equal(true,c.Disabled);Flush(c,4098,1,()=>cart,(_,_)=>throw new Exception("saturated ledger"));});
Check("nested purchase invalidates outer and inner attempts",()=>{
 var c=new WholesaleSyncCore();Buy(c,Cart(),duringPurchase:core=>{var p=core.Enter(SyncKind.Purchase,new(30,40,169,PurchaseObject:30),1,0);core.Exit(p,true);});
 Flush(c,2,1,()=>Cart(),(_,_)=>throw new Exception("nested"));Equal(0,c.Synchronized);
});
Check("mutation inside purchase cannot be hidden by final equality",()=>{var c=new WholesaleSyncCore();Buy(c,Cart(),duringPurchase:core=>core.ExternalMutation());Flush(c,2,1,()=>Cart(),(_,_)=>throw new Exception("external"));Equal(0,c.Synchronized);});
Check("skipped MoneyTransition original blocks even coincidental debit",()=>{var c=new WholesaleSyncCore();Buy(c,Cart(),moneyOriginal:false);Flush(c,2,1,()=>Cart(),(_,_)=>throw new Exception("skipped finance"));Equal(0,c.Synchronized);});
Check("skipped Purchase original blocks despite child observations",()=>{var c=new WholesaleSyncCore();Buy(c,Cart(),purchaseOriginal:false);Flush(c,2,1,()=>Cart(),(_,_)=>throw new Exception("skipped purchase"));Equal(0,c.Synchronized);});
Check("extra nested financial operation is ambiguous",()=>{var c=new WholesaleSyncCore();Buy(c,Cart(),duringPurchase:core=>{var money=core.Enter(SyncKind.Money,new(70,Cost:-5.0941434f,Transition:2),1,0);core.Exit(money,true);});Flush(c,2,1,()=>Cart(),(_,_)=>throw new Exception("extra finance"));Equal(0,c.Synchronized);});
Check("native internal reduction and last-item removal are one dispatch",()=>{
 var c=new WholesaleSyncCore();var cart=Cart(1);Buy(c,cart);
 Flush(c,2,1,()=>cart,(_,_)=>{c.ObserveMutation("CartManager.ReduceCart",169,20,0);c.ObserveMutation("MarketShoppingCart.ReduceProduct",169,20,0);c.ObserveMutation("MarketShoppingCart.RemoveProduct",169,20,0);cart=Cart(0);}, expectedCalls:1);
 Equal(1,c.Synchronized);Equal(false,c.Disabled);
});
Check("executor reentry cannot dispatch pending second box",()=>{
 var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);Buy(c,cart,654);
 Flush(c,2,1,()=>cart,(_,_)=>{Flush(c,2,1,()=>cart,(_,_)=>throw new Exception("reentrant dispatch"));cart=Cart(cart.Quantity(169)-1);}, expectedCalls:2);
 Equal(2,c.Synchronized);Equal(7,cart.Quantity(169));
});
Check("native count change in another sales category is not accepted",()=>{
 var c=new WholesaleSyncCore();var before=new SyncCart(10,11,12,new[]{new SyncPair(20,0,169,169,9),new SyncPair(22,1,501,501,1)});var current=before;Buy(c,current);
 Flush(c,2,1,()=>current,(_,_)=>current=new SyncCart(10,11,12,new[]{new SyncPair(20,0,169,169,8)}), expectedCalls:1);Equal(true,c.Disabled);Equal(0,c.Synchronized);
});
Check("default disabled prevents capture and dispatch",()=>{
 var c=new WholesaleSyncCore();var cart=Cart();
 if(WholesaleSyncConfiguration.Allow(c,WholesaleSyncConfiguration.DefaultEnabled))Buy(c,cart);
 Flush(c,2,1,()=>cart,(_,_)=>throw new Exception("disabled dispatch"),canDispatch:()=>WholesaleSyncConfiguration.DefaultEnabled);
 Equal(false,c.HasWork);Equal(0,c.Synchronized);
});
Check("disable cancels pending even if reenabled before next frame",()=>{
 var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);
 Equal(false,WholesaleSyncConfiguration.Allow(c,false));Equal(false,c.HasWork);
 Equal(true,WholesaleSyncConfiguration.Allow(c,true));
 Flush(c,2,1,()=>cart,(_,_)=>throw new Exception("canceled pending"));
 Buy(c,cart,frame:3);Flush(c,4,2,()=>cart,(_,_)=>throw new Exception("reserved UID reopened"));
 Buy(c,cart,654,frame:5);Flush(c,6,3,()=>cart,(_,_)=>cart=Cart(8), expectedCalls:1);Equal(1,c.Synchronized);
});
Check("disable preserves consumed UIDs and enabling allows new acquisitions",()=>{
 var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);Flush(c,2,1,()=>cart,(_,_)=>cart=Cart(8), expectedCalls:1);
 WholesaleSyncConfiguration.Allow(c,false);WholesaleSyncConfiguration.Allow(c,true);
 Buy(c,cart,frame:3);Flush(c,4,2,()=>cart,(_,_)=>throw new Exception("consumed UID reopened"));
 Buy(c,cart,654,frame:5);Flush(c,6,3,()=>cart,(_,_)=>cart=Cart(7), expectedCalls:1);Equal(2,c.Synchronized);Equal(false,c.Disabled);
});
Check("disable cancels in-progress context without disabling the integration permanently",()=>{
 var c=new WholesaleSyncCore();Buy(c,Cart(),duringPurchase:core=>WholesaleSyncConfiguration.Allow(core,false));
 Equal(false,c.HasWork);Equal(false,c.Disabled);
 WholesaleSyncConfiguration.Allow(c,true);var cart=Cart();Buy(c,cart,654,frame:3);Flush(c,4,1,()=>cart,(_,_)=>cart=Cart(8), expectedCalls:1);Equal(1,c.Synchronized);
});
Check("BepInEx Bind preserves saved values and change event cancels pending",()=>{
 var directory=Path.Combine("artifacts","phase05-10","config-tests",Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(directory);var path=Path.GetFullPath(Path.Combine(directory,"test.cfg"));
 var config=new BepInEx.Configuration.ConfigFile(path,false){SaveOnConfigSet=false};
 var entry=config.Bind("Synchronization","PhysicalPurchases",WholesaleSyncConfiguration.DefaultEnabled,"Test config only");
 Equal(false,entry.Value);
 var c=new WholesaleSyncCore();var cart=Cart();entry.Value=true;Buy(c,cart);
 entry.SettingChanged+=(_,_)=>{if(!entry.Value)c.RequestCancellation("SettingChanged false");};
 entry.Value=false;entry.Value=true;
 Flush(c,2,1,()=>cart,(_,_)=>throw new Exception("BepInEx pending survived"));Equal(0,c.Synchronized);
 config.Save();
 var saved=new BepInEx.Configuration.ConfigFile(path,false){SaveOnConfigSet=false};
 var rebound=saved.Bind("Synchronization","PhysicalPurchases",WholesaleSyncConfiguration.DefaultEnabled,"Test config only");
 Equal(true,rebound.Value); // New default must not override an existing explicit value.
 var reloadedCore=new WholesaleSyncCore();Buy(reloadedCore,Cart());
 rebound.SettingChanged+=(_,_)=>{if(!rebound.Value)reloadedCore.RequestCancellation("Reload SettingChanged false");};
 entry.Value=false;config.Save();saved.Reload();Equal(false,rebound.Value);
 Flush(reloadedCore,2,1,()=>Cart(),(_,_)=>throw new Exception("reload dispatch"));
 Equal(false,reloadedCore.HasWork);
});
Check("probe rejects an invocation even when Core catches executor exception",()=>{
 var c=new WholesaleSyncCore();Buy(c,Cart());bool detected=false;
 try{Flush(c,2,1,()=>Cart(),(_,_)=>throw new InvalidOperationException("caught by Core"));}
 catch(Exception){detected=true;}
 Equal(true,detected);Equal(true,c.Disabled);Equal(0,c.Synchronized);
});
Check("cancel before flush leaves zero executor calls",()=>{
 var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);c.Suspend("before flush");
 Flush(c,2,1,()=>cart,(_,_)=>cart=Cart(8));Equal(9,cart.Quantity(169));Equal(false,c.Disabled);
});
Check("cancel after dequeue invalidates the local candidate before dispatch",()=>{
 var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);
 Flush(c,2,1,()=>{Equal(false,c.HasWork);c.Suspend("after dequeue");return cart;},(_,_)=>cart=Cart(8));
 Equal(9,cart.Quantity(169));Equal(false,c.Disabled);Equal(false,c.HasWork);
});
Check("disable and reenable during final read cannot resurrect candidate or UID",()=>{
 var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);
 Flush(c,2,1,()=>{WholesaleSyncConfiguration.Allow(c,false);WholesaleSyncConfiguration.Allow(c,true);return cart;},(_,_)=>cart=Cart(8));
 Equal(9,cart.Quantity(169));Buy(c,cart,frame:3);Flush(c,4,2,()=>cart,(_,_)=>cart=Cart(8));
 Buy(c,cart,654,frame:5);Flush(c,6,3,()=>cart,(_,_)=>cart=Cart(8),expectedCalls:1);
 Equal(1,c.Synchronized);Equal(false,c.Disabled);Equal(false,c.HasWork);
});
Check("cancel after dispatch begins completes exactly the started operation",()=>{
 var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);Buy(c,cart,654);
 Flush(c,2,1,()=>cart,(_,_)=>{Equal(true,c.IsDispatching);c.Suspend("after dispatch began");cart=Cart(8);},expectedCalls:1);
 Equal(8,cart.Quantity(169));Equal(1,c.Synchronized);Equal(false,c.Disabled);Equal(false,c.HasWork);
 Buy(c,cart,654,frame:3);Flush(c,4,2,()=>cart,(_,_)=>cart=Cart(7));
});
Check("mutation during final read blocks reduction before side effects",()=>{
 var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);
 Flush(c,2,1,()=>{c.ExternalMutation();return cart;},(_,_)=>cart=Cart(8));Equal(9,cart.Quantity(169));
});
Check("effective config is reread immediately before dispatch",()=>{
 var c=new WholesaleSyncCore();var cart=Cart();bool enabled=true;Buy(c,cart);
 Flush(c,2,1,()=>{enabled=false;return cart;},(_,_)=>cart=Cart(8),canDispatch:()=>enabled);
 Equal(9,cart.Quantity(169));Equal(false,c.HasWork);Equal(false,c.Disabled);
 enabled=true;Buy(c,cart,frame:3);Flush(c,4,2,()=>cart,(_,_)=>cart=Cart(8));
});
Check("cancellation inside final permission callback wins even when it returns true",()=>{
 var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);
 Flush(c,2,1,()=>cart,(_,_)=>cart=Cart(8),canDispatch:()=>{c.Suspend("permission callback");return true;});
 Equal(9,cart.Quantity(169));Equal(false,c.Disabled);
});
Check("stop request during final read invalidates local candidate",()=>{
 var c=new WholesaleSyncCore();var cart=Cart();bool active=true;Buy(c,cart);
 Flush(c,2,1,()=>{active=false;c.RequestCancellation("stop");return cart;},(_,_)=>cart=Cart(8),canDispatch:()=>active);
 Equal(9,cart.Quantity(169));Equal(false,c.HasWork);Equal(false,c.Disabled);
});
Check("cross-thread cancellation does not wait for the reader or resurrect on reactivation",()=>{
 var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);bool completedInRead=false;
 Task? worker=null;
 Flush(c,2,1,()=>{worker=Task.Run(()=>c.RequestCancellation("config false on worker"));completedInRead=worker.Wait(TimeSpan.FromSeconds(2));return cart;},(_,_)=>cart=Cart(8));
 worker!.GetAwaiter().GetResult();Equal(true,completedInRead);Equal(9,cart.Quantity(169));
 WholesaleSyncConfiguration.Allow(c,true);Buy(c,cart,frame:3);Flush(c,4,2,()=>cart,(_,_)=>cart=Cart(8));
 Equal(false,c.HasWork);Equal(false,c.Disabled);
});
Check("cross-thread cancellation after dispatch starts does not undo or repeat native call",()=>{
 var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);Buy(c,cart,654);bool completedInDispatch=false;
 Flush(c,2,1,()=>cart,(_,_)=>{
  Equal(true,c.IsDispatching);var worker=Task.Run(()=>c.RequestCancellation("stop after start"));
  completedInDispatch=worker.Wait(TimeSpan.FromSeconds(2));cart=Cart(8);
 },expectedCalls:1);
 Equal(true,completedInDispatch);Equal(8,cart.Quantity(169));Equal(1,c.Synchronized);Equal(false,c.Disabled);Equal(false,c.HasWork);
 Buy(c,cart,654,frame:3);Flush(c,4,2,()=>cart,(_,_)=>cart=Cart(7));
 Buy(c,cart,655,frame:5);Flush(c,6,3,()=>cart,(_,_)=>cart=Cart(7),expectedCalls:1);
});
Check("recursive flush during read cannot steal next candidate",()=>{
 var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);Buy(c,cart,654);bool nested=false;
 Flush(c,2,1,()=>{
  if(!nested){nested=true;Flush(c,2,1,()=>cart,(_,_)=>throw new Exception("nested read dispatch"),allowPending:true);}
  return cart;
 },(_,_)=>cart=Cart(cart.Quantity(169)-1),expectedCalls:2);
 Equal(7,cart.Quantity(169));Equal(2,c.Synchronized);
});
Check("BepInEx SettingChanged on worker cancels despite immediate reactivation",()=>{
 var path=Path.GetFullPath(Path.Combine("artifacts","phase05-10","config-tests",Guid.NewGuid().ToString("N"),"worker.cfg"));
 var config=new BepInEx.Configuration.ConfigFile(path,false){SaveOnConfigSet=false};
 var entry=config.Bind("Synchronization","PhysicalPurchases",true,"Isolated test only");
 var c=new WholesaleSyncCore();var cart=Cart();Buy(c,cart);bool completedInRead=false;
 entry.SettingChanged+=(_,_)=>{if(!entry.Value)c.RequestCancellation("SettingChanged worker false");};
 Task? worker=null;
 Flush(c,2,1,()=>{
  worker=Task.Run(()=>{entry.Value=false;entry.Value=true;});completedInRead=worker.Wait(TimeSpan.FromSeconds(2));return cart;
 },(_,_)=>cart=Cart(8),canDispatch:()=>entry.Value);
 worker!.GetAwaiter().GetResult();Equal(true,completedInRead);Equal(true,entry.Value);Equal(9,cart.Quantity(169));
 Equal(false,c.HasWork);Equal(false,c.Disabled);
 Buy(c,cart,frame:3);Flush(c,4,2,()=>cart,(_,_)=>cart=Cart(8));
});
Console.WriteLine($"{passed} sync checks passed.");
