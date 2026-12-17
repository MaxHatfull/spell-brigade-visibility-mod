namespace VisibilityMod.Highlights.Sources;

/// <summary>Enemies, discovered from the game's own enemies list.</summary>
public sealed class EnemyHighlightSource : HighlightSource
{
    private readonly IHighlightCandidateFinder _finder;

    public EnemyHighlightSource(IHighlightCandidateFinder finder, IHighlightLog log, IHighlightRenderResources resources)
        : base(HighlightKind.Enemy, "enemies", log, resources)
    {
        _finder = finder;
    }

    protected override bool IsEnabled(HighlightSettings config) => config.HighlightEnemies;

    protected override void Discover(HighlightSettings config)
    {
        AddTargets(_finder.Find(config));
    }

    protected override void GetHighlight(HighlightSettings config, float time, out ColorRgba color, out float intensity)
    {
        color = config.EnemyColor;
        intensity = config.Intensity;
    }
}

/// <summary>Allied wizards (including your own, unless configured otherwise).</summary>
public sealed class AllyHighlightSource : HighlightSource
{
    private readonly IHighlightCandidateFinder _finder;

    public AllyHighlightSource(IHighlightCandidateFinder finder, IHighlightLog log, IHighlightRenderResources resources)
        : base(HighlightKind.Ally, "allies", log, resources)
    {
        _finder = finder;
    }

    protected override bool IsEnabled(HighlightSettings config) => config.HighlightAllies;

    protected override void Discover(HighlightSettings config)
    {
        AddTargets(_finder.Find(config));
    }

    protected override void GetHighlight(HighlightSettings config, float time, out ColorRgba color, out float intensity)
    {
        color = config.AllyColor;
        intensity = config.Intensity;
    }
}
