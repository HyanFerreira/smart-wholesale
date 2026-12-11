using System;

namespace SmartWholesale;

internal static class CartReader
{
    public static bool Read(CartSnapshot destination, out IntPtr cartIdentity, out bool boxesMatch)
    {
        destination.Reset();
        cartIdentity = IntPtr.Zero;
        boxesMatch = false;
        if (!NoktaSingletonPunCallbacks<CartManager>.HasInstance) return false;
        var manager = NoktaSingletonPunCallbacks<CartManager>.Instance;
        if (manager == null) return false;
        var data = manager.CartData;
        var cart = manager.MarketShoppingCart;
        if (data == null || cart == null || data.ProductInCarts == null) return false;
        cartIdentity = data.Pointer;
        var records = data.ProductInCarts;
        for (int i = 0; i < records.Count; i++)
        {
            var record = records[i];
            // An incomplete native read is unavailable, not an empty or partially valid cart.
            if (record == null || record.Products == null) return false;
            foreach (var pair in record.Products) destination.Add(pair.Key, pair.Value);
        }
        destination.Complete();
        // Sanity check against the game's own box total, never a units/weight conversion.
        boxesMatch = destination.Total == cart.GetAllProductBoxCountInCart();
        return true;
    }
}
