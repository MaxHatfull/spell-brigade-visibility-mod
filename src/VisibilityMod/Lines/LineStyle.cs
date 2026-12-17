using UnityEngine;

namespace VisibilityMod.Lines;

/// <summary>
/// Visual settings for one line source. Sources rebuild this from config every frame,
/// so color/intensity/width/see-through changes can take effect live.
/// </summary>
internal struct LineStyle
{
    public Color Color;
    public float Intensity;
    public float Width;
    public bool SeeThroughWalls;
    public float OriginHeightOffset;
    public float TargetHeightOffset;
}
