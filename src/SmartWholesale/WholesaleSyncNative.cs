using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes;
using Photon.Pun;
using UnityEngine;

namespace SmartWholesale;

internal static class WholesaleSyncNative
{
    internal static long Pointer(Il2CppObjectBase? value)=>value?.Pointer.ToInt64()??0;
    internal static PlayerInstance LocalPlayer()
    {
        if(!NoktaSingleton<PlayerManager>.HasInstance)throw new InvalidOperationException("player missing");
        return NoktaSingleton<PlayerManager>.Instance.LocalPlayer ?? throw new InvalidOperationException("local player missing");
    }
    internal static void RequireOffline()
    {
        if(PhotonNetwork.IsConnected)throw new InvalidOperationException("connected");
    }
    internal static bool ContextClear()
    {
        RequireOffline();var player=LocalPlayer();var interaction=player.PlayerInteraction;
        if(interaction==null || interaction.Pause || interaction.InGameMenu || !player.gameObject.activeInHierarchy ||
            !Application.isFocused || Time.timeScale<=0 || Cursor.lockState!=CursorLockMode.Locked)return false;
        var scanner=player.ScannerInteraction;
        if(scanner==null || scanner.Enable || (interaction.ScannerDevice!=null && interaction.ScannerDevice.isOpened))return false;
        if(NoktaSingleton<TabletDevice>.HasInstance && NoktaSingleton<TabletDevice>.Instance.m_IsOpen)return false;
        var computer=player.ComputerInteraction;
        if(computer!=null && computer.CurrentComputer!=null && computer.CurrentComputer.OpenPC)return false;
        return true;
    }
    internal static SyncFacts Product(PurchasableProduct product,IPurchaser? buyer=null)
    {
        var so=product.m_ProductSO;
        if(so==null || so.IsBakeryProduct)throw new InvalidOperationException("unsupported product");
        return new SyncFacts(Pointer(product),Pointer(buyer),so.ID,PurchaseObject:Pointer(product));
    }
    internal static SyncFacts Interaction(PlayerInteraction interaction,bool hold,bool custom,bool outer)
    {
        var current=interaction.m_CurrentInteractable;
        if(!outer)return Box(current?.TryCast<Box>());
        if(!hold || custom || !ContextClear())return new SyncFacts();
        var player=LocalPlayer();
        if(Pointer(interaction.m_PlayerInstance)!=Pointer(player) || Pointer(player.PlayerInteraction)!=Pointer(interaction))return new SyncFacts();
        var product=current?.TryCast<PurchasableProduct>();
        if(product==null)return new SyncFacts();
        // HoldingInteract obtains IPurchaser from the player's interaction component.
        var buyer=interaction.GetComponent<PlayerPurchaser>();
        if(buyer==null)return new SyncFacts();
        return Product(product) with {Instance=Pointer(interaction),Buyer=Pointer(buyer),Eligible=true};
    }
    internal static SyncFacts Box(Box? box)
    {
        if(box==null || box.m_Data==null)return new SyncFacts();
        var data=box.m_Data;
        return new SyncFacts(Pointer(box),Product:data.ProductID,Uid:data.m_UID,Box:Pointer(box),Data:Pointer(data));
    }
    internal static SyncFacts Money(PlayerPurchaser buyer,float cost,bool balance)
    {
        if(!balance)return new SyncFacts(Pointer(buyer),Pointer(buyer),Cost:cost);
        RequireOffline();
        // Existing in-memory fields only; never MoneyManager.Money, CachedMoney or a save-file read.
        if(!NoktaSingleton<SaveManager>.HasInstance)throw new InvalidOperationException("progression missing");
        var progression=NoktaSingleton<SaveManager>.Instance.Progression;
        if(progression==null)throw new InvalidOperationException("progression missing");
        return new SyncFacts(Pointer(buyer),Pointer(buyer),Cost:cost,Balance:progression.Money,Progression:Pointer(progression));
    }
    private static CartManager Manager()
    {
        RequireOffline();
        if(!NoktaSingletonPunCallbacks<CartManager>.HasInstance)throw new InvalidOperationException("cart manager missing");
        return NoktaSingletonPunCallbacks<CartManager>.Instance ?? throw new InvalidOperationException("cart manager missing");
    }
    internal static SyncCart ReadCart()
    {
        var manager=Manager();var data=manager.m_CartData;var component=manager.MarketShoppingCart;
        if(data==null || component==null)throw new InvalidOperationException("cart missing");
        var pairs=new List<SyncPair>();
        void Read(Il2CppSystem.Collections.Generic.List<ItemQuantity>? list,int type)
        {
            if(list==null || list.Count>128)throw new InvalidOperationException("incomplete cart");
            for(int i=0;i<list.Count;i++)
            {
                var item=list[i];if(item==null || item.Products==null || item.Products.Count==0)throw new InvalidOperationException("invalid record");
                int first=item.FirstItemID;
                foreach(var pair in item.Products)
                {
                    if(pairs.Count>=512)throw new InvalidOperationException("cart limit");
                    pairs.Add(new SyncPair(Pointer(item),type,first,pair.Key,pair.Value));
                }
            }
        }
        Read(data.ProductInCarts,0);Read(data.FurnituresInCarts,1);Read(data.BucketsInCarts,2);Read(data.FloorBoxesInCarts,3);
        var snapshot=new SyncCart(Pointer(data),Pointer(manager),Pointer(component),pairs.ToArray());
        long total=0;foreach(var pair in pairs)if(pair.SalesType==0)total+=pair.Count;
        if(total!=component.GetAllProductBoxCountInCart())throw new InvalidOperationException("native count mismatch");
        return snapshot;
    }
    // The only game-mutating call in Smart Wholesale. No alternate API, retry or UI update.
    internal static void Reduce(int product,long record)
    {
        RequireOffline();var manager=Manager();var data=manager.m_CartData;
        if(data==null || data.ProductInCarts==null)throw new InvalidOperationException("cart changed");
        ItemQuantity? selected=null;
        foreach(var item in data.ProductInCarts)
        {
            if(item==null || item.Products==null)throw new InvalidOperationException("invalid record");
            if(Pointer(item)!=record)continue;
            if(selected!=null || item.Products.Count!=1 || item.FirstItemID!=product || item.FirstItemCount<=0)throw new InvalidOperationException("invalid mapping");
            selected=item;
        }
        if(selected==null)throw new InvalidOperationException("item missing");
        manager.ReduceCart(selected,SalesType.PRODUCT);
    }
}
