using UnityEngine;

namespace VisibilityMod.Highlights;

internal sealed class UnityHighlightEnvironment : IHighlightEnvironment
{
    public float UnscaledTime => Time.unscaledTime;
    public int FrameCount => Time.frameCount;
}
