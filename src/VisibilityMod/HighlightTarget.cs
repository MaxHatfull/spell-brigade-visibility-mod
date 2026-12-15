using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VisibilityMod;

/// <summary>
/// Tracks one character (enemy or allied wizard) and applies an additive highlight
/// to its body renderers, either through the shader's own emission output or through
/// a duplicate overlay renderer that shares the original mesh/bones.
/// </summary>
internal sealed class HighlightTarget
{
    public const string OverlayName = "__VMHighlight";

    private sealed class Entry
    {
        public Renderer Source;
        public bool UseEmission;
        public int EmissionColorId = -1;
        public int EmissionMapId = -1;
        public MaterialPropertyBlock Block;
        public Renderer Overlay;
        public Material OverlayMaterial;
        public bool OverlayUsesClonedMaterial;
    }

    private readonly List<Entry> _entries = new();
    private MaterialPropertyBlock _syncBlock;

    public Component Source { get; }
    public bool IsEnemy { get; }
    public Transform VisualRoot { get; private set; }

    public int RendererCount => _entries.Count;

    public HighlightTarget(Component source, Transform visualRoot, bool isEnemy)
    {
        Source = source;
        IsEnemy = isEnemy;
        VisualRoot = visualRoot;
        Rebuild();
    }

    public bool IsAlive => Source != null && VisualRoot != null;

    public void Rebuild()
    {
        Clear();
        if (!IsAlive)
            return;

        var renderers = VisualRoot.GetComponentsInChildren<Renderer>(false);
        foreach (var renderer in renderers)
        {
            if (renderer == null)
                continue;
            if (renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer)
                continue; // skip particles, trails, lines, VFX
            if (renderer.gameObject.name.StartsWith(OverlayName))
                continue; // never highlight our own overlays

            _entries.Add(CreateEntry(renderer));
        }
    }

    private static Entry CreateEntry(Renderer renderer)
    {
        var entry = new Entry { Source = renderer };
        var material = renderer.sharedMaterial;

        if (HighlightMaterials.TryGetEmissionProperties(material, out int colorId, out int mapId))
        {
            // Preferred path: drive the shader's own emission. This is additive by nature,
            // needs no extra draw calls and always follows the game's animation.
            entry.UseEmission = true;
            entry.EmissionColorId = colorId;
            entry.EmissionMapId = mapId;
            entry.Block = new MaterialPropertyBlock();
            return entry;
        }

        // Fallback: draw the same mesh/bones a second time with an additive material.
        entry.OverlayMaterial = HighlightMaterials.CreateOverlayMaterial(material, Color.white);
        entry.OverlayUsesClonedMaterial = HighlightMaterials.SupportsBlendOverride(material);
        entry.Overlay = CreateOverlayRenderer(renderer, entry.OverlayMaterial);
        return entry;
    }

    private static Renderer CreateOverlayRenderer(Renderer source, Material material)
    {
        if (material == null)
            return null;

        var overlayObject = new GameObject(OverlayName);
        overlayObject.transform.SetParent(source.transform, false);
        overlayObject.layer = source.gameObject.layer;

        Renderer overlay;
        if (source is SkinnedMeshRenderer skinned)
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
            var sourceFilter = source.GetComponent<MeshFilter>();
            if (sourceFilter == null || sourceFilter.sharedMesh == null)
            {
                Object.Destroy(overlayObject);
                return null;
            }

            overlayObject.AddComponent<MeshFilter>().sharedMesh = sourceFilter.sharedMesh;
            overlay = overlayObject.AddComponent<MeshRenderer>();
        }

        int materialCount = Mathf.Max(1, source.sharedMaterials.Length);
        var materials = new Material[materialCount];
        for (int i = 0; i < materials.Length; i++)
            materials[i] = material;
        overlay.sharedMaterials = materials;

        overlay.shadowCastingMode = ShadowCastingMode.Off;
        overlay.receiveShadows = false;
        overlay.lightProbeUsage = LightProbeUsage.Off;
        overlay.reflectionProbeUsage = ReflectionProbeUsage.Off;
        overlay.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        overlay.enabled = source.enabled;
        return overlay;
    }

    public void Apply(Color color, float intensity)
    {
        if (!IsAlive)
            return;

        var highlight = new Color(color.r * intensity, color.g * intensity, color.b * intensity, 1f);

        foreach (var entry in _entries)
        {
            if (entry.Source == null)
                continue;

            if (entry.UseEmission)
            {
                // Merge with whatever the game put in the property block (hit flash, animation...).
                entry.Source.GetPropertyBlock(entry.Block);
                entry.Block.SetColor(entry.EmissionColorId, highlight);
                if (entry.EmissionMapId >= 0)
                    entry.Block.SetTexture(entry.EmissionMapId, Texture2D.whiteTexture);
                entry.Source.SetPropertyBlock(entry.Block);
            }
            else if (entry.Overlay != null)
            {
                entry.Overlay.enabled = entry.Source.enabled && entry.Source.gameObject.activeInHierarchy;
                HighlightMaterials.SetTint(entry.OverlayMaterial, highlight);

                if (entry.OverlayUsesClonedMaterial)
                {
                    // Keep shader-driven animation in sync with the original renderer.
                    _syncBlock ??= new MaterialPropertyBlock();
                    entry.Source.GetPropertyBlock(_syncBlock);
                    entry.Overlay.SetPropertyBlock(_syncBlock);
                }
            }
        }
    }

    public void Clear()
    {
        foreach (var entry in _entries)
        {
            if (entry.UseEmission && entry.Source != null && entry.Block != null)
            {
                entry.Source.GetPropertyBlock(entry.Block);
                entry.Block.SetColor(entry.EmissionColorId, Color.clear);
                if (entry.EmissionMapId >= 0)
                {
                    var original = entry.Source.sharedMaterial;
                    entry.Block.SetTexture(entry.EmissionMapId,
                        original != null && original.HasProperty(entry.EmissionMapId)
                            ? original.GetTexture(entry.EmissionMapId)
                            : null);
                }
                entry.Source.SetPropertyBlock(entry.Block);
            }

            if (entry.Overlay != null)
                Object.Destroy(entry.Overlay.gameObject);
        }

        _entries.Clear();
    }

    public string Describe()
    {
        int emission = 0, overlay = 0;
        var shaders = new HashSet<string>();
        foreach (var entry in _entries)
        {
            if (entry.UseEmission) emission++; else overlay++;
            var material = entry.Source != null ? entry.Source.sharedMaterial : null;
            if (material != null && material.shader != null)
                shaders.Add(material.shader.name);
        }

        return $"{(IsEnemy ? "enemy" : "ally")} '{Source.name}': {_entries.Count} renderers " +
               $"({emission} emission, {overlay} overlay), shaders: {string.Join(", ", shaders)}";
    }
}
