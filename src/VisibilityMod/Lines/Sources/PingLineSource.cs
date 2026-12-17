using UnityEngine;

namespace VisibilityMod.Lines.Sources;

/// <summary>
/// Pings reported by <see cref="Patches.PerformPingPatch"/>. Targets last for the game's
/// ping visibility duration; re-pinging the same performer extends the existing line.
/// </summary>
internal sealed class PingLineSource : LineSource
{
    public PingLineSource() : base("ping lines")
    {
    }

    public override bool IsEnabled(ModConfig config) => config.PingLinesEnabled.Value;

    public override LineStyle GetStyle(ModConfig config)
    {
        return new LineStyle
        {
            Color = config.GetPingLineColor(),
            Intensity = config.PingLineIntensity.Value,
            Width = config.PingLineWidth.Value,
            SeeThroughWalls = config.PingLineSeeThrough.Value,
            OriginHeightOffset = 1.1f,
            TargetHeightOffset = 0.6f,
        };
    }

    public void NotifyPingPerformed(PingPerformer performer, float visibilityDuration)
    {
        if (performer == null)
            return;

        float expiresAt = Time.unscaledTime + Mathf.Max(1f, visibilityDuration);
        var existing = FindByOwner(performer);
        if (existing != null)
        {
            existing.ExpiresAt = expiresAt; // re-pinged: extend instead of duplicating
            return;
        }

        AddTarget(GetPingTarget(performer), performer, expiresAt);
        if (Plugin.Config.Enabled.Value && Plugin.Config.PingLinesEnabled.Value)
            Plugin.Log.LogInfo($"Ping line to '{performer.name}' for {visibilityDuration:0.#}s.");
    }

    public override void Tick(ModConfig config, float unscaledTime)
    {
        for (int i = Count - 1; i >= 0; i--)
        {
            var line = Targets[i];
            var performer = line.Owner as PingPerformer;
            if (performer == null || performer.IsDeactivated || unscaledTime > line.ExpiresAt)
            {
                RemoveAt(i);
                continue;
            }

            var resolvedTarget = GetPingTarget(performer);
            if (resolvedTarget != null)
                line.Target = resolvedTarget;
        }
    }

    private static Transform GetPingTarget(PingPerformer performer)
    {
        // Pingable objects can expose a dedicated transform to aim at; location pings
        // simply sit at the pinged world position.
        return performer.pingableTransform != null ? performer.pingableTransform : performer.transform;
    }
}
