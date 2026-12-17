using UnityEngine;

namespace VisibilityMod.Lines.Sources;

/// <summary>
/// Edge-of-screen objective markers. The game creates a ScreenPointer for the main
/// objective, for objective components (pushable balls, destructible statues, ...),
/// and separate hint pointers when a component needs attention (e.g. out of its zone);
/// those pointer start/stop callbacks drive this source.
/// </summary>
internal sealed class ObjectiveLineSource : LineSource
{
    public ObjectiveLineSource() : base("objective lines")
    {
    }

    public override bool IsEnabled(ModConfig config) => config.ObjectiveLinesEnabled.Value;

    public override LineStyle GetStyle(ModConfig config)
    {
        return new LineStyle
        {
            Color = config.GetObjectiveLineColor(),
            Intensity = config.ObjectiveLineIntensity.Value,
            Width = config.ObjectiveLineWidth.Value,
            SeeThroughWalls = config.ObjectiveLineSeeThrough.Value,
            OriginHeightOffset = 1.1f,
            TargetHeightOffset = 0.6f,
        };
    }

    public void NotifyPointerStarted(Transform target)
    {
        if (target == null || FindByTransform(target) != null)
            return;

        AddTarget(target);
        if (Plugin.Config.Enabled.Value && Plugin.Config.ObjectiveLinesEnabled.Value)
            Plugin.Log.LogInfo($"Objective line to '{target.name}'.");
    }

    public void NotifyPointerStopped(Transform target)
    {
        if (target != null)
            RemoveTarget(target);
    }
}
