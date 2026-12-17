using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VisibilityMod.Highlights;

/// <summary>
/// Tracks one character (enemy or allied wizard) and applies an additive highlight
/// to its body renderers, either through the shader's own emission output or through
/// a duplicate overlay renderer that shares the original mesh/bones.
/// </summary>
internal sealed class HighlightTarget : IHighlightTarget
{
    public const string OverlayName = "__VMHighlight";

    private sealed class Entry
    {
        public Renderer Source;
        public Material SourceMaterial;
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
    public object SourceKey => Source;
    public HighlightKind Kind { get; }
    public bool IsEnemy => Kind == HighlightKind.Enemy;
    public Transform VisualRoot { get; private set; }

    public int RendererCount => _entries.Count;
    public int MeshRendererCount { get; private set; }
    public int SkinnedRendererCount { get; private set; }
    public int SkippedEffectCount { get; private set; }
    public bool UsedHitFlashList { get; private set; }

    public HighlightTarget(Component source, Transform visualRoot, HighlightKind kind)
    {
        Source = source;
        Kind = kind;
        VisualRoot = visualRoot;
        Rebuild();
    }

    public bool IsAlive => Source != null && VisualRoot != null;

    public void Rebuild()
    {
        Clear();
        if (!IsAlive)
            return;

        // Characters: prefer the exact set of body renderers the game itself flashes on hit.
        // This keeps ability/attack VFX (cones, circles, ...) out of the highlight.
        if (TryBuildFromHitFlashRenderers())
            return;

        // Query the concrete renderer types directly: GetComponentsInChildren<Renderer>()
        // can hand back base-typed IL2CPP wrappers, which breaks 'is MeshRenderer' checks.
        foreach (var renderer in VisualRoot.GetComponentsInChildren<MeshRenderer>(true))
        {
            MeshRendererCount++;
            AddRenderer(renderer);
        }

        foreach (var renderer in VisualRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            SkinnedRendererCount++;
            AddRenderer(renderer);
        }
    }

    private bool TryBuildFromHitFlashRenderers()
    {
        if (Kind != HighlightKind.Enemy && Kind != HighlightKind.Ally)
            return false;

        var hitEffects = VisualRoot.GetComponentsInChildren<HitEffectVisualizer>(true);
        if (hitEffects.Length == 0 && Source != null)
            hitEffects = Source.GetComponentsInChildren<HitEffectVisualizer>(true);

        int added = 0;
        foreach (var hitEffect in hitEffects)
        {
            if (hitEffect == null || hitEffect.flashableRenderers == null)
                continue;

            foreach (var renderer in hitEffect.flashableRenderers)
            {
                if (renderer == null)
                    continue;

                if (renderer.TryCast<SkinnedMeshRenderer>() != null)
                    SkinnedRendererCount++;
                else
                    MeshRendererCount++;

                AddRenderer(renderer);
                added++;
            }
        }

        UsedHitFlashList = added > 0;
        return UsedHitFlashList;
    }

    private void AddRenderer(Renderer renderer)
    {
        if (renderer == null)
            return;
        if (renderer.gameObject.name.StartsWith(OverlayName))
            return; // never highlight our own overlays
        if (IsEffectRenderer(renderer.transform))
        {
            SkippedEffectCount++;
            return;
        }

        var entry = CreateEntry(renderer);
        if (entry != null)
            _entries.Add(entry);
        else
            SkippedEffectCount++;
    }

    /// <summary>Skips particle/spell/effect subtrees so only the character body is highlighted.</summary>
    private bool IsEffectRenderer(Transform transform)
    {
        var current = transform;
        while (current != null && current != VisualRoot)
        {
            string name = current.name;
            if (name.EndsWith("Visualizer") || name.EndsWith("Effects") || name == "VFX" ||
                name.StartsWith("Ps_") || name.StartsWith("PS_") || name.StartsWith("Effect_"))
                return true;

            current = current.parent;
        }

        return false;
    }

    private Entry CreateEntry(Renderer renderer)
    {
        var entry = new Entry { Source = renderer };
        var material = renderer.sharedMaterial;
        entry.SourceMaterial = material;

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
        // For characters, never do this for transparent materials: duplicating large
        // translucent VFX (boss ability cones/circles) additively would wash out the screen.
        // Pickups (potions, scrolls) are small and keep the old behaviour.
        if ((Kind == HighlightKind.Enemy || Kind == HighlightKind.Ally) && IsTransparent(material))
            return null;

        entry.OverlayMaterial = HighlightMaterials.CreateOverlayMaterial(material, Color.white);
        entry.OverlayUsesClonedMaterial = HighlightMaterials.SupportsBlendOverride(material);
        entry.Overlay = CreateOverlayRenderer(renderer, entry.OverlayMaterial);
        return entry;
    }

    private static bool IsTransparent(Material material)
    {
        if (material == null)
            return false;

        int queue = material.renderQueue >= 0 ? material.renderQueue : material.shader.renderQueue;
        return queue >= (int)RenderQueue.Transparent;
    }

    private static Renderer CreateOverlayRenderer(Renderer source, Material material)
    {
        if (material == null)
            return null;

        var overlayObject = new GameObject(OverlayName);
        overlayObject.transform.SetParent(source.transform, false);
        overlayObject.layer = source.gameObject.layer;

        Renderer overlay;
        var skinned = source.TryCast<SkinnedMeshRenderer>();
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

    public void Apply(ColorRgba color, float intensity)
    {
        if (!IsAlive)
            return;

        // Some enemies swap materials/renderers for special states (burrowing, shields, ...).
        // Re-evaluate the strategy when that happens instead of highlighting a stale material.
        if (MaterialsChanged())
            Rebuild();

        var scaled = HighlightMath.ScaleForHighlight(color, intensity);
        var highlight = new Color(scaled.R, scaled.G, scaled.B, scaled.A);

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

    private bool MaterialsChanged()
    {
        foreach (var entry in _entries)
        {
            if (entry.Source == null || entry.Source.sharedMaterial != entry.SourceMaterial)
                return true;
        }

        return false;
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
        MeshRendererCount = 0;
        SkinnedRendererCount = 0;
        SkippedEffectCount = 0;
        UsedHitFlashList = false;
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

        string discovery = (Kind == HighlightKind.Enemy || Kind == HighlightKind.Ally)
            ? (UsedHitFlashList ? "hit-flash list" : "renderer scan")
            : "pickup scan";

        return $"{Kind.ToString().ToLowerInvariant()} '{Source.name}' root '{VisualRoot.name}' [{discovery}]: " +
               $"found {MeshRendererCount} mesh + {SkinnedRendererCount} skinned renderers " +
               $"({SkippedEffectCount} skipped) -> {_entries.Count} highlighted " +
               $"({emission} emission, {overlay} overlay), shaders: {string.Join(", ", shaders)}";
    }
}
