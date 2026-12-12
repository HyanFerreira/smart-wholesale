using System;
using __Project__.Scripts.UI;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;

namespace SmartWholesale;

public sealed class HudBehaviour : MonoBehaviour
{
    private CartSnapshot _current = new();
    private CartSnapshot _next = new();
    private ShoppingHud? _hud;
    private readonly WarehouseReader _warehouse = new();
    private float _nextRead;
    private float _nextGate;
    private float _nextWarning;
    private bool _started;
    private bool _userVisible;
    private bool _gameplay;
    private bool _hasBlockingUi;
    private bool _isHoldingItem;
    private bool _readSucceeded;
    private bool _boxesMatch;
    private IntPtr _cartIdentity;
    private IntPtr _playerIdentity;
    private int _sceneHandle = -1;
    private string _locale = "";
    private KeyCode _validatedKey = KeyCode.None;
    private bool _keyConflicts;

    public HudBehaviour(IntPtr pointer) : base(pointer) { }

    public void Update()
    {
        try
        {
            if (!_started)
            {
                _userVisible = Plugin.Instance.ShowByDefault.Value;
                _started = true;
            }
            // Avoid creating native singleton/player wrappers every frame.
            if (Time.unscaledTime >= _nextGate)
            {
                bool wasClear = HudVisibility.IsContextClear(_gameplay, _hasBlockingUi, _isHoldingItem);
                _nextGate = Time.unscaledTime + 0.1f;
                _gameplay = GameplayAllowed();
                if (!wasClear && HudVisibility.IsContextClear(_gameplay, _hasBlockingUi, _isHoldingItem))
                    _nextRead = 0; // refresh the native cart before returning from a blocking context
            }
            if (!HudVisibility.ShouldShow(_userVisible, _gameplay, _current.Rows.Count, _readSucceeded,
                _hasBlockingUi, _isHoldingItem)) _hud?.SetVisible(false);
            var key = Plugin.Instance.ToggleKey.Value;
            if (_gameplay && !_keyConflicts && key != KeyCode.None && Input.GetKeyDown(key))
            {
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                    _hud?.ScrollPage();
                else
                {
                    _userVisible = !_userVisible;
                    if (_userVisible) _nextRead = 0; // refresh before revealing stale rows
                    else _hud?.SetVisible(false);
                }
            }
            bool control = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            float wheel = control ? Input.mouseScrollDelta.y : 0;
            if (wheel != 0)
            {
                // Recheck at the input edge: a menu may have opened since the 100 ms gate.
                _gameplay = GameplayAllowed();
                var events = EventSystem.current;
                bool selected = events != null && events.currentSelectedGameObject != null;
                bool visible = HudVisibility.ShouldShow(_userVisible, _gameplay, _current.Rows.Count,
                    _readSucceeded, _hasBlockingUi, _isHoldingItem);
                if (HudVisibility.CanScroll(visible, control, selected)) _hud?.Scroll(wheel);
            }
            if (Time.unscaledTime < _nextRead) return;
            _nextRead = Time.unscaledTime + 0.35f;
            ReadAndRefresh();
        }
        catch (Exception exception)
        {
            _warehouse.Clear();
            _readSucceeded = false;
            _hud?.SetVisible(false);
            _hud?.Dispose();
            _hud = null; // Recreate after destroyed UI or a render failure, never reuse a broken wrapper.
            _nextRead = Time.unscaledTime + 2f;
            if (Time.unscaledTime >= _nextWarning)
            {
                _nextWarning = Time.unscaledTime + 30f;
                Plugin.Instance.Log.LogWarning("HUD read/render failed; hidden, cart unchanged: " + exception.Message);
            }
        }
    }

    [HideFromIl2Cpp]
    private bool GameplayAllowed()
    {
        _hasBlockingUi = false;
        _isHoldingItem = false;
        if (!Application.isFocused || !NoktaSingleton<PlayerManager>.HasInstance) return false;
        var player = NoktaSingleton<PlayerManager>.Instance.LocalPlayer;
        if (player == null || !player.gameObject.activeInHierarchy) return false;
        var interaction = player.PlayerInteraction;
        if (interaction == null || interaction.Pause || interaction.InGameMenu) return false;
        if (NoktaSingleton<EscapeMenuManager>.HasInstance &&
            NoktaSingleton<EscapeMenuManager>.Instance.IsPauseMenuOpened) return false;
        // Preserve the existing cursor/menu gate that already hides the tool wheel.
        if (Time.timeScale <= 0 || Cursor.lockState != CursorLockMode.Locked) return false;

        // Use the LOCAL player's holder: other players carrying boxes must not hide this HUD.
        // PlayerInteraction.Holding is a hold-input state, not proof of an object in the hand.
        var holder = player.PlayerObjectHolder;
        var held = holder == null ? null : holder.CurrentObject;
        _isHoldingItem = HudVisibility.IsHoldingItem(holder != null, held != null,
            held != null && held.activeInHierarchy);
        _hasBlockingUi = HasBlockingUi(player, interaction);
        return true;
    }

    [HideFromIl2Cpp]
    private static bool HasBlockingUi(PlayerInstance player, PlayerInteraction interaction)
    {
        // Native states cover panels that leave the cursor locked. No scene-wide UI scans.
        var scanner = player.ScannerInteraction;
        if (scanner != null && scanner.Enable) return true;
        var device = interaction.ScannerDevice;
        if (device != null && device.isOpened) return true;
        if (NoktaSingleton<TabletDevice>.HasInstance && NoktaSingleton<TabletDevice>.Instance.m_IsOpen)
            return true;
        if (NoktaSingleton<WeaponWheelController>.HasInstance &&
            NoktaSingleton<WeaponWheelController>.Instance.IsOpen) return true;

        var computerInteraction = player.ComputerInteraction;
        var computer = computerInteraction == null ? null : computerInteraction.CurrentComputer;
        if (computer != null && computer.OpenPC) return true;
        if (NoktaSingletonPunCallbacks<CartManager>.HasInstance)
        {
            var cart = NoktaSingletonPunCallbacks<CartManager>.Instance.MarketShoppingCart;
            var window = cart == null ? null : cart.m_CartWindow;
            if (window != null && window.activeInHierarchy) return true;
        }
        return false;
    }

    [HideFromIl2Cpp]
    private void ReadAndRefresh()
    {
        int scene = SceneManager.GetActiveScene().handle;
        IntPtr player = IntPtr.Zero;
        if (NoktaSingleton<PlayerManager>.HasInstance)
        {
            var local = NoktaSingleton<PlayerManager>.Instance.LocalPlayer;
            if (local != null) player = local.Pointer;
        }
        bool world = player != IntPtr.Zero;
        if (!world)
        {
            ResetSession();
            _sceneHandle = scene;
            return;
        }
        _readSucceeded = CartReader.Read(_next, out IntPtr cart, out bool boxesMatch);
        if (scene != _sceneHandle || player != _playerIdentity || cart != _cartIdentity)
        {
            ResetSession();
            _sceneHandle = scene;
            _playerIdentity = player;
            _cartIdentity = cart;
            // ResetSession clears the buffers: read again against the new world only.
            _readSucceeded = CartReader.Read(_next, out _, out boxesMatch);
            ValidateKey();
        }
        if (Plugin.Instance.ToggleKey.Value != _validatedKey) ValidateKey();
        var locale = LocalizationSettings.SelectedLocale;
        string code = locale == null ? "en" : locale.Identifier.Code;
        bool changed = !_next.SameAs(_current) || boxesMatch != _boxesMatch;
        if (changed && _readSucceeded)
        {
            Plugin.Instance.Log.LogInfo($"Cart observed: {_next.Rows.Count} product IDs, {_next.Total} raw count; native box total matches={boxesMatch}.");
            if (!boxesMatch)
                Plugin.Instance.Log.LogWarning("Quantity mismatch: numeric box counts suppressed pending validation.");
        }
        _locale = code;
        _boxesMatch = boxesMatch;
        (_current, _next) = (_next, _current);
        if (_readSucceeded) _warehouse.Tick(_current);
        else _warehouse.Clear();
        bool visible = HudVisibility.ShouldShow(_userVisible, _gameplay, _current.Rows.Count, _readSucceeded,
            _hasBlockingUi, _isHoldingItem);
        if (visible)
        {
            if (_hud != null && !_hud.IsAlive) { _hud.Dispose(); _hud = null; }
            _hud ??= new ShoppingHud(transform);
            _hud.Refresh(_current, _warehouse, _locale, _boxesMatch, Plugin.Instance.UiScale.Value, Plugin.Instance.ToggleKey.Value);
        }
        _hud?.SetVisible(visible);
    }

    [HideFromIl2Cpp]
    private void ValidateKey()
    {
        _validatedKey = Plugin.Instance.ToggleKey.Value;
        _keyConflicts = false;
        var playerInput = NoktaSingleton<PlayerManager>.Instance.PlayerInput;
        if (playerInput == null || playerInput.actions == null) return;
        string suffix = "/" + _validatedKey.ToString();
        var bindings = playerInput.actions.bindings.GetEnumerator();
        try
        {
            var iterator = bindings.Cast<Il2CppSystem.Collections.IEnumerator>();
            while (iterator.MoveNext())
            {
                string path = bindings.Current.effectivePath;
                if (!string.IsNullOrEmpty(path) && path.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    _keyConflicts = true;
                    Plugin.Instance.Log.LogWarning("HUD shortcut conflicts with a native binding; choose another ToggleKey in config: " + _validatedKey);
                    return;
                }
            }
        }
        finally { bindings.Cast<Il2CppSystem.IDisposable>().Dispose(); }
    }

    [HideFromIl2Cpp]
    private void ResetSession()
    {
        _hud?.Dispose();
        _hud = null;
        _current.Reset();
        _next.Reset();
        _cartIdentity = IntPtr.Zero;
        _playerIdentity = IntPtr.Zero;
        _readSucceeded = false;
        _warehouse.Clear();
    }

    public void OnDestroy() => ResetSession();
}
