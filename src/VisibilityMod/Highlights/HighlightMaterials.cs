using UnityEngine;

namespace VisibilityMod.Highlights;

/// <summary>
/// Unity Material convenience wrapper used by the world-line renderer. The
/// additive-material rules live in <see cref="HighlightMaterialHelper"/>.
/// </summary>
internal static class HighlightMaterials
{
    private static readonly UnityHighlightRenderResources Resources = UnityHighlightRenderResources.Shared;

    public static Material CreateOverlayMaterial(Material source, Color color)
    {
        var coreSource = source != null ? new UnityHighlightMaterial(source) : null;
        var result = HighlightMaterialHelper.CreateOverlayMaterial(coreSource, ToRgba(color), Resources);
        return (result as UnityHighlightMaterial)?.Material;
    }

    public static void SetTint(Material material, Color color)
    {
        if (material == null)
            return;
        HighlightMaterialHelper.SetTint(new UnityHighlightMaterial(material), ToRgba(color));
    }

    public static void TrySetSeeThrough(Material material, bool seeThrough = true)
    {
        if (material == null)
            return;
        HighlightMaterialHelper.TrySetSeeThrough(new UnityHighlightMaterial(material), seeThrough);
    }

    private static ColorRgba ToRgba(Color color) => new(color.r, color.g, color.b, color.a);
}
