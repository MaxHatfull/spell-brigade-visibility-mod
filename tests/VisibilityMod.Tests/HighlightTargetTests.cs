using VisibilityMod;
using VisibilityMod.Highlights;

namespace VisibilityMod.Tests;

public class HighlightTargetTests
{
    private static FakeMaterial EmissionMaterial(string emissionColor = "_EmissionColor", string emissionMap = "_EmissionMap")
    {
        var material = new FakeMaterial { ShaderName = "Shader Graphs/Character" }
            .AddProperty(emissionColor, HighlightShaderPropertyType.Color)
            .AddProperty(emissionMap, HighlightShaderPropertyType.Texture)
            .AddProperty(HighlightMaterialHelper.ColorProperty);
        material.Textures[emissionMap] = new FakeTexture("source-map");
        return material;
    }

    private static FakeMaterial OpaqueMaterial()
    {
        return new FakeMaterial { ShaderName = "Shader Graphs/Character", RenderQueue = 2000 }
            .AddProperty(HighlightMaterialHelper.SrcBlendProperty)
            .AddProperty(HighlightMaterialHelper.DstBlendProperty)
            .AddProperty(HighlightMaterialHelper.ColorProperty);
    }

    [Fact]
    public void Enemy_RendererWithEmission_UsesEmissionAndScalesHighlightColor()
    {
        var material = EmissionMaterial();
        var renderer = new FakeRenderer { Material = material };
        renderer.CurrentBlock.Colors["_ExistingFlash"] = new ColorRgba(0.1f, 0.2f, 0.3f, 1f);
        var candidate = new FakeCandidate { SourceName = "Enemy", VisualRootName = "Visuals" };
        candidate.MeshRenderers.Add(renderer);
        var resources = new FakeRenderResources();

        var target = new HighlightTarget(candidate, HighlightKind.Enemy, resources);

        Assert.Equal(1, target.RendererCount);
        Assert.Equal(1, target.MeshRendererCount);
        Assert.Equal(0, target.SkinnedRendererCount);
        Assert.False(target.UsedHitFlashList);
        Assert.Equal(0, renderer.CreateOverlayCalls);

        target.Apply(new ColorRgba(0.5f, 0.25f, 0.1f, 0.3f), 2f);

        var expected = new ColorRgba(1f, 0.5f, 0.2f, 1f);
        Assert.Equal(expected, renderer.CurrentBlock.Colors["_EmissionColor"]);
        Assert.Equal(resources.WhiteTexture, renderer.CurrentBlock.Textures["_EmissionMap"]);
        Assert.Equal(new ColorRgba(0.1f, 0.2f, 0.3f, 1f), renderer.CurrentBlock.Colors["_ExistingFlash"]);
        Assert.Equal(1, renderer.SetPropertyBlockCalls);
    }

    [Fact]
    public void Character_UsesHitFlashRenderersWhenPresent_AndSkipsFallbackScan()
    {
        var body = new FakeRenderer { Material = EmissionMaterial() };
        var fallback = new FakeRenderer { Material = EmissionMaterial() };
        var candidate = new FakeCandidate();
        candidate.HitFlashRenderers.Add(body);
        candidate.MeshRenderers.Add(fallback);
        var resources = new FakeRenderResources();

        var target = new HighlightTarget(candidate, HighlightKind.Enemy, resources);

        Assert.True(target.UsedHitFlashList);
        Assert.Equal(1, target.RendererCount);
        Assert.Equal(1, target.MeshRendererCount);
        Assert.Equal(0, target.SkinnedRendererCount);
        Assert.Equal(0, body.CreateOverlayCalls);
        target.Apply(new ColorRgba(1f, 1f, 1f, 1f), 1f);
        Assert.True(body.CurrentBlock.Colors.ContainsKey("_EmissionColor"));
        Assert.False(fallback.CurrentBlock.Colors.ContainsKey("_EmissionColor"));
    }

    [Fact]
    public void Character_FallsBackToMeshAndSkinnedScanWhenHitFlashEmpty()
    {
        var mesh = new FakeRenderer { Material = EmissionMaterial(), Kind = HighlightRendererKind.Mesh };
        var skinned = new FakeRenderer { Material = EmissionMaterial(), Kind = HighlightRendererKind.SkinnedMesh };
        var candidate = new FakeCandidate();
        candidate.MeshRenderers.Add(mesh);
        candidate.SkinnedRenderers.Add(skinned);
        var resources = new FakeRenderResources();

        var target = new HighlightTarget(candidate, HighlightKind.Ally, resources);

        Assert.False(target.UsedHitFlashList);
        Assert.Equal(2, target.RendererCount);
        Assert.Equal(1, target.MeshRendererCount);
        Assert.Equal(1, target.SkinnedRendererCount);
    }

    [Fact]
    public void Character_TransparentMaterialWithoutEmission_IsSkipped()
    {
        var material = new FakeMaterial { RenderQueue = HighlightMaterialHelper.TransparentRenderQueue }
            .AddProperty(HighlightMaterialHelper.ColorProperty);
        var renderer = new FakeRenderer { Material = material };
        var candidate = new FakeCandidate();
        candidate.MeshRenderers.Add(renderer);
        var resources = new FakeRenderResources();

        var target = new HighlightTarget(candidate, HighlightKind.Enemy, resources);

        Assert.Equal(0, target.RendererCount);
        Assert.Equal(1, target.MeshRendererCount);
        Assert.Equal(1, target.SkippedEffectCount);
        Assert.Equal(0, renderer.CreateOverlayCalls);
        Assert.Equal(0, material.CloneCount);
        Assert.Equal(0, resources.CreateAdditiveMaterialCalls);
    }

    [Fact]
    public void Character_OverlayMaterialQueueFallsBackToShaderQueue_WhenRenderQueueUnset()
    {
        var material = new FakeMaterial
        {
            RenderQueue = -1,
            ShaderRenderQueue = HighlightMaterialHelper.TransparentRenderQueue,
        };
        var renderer = new FakeRenderer { Material = material };
        var candidate = new FakeCandidate();
        candidate.MeshRenderers.Add(renderer);

        var target = new HighlightTarget(candidate, HighlightKind.Enemy, new FakeRenderResources());

        Assert.Equal(0, target.RendererCount);
        Assert.Equal(1, target.SkippedEffectCount);
    }

    [Fact]
    public void Pickup_TransparentMaterialWithoutEmission_StillGetsOverlay()
    {
        var material = new FakeMaterial { RenderQueue = HighlightMaterialHelper.TransparentRenderQueue }
            .AddProperty(HighlightMaterialHelper.ColorProperty);
        var renderer = new FakeRenderer { Material = material };
        var candidate = new FakeCandidate { SourceName = "Potion" };
        candidate.MeshRenderers.Add(renderer);
        var resources = new FakeRenderResources();

        var target = new HighlightTarget(candidate, HighlightKind.HealthPotion, resources);

        Assert.Equal(1, target.RendererCount);
        Assert.Equal(1, renderer.CreateOverlayCalls);
        Assert.Equal(1, resources.CreateAdditiveMaterialCalls);
    }

    [Fact]
    public void Enemy_NoEmissionWithBlendOverride_ClonesMaterialAndCreatesOverlay()
    {
        var material = OpaqueMaterial();
        var renderer = new FakeRenderer { Material = material, Enabled = true, IsActiveInHierarchy = true };
        renderer.CurrentBlock.Colors["_AnimationValue"] = new ColorRgba(0.4f, 0.5f, 0.6f, 1f);
        var candidate = new FakeCandidate();
        candidate.MeshRenderers.Add(renderer);
        var resources = new FakeRenderResources();

        var target = new HighlightTarget(candidate, HighlightKind.Enemy, resources);
        target.Apply(new ColorRgba(0.5f, 0.25f, 0.1f, 1f), 2f);

        Assert.Equal(1, target.RendererCount);
        Assert.Equal(1, material.CloneCount);
        Assert.Equal(0, resources.CreateAdditiveMaterialCalls);
        Assert.Equal(1, renderer.CreateOverlayCalls);
        var overlay = renderer.LastOverlay;
        Assert.NotNull(overlay);
        Assert.True(material.LastClone.Colors.ContainsKey(HighlightMaterialHelper.ColorProperty));
        Assert.Equal(new ColorRgba(1f, 0.5f, 0.2f, 1f), material.LastClone.Colors[HighlightMaterialHelper.ColorProperty]);
        Assert.True(overlay.Enabled);
        Assert.Equal(renderer.CurrentBlock.Colors["_AnimationValue"], overlay.CurrentBlock.Colors["_AnimationValue"]);
        Assert.Equal(1, overlay.SetPropertyBlockCalls);
    }

    [Fact]
    public void Enemy_NoEmissionWithoutBlendOverride_UsesAdditiveMaterialForOverlay()
    {
        var material = new FakeMaterial { RenderQueue = 2000 };
        var renderer = new FakeRenderer { Material = material };
        var candidate = new FakeCandidate();
        candidate.MeshRenderers.Add(renderer);
        var resources = new FakeRenderResources();

        var target = new HighlightTarget(candidate, HighlightKind.Enemy, resources);
        target.Apply(new ColorRgba(0.5f, 0.25f, 0.1f, 1f), 2f);

        Assert.Equal(1, target.RendererCount);
        Assert.Equal(0, material.CloneCount);
        Assert.Equal(1, resources.CreateAdditiveMaterialCalls);
        Assert.Equal(1, renderer.CreateOverlayCalls);
        var additive = resources.LastAdditiveMaterial;
        Assert.NotNull(additive);
        Assert.Equal(new ColorRgba(1f, 0.5f, 0.2f, 1f), additive.Colors[HighlightMaterialHelper.ColorProperty]);
        Assert.Equal(1, additive.Ints[HighlightMaterialHelper.SrcBlendProperty]);
        Assert.Equal(HighlightMaterialHelper.TransparentRenderQueue, additive.RenderQueue);
    }

    [Fact]
    public void Overlay_DisabledWhenSourceDisabledOrInactive()
    {
        var material = OpaqueMaterial();
        var renderer = new FakeRenderer { Material = material, Enabled = false, IsActiveInHierarchy = true };
        var candidate = new FakeCandidate();
        candidate.MeshRenderers.Add(renderer);

        var target = new HighlightTarget(candidate, HighlightKind.Enemy, new FakeRenderResources());
        target.Apply(new ColorRgba(1f, 1f, 1f, 1f), 1f);
        Assert.False(renderer.LastOverlay.Enabled);

        renderer.Enabled = true;
        renderer.IsActiveInHierarchy = false;
        target.Apply(new ColorRgba(1f, 1f, 1f, 1f), 1f);
        Assert.False(renderer.LastOverlay.Enabled);

        renderer.IsActiveInHierarchy = true;
        target.Apply(new ColorRgba(1f, 1f, 1f, 1f), 1f);
        Assert.True(renderer.LastOverlay.Enabled);
    }

    [Fact]
    public void EffectSubtrees_OwnOverlaysAndVfxNamesAreSkipped()
    {
        var body = new FakeRenderer { GameObjectName = "Body", Material = EmissionMaterial() };
        var vfx = new FakeRenderer { GameObjectName = "VFX", Material = EmissionMaterial() };
        var effects = new FakeRenderer { GameObjectName = "SpellEffects", Material = EmissionMaterial() };
        var particles = new FakeRenderer { GameObjectName = "Ps_Fire", Material = EmissionMaterial() };
        var visualizer = new FakeRenderer { GameObjectName = "HitVisualizer", Material = EmissionMaterial() };
        var ownOverlay = new FakeRenderer { GameObjectName = HighlightTarget.OverlayName + "_Child", Material = EmissionMaterial() };
        var candidate = new FakeCandidate();
        foreach (var renderer in new[] { body, vfx, effects, particles, visualizer, ownOverlay })
            candidate.MeshRenderers.Add(renderer);
        candidate.TransformNames[vfx] = new[] { "VFX" };
        candidate.TransformNames[effects] = new[] { "SpellEffects", "Root" };
        candidate.TransformNames[particles] = new[] { "Ps_Fire", "Parent" };
        candidate.TransformNames[visualizer] = new[] { "HitVisualizer" };
        candidate.TransformNames[body] = new[] { "Body", "Spine" };

        var target = new HighlightTarget(candidate, HighlightKind.Enemy, new FakeRenderResources());

        Assert.Equal(1, target.RendererCount);
        Assert.Equal(6, target.MeshRendererCount);
        Assert.Equal(4, target.SkippedEffectCount);
    }

    [Fact]
    public void Apply_MaterialSwapTriggersRebuild()
    {
        var emissionMaterial = EmissionMaterial();
        var renderer = new FakeRenderer { Material = emissionMaterial };
        var candidate = new FakeCandidate();
        candidate.MeshRenderers.Add(renderer);
        var resources = new FakeRenderResources();

        var target = new HighlightTarget(candidate, HighlightKind.Enemy, resources);
        target.Apply(new ColorRgba(1f, 1f, 1f, 1f), 1f);

        var overlayMaterial = OpaqueMaterial();
        renderer.Material = overlayMaterial;
        target.Apply(new ColorRgba(0.5f, 0.5f, 0.5f, 1f), 1f);

        Assert.Equal(1, renderer.CreateOverlayCalls);
        Assert.Equal(1, overlayMaterial.CloneCount);
        Assert.Equal(1, target.RendererCount);
        Assert.Equal(new ColorRgba(0f, 0f, 0f, 0f), renderer.CurrentBlock.Colors["_EmissionColor"]);
    }

    [Fact]
    public void Clear_RestoresEmissionBlockAndDestroysOverlays()
    {
        var emissionRenderer = new FakeRenderer { Material = EmissionMaterial() };
        var overlayMaterial = OpaqueMaterial();
        var overlayRenderer = new FakeRenderer { Material = overlayMaterial };
        var candidate = new FakeCandidate();
        candidate.MeshRenderers.Add(emissionRenderer);
        candidate.MeshRenderers.Add(overlayRenderer);
        var resources = new FakeRenderResources();

        var target = new HighlightTarget(candidate, HighlightKind.Enemy, resources);
        target.Apply(new ColorRgba(1f, 1f, 1f, 1f), 1f);
        target.Clear();

        Assert.Equal(0, target.RendererCount);
        Assert.Equal(0, target.MeshRendererCount);
        Assert.Equal(0, target.SkinnedRendererCount);
        Assert.Equal(0, target.SkippedEffectCount);
        Assert.False(target.UsedHitFlashList);
        Assert.Equal(new ColorRgba(0f, 0f, 0f, 0f), emissionRenderer.CurrentBlock.Colors["_EmissionColor"]);
        Assert.Equal(new FakeTexture("source-map").Name, ((FakeTexture)emissionRenderer.CurrentBlock.Textures["_EmissionMap"]).Name);
        Assert.True(overlayRenderer.LastOverlay.Destroyed);
        Assert.Equal(candidate.SourceKey, target.SourceKey);
    }

    [Fact]
    public void Describe_ReportsDiscoveryCountsAndStrategies()
    {
        var body = new FakeRenderer { Material = EmissionMaterial() };
        var candidate = new FakeCandidate { SourceName = "Goblin", VisualRootName = "Visuals" };
        candidate.HitFlashRenderers.Add(body);
        var target = new HighlightTarget(candidate, HighlightKind.Enemy, new FakeRenderResources());

        var description = target.Describe();

        Assert.Equal(
            "enemy 'Goblin' root 'Visuals' [hit-flash list]: found 1 mesh + 0 skinned renderers (0 skipped) -> 1 highlighted (1 emission, 0 overlay), shaders: Shader Graphs/Character",
            description);
    }
}
