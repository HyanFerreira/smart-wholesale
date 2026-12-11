namespace SmartWholesale;

internal static class HudVisibility
{
    public static bool ShouldShow(bool userVisible, bool gameplay, int rows, bool readSucceeded,
        bool hasBlockingUi = false, bool isHoldingItem = false)
        => userVisible && IsContextClear(gameplay, hasBlockingUi, isHoldingItem) && rows > 0 && readSucceeded;

    public static bool IsContextClear(bool gameplay, bool hasBlockingUi, bool isHoldingItem)
        => gameplay && !hasBlockingUi && !isHoldingItem;
}
