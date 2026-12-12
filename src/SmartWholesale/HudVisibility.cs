namespace SmartWholesale;

internal static class HudVisibility
{
    // Native tools can retain CurrentObject after deactivating its GameObject.
    public static bool IsHoldingItem(bool holderAvailable, bool hasObject, bool objectActive)
        => !holderAvailable || (hasObject && objectActive);

    public static bool CanScroll(bool visible, bool controlPressed, bool nativeUiSelected)
        => visible && controlPressed && !nativeUiSelected;

    public static bool ShouldShow(bool userVisible, bool gameplay, int rows, bool readSucceeded,
        bool hasBlockingUi = false, bool isHoldingItem = false)
        => userVisible && IsContextClear(gameplay, hasBlockingUi, isHoldingItem) && rows > 0 && readSucceeded;

    public static bool IsContextClear(bool gameplay, bool hasBlockingUi, bool isHoldingItem)
        => gameplay && !hasBlockingUi && !isHoldingItem;
}
