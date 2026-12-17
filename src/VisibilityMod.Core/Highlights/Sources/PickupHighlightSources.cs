namespace VisibilityMod.Highlights.Sources;

/// <summary>Health potions: only the bottle + fluid, not the ground circle/respawn effects.</summary>
public sealed class HealthPotionHighlightSource : HighlightSource
{
    private readonly IHighlightCandidateFinder _finder;

    public HealthPotionHighlightSource(IHighlightCandidateFinder finder, IHighlightLog log, IHighlightRenderResources resources)
        : base(HighlightKind.HealthPotion, "health potions", log, resources)
    {
        _finder = finder;
    }

    protected override bool IsEnabled(HighlightSettings config) => config.HighlightHealthPotions;

    protected override void Discover(HighlightSettings config)
    {
        AddTargets(_finder.Find(config));
    }

    protected override void GetHighlight(HighlightSettings config, float time, out ColorRgba color, out float intensity)
    {
        color = config.HealthPotionColor;
        if (config.RainbowHealthPotions)
            color = HighlightMath.ApplyRainbow(color, time, config.RainbowCycleDuration);
        intensity = config.HealthPotionIntensity;
    }
}

/// <summary>Scrolls / artifact chests, plus standalone scroll pickups.</summary>
public sealed class ScrollHighlightSource : HighlightSource
{
    private readonly IHighlightCandidateFinder _finder;

    public ScrollHighlightSource(IHighlightCandidateFinder finder, IHighlightLog log, IHighlightRenderResources resources)
        : base(HighlightKind.Scroll, "scrolls", log, resources)
    {
        _finder = finder;
    }

    protected override bool IsEnabled(HighlightSettings config) => config.HighlightScrolls;

    protected override void Discover(HighlightSettings config)
    {
        AddTargets(_finder.Find(config));
    }

    protected override void GetHighlight(HighlightSettings config, float time, out ColorRgba color, out float intensity)
    {
        color = config.ScrollColor;
        if (config.RainbowScrolls)
            color = HighlightMath.ApplyRainbow(color, time, config.RainbowCycleDuration);
        intensity = config.ScrollIntensity;
    }
}

/// <summary>Magnet pickups: the Magnet_ROOT model (core + rim).</summary>
public sealed class MagnetHighlightSource : HighlightSource
{
    private readonly IHighlightCandidateFinder _finder;

    public MagnetHighlightSource(IHighlightCandidateFinder finder, IHighlightLog log, IHighlightRenderResources resources)
        : base(HighlightKind.Magnet, "magnets", log, resources)
    {
        _finder = finder;
    }

    protected override bool IsEnabled(HighlightSettings config) => config.HighlightMagnets;

    protected override void Discover(HighlightSettings config)
    {
        AddTargets(_finder.Find(config));
    }

    protected override void GetHighlight(HighlightSettings config, float time, out ColorRgba color, out float intensity)
    {
        color = config.MagnetColor;
        if (config.RainbowMagnets)
            color = HighlightMath.ApplyRainbow(color, time, config.RainbowCycleDuration);
        intensity = config.MagnetIntensity;
    }
}
