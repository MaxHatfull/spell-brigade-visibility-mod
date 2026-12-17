using VisibilityMod;
using VisibilityMod.Highlights;

namespace VisibilityMod.Tests;

public class HighlightMaterialHelperTests
{
    [Fact]
    public void SupportsBlendOverride_NullMaterial_ReturnsFalse()
    {
        Assert.False(HighlightMaterialHelper.SupportsBlendOverride(null));
    }

    [Fact]
    public void SupportsBlendOverride_RequiresBothBlendProperties()
    {
        var onlySrc = new FakeMaterial().AddProperty(HighlightMaterialHelper.SrcBlendProperty);
        var both = new FakeMaterial()
            .AddProperty(HighlightMaterialHelper.SrcBlendProperty)
            .AddProperty(HighlightMaterialHelper.DstBlendProperty);

        Assert.False(HighlightMaterialHelper.SupportsBlendOverride(onlySrc));
        Assert.True(HighlightMaterialHelper.SupportsBlendOverride(both));
    }

    [Fact]
    public void ConfigureAdditive_SetsBlendStateKeywordsQueueAndTintForPresentProperties()
    {
        var material = new FakeMaterial()
            .AddProperty(HighlightMaterialHelper.SurfaceProperty)
            .AddProperty(HighlightMaterialHelper.SurfaceTypeProperty)
            .AddProperty(HighlightMaterialHelper.BlendProperty)
            .AddProperty(HighlightMaterialHelper.SrcBlendProperty)
            .AddProperty(HighlightMaterialHelper.DstBlendProperty)
            .AddProperty(HighlightMaterialHelper.ZWriteProperty)
            .AddProperty(HighlightMaterialHelper.BaseColorProperty)
            .AddProperty(HighlightMaterialHelper.ColorProperty);
        var tint = new ColorRgba(0.2f, 0.4f, 0.6f, 0.8f);

        HighlightMaterialHelper.ConfigureAdditive(material, tint);

        Assert.Equal(1f, material.Floats[HighlightMaterialHelper.SurfaceProperty]);
        Assert.Equal(1f, material.Floats[HighlightMaterialHelper.SurfaceTypeProperty]);
        Assert.Equal(2f, material.Floats[HighlightMaterialHelper.BlendProperty]);
        Assert.Equal(HighlightMaterialHelper.BlendOne, material.Ints[HighlightMaterialHelper.SrcBlendProperty]);
        Assert.Equal(HighlightMaterialHelper.BlendOne, material.Ints[HighlightMaterialHelper.DstBlendProperty]);
        Assert.Equal(0, material.Ints[HighlightMaterialHelper.ZWriteProperty]);
        Assert.Contains("_SURFACE_TYPE_TRANSPARENT", material.EnabledKeywords);
        Assert.Contains("_ALPHATEST_ON", material.DisabledKeywords);
        Assert.Equal(HighlightMaterialHelper.TransparentRenderQueue, material.RenderQueue);
        Assert.Equal(tint, material.Colors[HighlightMaterialHelper.BaseColorProperty]);
        Assert.Equal(tint, material.Colors[HighlightMaterialHelper.ColorProperty]);
    }

    [Fact]
    public void ConfigureAdditive_SkipsPropertiesNotOnMaterial()
    {
        var material = new FakeMaterial();

        HighlightMaterialHelper.ConfigureAdditive(material, new ColorRgba(1f, 0f, 0f, 1f));

        Assert.Empty(material.Floats);
        Assert.Empty(material.Ints);
        Assert.Empty(material.Colors);
        Assert.Equal(HighlightMaterialHelper.TransparentRenderQueue, material.RenderQueue);
    }

    [Fact]
    public void SetTint_NullMaterial_IsNoOp()
    {
        HighlightMaterialHelper.SetTint(null, new ColorRgba(1f, 0f, 0f, 1f));
    }

    [Fact]
    public void TrySetSeeThrough_SetsZTestAndQueueForBothModes()
    {
        var material = new FakeMaterial().AddProperty(HighlightMaterialHelper.ZTestProperty);

        HighlightMaterialHelper.TrySetSeeThrough(material, seeThrough: true);
        Assert.Equal(HighlightMaterialHelper.CompareAlways, material.Ints[HighlightMaterialHelper.ZTestProperty]);
        Assert.Equal(HighlightMaterialHelper.OverlayRenderQueue, material.RenderQueue);

        HighlightMaterialHelper.TrySetSeeThrough(material, seeThrough: false);
        Assert.Equal(HighlightMaterialHelper.CompareLessEqual, material.Ints[HighlightMaterialHelper.ZTestProperty]);
        Assert.Equal(HighlightMaterialHelper.TransparentRenderQueue, material.RenderQueue);
    }

    [Fact]
    public void CreateOverlayMaterial_ClonesSourceWhenBlendOverrideSupported()
    {
        var source = new FakeMaterial()
            .AddProperty(HighlightMaterialHelper.SrcBlendProperty)
            .AddProperty(HighlightMaterialHelper.DstBlendProperty)
            .AddProperty(HighlightMaterialHelper.ColorProperty);
        var resources = new FakeRenderResources();

        var result = HighlightMaterialHelper.CreateOverlayMaterial(
            source, new ColorRgba(1f, 1f, 1f, 1f), resources);

        Assert.NotNull(result);
        Assert.Equal(1, source.CloneCount);
        Assert.Equal(0, resources.CreateAdditiveMaterialCalls);
        Assert.True(((FakeMaterial)result).WasCloned);
        Assert.Equal(
            new ColorRgba(1f, 1f, 1f, 1f),
            source.LastClone.Colors[HighlightMaterialHelper.ColorProperty]);
    }

    [Fact]
    public void CreateOverlayMaterial_UsesAdditiveResourcesWhenNoBlendOverride()
    {
        var source = new FakeMaterial().AddProperty(HighlightMaterialHelper.ColorProperty);
        var resources = new FakeRenderResources();

        var result = HighlightMaterialHelper.CreateOverlayMaterial(
            source, new ColorRgba(0.5f, 0.25f, 0.1f, 1f), resources);

        Assert.NotNull(result);
        Assert.Equal(0, source.CloneCount);
        Assert.Equal(1, resources.CreateAdditiveMaterialCalls);
        var additive = Assert.IsType<FakeMaterial>(result);
        Assert.True(additive.IsAdditiveMaterial);
        Assert.Equal(new ColorRgba(0.5f, 0.25f, 0.1f, 1f), additive.Colors[HighlightMaterialHelper.ColorProperty]);
    }

    [Fact]
    public void CreateOverlayMaterial_ReturnsNullWhenAdditiveShaderUnavailable()
    {
        var source = new FakeMaterial();
        var resources = new FakeRenderResources { ReturnNullAdditive = true };

        var result = HighlightMaterialHelper.CreateOverlayMaterial(
            source, new ColorRgba(1f, 1f, 1f, 1f), resources);

        Assert.Null(result);
        Assert.Equal(1, resources.CreateAdditiveMaterialCalls);
    }

    [Fact]
    public void TryGetEmissionProperties_NullOrNoShader_ReturnsFalse()
    {
        Assert.False(HighlightMaterialHelper.TryGetEmissionProperties(null, out _, out _));

        var noShader = new FakeMaterial { HasShader = false }
            .AddProperty("_EmissionColor", HighlightShaderPropertyType.Color);

        Assert.False(HighlightMaterialHelper.TryGetEmissionProperties(noShader, out _, out _));
    }

    [Fact]
    public void TryGetEmissionProperties_FindsColorAndTextureWithKnownSpellings()
    {
        var material = new FakeMaterial()
            .AddProperty("_EmmisionColor", HighlightShaderPropertyType.Color)
            .AddProperty("_Emmision", HighlightShaderPropertyType.Texture)
            .AddProperty("_EmissionColor2", HighlightShaderPropertyType.Color)
            .AddProperty("_EmissionMap2", HighlightShaderPropertyType.Texture);

        Assert.True(HighlightMaterialHelper.TryGetEmissionProperties(material, out string color, out string map));
        Assert.Equal("_EmmisionColor", color);
        Assert.Equal("_Emmision", map);
    }

    [Fact]
    public void TryGetEmissionProperties_TextureOnly_ReturnsFalseButReportsTexture()
    {
        var material = new FakeMaterial()
            .AddProperty("_EmissionMap", HighlightShaderPropertyType.Texture);

        Assert.False(HighlightMaterialHelper.TryGetEmissionProperties(material, out string color, out string map));
        Assert.Null(color);
        Assert.Equal("_EmissionMap", map);
    }
}
