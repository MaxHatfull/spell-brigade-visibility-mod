using System;
using System.Collections.Generic;

namespace VisibilityMod.Highlights;

/// <summary>
/// One category of things to highlight (enemies, allies, a pickup type, ...).
/// The base class owns target tracking and rescan/apply plumbing; derived
/// classes say how to find their objects and which color/intensity to use.
/// </summary>
public abstract class HighlightSourceBase<TConfig, TTarget>
    where TTarget : class, IHighlightTarget
{
    private readonly HighlightTargetList<TTarget> _targets = new();

    protected HighlightSourceBase(string displayName)
    {
        DisplayName = displayName ?? string.Empty;
    }

    public string DisplayName { get; }
    public int Count => _targets.Count;
    protected IReadOnlyList<TTarget> Targets => _targets.Targets;

    /// <summary>Whether this source should currently have any targets (from config).</summary>
    protected abstract bool IsEnabled(TConfig config);

    /// <summary>Find current objects and call <see cref="AddOrUpdate"/> for each.</summary>
    protected abstract void Discover();

    /// <summary>The color and intensity for this source at the given time.</summary>
    protected abstract void GetHighlight(TConfig config, float time, out ColorRgba color, out float intensity);

    protected TTarget AddOrUpdate(object sourceKey, Func<TTarget> factory, out bool created, out bool rebuilt)
    {
        return _targets.AddOrUpdate(sourceKey, factory, out created, out rebuilt);
    }

    public void Rescan(TConfig config)
    {
        _targets.Prune();

        if (!IsEnabled(config))
        {
            _targets.Clear();
            return;
        }

        Discover();
    }

    public void Apply(TConfig config, float time)
    {
        GetHighlight(config, time, out var color, out float intensity);
        intensity = HighlightMath.ClampIntensity(intensity);

        _targets.Apply(color, intensity);
    }

    public void ClearTargets()
    {
        _targets.Clear();
    }
}
