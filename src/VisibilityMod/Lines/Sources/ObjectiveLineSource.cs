using UnityEngine;

namespace VisibilityMod.Lines.Sources;

/// <summary>
/// Objective marker lines. The game creates a ScreenPointer for the main objective, for
/// objective components (pushable balls, destructible statues, ...), and separate hint
/// pointers when a component needs attention (e.g. out of its zone); those pointer
/// start/stop callbacks drive target tracking.
///
/// A line is only drawn while the game's ScreenPointer for that target is actually showing
/// its icon (at the screen edge or above the target). The pointer component stays alive
/// while its icon can be hidden (on/off-screen behaviour, delayed showing, etc.), so
/// tracking the pointer alone would reveal targets the game is not currently marking.
/// </summary>
internal sealed class ObjectiveLineSource : LineSource
{
    private ScreenPointerManager _manager;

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

    public void NotifyPointerStarted(ScreenPointerManager manager, Transform target)
    {
        if (manager != null)
            _manager = manager;

        if (target == null || FindByTransform(target) != null)
            return;

        AddTarget(target);
        if (Plugin.Config.Enabled.Value && Plugin.Config.ObjectiveLinesEnabled.Value)
            Plugin.Log.LogInfo($"Objective pointer tracked: '{target.name}'.");
    }

    public void NotifyPointerStopped(Transform target)
    {
        if (target != null)
            RemoveTarget(target);
    }

    private ScreenPointerManager GetManager()
    {
        if (_manager == null)
            _manager = ScreenPointerManager.Instance;
        return _manager;
    }

    private ScreenPointer ResolvePointer(LineTarget line)
    {
        var target = line.Target;
        if (target == null)
            return null;

        var manager = GetManager();
        if (manager != null)
        {
            var pointers = manager.activePointers;
            if (pointers != null && pointers.TryGetValue(target, out var active) && active != null)
            {
                if (!ReferenceEquals(line.Owner, active))
                    line.Owner = active;
                return active;
            }
        }

        // Fall back to a cached component or a scene lookup in case the dictionary lookup
        // did not match (e.g. a wrapper identity mismatch).
        if (line.Owner is ScreenPointer cached && cached != null &&
            cached.gameObject != null && cached.gameObject.activeInHierarchy && cached.target == target)
            return cached;

        foreach (var pointer in UnityEngine.Object.FindObjectsOfType<ScreenPointer>())
        {
            if (pointer == null || pointer.target != target)
                continue;

            line.Owner = pointer;
            return pointer;
        }

        return null;
    }

    private static bool IsPointerShown(ScreenPointer pointer)
    {
        if (pointer == null || pointer.gameObject == null || !pointer.gameObject.activeInHierarchy || !pointer.enabled)
            return false;

        var animationPlayer = pointer.animationPlayer;
        var animator = animationPlayer != null ? animationPlayer.animator : null;
        if (animator != null)
            return animator.GetBool(ScreenPointerAnimationPlayer.IsShownParameter);

        return pointer.wasShown;
    }

    public override void Tick(ModConfig config, float unscaledTime)
    {
        for (int i = 0; i < Count; i++)
        {
            var line = Targets[i];
            bool visible = IsTargetVisible(line);
            if (visible == line.LastVisible)
                continue;

            line.LastVisible = visible;
            var target = line.Target;
            string name = target != null ? target.name : "<destroyed>";
            Plugin.Log.LogInfo($"Objective line {(visible ? "shown" : "hidden")} for '{name}'.");
        }
    }

    public override bool IsTargetVisible(LineTarget line)
    {
        if (line.Target == null)
            return false;

        return IsPointerShown(ResolvePointer(line));
    }

    public override void DumpDiagnostics()
    {
        var manager = GetManager();
        Plugin.Log.LogInfo($"  ScreenPointerManager: {(manager != null ? manager.name : "<null>")} (captured={_manager != null})");
        var pointers = manager != null ? manager.activePointers : null;
        Plugin.Log.LogInfo($"  activePointers: {(pointers != null ? pointers.Count.ToString() : "<null>")}");

        for (int i = 0; i < Count; i++)
        {
            var line = Targets[i];
            var target = line.Target;
            string name = target != null ? target.name : "<destroyed>";
            var pointer = ResolvePointer(line);
            string renderer = line.Renderer == null ? "none" : (line.Renderer.enabled ? "enabled" : "disabled");
            Plugin.Log.LogInfo($"  '{name}' visible={IsTargetVisible(line)} pointer={DescribePointer(pointer)} renderer={renderer}");
        }

        foreach (var pointer in UnityEngine.Object.FindObjectsOfType<ScreenPointer>())
            Plugin.Log.LogInfo($"  scene ScreenPointer {DescribePointer(pointer)}");
    }

    private static string DescribePointer(ScreenPointer pointer)
    {
        if (pointer == null)
            return "<null>";

        var animationPlayer = pointer.animationPlayer;
        var animator = animationPlayer != null ? animationPlayer.animator : null;
        bool animatorShown = animator != null && animator.GetBool(ScreenPointerAnimationPlayer.IsShownParameter);
        var target = pointer.target;
        string targetName = target != null ? target.name : "<null>";
        return $"name='{pointer.name}' enabled={pointer.enabled} active={pointer.gameObject.activeInHierarchy} " +
               $"wasShown={pointer.wasShown} animatorShown={animatorShown} highlighted={pointer.isHighlighted} " +
               $"offScreen={pointer.IsTargetOffScreen()} target='{targetName}' " +
               $"on={pointer.onScreenBehaviour} off={pointer.offScreenBehaviour} " +
               $"hiOn={pointer.highlightOnScreenBehaviour} hiOff={pointer.highlightOffScreenBehaviour}";
    }
}
