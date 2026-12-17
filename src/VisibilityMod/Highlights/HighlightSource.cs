using UnityEngine;

namespace VisibilityMod.Highlights;

/// <summary>
/// Unity-facing half of a highlight source: converts between Unity colors and
/// the testable core helpers, creates <see cref="HighlightTarget"/> instances
/// and logs target diagnostics.
/// </summary>
internal abstract class HighlightSource : HighlightSourceBase<ModConfig, HighlightTarget>
{
    protected HighlightSource(HighlightKind kind, string displayName) : base(displayName)
    {
        Kind = kind;
    }

    public HighlightKind Kind { get; }

    protected sealed override void GetHighlight(ModConfig config, float time, out ColorRgba color, out float intensity)
    {
        GetHighlightColor(config, time, out Color unityColor, out intensity);
        color = new ColorRgba(unityColor.r, unityColor.g, unityColor.b, unityColor.a);
    }

    /// <summary>The Unity color and intensity for this source at the given time.</summary>
    protected abstract void GetHighlightColor(ModConfig config, float time, out Color color, out float intensity);

    /// <summary>Rotates <paramref name="baseColor"/>'s hue over time, keeping its saturation/brightness.</summary>
    protected static Color ApplyRainbow(Color baseColor, ModConfig config, float time)
    {
        var result = HighlightMath.ApplyRainbow(
            new ColorRgba(baseColor.r, baseColor.g, baseColor.b, baseColor.a),
            time,
            config.RainbowCycleDuration.Value);
        return new Color(result.R, result.G, result.B, result.A);
    }

    protected void AddTarget(Component source, Transform visualRoot)
    {
        if (source == null || visualRoot == null)
            return;

        var target = AddOrUpdate(
            source,
            () => new HighlightTarget(source, visualRoot, Kind),
            out bool created,
            out bool rebuilt);
        if (target == null)
            return;

        if (created)
        {
            if (target.RendererCount > 0)
                Plugin.Log.LogInfo(target.Describe());
            else
                Plugin.Log.LogWarning($"No highlightable renderers yet for '{source.name}' under '{visualRoot.name}'.");
        }
        else if (rebuilt && target.RendererCount > 0)
        {
            // Visuals can be instantiated after the object itself; keep retrying
            // until we actually found renderers to highlight.
            Plugin.Log.LogInfo(target.Describe());
        }
    }

    public void DumpDiagnostics(int maxTargets = 8)
    {
        int shown = 0;
        foreach (var target in Targets)
        {
            if (shown++ >= maxTargets)
            {
                Plugin.Log.LogInfo($"... and {Count - shown + 1} more {DisplayName}");
                break;
            }

            Plugin.Log.LogInfo(target.IsAlive ? target.Describe() : $"<dead {Kind} target>");
        }
    }
}
