using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SmartWholesale;

internal sealed class ShoppingHud : IDisposable
{
    private sealed class Row
    {
        public RectTransform Root = null!;
        public Image Icon = null!;
        public TextMeshProUGUI Name = null!;
        public TextMeshProUGUI Quantity = null!;
        public TextMeshProUGUI Stock = null!;
        public WarehouseStock LastStock;
        public int ProductId = int.MinValue;
        public long Count = -1;
        public bool Verified;
        public bool ResourceReady;
        public int LastWarnedId = int.MinValue;
    }

    private readonly GameObject _root;
    private readonly RectTransform _panel;
    private readonly RectTransform _viewport;
    private readonly RectTransform _content;
    private readonly RectTransform _scrollThumb;
    private readonly ScrollRect _scroll;
    private readonly Canvas _canvas;
    private readonly Image _cartIcon;
    private readonly TextMeshProUGUI _title;
    private readonly TextMeshProUGUI _total;
    private readonly TextMeshProUGUI _footer;
    private readonly TextMeshProUGUI _controls;
    private readonly Sprite _eye;
    private readonly Texture2D _eyeTexture;
    private readonly RectTransform _eyeRect;
    private readonly TMP_FontAsset _font;
    private readonly Sprite _background;
    private readonly Texture2D _backgroundTexture;
    private readonly List<Row> _rows = new();
    private string _locale = "";
    private int _visibleRows;
    private int _count;
    private int _offset;
    private KeyCode _key;
    private long _lastTotal = -1;
    private bool _lastVerified;
    private bool _disposed;
    private float _retryResourcesAt;

    public bool IsAlive => !_disposed && _root != null && _panel != null;

    public ShoppingHud(Transform owner)
    {
        // Resources are borrowed. No font or product asset is exported or cloned.
        _font = FindFont();
        if (_font == null) throw new InvalidOperationException("Native TMP font is not available yet.");
        _root = new GameObject("SmartWholesale HUD");
        try
        {
            _root.transform.SetParent(owner, false);
            _root.layer = 5;
            _canvas = _root.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;
            // No GraphicRaycaster, input focus, buttons or EventSystem: gameplay input stays native.
            _panel = Rect("Shopping panel", _root.transform);
            _panel.anchorMin = _panel.anchorMax = new Vector2(0, 1);
            _panel.pivot = new Vector2(0, 1);
            _panel.anchoredPosition = new Vector2(18, -18);
            _backgroundTexture = RoundedTexture();
            _background = Sprite.Create(_backgroundTexture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f),
                100, 0, SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
            var background = _panel.gameObject.AddComponent<Image>();
            background.sprite = _background;
            background.type = Image.Type.Sliced;
            background.color = new Color(48 / 255f, 50 / 255f, 56 / 255f, 0.90f);
            background.raycastTarget = false;

            var cartIcon = Rect("Native cart icon", _panel);
            Place(cartIcon, 16, 13, 28, 28);
            var image = cartIcon.gameObject.AddComponent<Image>();
            _cartIcon = image;
            image.sprite = FindCartIcon();
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = image.sprite != null;
            _title = Text("Title", _panel, 22, TextAlignmentOptions.MidlineLeft);
            Place(_title.rectTransform, 54, 10, HudLayout.Width - 140, 34);
            _total = Text("Total boxes", _panel, 22, TextAlignmentOptions.MidlineRight);
            Place(_total.rectTransform, HudLayout.Width - 86, 10, 68, 34);
            var divider = Rect("Divider", _panel);
            Place(divider, 16, 53, HudLayout.Width - 32, 1);
            var line = divider.gameObject.AddComponent<Image>();
            line.color = new Color(85 / 255f, 87 / 255f, 92 / 255f, 0.75f);
            line.raycastTarget = false;

            _viewport = Rect("Viewport", _panel);
            _viewport.gameObject.AddComponent<RectMask2D>();
            _content = Rect("Content", _viewport);
            _scroll = _viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = _viewport;
            _scroll.content = _content;
            _scroll.horizontal = false;
            _scroll.vertical = true;
            _scroll.inertia = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scrollThumb = Rect("Scroll indicator", _panel);
            var thumb = _scrollThumb.gameObject.AddComponent<Image>();
            thumb.color = new Color(1, 1, 1, 0.25f);
            thumb.raycastTarget = false;
            _footer = Text("Visible range", _panel, 13, TextAlignmentOptions.MidlineLeft);
            _footer.color = new Color(1, 1, 1, 0.6f);
            _controls = Text("Controls", _panel, 12, TextAlignmentOptions.MidlineRight);
            _controls.color = _footer.color;
            _controls.enableAutoSizing = true;
            _controls.fontSizeMin = 8;
            _controls.fontSizeMax = 12;
            _eyeTexture = EyeTexture();
            _eye = Sprite.Create(_eyeTexture, new Rect(0, 0, 24, 16), new Vector2(0.5f, 0.5f));
            _eyeRect = Rect("Visibility eye", _panel);
            var eye = _eyeRect.gameObject.AddComponent<Image>();
            eye.sprite = _eye;
            eye.color = _footer.color;
            eye.raycastTarget = false;
            Plugin.Instance.Log.LogInfo("Native HUD resources ready: font=" + _font.name + "; cart icon=" +
                (image.sprite == null ? "unavailable" : image.sprite.name));
        }
        catch
        {
            Object.Destroy(_root);
            // Constructor failures must not leak plugin-owned generated resources.
            if (_background != null) Object.Destroy(_background);
            if (_backgroundTexture != null) Object.Destroy(_backgroundTexture);
            if (_eye != null) Object.Destroy(_eye);
            if (_eyeTexture != null) Object.Destroy(_eyeTexture);
            throw;
        }
    }

    public void Refresh(CartSnapshot snapshot, WarehouseReader warehouse, string locale, bool boxesMatch, float scale, KeyCode key)
    {
        if (_disposed || _root == null) throw new InvalidOperationException("HUD objects were destroyed.");
        bool languageChanged = locale != _locale;
        _locale = locale;
        _key = key;
        bool portuguese = locale.StartsWith("pt", StringComparison.OrdinalIgnoreCase);
        if (languageChanged) _title.text = portuguese ? "Lista de compras" : "Shopping list";
        if (_lastTotal != snapshot.Total || boxesMatch != _lastVerified)
        {
            _total.text = boxesMatch ? snapshot.Total.ToString(CultureInfo.InvariantCulture) : "—";
            _lastTotal = snapshot.Total;
            _lastVerified = boxesMatch;
        }
        var layout = HudLayout.Calculate(Screen.width, Screen.height, scale, snapshot.Rows.Count);
        _canvas.scaleFactor = layout.Scale;
        _visibleRows = layout.VisibleRows;
        _count = snapshot.Rows.Count;
        _offset = HudScroll.Clamp(_offset, _count, _visibleRows);
        _panel.sizeDelta = new Vector2(HudLayout.Width, layout.PanelHeight);
        Place(_viewport, 8, 62, HudLayout.ContentWidth, _visibleRows * HudLayout.RowHeight);
        Place(_content, 0, 0, HudLayout.ContentWidth, _count * HudLayout.RowHeight);
        float footerY = 64 + _visibleRows * HudLayout.RowHeight;
        Place(_footer.rectTransform, 16, footerY, 96, 20);
        Place(_controls.rectTransform, 138, footerY, HudLayout.Width - 154, 20);
        bool retry = Time.unscaledTime >= _retryResourcesAt;
        if (retry) _retryResourcesAt = Time.unscaledTime + 2;
        if (retry && _cartIcon.sprite == null)
        {
            _cartIcon.sprite = FindCartIcon();
            _cartIcon.enabled = _cartIcon.sprite != null;
        }

        for (int i = 0; i < _count; i++)
        {
            if (i == _rows.Count) _rows.Add(CreateRow(i));
            var row = _rows[i];
            var data = snapshot.Rows[i];
            row.Root.gameObject.SetActive(true);
            if (row.ProductId != data.ProductId || languageChanged || (!row.ResourceReady && retry))
            {
                // Clear every borrowed resource before a native call can fail for a different ID.
                row.ResourceReady = false;
                row.ProductId = data.ProductId;
                row.Icon.sprite = null;
                row.Icon.enabled = false;
                row.Name.text = ProductLabel.Resolve(data.ProductId, null, null, portuguese).Text;
                row.ResourceReady = SetProduct(row, portuguese);
            }
            if (row.Count != data.Boxes || row.Verified != boxesMatch)
            {
                row.Quantity.text = boxesMatch ? data.Boxes.ToString(CultureInfo.InvariantCulture) + "x" : "—";
                row.Count = data.Boxes;
                row.Verified = boxesMatch;
            }
            var stock = warehouse.Get(data.ProductId);
            if (!row.LastStock.SameAs(stock))
            {
                row.Stock.text = stock.Text;
                row.Stock.color = !stock.Available ? new Color(1, 1, 1, 0.45f)
                    : stock.IsEmpty ? new Color(255 / 255f, 145 / 255f, 103 / 255f)
                    : new Color(137 / 255f, 214 / 255f, 162 / 255f);
                row.LastStock = stock;
            }
        }
        for (int i = _count; i < _rows.Count; i++) _rows[i].Root.gameObject.SetActive(false);
        UpdateScroll();
    }

    private bool SetProduct(Row row, bool portuguese)
    {
        try
        {
            ProductSO? product = null;
            if (NoktaSingleton<IDManager>.HasInstance)
                product = NoktaSingleton<IDManager>.Instance.ProductSO(row.ProductId);
            string? localized = null;
            if (NoktaSingleton<LocalizationManager>.HasInstance)
                localized = NoktaSingleton<LocalizationManager>.Instance.LocalizedProductName(row.ProductId);
            var label = ProductLabel.Resolve(row.ProductId, localized, product == null ? null : product.ProductName, portuguese);
            row.Name.text = label.Text;
            row.Icon.sprite = product == null ? null : product.ProductIcon;
            row.Icon.enabled = row.Icon.sprite != null;
            return product != null && row.Icon.sprite != null && label.IsLocalized;
        }
        catch (Exception exception)
        {
            if (row.LastWarnedId != row.ProductId)
            {
                row.LastWarnedId = row.ProductId;
                Plugin.Instance.Log.LogWarning("Product resource unavailable for ID " + row.ProductId + ": " + exception.Message);
            }
            return false;
        }
    }

    private Row CreateRow(int index)
    {
        var row = new Row();
        row.Root = Rect("Product row", _content);
        Place(row.Root, 0, index * HudLayout.RowHeight, HudLayout.ContentWidth, HudLayout.RowHeight);
        var icon = Rect("Native product sprite", row.Root);
        Place(icon, 8, 6, 32, 32);
        row.Icon = icon.gameObject.AddComponent<Image>();
        row.Icon.preserveAspect = true;
        row.Icon.raycastTarget = false;
        row.Name = Text("Localized product name", row.Root, 20, TextAlignmentOptions.MidlineLeft);
        Place(row.Name.rectTransform, 48, 2, HudLayout.NameWidth, 40);
        row.Name.overflowMode = TextOverflowModes.Ellipsis;
        row.Quantity = Text("Cart boxes", row.Root, 21, TextAlignmentOptions.MidlineRight);
        Place(row.Quantity.rectTransform, HudLayout.QuantityX, 2, HudLayout.QuantityWidth, 40);
        var stock = Text("Storage unavailable", row.Root, 19, TextAlignmentOptions.MidlineRight);
        row.Stock = stock;
        Place(stock.rectTransform, HudLayout.StockX, 2, HudLayout.StockWidth, 40);
        stock.text = "—";
        stock.color = new Color(1, 1, 1, 0.45f);
        return row;
    }

    public void ScrollPage()
    {
        if (_count <= _visibleRows) return;
        _offset = HudScroll.Clamp(_offset + _visibleRows, _count, _visibleRows);
        UpdateScroll();
    }

    public void Scroll(float wheel)
    {
        _offset = HudScroll.Move(_offset, _count, _visibleRows, wheel);
        UpdateScroll();
    }

    private void UpdateScroll()
    {
        bool overflow = _count > _visibleRows;
        _scrollThumb.gameObject.SetActive(overflow);
        _footer.text = _count == 0 ? "0 / 0" : $"{_offset + 1}–{_offset + _visibleRows} / {_count}";
        string controls = $"{_key}  ·  ↑↓ CTRL + Scroll";
        if (_controls.text != controls)
        {
            _controls.text = controls;
            _controls.ForceMeshUpdate(true);
        }
        // Keep the eye with the right-aligned text, including its existing four-unit gap.
        float controlsWidth = _controls.GetRenderedValues(false).x;
        Place(_eyeRect, HudLayout.Width - 16 - controlsWidth - 22,
            68 + _visibleRows * HudLayout.RowHeight, 18, 12);
        if (!overflow) { _offset = 0; _scroll.verticalNormalizedPosition = 1; return; }
        _scroll.verticalNormalizedPosition = 1f - (float)_offset / (_count - _visibleRows);
        float viewportHeight = _visibleRows * HudLayout.RowHeight;
        float thumbHeight = Math.Max(16, viewportHeight * _visibleRows / _count);
        float y = 62 + (viewportHeight - thumbHeight) * _offset / (_count - _visibleRows);
        Place(_scrollThumb, HudLayout.Width - 7, y, 3, thumbHeight);
    }

    public void SetVisible(bool visible)
    {
        if (!_disposed && _root != null && _root.activeSelf != visible) _root.SetActive(visible);
    }

    private TextMeshProUGUI Text(string name, Transform parent, float size, TextAlignmentOptions alignment)
    {
        var node = Rect(name, parent);
        var text = node.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = _font;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        text.richText = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        var node = new GameObject(name);
        node.layer = 5;
        var rect = node.AddComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.localScale = Vector3.one;
        return rect;
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        var position = new Vector2(x, -y);
        var size = new Vector2(width, height);
        if (rect.anchoredPosition != position) rect.anchoredPosition = position;
        if (rect.sizeDelta != size) rect.sizeDelta = size;
    }

    private static TMP_FontAsset FindFont()
    {
        foreach (var font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            if (font != null && font.name == "UptownBoy SDF") return font;
        return TMP_Settings.defaultFontAsset;
    }

    private static Sprite? FindCartIcon()
    {
        foreach (var sprite in Resources.FindObjectsOfTypeAll<Sprite>())
            if (sprite != null && (sprite.name == "icon_shopping_52" || sprite.name == "icon_shopping_26")) return sprite;
        return null;
    }

    private static Texture2D RoundedTexture()
    {
        var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        texture.name = "SmartWholesale rounded panel";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 32; x++)
        {
            float dx = Math.Max(0, Math.Abs(x - 15.5f) - 4);
            float dy = Math.Max(0, Math.Abs(y - 15.5f) - 4);
            float alpha = Math.Clamp(12 - MathF.Sqrt(dx * dx + dy * dy), 0, 1);
            texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
        }
        texture.Apply(false, true);
        return texture;
    }

    private static Texture2D EyeTexture()
    {
        var texture = new Texture2D(24, 16, TextureFormat.RGBA32, false);
        texture.name = "SmartWholesale visibility eye";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 16; y++)
        for (int x = 0; x < 24; x++)
        {
            float dx = (x - 11.5f) / 11;
            float dy = (y - 7.5f) / 7;
            float rim = Math.Abs(dx * dx + dy * dy - 0.85f);
            bool pupil = (x - 11.5f) * (x - 11.5f) + (y - 7.5f) * (y - 7.5f) <= 7;
            texture.SetPixel(x, y, new Color(1, 1, 1, pupil ? 1 : Math.Clamp((0.23f - rim) * 6, 0, 1)));
        }
        texture.Apply(false, true);
        return texture;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_root != null) Object.Destroy(_root);
        if (_background != null) Object.Destroy(_background);
        if (_backgroundTexture != null) Object.Destroy(_backgroundTexture);
        if (_eye != null) Object.Destroy(_eye);
        if (_eyeTexture != null) Object.Destroy(_eyeTexture);
        _rows.Clear();
    }
}
