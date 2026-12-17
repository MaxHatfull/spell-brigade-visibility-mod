using UnityEngine;

namespace VisibilityMod.Lines;

/// <summary>
/// One thing a <see cref="LineSource"/> wants drawn. The renderer lives on this entry
/// and is created lazily by <see cref="WorldLineController"/>.
/// </summary>
internal sealed class LineTarget
{
    public Transform Target;
    public object Owner;
    public float ExpiresAt = float.PositiveInfinity;
    public LineRenderer Renderer;
    public bool LastVisible;

    public void DestroyVisual()
    {
        if (Renderer != null)
        {
            UnityEngine.Object.Destroy(Renderer.gameObject);
            Renderer = null;
        }
    }
}
