using VisibilityMod;
using VisibilityMod.Highlights;

namespace VisibilityMod.Tests;

public class HighlightRuntimeTests
{
    private sealed class Harness
    {
        public HighlightSettings Settings { get; } = new();
        public FakeEnvironment Environment { get; } = new();
        public FakeLog Log { get; } = new();
        public FakeSource Source { get; } = new();
        public FakeRenderResources Resources { get; } = new();
        public HighlightRuntime Runtime { get; }

        public Harness(bool enabled = true)
        {
            Runtime = new HighlightRuntime(
                new IHighlightSource[] { Source },
                Resources,
                Log,
                Environment,
                () => Settings,
                enabled);
        }
    }

    [Fact]
    public void Update_RescansOnFirstCallAndAtConfiguredInterval()
    {
        var h = new Harness();
        h.Environment.UnscaledTime = 10f;

        h.Runtime.Update();
        Assert.Equal(1, h.Source.RescanCalls);
        Assert.Equal(0, h.Source.ApplyCalls);
        Assert.Contains("Highlight controller Update loop running.", h.Log.Infos);
        Assert.Same(h.Settings, h.Source.LastRescanSettings);

        h.Environment.UnscaledTime = 10.4f;
        h.Runtime.Update();
        Assert.Equal(1, h.Source.RescanCalls);

        h.Environment.UnscaledTime = 10.5f;
        h.Runtime.Update();
        Assert.Equal(2, h.Source.RescanCalls);
    }

    [Fact]
    public void Update_ClampsRescanIntervalToMinimum()
    {
        var h = new Harness();
        h.Settings.RescanInterval = 0.01f;
        h.Environment.UnscaledTime = 0f;

        h.Runtime.Update();
        Assert.Equal(1, h.Source.RescanCalls);

        h.Environment.UnscaledTime = 0.05f;
        h.Runtime.Update();
        Assert.Equal(1, h.Source.RescanCalls);

        h.Environment.UnscaledTime = 0.1f;
        h.Runtime.Update();
        Assert.Equal(2, h.Source.RescanCalls);
    }

    [Fact]
    public void Update_WhenDisabled_ClearsTargetsWithoutRescanning()
    {
        var h = new Harness(enabled: false);
        h.Environment.UnscaledTime = 10f;

        h.Runtime.Update();

        Assert.Equal(1, h.Source.ClearCalls);
        Assert.Equal(0, h.Source.RescanCalls);
        Assert.Equal(0, h.Source.ApplyCalls);

        h.Runtime.Update();
        Assert.Equal(2, h.Source.ClearCalls);
    }

    [Fact]
    public void ToggleEnabled_DisablesHighlightsAndClearsTargets()
    {
        var h = new Harness();
        h.Environment.UnscaledTime = 10f;

        h.Runtime.ToggleEnabled();
        Assert.False(h.Runtime.Enabled);
        Assert.Contains("Highlights disabled.", h.Log.Infos);
        Assert.True(h.Source.ClearCalls >= 1);

        h.Runtime.Update();
        Assert.Equal(0, h.Source.RescanCalls);
    }

    [Fact]
    public void ToggleEnabled_EnablesHighlights()
    {
        var h = new Harness(enabled: false);
        h.Environment.UnscaledTime = 10f;

        h.Runtime.ToggleEnabled();

        Assert.True(h.Runtime.Enabled);
        Assert.Contains("Highlights enabled.", h.Log.Infos);

        h.Runtime.Update();
        Assert.Equal(1, h.Source.RescanCalls);
    }

    [Fact]
    public void SetEnabled_SameState_DoesNotLogOrClearTargets()
    {
        var h = new Harness();

        h.Runtime.SetEnabled(true);

        Assert.True(h.Runtime.Enabled);
        Assert.Empty(h.Log.Infos);
        Assert.Equal(0, h.Source.ClearCalls);
    }

    [Fact]
    public void DumpDiagnostics_LogsEnabledAdditiveShaderAndSources()
    {
        var h = new Harness();
        h.Source.Count = 2;

        h.Runtime.DumpDiagnostics();

        Assert.Equal(1, h.Source.DumpCalls);
        Assert.Contains("--- Visibility Mod diagnostics ---", h.Log.Infos);
        Assert.Contains("Enabled: True", h.Log.Infos);
        Assert.Contains($"Additive overlay shader: {h.Resources.AdditiveShaderName}", h.Log.Infos);
        Assert.Contains("fakes: 2 tracked", h.Log.Infos);
    }

    [Fact]
    public void OnBeginCameraRendering_AppliesHighlightsOncePerFrame()
    {
        var h = new Harness();
        h.Environment.FrameCount = 5;
        h.Environment.UnscaledTime = 1.25f;

        h.Runtime.OnBeginCameraRendering();
        Assert.Equal(1, h.Source.ApplyCalls);
        Assert.Equal(1.25f, h.Source.LastAppliedTime);
        Assert.Same(h.Settings, h.Source.LastAppliedSettings);

        h.Runtime.OnBeginCameraRendering();
        Assert.Equal(1, h.Source.ApplyCalls);

        h.Environment.FrameCount = 6;
        h.Runtime.OnBeginCameraRendering();
        Assert.Equal(2, h.Source.ApplyCalls);

        Assert.Single(h.Log.Infos,
            message => message == "Applying highlights just before camera rendering (SRP callback active).");
    }

    [Fact]
    public void OnBeginCameraRendering_WhenDisabled_DoesNotApplyHighlights()
    {
        var h = new Harness(enabled: false);
        h.Environment.FrameCount = 5;

        h.Runtime.OnBeginCameraRendering();

        Assert.Equal(0, h.Source.ApplyCalls);
    }

    [Fact]
    public void LateUpdate_FallbackAppliesWhenNoCameraCallback()
    {
        var h = new Harness();
        h.Environment.FrameCount = 5;
        h.Environment.UnscaledTime = 1f;

        h.Runtime.LateUpdate();
        Assert.Equal(1, h.Source.ApplyCalls);

        h.Runtime.LateUpdate();
        Assert.Equal(1, h.Source.ApplyCalls);

        h.Environment.FrameCount = 6;
        h.Runtime.LateUpdate();
        Assert.Equal(2, h.Source.ApplyCalls);
    }

    [Fact]
    public void LateUpdate_DoesNotDoubleApplyAfterCameraCallback()
    {
        var h = new Harness();
        h.Environment.FrameCount = 5;
        h.Runtime.OnBeginCameraRendering();

        h.Runtime.LateUpdate();

        Assert.Equal(1, h.Source.ApplyCalls);
    }

    [Fact]
    public void Update_LogsTrackingCountsOnlyWhenTotalChanges()
    {
        var h = new Harness();
        h.Settings.RescanInterval = 0.1f;
        h.Environment.UnscaledTime = 0f;
        h.Source.Count = 0;

        h.Runtime.Update();
        h.Environment.UnscaledTime = 0.1f;
        h.Runtime.Update();
        h.Source.Count = 2;
        h.Environment.UnscaledTime = 0.2f;
        h.Runtime.Update();

        Assert.Single(h.Log.Infos, message => message == "Tracking 0 objects (0 fakes).");
        Assert.Single(h.Log.Infos, message => message == "Tracking 2 objects (2 fakes).");
    }

    [Fact]
    public void ApplyExceptions_AreLoggedAndThrottledAfterFive()
    {
        var h = new Harness();
        h.Source.ThrowOnApply = new InvalidOperationException("boom");
        h.Environment.FrameCount = 0;

        for (int i = 0; i < 7; i++)
        {
            h.Environment.FrameCount++;
            h.Runtime.OnBeginCameraRendering();
        }

        Assert.Equal(7, h.Source.ApplyCalls);
        Assert.Equal(5, h.Log.Errors.Count(message => message.StartsWith("Highlight controller error:")));
        Assert.Single(h.Log.Errors, message => message == "Further highlight errors will be suppressed.");
    }

    [Fact]
    public void Shutdown_ClearsAllTargets()
    {
        var h = new Harness();

        h.Runtime.Shutdown();

        Assert.Equal(1, h.Source.ClearCalls);
    }
}
