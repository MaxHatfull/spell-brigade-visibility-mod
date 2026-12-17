namespace VisibilityMod.Highlights;

/// <summary>
/// Unity-independent view of a tracked highlight target, allowing target
/// lifecycle logic to be tested without the game runtime.
/// </summary>
public interface IHighlightTarget
{
    object SourceKey { get; }
    bool IsAlive { get; }
    int RendererCount { get; }
    void Rebuild();
    void Apply(ColorRgba color, float intensity);
    void Clear();
    string Describe();
}
