using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VisibilityMod.Highlights;

internal sealed class UnityHighlightTexture : IHighlightTexture
{
    public UnityHighlightTexture(Texture texture)
    {
        Texture = texture;
    }

    public Texture Texture { get; }
}

internal sealed class UnityMaterialPropertyBlock : IHighlightPropertyBlock
{
    private static readonly Dictionary<string, int> PropertyIds = new();

    public UnityMaterialPropertyBlock(MaterialPropertyBlock block = null)
    {
        Block = block ?? new MaterialPropertyBlock();
    }

    public MaterialPropertyBlock Block { get; }

    public void SetColor(string propertyName, ColorRgba color)
    {
        Block.SetColor(PropertyId(propertyName), new Color(color.R, color.G, color.B, color.A));
    }

    public void SetTexture(string propertyName, IHighlightTexture texture)
    {
        Block.SetTexture(PropertyId(propertyName), (texture as UnityHighlightTexture)?.Texture);
    }

    private static int PropertyId(string propertyName)
    {
        if (!PropertyIds.TryGetValue(propertyName, out int id))
        {
            id = Shader.PropertyToID(propertyName);
            PropertyIds[propertyName] = id;
        }

        return id;
    }
}

/// <summary>Thin Material adapter implementing the core's <see cref="IHighlightMaterial"/> port.</summary>
internal sealed class UnityHighlightMaterial : IHighlightMaterial
{
    private static readonly Dictionary<string, int> PropertyIds = new();

    public UnityHighlightMaterial(Material material)
    {
        Material = material;
    }

    public Material Material { get; }

    public string ShaderName => Material != null && Material.shader != null ? Material.shader.name : null;
    public bool HasShader => Material != null && Material.shader != null;

    public int RenderQueue
    {
        get => Material != null ? Material.renderQueue : -1;
        set
        {
            if (Material != null)
                Material.renderQueue = value;
        }
    }

    public int ShaderRenderQueue => Material != null && Material.shader != null ? Material.shader.renderQueue : 0;

    public IReadOnlyList<HighlightShaderProperty> Properties
    {
        get
        {
            if (Material == null || Material.shader == null)
                return System.Array.Empty<HighlightShaderProperty>();

            var shader = Material.shader;
            int count = shader.GetPropertyCount();
            var properties = new List<HighlightShaderProperty>(count);
            for (int i = 0; i < count; i++)
            {
                string name = shader.GetPropertyName(i);
                var propertyType = shader.GetPropertyType(i);
                HighlightShaderPropertyType type =
                    propertyType == ShaderPropertyType.Color ? HighlightShaderPropertyType.Color :
                    propertyType == ShaderPropertyType.Texture ? HighlightShaderPropertyType.Texture :
                    HighlightShaderPropertyType.Other;
                properties.Add(new HighlightShaderProperty(name, type));
            }

            return properties;
        }
    }

    public bool HasProperty(string propertyName)
    {
        return Material != null && Material.HasProperty(PropertyId(propertyName));
    }

    public void SetFloat(string propertyName, float value)
    {
        if (Material != null)
            Material.SetFloat(PropertyId(propertyName), value);
    }

    public void SetInt(string propertyName, int value)
    {
        if (Material != null)
            Material.SetInt(PropertyId(propertyName), value);
    }

    public void SetColor(string propertyName, ColorRgba color)
    {
        if (Material != null)
            Material.SetColor(PropertyId(propertyName), new Color(color.R, color.G, color.B, color.A));
    }

    public void SetTexture(string propertyName, IHighlightTexture texture)
    {
        if (Material != null)
            Material.SetTexture(PropertyId(propertyName), (texture as UnityHighlightTexture)?.Texture);
    }

    public IHighlightTexture GetTexture(string propertyName)
    {
        if (Material == null)
            return null;

        var texture = Material.GetTexture(PropertyId(propertyName));
        return texture != null ? new UnityHighlightTexture(texture) : null;
    }

    public void EnableKeyword(string keyword)
    {
        if (Material != null)
            Material.EnableKeyword(keyword);
    }

    public void DisableKeyword(string keyword)
    {
        if (Material != null)
            Material.DisableKeyword(keyword);
    }

    public IHighlightMaterial Clone()
    {
        return Material != null ? new UnityHighlightMaterial(new Material(Material)) : null;
    }

    public override bool Equals(object obj)
    {
        return obj is UnityHighlightMaterial other && Equals(Material, other.Material);
    }

    public override int GetHashCode()
    {
        return Material != null ? Material.GetHashCode() : 96;
    }

    private static int PropertyId(string propertyName)
    {
        if (!PropertyIds.TryGetValue(propertyName, out int id))
        {
            id = Shader.PropertyToID(propertyName);
            PropertyIds[propertyName] = id;
        }

        return id;
    }
}

internal sealed class UnityHighlightRenderResources : IHighlightRenderResources
{
    private static readonly string[] AdditiveShaderCandidates =
    {
        "Universal Render Pipeline/Particles/Unlit",
        "Universal Render Pipeline/Unlit",
        "Sprites/Default",
        "Legacy Shaders/Particles/Additive",
    };

    public static readonly UnityHighlightRenderResources Shared = new();

    private Shader _additiveShader;
    private bool _searched;
    private UnityHighlightTexture _whiteTexture;

    private UnityHighlightRenderResources()
    {
    }

    public string AdditiveShaderName
    {
        get
        {
            ResolveAdditiveShader();
            return _additiveShader != null ? _additiveShader.name : null;
        }
    }

    public IHighlightTexture WhiteTexture
    {
        get
        {
            _whiteTexture ??= new UnityHighlightTexture(Texture2D.whiteTexture);
            return _whiteTexture;
        }
    }

    public IHighlightMaterial CreateAdditiveMaterial()
    {
        ResolveAdditiveShader();
        return _additiveShader != null ? new UnityHighlightMaterial(new Material(_additiveShader)) : null;
    }

    private void ResolveAdditiveShader()
    {
        if (_searched)
            return;
        _searched = true;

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
}
