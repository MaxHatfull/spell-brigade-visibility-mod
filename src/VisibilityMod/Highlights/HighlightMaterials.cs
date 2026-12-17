using UnityEngine;
using UnityEngine.Rendering;

namespace VisibilityMod.Highlights;

/// <summary>
/// Helpers for building additive highlight materials out of shaders that already
/// ship with the game (no custom shader/AssetBundle needed).
/// </summary>
internal static class HighlightMaterials
{
    private static readonly string[] AdditiveShaderCandidates =
    {
        "Universal Render Pipeline/Particles/Unlit",
        "Universal Render Pipeline/Unlit",
        "Sprites/Default",
        "Legacy Shaders/Particles/Additive",
    };

    public static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    public static readonly int ColorId = Shader.PropertyToID("_Color");
    public static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
    public static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
    public static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");
    public static readonly int SurfaceId = Shader.PropertyToID("_Surface");
    public static readonly int SurfaceTypeId = Shader.PropertyToID("_SurfaceType");
    public static readonly int BlendId = Shader.PropertyToID("_Blend");
    public static readonly int ZTestId = Shader.PropertyToID("_ZTest");

    private static Shader _additiveShader;
    private static bool _additiveShaderSearched;

    public static Shader AdditiveShader
    {
        get
        {
            if (!_additiveShaderSearched)
            {
                _additiveShaderSearched = true;
                foreach (var name in AdditiveShaderCandidates)
                {
                    var shader = Shader.Find(name);
                    if (shader != null)
                    {
                        _additiveShader = shader;
                        Plugin.Log.LogInfo($"Using additive overlay shader: {name}");
                        break;
                    }
                }

                if (_additiveShader == null)
                    Plugin.Log.LogWarning("No additive overlay shader found; overlay highlights will be unavailable.");
            }

            return _additiveShader;
        }
    }

    /// <summary>True if the material's blend state can be overridden (used for clone-based overlays).</summary>
    public static bool SupportsBlendOverride(Material material)
    {
        return material != null && material.HasProperty(SrcBlendId) && material.HasProperty(DstBlendId);
    }

    public static Material CreateOverlayMaterial(Material source, Color color)
    {
        Material material;
        if (SupportsBlendOverride(source))
        {
            // Keep the original shader so vertex/skinning animation and textures still match,
            // but render it additively on top of the original.
            material = new Material(source);
        }
        else
        {
            if (AdditiveShader == null)
                return null;

            material = new Material(AdditiveShader);
        }

        ConfigureAdditive(material, color);
        return material;
    }

    public static void ConfigureAdditive(Material material, Color color)
    {
        if (material.HasProperty(SurfaceId))
            material.SetFloat(SurfaceId, 1f); // transparent
        if (material.HasProperty(SurfaceTypeId))
            material.SetFloat(SurfaceTypeId, 1f);
        if (material.HasProperty(BlendId))
            material.SetFloat(BlendId, 2f); // additive
        if (material.HasProperty(SrcBlendId))
            material.SetInt(SrcBlendId, (int)BlendMode.One);
        if (material.HasProperty(DstBlendId))
            material.SetInt(DstBlendId, (int)BlendMode.One);
        if (material.HasProperty(ZWriteId))
            material.SetInt(ZWriteId, 0);

        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.DisableKeyword("_ALPHATEST_ON");
        material.renderQueue = (int)RenderQueue.Transparent;

        SetTint(material, color);
    }

    public static void SetTint(Material material, Color color)
    {
        if (material == null)
            return;

        if (material.HasProperty(BaseColorId))
            material.SetColor(BaseColorId, color);
        if (material.HasProperty(ColorId))
            material.SetColor(ColorId, color);
    }

    /// <summary>Makes a material render on top of world geometry, if its shader allows it.</summary>
    public static void TrySetSeeThrough(Material material, bool seeThrough = true)
    {
        if (material == null)
            return;

        if (material.HasProperty(ZTestId))
            material.SetInt(ZTestId, (int)(seeThrough ? CompareFunction.Always : CompareFunction.LessEqual));
        material.renderQueue = seeThrough ? 4000 : (int)RenderQueue.Transparent;
    }

    /// <summary>
    /// Finds the shader's emission color/texture properties (the game uses several spellings,
    /// e.g. _EmissionColor, _EmmisionColor, _Emmision). Returns false if the shader has none.
    /// </summary>
    public static bool TryGetEmissionProperties(Material material, out int colorId, out int mapId)
    {
        colorId = -1;
        mapId = -1;

        if (material == null || material.shader == null)
            return false;

        var shader = material.shader;
        int count = shader.GetPropertyCount();
        for (int i = 0; i < count; i++)
        {
            string name = shader.GetPropertyName(i);
            if (name == null || name.IndexOf("emiss", System.StringComparison.OrdinalIgnoreCase) < 0 &&
                name.IndexOf("emmision", System.StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            switch (shader.GetPropertyType(i))
            {
                case ShaderPropertyType.Color when colorId < 0:
                    colorId = Shader.PropertyToID(name);
                    break;
                case ShaderPropertyType.Texture when mapId < 0:
                    mapId = Shader.PropertyToID(name);
                    break;
            }
        }

        return colorId >= 0;
    }
}
