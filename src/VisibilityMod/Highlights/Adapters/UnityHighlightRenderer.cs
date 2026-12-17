using UnityEngine;
using UnityEngine.Rendering;

namespace VisibilityMod.Highlights;

/// <summary>Thin Renderer adapter implementing the core's <see cref="IHighlightRenderer"/> port.</summary>
internal sealed class UnityHighlightRenderer : IHighlightRenderer
{
    public UnityHighlightRenderer(Renderer renderer)
    {
        Raw = renderer;
    }

    public Renderer Raw { get; }

    public HighlightRendererKind Kind =>
        Raw.TryCast<SkinnedMeshRenderer>() != null ? HighlightRendererKind.SkinnedMesh : HighlightRendererKind.Mesh;

    public string GameObjectName => Raw.gameObject.name;
    public bool Exists => Raw != null;
    public bool Enabled
    {
        get => Raw.enabled;
        set => Raw.enabled = value;
    }

    public bool IsActiveInHierarchy => Raw.gameObject.activeInHierarchy;

    public IHighlightMaterial SharedMaterial
    {
        get
        {
            var material = Raw.sharedMaterial;
            return material != null ? new UnityHighlightMaterial(material) : null;
        }
    }

    public int SharedMaterialCount => Raw.sharedMaterials.Length;

    public IHighlightPropertyBlock CreatePropertyBlock()
    {
        return new UnityMaterialPropertyBlock();
    }

    public void GetPropertyBlock(IHighlightPropertyBlock block)
    {
        Raw.GetPropertyBlock(((UnityMaterialPropertyBlock)block).Block);
    }

    public void SetPropertyBlock(IHighlightPropertyBlock block)
    {
        Raw.SetPropertyBlock(((UnityMaterialPropertyBlock)block).Block);
    }

    public IHighlightRenderer CreateOverlay(IHighlightMaterial material)
    {
        var unityMaterial = material as UnityHighlightMaterial;
        if (unityMaterial == null || unityMaterial.Material == null)
            return null;

        var overlayObject = new GameObject(HighlightTarget.OverlayName);
        overlayObject.transform.SetParent(Raw.transform, false);
        overlayObject.layer = Raw.gameObject.layer;

        Renderer overlay;
        var skinned = Raw.TryCast<SkinnedMeshRenderer>();
        if (skinned != null)
        {
            var clone = overlayObject.AddComponent<SkinnedMeshRenderer>();
            clone.sharedMesh = skinned.sharedMesh;
            clone.bones = skinned.bones; // share the animated skeleton
            clone.rootBone = skinned.rootBone;
            clone.quality = skinned.quality;
            clone.updateWhenOffscreen = skinned.updateWhenOffscreen;
            clone.localBounds = skinned.localBounds;
            overlay = clone;
        }
        else
        {
            var sourceFilter = Raw.GetComponent<MeshFilter>();
            if (sourceFilter == null || sourceFilter.sharedMesh == null)
            {
                Object.Destroy(overlayObject);
                return null;
            }

            overlayObject.AddComponent<MeshFilter>().sharedMesh = sourceFilter.sharedMesh;
            overlay = overlayObject.AddComponent<MeshRenderer>();
        }

        int materialCount = Mathf.Max(1, Raw.sharedMaterials.Length);
        var materials = new Material[materialCount];
        for (int i = 0; i < materials.Length; i++)
            materials[i] = unityMaterial.Material;
        overlay.sharedMaterials = materials;

        overlay.shadowCastingMode = ShadowCastingMode.Off;
        overlay.receiveShadows = false;
        overlay.lightProbeUsage = LightProbeUsage.Off;
        overlay.reflectionProbeUsage = ReflectionProbeUsage.Off;
        overlay.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        overlay.enabled = Raw.enabled;

        return new UnityHighlightRenderer(overlay);
    }

    public void Destroy()
    {
        Object.Destroy(Raw.gameObject);
    }
}
