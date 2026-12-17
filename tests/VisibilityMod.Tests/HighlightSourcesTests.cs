using VisibilityMod;
using VisibilityMod.Highlights;
using VisibilityMod.Highlights.Sources;

namespace VisibilityMod.Tests;

public class HighlightSourcesTests
{
    private static readonly ColorRgba Red = new(1f, 0f, 0f, 1f);

    private static FakeRenderer CreateEmissionRenderer()
    {
        var material = new FakeMaterial()
            .AddProperty("_EmissionColor", HighlightShaderPropertyType.Color)
            .AddProperty(HighlightMaterialHelper.ColorProperty);
        return new FakeRenderer { Material = material };
    }

    private static FakeCandidate CreateCandidate()
    {
        var candidate = new FakeCandidate();
        candidate.MeshRenderers.Add(CreateEmissionRenderer());
        return candidate;
    }

    private static IHighlightSource CreateSource(
        HighlightKind kind,
        IHighlightCandidateFinder finder,
        IHighlightLog log,
        IHighlightRenderResources resources)
    {
        return kind switch
        {
            HighlightKind.Enemy => new EnemyHighlightSource(finder, log, resources),
            HighlightKind.Ally => new AllyHighlightSource(finder, log, resources),
            HighlightKind.HealthPotion => new HealthPotionHighlightSource(finder, log, resources),
            HighlightKind.Scroll => new ScrollHighlightSource(finder, log, resources),
            HighlightKind.Magnet => new MagnetHighlightSource(finder, log, resources),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
    }

    private static HighlightSettings CreateSettings()
    {
        return new HighlightSettings
        {
            HighlightEnemies = true,
            HighlightAllies = true,
            HighlightLocalPlayer = true,
            HighlightHealthPotions = true,
            HighlightScrolls = true,
            HighlightMagnets = true,
            EnemyColor = Red,
            AllyColor = Red,
            HealthPotionColor = Red,
            ScrollColor = Red,
            MagnetColor = Red,
            Intensity = 2f,
            HealthPotionIntensity = 2f,
            ScrollIntensity = 2f,
            MagnetIntensity = 2f,
            RainbowHealthPotions = false,
            RainbowScrolls = false,
            RainbowMagnets = false,
            RainbowCycleDuration = 1f,
        };
    }

    private static void Disable(HighlightSettings settings, HighlightKind kind)
    {
        switch (kind)
        {
            case HighlightKind.Enemy:
                settings.HighlightEnemies = false;
                break;
            case HighlightKind.Ally:
                settings.HighlightAllies = false;
                break;
            case HighlightKind.HealthPotion:
                settings.HighlightHealthPotions = false;
                break;
            case HighlightKind.Scroll:
                settings.HighlightScrolls = false;
                break;
            case HighlightKind.Magnet:
                settings.HighlightMagnets = false;
                break;
        }
    }

    private static void EnableRainbow(HighlightSettings settings, HighlightKind kind)
    {
        switch (kind)
        {
            case HighlightKind.HealthPotion:
                settings.RainbowHealthPotions = true;
                break;
            case HighlightKind.Scroll:
                settings.RainbowScrolls = true;
                break;
            case HighlightKind.Magnet:
                settings.RainbowMagnets = true;
                break;
        }
    }

    [Theory]
    [InlineData(HighlightKind.Enemy)]
    [InlineData(HighlightKind.Ally)]
    [InlineData(HighlightKind.HealthPotion)]
    [InlineData(HighlightKind.Scroll)]
    [InlineData(HighlightKind.Magnet)]
    public void Source_DiscoversTargets_AppliesConfiguredColorAndIntensity_AndClearsWhenDisabled(HighlightKind kind)
    {
        var candidate = CreateCandidate();
        var finder = new FakeFinder();
        finder.Candidates.Add(candidate);
        var settings = CreateSettings();
        var source = CreateSource(kind, finder, new FakeLog(), new FakeRenderResources());
        var renderer = (FakeRenderer)candidate.MeshRenderers[0];

        source.Rescan(settings);
        Assert.Equal(1, source.Count);
        Assert.Equal(1, finder.FindCalls);
        Assert.Same(settings, finder.LastSettings);

        source.Apply(settings, time: 0.5f);
        Assert.Equal(new ColorRgba(2f, 0f, 0f, 1f), renderer.CurrentBlock.Colors["_EmissionColor"]);

        Disable(settings, kind);
        source.Rescan(settings);
        Assert.Equal(0, source.Count);
        Assert.Equal(1, finder.FindCalls);
    }

    [Theory]
    [InlineData(HighlightKind.HealthPotion)]
    [InlineData(HighlightKind.Scroll)]
    [InlineData(HighlightKind.Magnet)]
    public void RainbowPickupSource_RotatesHueUsingConfiguredCycleDuration(HighlightKind kind)
    {
        var candidate = CreateCandidate();
        var finder = new FakeFinder();
        finder.Candidates.Add(candidate);
        var source = CreateSource(kind, finder, new FakeLog(), new FakeRenderResources());
        var renderer = (FakeRenderer)candidate.MeshRenderers[0];
        var settings = CreateSettings();
        settings.Intensity = 1f;
        settings.HealthPotionIntensity = 1f;
        settings.ScrollIntensity = 1f;
        settings.MagnetIntensity = 1f;
        EnableRainbow(settings, kind);

        source.Rescan(settings);

        source.Apply(settings, time: 0.5f);
        var halfCycle = renderer.CurrentBlock.Colors["_EmissionColor"];
        Assert.Equal(0f, halfCycle.R, 5);
        Assert.Equal(1f, halfCycle.G, 5);
        Assert.Equal(1f, halfCycle.B, 5);
        Assert.Equal(1f, halfCycle.A, 5);

        settings.RainbowCycleDuration = 2f;
        source.Apply(settings, time: 0.5f);
        var quarterCycle = renderer.CurrentBlock.Colors["_EmissionColor"];
        Assert.Equal(0.5f, quarterCycle.R, 5);
        Assert.Equal(1f, quarterCycle.G, 5);
        Assert.Equal(0f, quarterCycle.B, 5);
        Assert.Equal(1f, quarterCycle.A, 5);
    }

    [Fact]
    public void AllySource_GivesFinderAccessToHighlightLocalPlayerSetting()
    {
        var finder = new FakeFinder();
        var source = new AllyHighlightSource(finder, new FakeLog(), new FakeRenderResources());
        var settings = CreateSettings();

        settings.HighlightLocalPlayer = false;
        source.Rescan(settings);
        Assert.False(finder.LastSettings.HighlightLocalPlayer);

        settings.HighlightLocalPlayer = true;
        source.Rescan(settings);
        Assert.True(finder.LastSettings.HighlightLocalPlayer);
        Assert.Equal(2, finder.FindCalls);
    }

    [Fact]
    public void DisabledSource_DoesNotCallFinder()
    {
        var finder = new FakeFinder();
        finder.Candidates.Add(CreateCandidate());
        var source = new EnemyHighlightSource(finder, new FakeLog(), new FakeRenderResources());
        var settings = CreateSettings();
        settings.HighlightEnemies = false;

        source.Rescan(settings);

        Assert.Equal(0, source.Count);
        Assert.Equal(0, finder.FindCalls);
    }

    [Fact]
    public void Source_LogsWarningWhenTargetHasNoRenderersYet()
    {
        var finder = new FakeFinder();
        finder.Candidates.Add(new FakeCandidate { SourceName = "Spawner", VisualRootName = "Visuals" });
        var log = new FakeLog();
        var source = new EnemyHighlightSource(finder, log, new FakeRenderResources());

        source.Rescan(CreateSettings());

        Assert.Equal(1, source.Count);
        Assert.Contains(
            "No highlightable renderers yet for 'Spawner' under 'Visuals'.",
            Assert.Single(log.Warnings));
    }
}
