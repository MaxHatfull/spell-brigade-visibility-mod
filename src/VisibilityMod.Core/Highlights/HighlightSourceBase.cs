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
    private readonly List<TTarget> _targets = new();

    protected HighlightSourceBase(HighlightKind kind, string displayName, IHighlightLog log)
    {
        Kind = kind;
        DisplayName = displayName ?? string.Empty;
        Log = log;
    }

    public HighlightKind Kind { get; }
    public string DisplayName { get; }
    public IHighlightLog Log { get; }
    public int Count => _targets.Count;
    protected IReadOnlyList<TTarget> Targets => _targets;

    /// <summary>Whether this source should currently have any targets (from config).</summary>
    protected abstract bool IsEnabled(TConfig config);

    /// <summary>Find current objects and call <see cref="AddOrUpdate"/> for each.</summary>
    protected abstract void Discover(TConfig config);

    /// <summary>The color and intensity for this source at the given time.</summary>
    protected abstract void GetHighlight(TConfig config, float time, out ColorRgba color, out float intensity);

    protected TTarget AddOrUpdate(object sourceKey, Func<TTarget> factory, out bool created, out bool rebuilt)
    {
        created = false;
        rebuilt = false;

        var existing = Find(sourceKey);
        if (existing != null)
        {
            if (existing.RendererCount == 0)
            {
                existing.Rebuild();
                rebuilt = true;
            }

            return existing;
        }

        var target = factory();
        if (target == null)
            return null;

        _targets.Add(target);
        created = true;
        return target;
    }

    private TTarget Find(object sourceKey)
    {
        foreach (var target in _targets)
        {
            if (Equals(target.SourceKey, sourceKey))
                return target;
        }

        return null;
    }

    private void Prune()
    {
        for (int i = _targets.Count - 1; i >= 0; i--)
        {
            if (_targets[i].IsAlive)
                continue;

            _targets[i].Clear();
            _targets.RemoveAt(i);
        }
    }

    private void ApplyToTargets(ColorRgba color, float intensity)
    {
        foreach (var target in _targets)
            target.Apply(color, intensity);
    }

    public void Rescan(TConfig config)
    {
        Prune();

        if (!IsEnabled(config))
        {
            ClearTargets();
            return;
        }

        Discover(config);
    }

    public void Apply(TConfig config, float time)
    {
        GetHighlight(config, time, out var color, out float intensity);
        intensity = HighlightMath.ClampIntensity(intensity);

        ApplyToTargets(color, intensity);
    }

    public void ClearTargets()
    {
        foreach (var target in _targets)
            target.Clear();
        _targets.Clear();
    }

    public void DumpDiagnostics(int maxTargets = 8)
    {
        int shown = 0;
        foreach (var target in Targets)
        {
            if (shown++ >= maxTargets)
            {
                Log.Info($"... and {Count - shown + 1} more {DisplayName}");
                break;
            }

            Log.Info(target.IsAlive ? target.Describe() : $"<dead {Kind} target>");
        }
    }
}
