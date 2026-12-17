namespace VisibilityMod.Highlights;

/// <summary>Engine/input services needed by the highlight runtime loop.</summary>
public interface IHighlightHost
{
    float UnscaledTime { get; }
    int FrameCount { get; }

    /// <summary>True on the frame the named input key was pressed (false if no input device).</summary>
    bool WasKeyPressed(string keyName);
}
