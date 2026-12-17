using System;
using System.Collections.Generic;

namespace VisibilityMod.Highlights;

/// <summary>
/// Shared base for candidate-backed highlight sources. Owns the source surface
/// the runtime sees, target creation/logging, and render-resource access.
/// </summary>
public abstract class HighlightSource : HighlightSourceBase<HighlightSettings, HighlightTarget>, IHighlightSource
{
    protected HighlightSource(
        HighlightKind kind,
        string displayName,
        IHighlightLog log,
        IHighlightRenderResources resources) : base(kind, displayName, log)
    {
        Resources = resources;
    }

    protected IHighlightRenderResources Resources { get; }

    protected void AddTargets(IReadOnlyList<IHighlightCandidate> candidates)
    {
        if (candidates == null)
            return;

        foreach (var candidate in candidates)
            AddTarget(candidate);
    }

    protected void AddTarget(IHighlightCandidate candidate)
    {
        if (candidate == null || !candidate.IsAlive)
            return;

        var target = AddOrUpdate(
            candidate.SourceKey,
            () => new HighlightTarget(candidate, Kind, Resources),
            out bool created,
            out bool rebuilt);
        if (target == null)
            return;

        if (created)
        {
            if (target.RendererCount > 0)
                Log.Info(target.Describe());
            else
                Log.Warning($"No highlightable renderers yet for '{candidate.SourceName}' under '{candidate.VisualRootName}'.");
        }
        else if (rebuilt && target.RendererCount > 0)
        {
            // Visuals can be instantiated after the object itself; keep retrying
            // until we actually found renderers to highlight.
            Log.Info(target.Describe());
        }
    }
}
