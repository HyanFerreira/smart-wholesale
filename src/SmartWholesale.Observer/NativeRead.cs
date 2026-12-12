using System;
using System.Globalization;
using Il2CppInterop.Runtime.InteropTypes;
using Photon.Pun;

namespace SmartWholesale.Observer;

internal readonly record struct NativeInfo(long Instance, int? Product = null, long Buyer = 0,
    long Box = 0, long Data = 0, int? BoxProduct = null, int? Uid = null, int? ViewId = null,
    int? OwnerActor = null, int? BuyerOwnerActor = null, int? BuyerViewId = null, string Note = "none")
{
    public string Text => $"instance={Instance:X}|product={Product}|buyer={Buyer:X}|box={Box:X}|boxData={Data:X}" +
        $"|boxProduct={BoxProduct}|uid={Uid}|viewId={ViewId}|ownerActor={OwnerActor}|buyerOwnerActor={BuyerOwnerActor}" +
        $"|buyerViewId={BuyerViewId}|readNote={TraceText.Safe(Note)}";
}

internal static class NativeRead
{
    public static long Pointer(Il2CppObjectBase? instance) => instance?.Pointer.ToInt64() ?? 0;
    public static NativeInfo Product(PurchasableProduct instance, IPurchaser purchaser)
    {
        var product = instance.m_ProductSO; // Generated field accessor, not a behavior method.
        var player = purchaser.TryCast<PlayerPurchaser>();
        var buyer = player == null ? new NativeInfo(0) : Purchaser(player);
        return new NativeInfo(Pointer(instance), product == null ? null : product.ID, Pointer(purchaser),
            BuyerOwnerActor: buyer.BuyerOwnerActor, BuyerViewId: buyer.BuyerViewId);
    }
    public static NativeInfo SpawnProduct(ProductSO product) => new(0, product == null ? null : product.ID);
    public static NativeInfo Box(Box? box)
    {
        if (box == null) return new NativeInfo(0, Note: "box_null");
        var data = box.m_Data;
        var network = box.NetworkBox; // Field accessor; do not call the lazy PhotonView getter.
        var view = network == null ? null : network.m_PhotonView;
        return new NativeInfo(Pointer(box), Box: Pointer(box), Data: Pointer(data),
            BoxProduct: data == null ? null : data.ProductID, Uid: data == null ? null : data.m_UID,
            ViewId: view == null ? null : view.viewIdField, OwnerActor: view == null ? null : view.ownerActorNr,
            Note: data == null ? "box_data_null" : "viewId_from_backing_field");
    }
    public static NativeInfo Setup(NetworkBox box, int productId)
    {
        var data = box.m_BoxData;
        var view = box.m_PhotonView;
        return new NativeInfo(Pointer(box), productId, Box: Pointer(box.m_Box), Data: Pointer(data),
            BoxProduct: data == null ? null : data.ProductID, Uid: data == null ? null : data.m_UID,
            ViewId: view == null ? null : view.viewIdField, OwnerActor: view == null ? null : view.ownerActorNr);
    }
    public static NativeInfo Interaction(PlayerInteraction interaction)
    {
        var player = interaction.m_PlayerInstance;
        var view = player == null ? null : player.m_PhotonView;
        var current = interaction.m_CurrentInteractable;
        var box = current == null ? null : current.TryCast<Box>();
        var info = box == null ? new NativeInfo(0, Note: "current_interactable_is_not_a_box") : Box(box);
        return info with { Instance = Pointer(interaction), Buyer = Pointer(player),
            BuyerViewId = view == null ? null : view.viewIdField, BuyerOwnerActor = view == null ? null : view.ownerActorNr };
    }
    public static NativeInfo Purchaser(PlayerPurchaser purchaser)
    {
        // Component-local lookup only: GetComponent does not add/instantiate a component.
        var view = purchaser.GetComponent<PhotonView>();
        return new NativeInfo(Pointer(purchaser), Buyer: Pointer(purchaser),
            BuyerViewId: view == null ? null : view.viewIdField, BuyerOwnerActor: view == null ? null : view.ownerActorNr);
    }
    public static string Role()
    {
        bool connected = PhotonNetwork.IsConnected;
        return "connected=" + connected + "|master=" + (connected ? PhotonNetwork.IsMasterClient.ToString() : "not_applicable") +
            "|localActor=NAO_IDENTIFICADO|remoteCorrelation=NAO_IDENTIFICADO";
    }
    public static string Item(ItemQuantity? item)
    {
        if (item == null || item.Products == null) return "item=unavailable";
        var snapshot = new CartTrace(64);
        int first = item.FirstItemID;
        foreach (var pair in item.Products) if (!snapshot.Add(0, first, pair.Key, pair.Value)) break;
        return "item=" + snapshot.Text;
    }
    public static CartTrace Cart()
    {
        var snapshot = new CartTrace(64);
        try
        {
            if (!NoktaSingletonPunCallbacks<CartManager>.HasInstance) { snapshot.Fail("cart_manager_missing"); return snapshot; }
            var manager = NoktaSingletonPunCallbacks<CartManager>.Instance;
            var data = manager == null ? null : manager.m_CartData; // Never lazily initialize CartData.
            snapshot.Identity = Pointer(data);
            var records = data == null ? null : data.ProductInCarts;
            if (records == null) { snapshot.Fail("cart_data_missing"); return snapshot; }
            int count = records.Count;
            if (count > 128) { snapshot.Fail("record_budget"); count = 128; }
            for (int i = 0; i < count; i++)
            {
                var record = records[i];
                if (record == null || record.Products == null) { snapshot.Fail("null_record_or_products"); continue; }
                int first = record.FirstItemID;
                foreach (var pair in record.Products) if (!snapshot.Add(i, first, pair.Key, pair.Value)) return snapshot;
            }
        }
        catch (Exception e) { snapshot.Fail("native_read_" + e.GetType().Name); }
        return snapshot;
    }
    public static string Callbacks()
    {
        if (!NoktaSingleton<InventoryManager>.HasInstance) return "callbacks=manager_missing";
        var manager = NoktaSingleton<InventoryManager>.Instance;
        return $"OnProductPurchased={Pointer(manager.OnProductPurchased):X}|OnPurchaseCompleted={Pointer(manager.OnPurchaseCompleted):X}" +
            "|subscribers=NAO_IDENTIFICADO|invocation=NAO_IDENTIFICADO|delegates_not_enumerated_or_modified=true";
    }
    public static string Amount(float cost) => "cost=" + cost.ToString("R", CultureInfo.InvariantCulture) +
        "|costEvidence=" + (float.IsNaN(cost) || float.IsInfinity(cost) ? "INCONSISTENTE" : "CONFIRMADO") +
        "|financialMeaning=method_observed_not_receipt";
}
