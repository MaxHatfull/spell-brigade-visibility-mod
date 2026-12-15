using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.InputSystem;

namespace VisibilityMod;

internal sealed class ModConfig
{
    public ConfigEntry<bool> Enabled;
    public ConfigEntry<bool> HighlightEnemies;
    public ConfigEntry<bool> HighlightAllies;
    public ConfigEntry<bool> HighlightLocalPlayer;
    public ConfigEntry<string> EnemyColor;
    public ConfigEntry<string> AllyColor;
    public ConfigEntry<float> Intensity;
    public ConfigEntry<string> ToggleKey;
    public ConfigEntry<string> DumpKey;
    public ConfigEntry<float> RescanInterval;

    public ModConfig(ConfigFile config)
    {
        Enabled = config.Bind("General", "Enabled", true,
            "Master switch for the highlights. Also toggled in-game with the toggle key.");

        HighlightEnemies = config.Bind("General", "HighlightEnemies", true,
            "Add a highlight to enemies.");

        HighlightAllies = config.Bind("General", "HighlightAllies", true,
            "Add a highlight to allied wizards.");

        HighlightLocalPlayer = config.Bind("General", "HighlightLocalPlayer", true,
            "Also highlight your own wizard (only used when HighlightAllies is on).");

        Intensity = config.Bind("General", "Intensity", 1.25f,
            "Brightness multiplier for the highlight. Values above 1 push into HDR/bloom.");

        RescanInterval = config.Bind("General", "RescanInterval", 0.5f,
            "Seconds between scans for newly spawned/despawned characters.");

        EnemyColor = config.Bind("Colors", "Enemy", "#FF2828",
            "Additive highlight color for enemies, as a HTML color (#RRGGBB or #RRGGBBAA).");

        AllyColor = config.Bind("Colors", "Ally", "#28FF50",
            "Additive highlight color for allies, as a HTML color (#RRGGBB or #RRGGBBAA).");

        ToggleKey = config.Bind("Input", "ToggleKey", "F9",
            "Key (Unity InputSystem Key name, e.g. F9) that toggles the highlights.");

        DumpKey = config.Bind("Input", "DumpKey", "F8",
            "Key that writes highlight diagnostics (counts, shaders, strategies) to the BepInEx log.");
    }

    public Color GetEnemyColor() => ParseColor(EnemyColor.Value, new Color(1f, 0.16f, 0.16f, 1f));

    public Color GetAllyColor() => ParseColor(AllyColor.Value, new Color(0.16f, 1f, 0.31f, 1f));

    public Key GetToggleKey() => ParseKey(ToggleKey.Value, Key.F9);

    public Key GetDumpKey() => ParseKey(DumpKey.Value, Key.F8);

    private static Color ParseColor(string value, Color fallback)
    {
        return ColorUtility.TryParseHtmlString(value, out var color) ? color : fallback;
    }

    private static Key ParseKey(string value, Key fallback)
    {
        return System.Enum.TryParse(value, true, out Key key) ? key : fallback;
    }
}
