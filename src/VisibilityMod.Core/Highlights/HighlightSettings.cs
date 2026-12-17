namespace VisibilityMod.Highlights;

/// <summary>
/// Engine-independent snapshot of the highlight configuration. The mod builds
/// this from its BepInEx config entries at the boundary.
/// </summary>
public sealed class HighlightSettings
{
    public bool Enabled { get; set; } = true;
    public bool HighlightEnemies { get; set; } = true;
    public bool HighlightAllies { get; set; } = true;
    public bool HighlightLocalPlayer { get; set; } = true;
    public bool HighlightHealthPotions { get; set; } = true;
    public bool HighlightScrolls { get; set; } = true;
    public bool HighlightMagnets { get; set; } = true;

    public float Intensity { get; set; } = 1.25f;
    public float HealthPotionIntensity { get; set; } = 2f;
    public float ScrollIntensity { get; set; } = 1.75f;
    public float MagnetIntensity { get; set; } = 1.75f;

    public bool RainbowHealthPotions { get; set; } = true;
    public bool RainbowScrolls { get; set; } = true;
    public bool RainbowMagnets { get; set; } = true;
    public float RainbowCycleDuration { get; set; } = 1f;

    public ColorRgba EnemyColor { get; set; } = new(1f, 0x28 / 255f, 0x28 / 255f, 1f);
    public ColorRgba AllyColor { get; set; } = new(0x28 / 255f, 1f, 0x50 / 255f, 1f);
    public ColorRgba HealthPotionColor { get; set; } = new(1f, 0f, 1f, 1f);
    public ColorRgba ScrollColor { get; set; } = new(0f, 1f, 1f, 1f);
    public ColorRgba MagnetColor { get; set; } = new(1f, 0x95 / 255f, 0f, 1f);

    public float RescanInterval { get; set; } = 0.5f;
    public string ToggleKey { get; set; } = "F9";
}
