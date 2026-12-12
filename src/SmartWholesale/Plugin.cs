using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using UnityEngine;

namespace SmartWholesale;

[BepInPlugin("smartwholesale.plugin", "Smart Wholesale", "0.4.2")]
public sealed class Plugin : BasePlugin
{
    internal static Plugin Instance { get; private set; } = null!;
    internal ConfigEntry<bool> ShowByDefault { get; private set; } = null!;
    internal ConfigEntry<KeyCode> ToggleKey { get; private set; } = null!;
    internal ConfigEntry<float> UiScale { get; private set; } = null!;
    internal ConfigEntry<bool> WarehouseDiagnosticsEnabled { get; private set; } = null!;
    internal ConfigEntry<bool> SyncEnabled { get; private set; } = null!;
    private HudBehaviour? _behaviour;
    private WholesaleSyncBehaviour? _syncBehaviour;

    public override void Load()
    {
        Instance = this;
        ShowByDefault = Config.Bind("HUD", "ShowByDefault", true,
            "Exibir ao iniciar / Show HUD on startup. Toggle does not change the cart.");
        ToggleKey = Config.Bind("HUD", "ToggleKey", KeyCode.F8,
            "Exibir/ocultar / Toggle HUD. CTRL + mouse scroll navigates the list; Shift + this key advances a page.");
        UiScale = Config.Bind("HUD", "Scale", 1f, new ConfigDescription(
            "Escala / UI scale.", new AcceptableValueRange<float>(0.65f, 1.5f)));
        WarehouseDiagnosticsEnabled = Config.Bind("Diagnostics", "Warehouse", true,
            "Detalhes do diagnóstico / Detailed read-only warehouse logs. Stock sampling stays enabled independently.");
        _behaviour = AddComponent<HudBehaviour>();
        SyncEnabled = Config.Bind("Synchronization", "PhysicalPurchases", WholesaleSyncConfiguration.DefaultEnabled,
            "Compensar compras físicas offline comprovadas / Synchronize verified offline physical purchases. Delivery and scanner are excluded.");
        SyncEnabled.SettingChanged += SyncSettingChanged;
        try
        {
            WholesaleSyncRuntime.Start();
            _syncBehaviour = AddComponent<WholesaleSyncBehaviour>();
        }
        catch (System.Exception exception)
        {
            WholesaleSyncRuntime.Stop();
            Log.LogWarning("Synchronization startup failed; HUD preserved: " + exception.Message);
        }
        Log.LogInfo("Smart Wholesale 0.4.2 loaded; native cart HUD and read-only physical warehouse stock preserved.");
    }

    public override bool Unload()
    {
        SyncEnabled.SettingChanged -= SyncSettingChanged;
        WholesaleSyncRuntime.Stop();
        if (_syncBehaviour != null) Object.Destroy(_syncBehaviour);
        _syncBehaviour = null;
        if (_behaviour != null) Object.Destroy(_behaviour);
        _behaviour = null;
        return true;
    }

    private void SyncSettingChanged(object? sender, System.EventArgs args) =>
        WholesaleSyncRuntime.ConfigurationChanged(SyncEnabled.Value);
}
