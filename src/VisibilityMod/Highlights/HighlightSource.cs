using System.Collections.Generic;
using UnityEngine;

namespace VisibilityMod.Highlights;

/// <summary>
/// One category of things to highlight (enemies, allies, a pickup type, ...).
/// The base class owns target tracking, rescan/apply plumbing and the rainbow hue rotation;
/// derived classes only say how to find their objects and which color/intensity to use.
/// </summary>
internal abstract class HighlightSource
{
    private readonly List<HighlightTarget> _targets = new();

    protected HighlightSource(HighlightKind kind, string displayName)
    {
        Kind = kind;
        DisplayName = displayName;
    }

    public HighlightKind Kind { get; }
    public string DisplayName { get; }
    public int Count => _targets.Count;

    /// <summary>Whether this source should currently have any targets (from config).</summary>
    protected abstract bool IsEnabled(ModConfig config);

    /// <summary>Find current objects and call <see cref="AddTarget"/> for each.</summary>
    protected abstract void Discover();

    /// <summary>The configured (pre-rainbow) color and intensity for this source.</summary>
    protected abstract void GetBaseHighlight(ModConfig config, out Color color, out float intensity);

    public void Rescan(ModConfig config)
    {
        PruneDeadTargets();

        if (!IsEnabled(config))
        {
            ClearTargets();
            return;
        }

        Discover();
    }

    public void Apply(ModConfig config, float rainbowHue)
    {
        GetBaseHighlight(config, out var color, out float intensity);
        intensity = Mathf.Max(0f, intensity);

        if (config.IsRainbowEnabled(Kind))
        {
            // Rotate the hue but keep the configured saturation/brightness.
            Color.RGBToHSV(color, out _, out float saturation, out float value);
            color = Color.HSVToRGB(rainbowHue, saturation, value);
        }

        foreach (var target in _targets)
            target.Apply(color, intensity);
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
        foreach (var target in _targets)
        {
            if (shown++ >= maxTargets)
            {
                Plugin.Log.LogInfo($"... and {_targets.Count - shown + 1} more {DisplayName}");
                break;
            }

            Plugin.Log.LogInfo(target.IsAlive ? target.Describe() : $"<dead {Kind} target>");
        }
    }

    protected void AddTarget(Component source, Transform visualRoot)
    {
        if (source == null || visualRoot == null)
            return;

        foreach (var target in _targets)
        {
            if (target.Source == source)
            {
                // Visuals can be instantiated after the object itself; keep retrying
                // until we actually found renderers to highlight.
                if (target.RendererCount == 0)
                {
                    target.Rebuild();
                    if (target.RendererCount > 0)
                        Plugin.Log.LogInfo(target.Describe());
                }
                return;
            }
        }

        var created = new HighlightTarget(source, visualRoot, Kind);
        _targets.Add(created);
        if (created.RendererCount > 0)
            Plugin.Log.LogInfo(created.Describe());
        else
            Plugin.Log.LogWarning($"No highlightable renderers yet for '{source.name}' under '{visualRoot.name}'.");
    }

    private void PruneDeadTargets()
    {
        for (int i = _targets.Count - 1; i >= 0; i--)
        {
            if (_targets[i].IsAlive)
                continue;

            _targets[i].Clear();
            _targets.RemoveAt(i);
        }
    }
}
