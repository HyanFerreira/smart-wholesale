using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace SmartWholesale;

internal enum SyncKind { Interact, Holding, Purchase, Gate, Spend, Apply, Money, Spawn }
internal sealed record SyncFacts(long Instance=0,long Buyer=0,int Product=0,int Uid=0,long Box=0,long Data=0,
    long PurchaseObject=0,bool Eligible=false,float Cost=0,float Balance=float.NaN,long Progression=0,int Transition=0);
internal sealed record SyncPair(long Record,int SalesType,int FirstId,int Product,int Count);

// Immutable observations only; never a source for the HUD or native data writes.
internal sealed class SyncCart
{
    public long Identity { get; }
    public long Manager { get; }
    public long Component { get; }
    public SyncPair[] Pairs { get; }
    public SyncCart(long identity,long manager,long component,SyncPair[] pairs)
    {
        if(identity==0 || manager==0 || component==0 || pairs.Length>512) throw new InvalidOperationException("cart unavailable");
        Identity=identity;Manager=manager;Component=component;
        Pairs=pairs.OrderBy(p=>p.SalesType).ThenBy(p=>p.Record).ThenBy(p=>p.Product).ToArray();
        if(Pairs.Any(p=>p.Record==0 || p.Product<=0 || p.Count<=0)) throw new InvalidOperationException("invalid cart entry");
    }
    public int Quantity(int product) => checked((int)Pairs.Where(p=>p.SalesType==0 && p.Product==product).Sum(p=>(long)p.Count));
    public SyncPair? Target(int product)
    {
        var hits=Pairs.Where(p=>p.SalesType==0 && p.Product==product).ToArray();
        if(hits.Length!=1 || hits[0].FirstId!=product || Pairs.Count(p=>p.SalesType==0 && p.Record==hits[0].Record)!=1 ||
            Pairs.Any(p=>p.SalesType==0 && p.Record!=hits[0].Record && p.FirstId==product)) return null;
        return hits[0];
    }
    public bool Same(SyncCart other) => Identity==other.Identity && Manager==other.Manager && Component==other.Component && Pairs.SequenceEqual(other.Pairs);
    public bool ReducedTo(SyncCart after,int product)
    {
        var target=Target(product);if(target==null) return false;
        var expected=Pairs.Where(p=>p!=target || target.Count>1).Select(p=>p==target?p with {Count=p.Count-1}:p).ToArray();
        return new SyncCart(Identity,Manager,Component,expected).Same(after);
    }
}

internal sealed class WholesaleSyncCore
{
    private sealed class Root
    {
        public SyncFacts Facts;public SyncCart Cart;public long Revision,Generation;public bool Invalid;public Attempt? Attempt;
        public Root(SyncFacts facts,SyncCart cart,long revision,long generation){Facts=facts;Cart=cart;Revision=revision;Generation=generation;}
    }
    private sealed class Attempt
    {
        public long Id;public SyncFacts Product;public int Gates,Spends,Applies,Money,Spawns,Inner;
        public bool Gate,Debit,PurchaseReturned;public SyncFacts? Box;
        public Attempt(long id,SyncFacts product){Id=id;Product=product;}
    }
    private sealed record Call(long Id,SyncKind Kind,SyncFacts Facts,int Frame,double Time,Root? Root,Attempt? Attempt);
    private sealed class Candidate
    {
        public Attempt Attempt;public SyncCart Expected;public long Revision,Generation;public int Frame;public double Time;
        public Candidate(Attempt a,SyncCart cart,long revision,long generation,int frame,double time){Attempt=a;Expected=cart;Revision=revision;Generation=generation;Frame=frame;Time=time;}
    }
    private readonly Stack<Call> _stack=new();
    private readonly Queue<Candidate> _pending=new();
    private readonly HashSet<int> _seen=new();
    private long _sequence,_revision;
    // Only cancellation generation and the dispatch boundary share this SHORT lock.
    // No native calls, waiting on other threads, or runtime Gate acquisition inside it.
    private readonly object _dispatchGate=new();
    private long _generation;
    private int _cancelRequested;
    private string _cancelReason="canceled";
    private bool _flushing;
    private int _ownMutationStage;
    public string SessionId { get; }=Guid.NewGuid().ToString("N");
    public long WorldEpoch { get; private set; }
    public bool Disabled { get; private set; }
    public int Synchronized { get; private set; }
    public bool IsDispatching { get; private set; }
    public int DispatchProduct { get; private set; }
    public long DispatchRecord { get; private set; }
    public bool HasContext => _stack.Count>0;
    public bool HasAttempt => _stack.Count>0 && _stack.Peek().Attempt!=null;
    public bool HasWork => _pending.Count>0 || HasContext;
    public Action<string>? Notice { get; set; }
    private void Log(string message){try{Notice?.Invoke(message);}catch(Exception){}}
    private void Invalidate(){foreach(var c in _stack) if(c.Root!=null)c.Root.Invalid=true;}
    public void ExternalMutation(){_revision++;Invalidate();}
    public void ObserveMutation(string method,int product,long record,int salesType)
    {
        if(IsDispatching && salesType==0 && product==DispatchProduct && record==DispatchRecord &&
            ((_ownMutationStage==0 && method=="CartManager.ReduceCart") ||
             (_ownMutationStage==1 && method=="MarketShoppingCart.ReduceProduct") ||
             (_ownMutationStage==2 && method=="MarketShoppingCart.RemoveProduct"))) {_ownMutationStage++;return;}
        ExternalMutation();
    }
    // Safe from a config callback on another thread, even while the runtime Gate is held.
    // This invalidates the local dequeued candidate without touching thread-owned collections.
    public void RequestCancellation(string reason)
    {
        lock(_dispatchGate){_generation++;_cancelReason=reason;Volatile.Write(ref _cancelRequested,1);}
    }
    public void ApplyCancellation()
    {
        string reason;
        lock(_dispatchGate)
        {
            if(Interlocked.Exchange(ref _cancelRequested,0)==0)return;
            reason=_cancelReason;
        }
        Invalidate();_stack.Clear();_pending.Clear();Log("blocked="+reason);
    }
    public void Suspend(string reason){RequestCancellation(reason);ApplyCancellation();}
    public void ResetWorld(){Suspend("world boundary");WorldEpoch++;_seen.Clear();_revision++;}
    public void Expire(int frame,double now)
    {
        if(_stack.Count>0 && (_stack.Last().Frame!=frame || now-_stack.Last().Time>5))Suspend("expired synchronous context");
    }
    public void Disable(string reason){Disabled=true;Suspend(reason);}
    public long Enter(SyncKind kind,SyncFacts facts,int frame,double now,SyncCart? cart=null)
    {
        ApplyCancellation();
        if(Disabled || IsDispatching){if(IsDispatching)ExternalMutation();return 0;}
        if(_stack.Count>0 && (_stack.Peek().Frame!=frame || now-_stack.Last().Time>5))Suspend("unclosed context");
        if(_stack.Count>=16){Suspend("depth limit");return 0;}
        var parent=_stack.Count==0?null:_stack.Peek();var root=parent?.Root;var attempt=parent?.Attempt;
        long token=++_sequence;
        if(kind==SyncKind.Interact && parent==null)
        {
            if(cart==null || !facts.Eligible || facts.PurchaseObject==0 || facts.Buyer==0 || facts.Product<=0)return 0;
            root=new Root(facts,cart,_revision,Interlocked.Read(ref _generation));
        }
        else if(root==null)return 0;
        else if(kind==SyncKind.Holding)
        {
            if(parent?.Kind!=SyncKind.Interact || facts.Instance!=root.Facts.PurchaseObject)root.Invalid=true;
        }
        else if(kind==SyncKind.Purchase)
        {
            if(root.Attempt!=null || parent?.Kind!=SyncKind.Holding || facts.Instance!=root.Facts.PurchaseObject ||
                facts.Buyer!=root.Facts.Buyer || facts.Product!=root.Facts.Product)root.Invalid=true;
            attempt=new Attempt(token,facts);root.Attempt=attempt;
        }
        else if(attempt!=null)
        {
            if(kind==SyncKind.Gate){attempt.Gates++;if(parent?.Kind!=SyncKind.Purchase || facts.Instance!=attempt.Product.Instance || facts.Buyer!=attempt.Product.Buyer || facts.Product!=attempt.Product.Product)root.Invalid=true;}
            if(kind==SyncKind.Spend){attempt.Spends++;if(parent?.Kind!=SyncKind.Purchase || facts.Instance!=attempt.Product.Buyer || !float.IsFinite(facts.Cost) || facts.Cost<=0)root.Invalid=true;}
            if(kind==SyncKind.Apply){attempt.Applies++;if(parent?.Kind!=SyncKind.Spend || facts.Instance!=attempt.Product.Buyer || facts.Cost!=parent.Facts.Cost)root.Invalid=true;}
            if(kind==SyncKind.Money){attempt.Money++;if(parent?.Kind!=SyncKind.Apply || facts.Transition!=2 || facts.Cost!=-parent.Facts.Cost)root.Invalid=true;}
            if(kind==SyncKind.Spawn){attempt.Spawns++;if(parent?.Kind!=SyncKind.Purchase || facts.Product!=attempt.Product.Product)root.Invalid=true;}
            if(kind==SyncKind.Interact){attempt.Inner++;if(parent?.Kind!=SyncKind.Purchase || attempt.Box==null || facts.Box!=attempt.Box.Box || facts.Data!=attempt.Box.Data || facts.Uid!=attempt.Box.Uid || facts.Product!=attempt.Box.Product)root.Invalid=true;}
        }
        _stack.Push(new Call(token,kind,facts,frame,now,root,attempt));return token;
    }
    public static bool DebitMatches(float before,float after,float cost)
    {
        if(!float.IsFinite(before)||!float.IsFinite(after)||!float.IsFinite(cost)||cost<=0||after>=before)return false;
        float expected=before-cost;
        // Two ULP at the actual balance, never a percentage or a displayed-cent heuristic.
        float ulp=Math.Abs(MathF.BitIncrement(expected)-expected);
        return float.IsFinite(expected) && cost>ulp*2 && Math.Abs(after-expected)<=ulp*2;
    }
    public void Exit(long token,bool ran,bool result=true,SyncFacts? facts=null)
    {
        ApplyCancellation();
        if(token==0)return;
        if(_stack.Count==0 || _stack.Peek().Id!=token){Suspend("mismatched return");return;}
        var call=_stack.Pop();var root=call.Root!;var a=call.Attempt;
        if(!ran)root.Invalid=true;
        if(a!=null)
        {
            if(call.Kind==SyncKind.Gate)a.Gate=result;
            if(call.Kind==SyncKind.Apply)a.Debit=facts!=null && facts.Progression!=0 && facts.Progression==call.Facts.Progression && DebitMatches(call.Facts.Balance,facts.Balance,call.Facts.Cost);
            if(call.Kind==SyncKind.Spawn){a.Box=facts;if(facts==null || facts.Box==0 || facts.Data==0 || facts.Uid<=0 || facts.Product!=a.Product.Product)root.Invalid=true;}
            if(call.Kind==SyncKind.Purchase)a.PurchaseReturned=true;
        }
        if(call.Kind==SyncKind.Holding && !result)root.Invalid=true;
        if(_stack.Count!=0)return;
        a=root.Attempt;
        bool confirmed=!root.Invalid && root.Revision==_revision && root.Generation==Interlocked.Read(ref _generation) && a!=null && a.Gates==1 && a.Gate && a.Spends==1 && a.Applies==1 && a.Money==1 && a.Debit && a.Spawns==1 && a.Inner==1 && a.Box!=null && a.PurchaseReturned;
        if(!confirmed){Log("inconclusive_or_rejected");return;}
        int uid=a!.Box!.Uid;
        if(_seen.Contains(uid)){Log("duplicate_uid="+uid);return;}
        if(_seen.Count>=4096){Disable("uid capacity");return;}
        _seen.Add(uid); // Includes no-op/skipped acquisitions; never re-open on a later cart addition.
        if(root.Cart.Target(a.Product.Product)==null){Log("absent_or_unsupported="+a.Product.Product);return;}
        if(_pending.Count>=16){Suspend("candidate capacity");return;}
        _pending.Enqueue(new Candidate(a,root.Cart,_revision,root.Generation,call.Frame,call.Time));
        Log($"confirmed|attempt={a.Id}|product={a.Product.Product}|uid={uid}|world={WorldEpoch}");
    }
    private bool TryBeginDispatch(Candidate candidate,SyncPair target,Func<bool>? canDispatch)
    {
        lock(_dispatchGate)
        {
            if(Disabled || HasContext || IsDispatching || candidate.Revision!=_revision ||
                candidate.Generation!=_generation || _cancelRequested!=0)return false;
            // Runtime callback only reads active/config values; never invokes native code.
            if(canDispatch!=null && !canDispatch())return false;
            // Callback may cancel reentrantly. Recheck AFTER it, before committing the boundary.
            if(Disabled || HasContext || candidate.Revision!=_revision ||
                candidate.Generation!=_generation || _cancelRequested!=0)return false;
            IsDispatching=true;DispatchProduct=target.Product;DispatchRecord=target.Record;_ownMutationStage=0;
            return true; // Linearization point: cancellation cannot undo the operation from here.
        }
    }
    public void Flush(int frame,double now,Func<SyncCart> read,Action<int,long> reduce,Func<bool>? canDispatch=null)
    {
        if(_flushing)return;
        ApplyCancellation();
        if(Disabled || HasContext || IsDispatching)return;
        _flushing=true;
        try
        {
        while(_pending.Count>0)
        {
            var candidate=_pending.Peek();if(frame<=candidate.Frame)return;_pending.Dequeue();
            if(now-candidate.Time>5 || candidate.Revision!=_revision){Log("stale_or_changed");continue;}
            bool invoked=false;
            try
            {
                var before=read();var target=before.Target(candidate.Attempt.Product.Product);
                if(!before.Same(candidate.Expected) || target==null){Log("cart_changed_or_mapping_invalid");continue;}
                // UID is already reserved; no exception can make it eligible again.
                if(!TryBeginDispatch(candidate,target,canDispatch)){Suspend("canceled before dispatch");continue;}
                invoked=true;reduce(target.Product,target.Record);
                var after=read();
                if(candidate.Revision!=_revision || !before.ReducedTo(after,target.Product))throw new InvalidOperationException("unexpected reduction result");
                Synchronized++;
                foreach(var next in _pending)if(next.Revision==_revision && next.Expected.Same(before))next.Expected=after;
                Log($"synchronized|attempt={candidate.Attempt.Id}|product={target.Product}|uid={candidate.Attempt.Box!.Uid}");
            }
            catch(Exception e)
            {
                if(invoked){Disable("outcome_unknown_"+e.GetType().Name);return;}
                Log("read_unavailable_"+e.GetType().Name);
            }
            finally {IsDispatching=false;DispatchProduct=0;DispatchRecord=0;}
            ApplyCancellation();
        }
        }
        finally {_flushing=false;ApplyCancellation();}
    }
}
