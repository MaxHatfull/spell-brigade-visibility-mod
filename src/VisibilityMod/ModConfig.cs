using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.InputSystem;
using VisibilityMod.Highlights;

namespace VisibilityMod;

internal sealed class ModConfig
{
    public ConfigEntry<bool> Enabled;
    public ConfigEntry<bool> HighlightEnemies;
    public ConfigEntry<bool> HighlightAllies;
    public ConfigEntry<bool> HighlightLocalPlayer;
    public ConfigEntry<bool> HighlightHealthPotions;
    public ConfigEntry<bool> HighlightScrolls;
    public ConfigEntry<bool> HighlightMagnets;
    public ConfigEntry<string> EnemyColor;
    public ConfigEntry<string> AllyColor;
    public ConfigEntry<string> HealthPotionColor;
    public ConfigEntry<string> ScrollColor;
    public ConfigEntry<string> MagnetColor;
    public ConfigEntry<float> Intensity;
    public ConfigEntry<float> HealthPotionIntensity;
    public ConfigEntry<float> ScrollIntensity;
    public ConfigEntry<float> MagnetIntensity;
    public ConfigEntry<bool> RainbowHealthPotions;
    public ConfigEntry<bool> RainbowScrolls;
    public ConfigEntry<bool> RainbowMagnets;
    public ConfigEntry<float> RainbowCycleDuration;
    public ConfigEntry<bool> PingLinesEnabled;
    public ConfigEntry<string> PingLineColor;
    public ConfigEntry<float> PingLineIntensity;
    public ConfigEntry<float> PingLineWidth;
    public ConfigEntry<bool> PingLineSeeThrough;
    public ConfigEntry<bool> ObjectiveLinesEnabled;
    public ConfigEntry<string> ObjectiveLineColor;
    public ConfigEntry<float> ObjectiveLineIntensity;
    public ConfigEntry<float> ObjectiveLineWidth;
    public ConfigEntry<bool> ObjectiveLineSeeThrough;
    public ConfigEntry<bool> SpeechEnabled;
    public ConfigEntry<bool> SpeechAnnounceObjectives;
    public ConfigEntry<string> SpeechVoice;
    public ConfigEntry<float> SpeechRate;
    public ConfigEntry<int> SpeechVolume;
    public ConfigEntry<bool> SpeechAnnounceCardPosition;
    public ConfigEntry<string> ToggleKey;
    public ConfigEntry<string> DumpKey;
    public ConfigEntry<string> SpeechToggleKey;
    public ConfigEntry<string> SpeechRepeatKey;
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

        HighlightMagnets = config.Bind("General", "HighlightMagnets", true,
            "Add a highlight to magnet pickups lying in the world.");

        MagnetIntensity = config.Bind("General", "MagnetIntensity", 1.75f,
            "Brightness multiplier for the magnet highlight.");

        RainbowHealthPotions = config.Bind("Rainbow", "HealthPotions", true,
            "Cycle the health potion highlight through the color spectrum (Mario star style).");

        RainbowScrolls = config.Bind("Rainbow", "Scrolls", true,
            "Cycle the scroll / artifact chest highlight through the color spectrum.");

        RainbowMagnets = config.Bind("Rainbow", "Magnets", true,
            "Cycle the magnet highlight through the color spectrum.");

        RainbowCycleDuration = config.Bind("Rainbow", "CycleDuration", 1f,
            "Seconds for one full rainbow hue cycle. The color's saturation and brightness " +
            "still come from the pickup's configured color; only the hue rotates.");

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

        MagnetColor = config.Bind("Colors", "Magnet", "#FF9500",
            "Additive highlight color for magnet pickups, as a HTML color (#RRGGBB or #RRGGBBAA). " +
            "With the rainbow effect on, this supplies saturation/brightness while the hue cycles.");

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

        ObjectiveLinesEnabled = config.Bind("ObjectiveLines", "Enabled", true,
            "Draw a line from your wizard to a quest objective marker whenever its icon is shown (at the screen edge or above the target). Covers the main objective, objective components such as pushables or statues, and their hint markers.");

        ObjectiveLineColor = config.Bind("ObjectiveLines", "Color", "#00FFA2",
            "Color of objective marker lines, as a HTML color (#RRGGBB or #RRGGBBAA). Matches the game's green pointer arrow tint.");

        ObjectiveLineIntensity = config.Bind("ObjectiveLines", "Intensity", 1.5f,
            "Brightness multiplier for objective marker lines.");

        ObjectiveLineWidth = config.Bind("ObjectiveLines", "Width", 0.06f,
            "Width of objective marker lines in world units (metres).");

        ObjectiveLineSeeThrough = config.Bind("ObjectiveLines", "SeeThroughWalls", true,
            "Draw objective marker lines on top of world geometry when the shader supports it.");

        SpeechEnabled = config.Bind("Speech", "Enabled", true,
            "Master switch for speech announcements (focused level-up cards and objective starts) using an installed Windows speech voice.");

        SpeechAnnounceObjectives = config.Bind("Speech", "AnnounceObjectives", true,
            "Read out the name of each objective when it starts. Only used when Speech.Enabled is true.");

        SpeechVoice = config.Bind("Speech", "Voice", "",
            "Windows SAPI voice name. Leave empty for the system default. F8 logs installed voice names.");

        SpeechRate = config.Bind("Speech", "Rate", 4f,
            new ConfigDescription("Speaking rate multiplier from 0.5x to 4x. The selected voice may cap the maximum rate.",
                new AcceptableValueRange<float>(0.5f, 4f)));

        SpeechVolume = config.Bind("Speech", "Volume", 100,
            new ConfigDescription("Speech volume from 0 to 100.",
                new AcceptableValueRange<int>(0, 100)));

        SpeechAnnounceCardPosition = config.Bind("Speech", "AnnounceCardPosition", true,
            "Append the focused card's position to announcements, for example '2 of 3'.");

        ToggleKey = config.Bind("Input", "ToggleKey", "F9",
            "Key (Unity InputSystem Key name, e.g. F9) that toggles the highlights.");

        DumpKey = config.Bind("Input", "DumpKey", "F8",
            "Key that writes highlight, world-line and speech diagnostics to the BepInEx log.");

        SpeechToggleKey = config.Bind("Input", "SpeechToggleKey", "F10",
            "Key that toggles all speech announcements (level-up cards and objectives) independently of visual effects.");

        SpeechRepeatKey = config.Bind("Input", "SpeechRepeatKey", "F7",
            "Key that repeats the currently focused level-up card.");
    }

    /// <summary>Builds the engine-independent highlight settings snapshot from the config entries.</summary>
    public HighlightSettings ReadHighlightSettings()
    {
        return new HighlightSettings
        {
            Enabled = Enabled.Value,
            HighlightEnemies = HighlightEnemies.Value,
            HighlightAllies = HighlightAllies.Value,
            HighlightLocalPlayer = HighlightLocalPlayer.Value,
            HighlightHealthPotions = HighlightHealthPotions.Value,
            HighlightScrolls = HighlightScrolls.Value,
            HighlightMagnets = HighlightMagnets.Value,
            Intensity = Intensity.Value,
            HealthPotionIntensity = HealthPotionIntensity.Value,
            ScrollIntensity = ScrollIntensity.Value,
            MagnetIntensity = MagnetIntensity.Value,
            RainbowHealthPotions = RainbowHealthPotions.Value,
            RainbowScrolls = RainbowScrolls.Value,
            RainbowMagnets = RainbowMagnets.Value,
            RainbowCycleDuration = RainbowCycleDuration.Value,
            EnemyColor = ToRgba(GetEnemyColor()),
            AllyColor = ToRgba(GetAllyColor()),
            HealthPotionColor = ToRgba(GetHealthPotionColor()),
            ScrollColor = ToRgba(GetScrollColor()),
            MagnetColor = ToRgba(GetMagnetColor()),
            RescanInterval = RescanInterval.Value,
            ToggleKey = GetToggleKey().ToString(),
        };
    }

    private static ColorRgba ToRgba(Color color) => new(color.r, color.g, color.b, color.a);

    public Color GetEnemyColor() => ParseColor(EnemyColor.Value, new Color(1f, 0.16f, 0.16f, 1f));

    public Color GetAllyColor() => ParseColor(AllyColor.Value, new Color(0.16f, 1f, 0.31f, 1f));

    public Color GetHealthPotionColor() => ParseColor(HealthPotionColor.Value, new Color(1f, 0f, 1f, 1f));

    public Color GetScrollColor() => ParseColor(ScrollColor.Value, new Color(0f, 1f, 1f, 1f));

    public Color GetMagnetColor() => ParseColor(MagnetColor.Value, new Color(1f, 0.58f, 0f, 1f));

    public Color GetPingLineColor() => ParseColor(PingLineColor.Value, new Color(1f, 0.84f, 0f, 1f));

    public Color GetObjectiveLineColor() => ParseColor(ObjectiveLineColor.Value, new Color(0f, 1f, 0.6353f, 1f));

    public Key GetToggleKey() => ParseKey(ToggleKey.Value, Key.F9);

    public Key GetDumpKey() => ParseKey(DumpKey.Value, Key.F8);

    public Key GetSpeechToggleKey() => ParseKey(SpeechToggleKey.Value, Key.F10);

    public Key GetSpeechRepeatKey() => ParseKey(SpeechRepeatKey.Value, Key.F7);

    private static Color ParseColor(string value, Color fallback)
    {
        return HtmlColor.TryParse(value, out var color)
            ? new Color(color.R, color.G, color.B, color.A)
            : fallback;
    }

    private static Key ParseKey(string value, Key fallback)
    {
        return EnumParsing.ParseOrDefault(value, fallback);
    }
}
