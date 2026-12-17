using VisibilityMod;
using VisibilityMod.Highlights;

namespace VisibilityMod.Tests;

public class HighlightSourceLifecycleTests
{
    private sealed class TestConfig
    {
        public bool Enabled { get; set; } = true;
        public ColorRgba Color { get; set; } = new(0.1f, 0.2f, 0.3f, 0.4f);
        public float Intensity { get; set; } = 1f;
    }

    private sealed class FakeTarget : IHighlightTarget
    {
        public object SourceKey { get; set; } = new object();
        public bool IsAlive { get; set; } = true;
        public int RendererCount { get; set; }
        public int RebuiltRendererCount { get; set; }
        public int RebuildCount { get; private set; }
        public int ClearCount { get; private set; }
        public string DescribeText { get; set; } = "fake";
        public List<(ColorRgba Color, float Intensity)> Applied { get; } = new();

        public void Rebuild()
        {
            RebuildCount++;
            RendererCount = RebuiltRendererCount;
        }

        public void Apply(ColorRgba color, float intensity) => Applied.Add((color, intensity));

        public void Clear() => ClearCount++;

        public string Describe() => DescribeText;
    }

    private sealed class NullLog : IHighlightLog
    {
        public void Info(string message) { }
        public void Warning(string message) { }
        public void Error(string message) { }
    }

    private sealed class FakeSource : HighlightSourceBase<TestConfig, FakeTarget>
    {
        public FakeSource(IHighlightLog? log = null) : base(HighlightKind.Enemy, "fakes", log ?? new NullLog())
        {
        }

        public Action? DiscoverAction { get; set; }
        public int DiscoverCalls { get; private set; }

        protected override bool IsEnabled(TestConfig config) => config.Enabled;

        protected override void Discover(TestConfig config)
        {
            DiscoverCalls++;
            DiscoverAction?.Invoke();
        }

        protected override void GetHighlight(TestConfig config, float time, out ColorRgba color, out float intensity)
        {
            color = config.Color;
            intensity = config.Intensity;
        }

        public FakeTarget Add(object key, Func<FakeTarget> factory, out bool created, out bool rebuilt)
        {
            return AddOrUpdate(key, factory, out created, out rebuilt);
        }
    }

    [Fact]
    public void Rescan_WhenEnabled_AddsDiscoveredTargets()
    {
        var config = new TestConfig();
        var source = new FakeSource();
        source.DiscoverAction = () =>
        {
            source.Add("a", () => new FakeTarget { SourceKey = "a", RendererCount = 1 }, out _, out _);
            source.Add("b", () => new FakeTarget { SourceKey = "b", RendererCount = 1 }, out _, out _);
        };

        source.Rescan(config);

        Assert.Equal(1, source.DiscoverCalls);
        Assert.Equal(2, source.Count);
    }

    [Fact]
    public void Rescan_WhenDisabled_ClearsExistingTargetsAndSkipsDiscovery()
    {
        var config = new TestConfig();
        var target = new FakeTarget { SourceKey = "a", RendererCount = 1 };
        var source = new FakeSource();
        source.DiscoverAction = () =>
            source.Add("a", () => target, out _, out _);
        source.Rescan(config);

        config.Enabled = false;
        source.DiscoverAction = () => throw new InvalidOperationException("Discover should not run");
        source.Rescan(config);

        Assert.Equal(0, source.Count);
        Assert.Equal(1, target.ClearCount);
        Assert.Equal(1, source.DiscoverCalls);
    }

    [Fact]
    public void Rescan_PrunesDeadTargetsBeforeDiscovery()
    {
        var config = new TestConfig();
        var alive = new FakeTarget { SourceKey = "alive", RendererCount = 1 };
        var dead = new FakeTarget { SourceKey = "dead", RendererCount = 1 };
        var source = new FakeSource();
        source.DiscoverAction = () =>
        {
            source.Add("alive", () => alive, out _, out _);
            source.Add("dead", () => dead, out _, out _);
        };
        source.Rescan(config);

        dead.IsAlive = false;
        source.DiscoverAction = () => { };
        source.Rescan(config);

        Assert.Equal(1, source.Count);
        Assert.Equal(1, dead.ClearCount);
        Assert.Equal(0, alive.ClearCount);
    }

    [Fact]
    public void Discover_DuplicateSourceWithRenderers_ReturnsExistingWithoutRebuild()
    {
        var config = new TestConfig();
        var first = new FakeTarget { SourceKey = "a", RendererCount = 2 };
        var source = new FakeSource();
        source.DiscoverAction = () =>
            source.Add("a", () => first, out _, out _);
        source.Rescan(config);

        bool created = true;
        bool rebuilt = true;
        FakeTarget? second = null;
        bool factoryCalled = false;
        source.DiscoverAction = () =>
            second = source.Add("a", () =>
            {
                factoryCalled = true;
                return new FakeTarget { SourceKey = "a", RendererCount = 2 };
            }, out created, out rebuilt);
        source.Rescan(config);

        Assert.Same(first, second);
        Assert.False(created);
        Assert.False(rebuilt);
        Assert.False(factoryCalled);
        Assert.Equal(0, first.RebuildCount);
        Assert.Equal(1, source.Count);
    }

    [Fact]
    public void Discover_DuplicateSourceWithNoRenderers_RebuildsExistingTarget()
    {
        var config = new TestConfig();
        var first = new FakeTarget
        {
            SourceKey = "a",
            RendererCount = 0,
            RebuiltRendererCount = 3,
        };
        var source = new FakeSource();
        source.DiscoverAction = () =>
            source.Add("a", () => first, out _, out _);
        source.Rescan(config);

        bool created = true;
        bool rebuilt = false;
        FakeTarget? second = null;
        source.DiscoverAction = () =>
            second = source.Add("a", () => new FakeTarget(), out created, out rebuilt);
        source.Rescan(config);

        Assert.Same(first, second);
        Assert.False(created);
        Assert.True(rebuilt);
        Assert.Equal(1, first.RebuildCount);
        Assert.Equal(3, first.RendererCount);
        Assert.Equal(1, source.Count);
    }

    [Fact]
    public void Add_NullFactoryResult_IsIgnored()
    {
        var source = new FakeSource();

        var target = source.Add("a", () => null!, out bool created, out bool rebuilt);

        Assert.Null(target);
        Assert.False(created);
        Assert.False(rebuilt);
        Assert.Equal(0, source.Count);
    }

    [Fact]
    public void Apply_PassesColorAndClampsNegativeIntensityToZero()
    {
        var config = new TestConfig
        {
            Color = new ColorRgba(0.25f, 0.5f, 0.75f, 0.4f),
            Intensity = -3f,
        };
        var target = new FakeTarget { SourceKey = "a", RendererCount = 1 };
        var source = new FakeSource();
        source.DiscoverAction = () =>
            source.Add("a", () => target, out _, out _);
        source.Rescan(config);

        source.Apply(config, time: 12.5f);

        var applied = Assert.Single(target.Applied);
        Assert.Equal(config.Color, applied.Color);
        Assert.Equal(0f, applied.Intensity, 5);
    }

    [Fact]
    public void Apply_PassesPositiveIntensityToEveryTarget()
    {
        var config = new TestConfig
        {
            Color = new ColorRgba(0.2f, 0.4f, 0.6f, 0.8f),
            Intensity = 2.5f,
        };
        var first = new FakeTarget { SourceKey = "a", RendererCount = 1 };
        var second = new FakeTarget { SourceKey = "b", RendererCount = 1 };
        var source = new FakeSource();
        source.DiscoverAction = () =>
        {
            source.Add("a", () => first, out _, out _);
            source.Add("b", () => second, out _, out _);
        };
        source.Rescan(config);

        source.Apply(config, time: 0f);

        Assert.Equal((config.Color, 2.5f), Assert.Single(first.Applied));
        Assert.Equal((config.Color, 2.5f), Assert.Single(second.Applied));
    }

    [Fact]
    public void ClearTargets_ClearsEveryTargetAndEmptiesTheSource()
    {
        var config = new TestConfig();
        var first = new FakeTarget { SourceKey = "a", RendererCount = 1 };
        var second = new FakeTarget { SourceKey = "b", RendererCount = 1 };
        var source = new FakeSource();
        source.DiscoverAction = () =>
        {
            source.Add("a", () => first, out _, out _);
            source.Add("b", () => second, out _, out _);
        };
        source.Rescan(config);

        source.ClearTargets();

        Assert.Equal(0, source.Count);
        Assert.Equal(1, first.ClearCount);
        Assert.Equal(1, second.ClearCount);
    }

    [Fact]
    public void Rescan_AfterDeadTargetPruned_SameKeyCreatesNewTarget()
    {
        var config = new TestConfig();
        var first = new FakeTarget { SourceKey = "a", RendererCount = 1 };
        var source = new FakeSource();
        source.DiscoverAction = () => source.Add("a", () => first, out _, out _);
        source.Rescan(config);

        first.IsAlive = false;
        var replacement = new FakeTarget { SourceKey = "a", RendererCount = 1 };
        bool created = false;
        FakeTarget? result = null;
        source.DiscoverAction = () => result = source.Add("a", () => replacement, out created, out _);
        source.Rescan(config);

        Assert.Same(replacement, result);
        Assert.True(created);
        Assert.Equal(1, first.ClearCount);
        Assert.Equal(1, source.Count);
    }

    [Fact]
    public void DumpDiagnostics_ListsLiveTargetsAndTruncatesBeyondMax()
    {
        var config = new TestConfig();
        var log = new FakeLog();
        var source = new FakeSource(log);
        source.DiscoverAction = () =>
        {
            source.Add("a", () => new FakeTarget { SourceKey = "a", DescribeText = "target-a" }, out _, out _);
            source.Add("b", () => new FakeTarget { SourceKey = "b", DescribeText = "target-b" }, out _, out _);
            source.Add("c", () => new FakeTarget { SourceKey = "c", DescribeText = "target-c" }, out _, out _);
        };
        source.Rescan(config);

        source.DumpDiagnostics(maxTargets: 2);

        Assert.Equal(new[] { "target-a", "target-b", "... and 1 more fakes" }, log.Infos);
    }

    [Fact]
    public void DumpDiagnostics_DeadTarget_LogsDeadMarker()
    {
        var config = new TestConfig();
        var log = new FakeLog();
        var source = new FakeSource(log);
        var dead = new FakeTarget { SourceKey = "dead", DescribeText = "should-not-appear" };
        source.DiscoverAction = () => source.Add("dead", () => dead, out _, out _);
        source.Rescan(config);

        dead.IsAlive = false;
        source.DumpDiagnostics();

        Assert.Equal(new[] { "<dead Enemy target>" }, log.Infos);
    }
}
