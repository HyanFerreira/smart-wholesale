namespace SmartWholesale;

internal static class WholesaleSyncConfiguration
{
    internal const bool DefaultEnabled = false;
    internal static bool Allow(WholesaleSyncCore core, bool enabled)
    {
        if (enabled) return true;
        core.Suspend("disabled in own config"); // Cancels contexts/queue, deliberately preserves the UID ledger.
        return false;
    }
}
