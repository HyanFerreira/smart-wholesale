using System.Globalization;

namespace SmartWholesale;

internal readonly struct ProductLabel
{
    public string Text { get; }
    public bool IsLocalized { get; }

    private ProductLabel(string text, bool localized) { Text = text; IsLocalized = localized; }

    public static ProductLabel Resolve(int id, string? localized, string? nativeName, bool portuguese)
    {
        if (!string.IsNullOrWhiteSpace(localized)) return new ProductLabel(localized, true);
        if (!string.IsNullOrWhiteSpace(nativeName)) return new ProductLabel(nativeName, false);
        return new ProductLabel((portuguese ? "Produto #" : "Product #") +
            id.ToString(CultureInfo.InvariantCulture), false);
    }
}
