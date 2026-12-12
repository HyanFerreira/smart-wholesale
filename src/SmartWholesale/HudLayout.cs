using System;

namespace SmartWholesale;

internal readonly struct HudLayout
{
    public const float Width = 374;
    public const float ContentWidth = Width - 16;
    public const float StockWidth = 78;
    public const float StockX = ContentWidth - 12 - StockWidth;
    public const float QuantityWidth = 56;
    public const float QuantityX = StockX - 6 - QuantityWidth;
    public const float NameWidth = QuantityX - 8 - 48;
    public const float RowHeight = 44;
    public const int MaxVisibleRows = 6;
    public float Scale { get; }
    public int VisibleRows { get; }
    public float PanelHeight { get; }

    private HudLayout(float scale, int rows)
    {
        Scale = scale;
        VisibleRows = rows;
        PanelHeight = 64 + rows * RowHeight + 24;
    }

    public static HudLayout Calculate(int width, int height, float requestedScale, int count)
    {
        float scale = Math.Min(width / 1920f, height / 1080f) * Math.Clamp(requestedScale, 0.65f, 1.5f);
        scale = Math.Max(0.1f, scale);
        int limit = Math.Max(1, (int)((height * 0.55f / scale - 88) / RowHeight));
        int rows = Math.Min(Math.Max(0, count), Math.Min(MaxVisibleRows, limit));
        return new HudLayout(scale, rows);
    }
}
