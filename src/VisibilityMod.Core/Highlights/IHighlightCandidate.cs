using System.Collections.Generic;

namespace VisibilityMod.Highlights;

/// <summary>
/// A discovered object to highlight (an enemy, wizard, or pickup) together with
/// the engine queries needed to inspect its renderers.
/// </summary>
public interface IHighlightCandidate
{
    object SourceKey { get; }
    string SourceName { get; }
    string VisualRootName { get; }
    bool IsAlive { get; }

    IReadOnlyList<IHighlightRenderer> FindHitFlashRenderers();
    IReadOnlyList<IHighlightRenderer> FindMeshRenderers();
    IReadOnlyList<IHighlightRenderer> FindSkinnedRenderers();

    /// <summary>
    /// Names of the renderer's transform and its ancestors, stopping before the
    /// target's visual root (used to filter particle/spell/VFX subtrees).
    /// </summary>
    IReadOnlyList<string> GetTransformNamesUntilVisualRoot(IHighlightRenderer renderer);
}
