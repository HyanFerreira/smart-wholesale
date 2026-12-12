using System;

namespace SmartWholesale;

// Visual row offset only; deliberately has no access to snapshots or native data.
internal static class HudScroll
{
    public static int Clamp(int offset, int count, int visibleRows)
        => Math.Clamp(offset, 0, Math.Max(0, count - visibleRows));

    public static int Move(int offset, int count, int visibleRows, float wheel)
        => Clamp(Clamp(offset, count, visibleRows) - (wheel > 0 ? 1 : wheel < 0 ? -1 : 0), count, visibleRows);
}
