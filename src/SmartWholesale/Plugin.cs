using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using UnityEngine;

namespace SmartWholesale;

[BepInPlugin("smartwholesale.plugin", "Smart Wholesale", "0.3.0")]
public sealed class Plugin : BasePlugin
{
    internal static Plugin Instance { get; private set; } = null!;
    internal ConfigEntry<bool> ShowByDefault { get; private set; } = null!;
    internal ConfigEntry<KeyCode> ToggleKey { get; private set; } = null!;
    internal ConfigEntry<float> UiScale { get; private set; } = null!;
    internal ConfigEntry<bool> WarehouseDiagnosticsEnabled { get; private set; } = null!;
    private HudBehaviour? _behaviour;

    public override void Load()
    {
        Instance = this;
        ShowByDefault = Config.Bind("HUD", "ShowByDefault", true,
            "Exibir ao iniciar / Show HUD on startup. Toggle does not change the cart.");
        ToggleKey = Config.Bind("HUD", "ToggleKey", KeyCode.F8,
            "Exibir/ocultar / Toggle HUD. Shift + this key scrolls long lists.");
        UiScale = Config.Bind("HUD", "Scale", 1f, new ConfigDescription(
            "Escala / UI scale.", new AcceptableValueRange<float>(0.65f, 1.5f)));
        WarehouseDiagnosticsEnabled = Config.Bind("Diagnostics", "Warehouse", true,
            "Detalhes do diagnóstico / Detailed read-only warehouse logs. Stock sampling stays enabled independently.");
        _behaviour = AddComponent<HudBehaviour>();
        Log.LogInfo("Smart Wholesale 0.3.0 loaded; read-only physical warehouse stock; inconsistent or unsupported products show —.");
    }

    public override bool Unload()
    {
        if (_behaviour != null) Object.Destroy(_behaviour);
        _behaviour = null;
        return true;
    }
}
