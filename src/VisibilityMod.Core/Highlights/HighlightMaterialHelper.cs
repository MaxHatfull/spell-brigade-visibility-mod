using System;

namespace VisibilityMod.Highlights;

/// <summary>
/// Engine-independent material adjustment rules for additive highlights and
/// world lines. All actual material access goes through <see cref="IHighlightMaterial"/>.
/// </summary>
public static class HighlightMaterialHelper
{
    public const string BaseColorProperty = "_BaseColor";
    public const string ColorProperty = "_Color";
    public const string SrcBlendProperty = "_SrcBlend";
    public const string DstBlendProperty = "_DstBlend";
    public const string ZWriteProperty = "_ZWrite";
    public const string SurfaceProperty = "_Surface";
    public const string SurfaceTypeProperty = "_SurfaceType";
    public const string BlendProperty = "_Blend";
    public const string ZTestProperty = "_ZTest";

    public const int TransparentRenderQueue = 3000;
    public const int OverlayRenderQueue = 4000;
    public const int BlendOne = 1;
    public const int CompareAlways = 8;
    public const int CompareLessEqual = 4;

    /// <summary>True if the material's blend state can be overridden (used for clone-based overlays).</summary>
    public static bool SupportsBlendOverride(IHighlightMaterial material)
    {
        return material != null &&
               material.HasProperty(SrcBlendProperty) &&
               material.HasProperty(DstBlendProperty);
    }

    public static IHighlightMaterial CreateOverlayMaterial(
        IHighlightMaterial source,
        ColorRgba color,
        IHighlightRenderResources resources)
    {
        IHighlightMaterial material;
        if (SupportsBlendOverride(source))
        {
            // Keep the original shader so vertex/skinning animation and textures still match,
            // but render it additively on top of the original.
            material = source.Clone();
        }
        else
        {
            material = resources != null ? resources.CreateAdditiveMaterial() : null;
            if (material == null)
                return null;
        }

        if (material == null)
            return null;

        ConfigureAdditive(material, color);
        return material;
    }

    public static void ConfigureAdditive(IHighlightMaterial material, ColorRgba color)
    {
        if (material == null)
            return;

        if (material.HasProperty(SurfaceProperty))
            material.SetFloat(SurfaceProperty, 1f); // transparent
        if (material.HasProperty(SurfaceTypeProperty))
            material.SetFloat(SurfaceTypeProperty, 1f);
        if (material.HasProperty(BlendProperty))
            material.SetFloat(BlendProperty, 2f); // additive
        if (material.HasProperty(SrcBlendProperty))
            material.SetInt(SrcBlendProperty, BlendOne);
        if (material.HasProperty(DstBlendProperty))
            material.SetInt(DstBlendProperty, BlendOne);
        if (material.HasProperty(ZWriteProperty))
            material.SetInt(ZWriteProperty, 0);

        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.DisableKeyword("_ALPHATEST_ON");
        material.RenderQueue = TransparentRenderQueue;

        SetTint(material, color);
    }

    public static void SetTint(IHighlightMaterial material, ColorRgba color)
    {
        if (material == null)
            return;

        if (material.HasProperty(BaseColorProperty))
            material.SetColor(BaseColorProperty, color);
        if (material.HasProperty(ColorProperty))
            material.SetColor(ColorProperty, color);
    }

    /// <summary>Makes a material render on top of world geometry, if its shader allows it.</summary>
    public static void TrySetSeeThrough(IHighlightMaterial material, bool seeThrough = true)
    {
        if (material == null)
            return;

        if (material.HasProperty(ZTestProperty))
            material.SetInt(ZTestProperty, seeThrough ? CompareAlways : CompareLessEqual);
        material.RenderQueue = seeThrough ? OverlayRenderQueue : TransparentRenderQueue;
    }

    /// <summary>
    /// Finds the shader's emission color/texture properties (the game uses several spellings,
    /// e.g. _EmissionColor, _EmmisionColor, _Emmision). Returns false if the shader has no
    /// emission color property.
    /// </summary>
    public static bool TryGetEmissionProperties(
        IHighlightMaterial material,
        out string colorProperty,
        out string mapProperty)
    {
        colorProperty = null;
        mapProperty = null;

        if (material == null || !material.HasShader)
            return false;

        var properties = material.Properties;
        if (properties == null)
            return false;

        for (int i = 0; i < properties.Count; i++)
        {
            var property = properties[i];
            string name = property.Name;
            if (name == null ||
                name.IndexOf("emiss", StringComparison.OrdinalIgnoreCase) < 0 &&
                name.IndexOf("emmision", StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            switch (property.Type)
            {
                case HighlightShaderPropertyType.Color when colorProperty == null:
                    colorProperty = name;
                    break;
                case HighlightShaderPropertyType.Texture when mapProperty == null:
                    mapProperty = name;
                    break;
            }
        }

        return colorProperty != null;
    }
}
