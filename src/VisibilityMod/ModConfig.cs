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
    public ConfigEntry<bool> HighlightHealthPotions;
    public ConfigEntry<bool> HighlightScrolls;
    public ConfigEntry<string> EnemyColor;
    public ConfigEntry<string> AllyColor;
    public ConfigEntry<string> HealthPotionColor;
    public ConfigEntry<string> ScrollColor;
    public ConfigEntry<float> Intensity;
    public ConfigEntry<float> HealthPotionIntensity;
    public ConfigEntry<float> ScrollIntensity;
    public ConfigEntry<bool> PingLinesEnabled;
    public ConfigEntry<string> PingLineColor;
    public ConfigEntry<float> PingLineIntensity;
    public ConfigEntry<float> PingLineWidth;
    public ConfigEntry<bool> PingLineSeeThrough;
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

        HighlightHealthPotions = config.Bind("General", "HighlightHealthPotions", true,
            "Add a bright magenta highlight to health potions lying in the world.");

        Intensity = config.Bind("General", "Intensity", 1.25f,
            "Brightness multiplier for the character highlights. Values above 1 push into HDR/bloom.");

        HealthPotionIntensity = config.Bind("General", "HealthPotionIntensity", 2f,
            "Brightness multiplier for the health potion highlight.");

        HighlightScrolls = config.Bind("General", "HighlightScrolls", true,
            "Add a cyan highlight to scrolls / artifact chests lying in the world.");

        ScrollIntensity = config.Bind("General", "ScrollIntensity", 1.75f,
            "Brightness multiplier for the scroll highlight.");

        RescanInterval = config.Bind("General", "RescanInterval", 0.5f,
            "Seconds between scans for newly spawned/despawned characters.");

        EnemyColor = config.Bind("Colors", "Enemy", "#FF2828",
            "Additive highlight color for enemies, as a HTML color (#RRGGBB or #RRGGBBAA).");

        AllyColor = config.Bind("Colors", "Ally", "#28FF50",
            "Additive highlight color for allies, as a HTML color (#RRGGBB or #RRGGBBAA).");

        HealthPotionColor = config.Bind("Colors", "HealthPotion", "#FF00FF",
            "Additive highlight color for health potions, as a HTML color (#RRGGBB or #RRGGBBAA).");

        ScrollColor = config.Bind("Colors", "Scroll", "#00FFFF",
            "Additive highlight color for scrolls / artifact chests, as a HTML color (#RRGGBB or #RRGGBBAA).");

        PingLinesEnabled = config.Bind("PingLines", "Enabled", true,
            "Draw a line from your wizard to active pings (object and location pings).");

        PingLineColor = config.Bind("PingLines", "Color", "#FFD700",
            "Color of the ping line, as a HTML color (#RRGGBB or #RRGGBBAA).");

        PingLineIntensity = config.Bind("PingLines", "Intensity", 1.5f,
            "Brightness multiplier for the ping line.");

        PingLineWidth = config.Bind("PingLines", "Width", 0.06f,
            "Width of the ping line in world units (metres).");

        PingLineSeeThrough = config.Bind("PingLines", "SeeThroughWalls", true,
            "Draw ping lines on top of world geometry when the shader supports it.");

        ToggleKey = config.Bind("Input", "ToggleKey", "F9",
            "Key (Unity InputSystem Key name, e.g. F9) that toggles the highlights.");

        DumpKey = config.Bind("Input", "DumpKey", "F8",
            "Key that writes highlight diagnostics (counts, shaders, strategies) to the BepInEx log.");
    }

    public Color GetEnemyColor() => ParseColor(EnemyColor.Value, new Color(1f, 0.16f, 0.16f, 1f));

    public Color GetAllyColor() => ParseColor(AllyColor.Value, new Color(0.16f, 1f, 0.31f, 1f));

    public Color GetHealthPotionColor() => ParseColor(HealthPotionColor.Value, new Color(1f, 0f, 1f, 1f));

    public Color GetScrollColor() => ParseColor(ScrollColor.Value, new Color(0f, 1f, 1f, 1f));

    public Color GetPingLineColor() => ParseColor(PingLineColor.Value, new Color(1f, 0.84f, 0f, 1f));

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
