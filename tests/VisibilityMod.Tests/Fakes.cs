#nullable disable
using System;
using System.Collections.Generic;
using VisibilityMod;
using VisibilityMod.Highlights;

namespace VisibilityMod.Tests;

internal sealed class FakeTexture : IHighlightTexture
{
    public FakeTexture(string name = "texture")
    {
        Name = name;
    }

    public string Name { get; }
}

internal sealed class FakePropertyBlock : IHighlightPropertyBlock
{
    public Dictionary<string, ColorRgba> Colors { get; } = new();
    public Dictionary<string, IHighlightTexture> Textures { get; } = new();

    public void SetColor(string propertyName, ColorRgba color) => Colors[propertyName] = color;

    public void SetTexture(string propertyName, IHighlightTexture texture) => Textures[propertyName] = texture;

    public void CopyFrom(FakePropertyBlock other)
    {
        Colors.Clear();
        foreach (var pair in other.Colors)
            Colors[pair.Key] = pair.Value;

        Textures.Clear();
        foreach (var pair in other.Textures)
            Textures[pair.Key] = pair.Value;
    }
}

internal sealed class FakeMaterial : IHighlightMaterial
{
    public string ShaderName { get; set; } = "Fake/Standard";
    public bool HasShader { get; set; } = true;
    public int RenderQueue { get; set; } = -1;
    public int ShaderRenderQueue { get; set; } = 2000;
    public bool IsAdditiveMaterial { get; set; }
    private readonly List<HighlightShaderProperty> _properties = new();
    public IReadOnlyList<HighlightShaderProperty> Properties => _properties;
    public HashSet<string> PropertyNames { get; } = new();
    public Dictionary<string, ColorRgba> Colors { get; } = new();
    public Dictionary<string, float> Floats { get; } = new();
    public Dictionary<string, int> Ints { get; } = new();
    public Dictionary<string, IHighlightTexture> Textures { get; } = new();
    public HashSet<string> EnabledKeywords { get; } = new();
    public HashSet<string> DisabledKeywords { get; } = new();
    public int CloneCount { get; private set; }
    public bool WasCloned { get; private set; }
    public FakeMaterial LastClone { get; private set; }

    public FakeMaterial AddProperty(string name, HighlightShaderPropertyType type = HighlightShaderPropertyType.Other)
    {
        _properties.Add(new HighlightShaderProperty(name, type));
        PropertyNames.Add(name);
        return this;
    }

    public bool HasProperty(string propertyName) => PropertyNames.Contains(propertyName);

    public void SetFloat(string propertyName, float value) => Floats[propertyName] = value;

    public void SetInt(string propertyName, int value) => Ints[propertyName] = value;

    public void SetColor(string propertyName, ColorRgba color) => Colors[propertyName] = color;

    public void SetTexture(string propertyName, IHighlightTexture texture) => Textures[propertyName] = texture;

    public IHighlightTexture GetTexture(string propertyName)
    {
        return Textures.TryGetValue(propertyName, out var texture) ? texture : null;
    }

    public void EnableKeyword(string keyword) => EnabledKeywords.Add(keyword);

    public void DisableKeyword(string keyword) => DisabledKeywords.Add(keyword);

    public IHighlightMaterial Clone()
    {
        CloneCount++;
        var clone = new FakeMaterial
        {
            ShaderName = ShaderName,
            HasShader = HasShader,
            RenderQueue = RenderQueue,
            ShaderRenderQueue = ShaderRenderQueue,
            WasCloned = true,
        };

        clone._properties.AddRange(_properties);
        foreach (var name in PropertyNames)
            clone.PropertyNames.Add(name);

        LastClone = clone;
        return clone;
    }
}

internal sealed class FakeRenderResources : IHighlightRenderResources
{
    public string AdditiveShaderName { get; set; } = "Fake/Additive";
    public IHighlightTexture WhiteTexture { get; } = new FakeTexture("white");
    public bool ReturnNullAdditive { get; set; }
    public int CreateAdditiveMaterialCalls { get; private set; }
    public FakeMaterial LastAdditiveMaterial { get; private set; }

    public IHighlightMaterial CreateAdditiveMaterial()
    {
        CreateAdditiveMaterialCalls++;
        if (ReturnNullAdditive)
            return null;

        var material = new FakeMaterial
        {
            ShaderName = AdditiveShaderName,
            IsAdditiveMaterial = true,
        };
        material.AddProperty(HighlightMaterialHelper.BaseColorProperty);
        material.AddProperty(HighlightMaterialHelper.ColorProperty);
        material.AddProperty(HighlightMaterialHelper.SurfaceProperty);
        material.AddProperty(HighlightMaterialHelper.SrcBlendProperty);
        material.AddProperty(HighlightMaterialHelper.DstBlendProperty);
        material.AddProperty(HighlightMaterialHelper.ZWriteProperty);
        LastAdditiveMaterial = material;
        return material;
    }
}

internal sealed class FakeRenderer : IHighlightRenderer
{
    public HighlightRendererKind Kind { get; set; } = HighlightRendererKind.Mesh;
    public string GameObjectName { get; set; } = "Body";
    public bool Exists { get; set; } = true;
    public bool Enabled { get; set; } = true;
    public bool IsActiveInHierarchy { get; set; } = true;
    public FakeMaterial Material { get; set; } = new();
    public IHighlightMaterial SharedMaterial => Material;
    public int SharedMaterialCount { get; set; } = 1;

    public FakePropertyBlock CurrentBlock { get; } = new();
    public int CreatePropertyBlockCalls { get; private set; }
    public int SetPropertyBlockCalls { get; private set; }
    public int CreateOverlayCalls { get; private set; }
    public IHighlightMaterial LastOverlayMaterial { get; private set; }
    public FakeRenderer LastOverlay { get; private set; }
    public bool OverlayCreationReturnsNull { get; set; }
    public bool Destroyed { get; private set; }
    public int DestroyCalls { get; private set; }

    public IHighlightPropertyBlock CreatePropertyBlock()
    {
        CreatePropertyBlockCalls++;
        return new FakePropertyBlock();
    }

    public void GetPropertyBlock(IHighlightPropertyBlock block)
    {
        ((FakePropertyBlock)block).CopyFrom(CurrentBlock);
    }

    public void SetPropertyBlock(IHighlightPropertyBlock block)
    {
        CurrentBlock.CopyFrom((FakePropertyBlock)block);
        SetPropertyBlockCalls++;
    }

    public IHighlightRenderer CreateOverlay(IHighlightMaterial material)
    {
        CreateOverlayCalls++;
        LastOverlayMaterial = material;
        if (OverlayCreationReturnsNull)
            return null;

        var overlay = new FakeRenderer
        {
            Kind = Kind,
            GameObjectName = HighlightTarget.OverlayName,
            Material = material as FakeMaterial ?? new FakeMaterial(),
            Exists = true,
            Enabled = Enabled,
            IsActiveInHierarchy = IsActiveInHierarchy,
        };
        LastOverlay = overlay;
        return overlay;
    }

    public void Destroy()
    {
        DestroyCalls++;
        Destroyed = true;
        Exists = false;
    }
}

internal sealed class FakeCandidate : IHighlightCandidate
{
    public object SourceKey { get; set; } = new object();
    public string SourceName { get; set; } = "Source";
    public string VisualRootName { get; set; } = "Root";
    public bool IsAlive { get; set; } = true;
    public List<IHighlightRenderer> HitFlashRenderers { get; } = new();
    public List<IHighlightRenderer> MeshRenderers { get; } = new();
    public List<IHighlightRenderer> SkinnedRenderers { get; } = new();
    public Dictionary<IHighlightRenderer, IReadOnlyList<string>> TransformNames { get; } = new();

    public IReadOnlyList<IHighlightRenderer> FindHitFlashRenderers() => HitFlashRenderers;

    public IReadOnlyList<IHighlightRenderer> FindMeshRenderers() => MeshRenderers;

    public IReadOnlyList<IHighlightRenderer> FindSkinnedRenderers() => SkinnedRenderers;

    public IReadOnlyList<string> GetTransformNamesUntilVisualRoot(IHighlightRenderer renderer)
    {
        return TransformNames.TryGetValue(renderer, out var names)
            ? names
            : Array.Empty<string>();
    }
}

internal sealed class FakeLog : IHighlightLog
{
    public List<string> Infos { get; } = new();
    public List<string> Warnings { get; } = new();
    public List<string> Errors { get; } = new();

    public void Info(string message) => Infos.Add(message);

    public void Warning(string message) => Warnings.Add(message);

    public void Error(string message) => Errors.Add(message);
}

internal sealed class FakeFinder : IHighlightCandidateFinder
{
    public List<IHighlightCandidate> Candidates { get; } = new();
    public int FindCalls { get; private set; }
    public HighlightSettings LastSettings { get; private set; }

    public IReadOnlyList<IHighlightCandidate> Find(HighlightSettings config)
    {
        FindCalls++;
        LastSettings = config;
        return Candidates;
    }
}

internal sealed class FakeHost : IHighlightHost
{
    public float UnscaledTime { get; set; }
    public int FrameCount { get; set; }
    public HashSet<string> PressedKeys { get; } = new();

    public bool WasKeyPressed(string keyName) => PressedKeys.Contains(keyName);
}

internal sealed class FakeSource : IHighlightSource
{
    public HighlightKind Kind { get; set; } = HighlightKind.Enemy;
    public string DisplayName { get; set; } = "fakes";
    public int Count { get; set; }
    public int RescanCalls { get; private set; }
    public int ApplyCalls { get; private set; }
    public int ClearCalls { get; private set; }
    public int DumpCalls { get; private set; }
    public HighlightSettings LastRescanSettings { get; private set; }
    public HighlightSettings LastAppliedSettings { get; private set; }
    public float LastAppliedTime { get; private set; }
    public Exception ThrowOnApply { get; set; }

    public void Rescan(HighlightSettings config)
    {
        RescanCalls++;
        LastRescanSettings = config;
    }

    public void Apply(HighlightSettings config, float time)
    {
        ApplyCalls++;
        LastAppliedSettings = config;
        LastAppliedTime = time;
        if (ThrowOnApply != null)
            throw ThrowOnApply;
    }

    public void ClearTargets() => ClearCalls++;

    public void DumpDiagnostics(int maxTargets = 8) => DumpCalls++;
}
