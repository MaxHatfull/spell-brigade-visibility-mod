namespace VisibilityMod.Highlights;

/// <summary>Engine timing services needed by the highlight runtime loop.</summary>
public interface IHighlightEnvironment
{
    float UnscaledTime { get; }
    int FrameCount { get; }
}
