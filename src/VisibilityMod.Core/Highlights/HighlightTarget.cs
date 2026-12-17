using System.Collections.Generic;

namespace VisibilityMod.Highlights;

/// <summary>
/// Tracks one highlightable object and applies a highlight to its renderers,
/// either through the shader's own emission output or through a duplicate
/// overlay renderer that shares the original mesh/bones. All engine access goes
/// through the highlight ports so the strategy logic can be tested offline.
/// </summary>
public sealed class HighlightTarget : IHighlightTarget
{
    public const string OverlayName = "__VMHighlight";

    private sealed class Entry
    {
        public IHighlightRenderer Source;
        public IHighlightMaterial SourceMaterial;
        public bool UseEmission;
        public string EmissionColorProperty;
        public string EmissionMapProperty;
        public IHighlightPropertyBlock Block;
        public IHighlightRenderer Overlay;
        public IHighlightMaterial OverlayMaterial;
        public bool OverlayUsesClonedMaterial;
    }

    private readonly IHighlightCandidate _candidate;
    private readonly IHighlightRenderResources _resources;
    private readonly List<Entry> _entries = new();
    private IHighlightPropertyBlock _syncBlock;

    public HighlightTarget(IHighlightCandidate candidate, HighlightKind kind, IHighlightRenderResources resources)
    {
        _candidate = candidate;
        _resources = resources;
        Kind = kind;
        Rebuild();
    }

    public object SourceKey => _candidate.SourceKey;
    public HighlightKind Kind { get; }
    public bool IsEnemy => Kind == HighlightKind.Enemy;
    public bool IsAlive => _candidate.IsAlive;

    public int RendererCount => _entries.Count;
    public int MeshRendererCount { get; private set; }
    public int SkinnedRendererCount { get; private set; }
    public int SkippedEffectCount { get; private set; }
    public bool UsedHitFlashList { get; private set; }

    public void Rebuild()
    {
        Clear();
        if (!IsAlive)
            return;

        // Characters: prefer the exact set of body renderers the game itself flashes on hit.
        // This keeps ability/attack VFX (cones, circles, ...) out of the highlight.
        if (TryBuildFromHitFlashRenderers())
            return;

        foreach (var renderer in _candidate.FindMeshRenderers())
        {
            MeshRendererCount++;
            AddRenderer(renderer);
        }

        foreach (var renderer in _candidate.FindSkinnedRenderers())
        {
            SkinnedRendererCount++;
            AddRenderer(renderer);
        }
    }

    private bool TryBuildFromHitFlashRenderers()
    {
        if (Kind != HighlightKind.Enemy && Kind != HighlightKind.Ally)
            return false;

        var hitRenderers = _candidate.FindHitFlashRenderers();
        int added = 0;
        if (hitRenderers != null)
        {
            foreach (var renderer in hitRenderers)
            {
                if (renderer == null)
                    continue;

                if (renderer.Kind == HighlightRendererKind.SkinnedMesh)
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

    private void AddRenderer(IHighlightRenderer renderer)
    {
        if (renderer == null || !renderer.Exists)
            return;
        if (renderer.GameObjectName.StartsWith(OverlayName))
            return; // never highlight our own overlays
        if (IsEffectRenderer(renderer))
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
    private bool IsEffectRenderer(IHighlightRenderer renderer)
    {
        var names = _candidate.GetTransformNamesUntilVisualRoot(renderer);
        if (names == null)
            return false;

        foreach (string name in names)
        {
            if (name == null)
                continue;

            if (name.EndsWith("Visualizer") || name.EndsWith("Effects") || name == "VFX" ||
                name.StartsWith("Ps_") || name.StartsWith("PS_") || name.StartsWith("Effect_"))
                return true;
        }

        return false;
    }

    private Entry CreateEntry(IHighlightRenderer renderer)
    {
        var entry = new Entry { Source = renderer };
        var material = renderer.SharedMaterial;
        entry.SourceMaterial = material;

        if (HighlightMaterialHelper.TryGetEmissionProperties(material, out string colorProperty, out string mapProperty))
        {
            // Preferred path: drive the shader's own emission. This is additive by nature,
            // needs no extra draw calls and always follows the game's animation.
            entry.UseEmission = true;
            entry.EmissionColorProperty = colorProperty;
            entry.EmissionMapProperty = mapProperty;
            entry.Block = renderer.CreatePropertyBlock();
            return entry;
        }

        // Fallback: draw the same mesh/bones a second time with an additive material.
        // For characters, never do this for transparent materials: duplicating large
        // translucent VFX (boss ability cones/circles) additively would wash out the screen.
        // Pickups (potions, scrolls) are small and keep the old behaviour.
        if ((Kind == HighlightKind.Enemy || Kind == HighlightKind.Ally) && IsTransparent(material))
            return null;

        entry.OverlayMaterial = HighlightMaterialHelper.CreateOverlayMaterial(
            material,
            new ColorRgba(1f, 1f, 1f, 1f),
            _resources);
        entry.OverlayUsesClonedMaterial = HighlightMaterialHelper.SupportsBlendOverride(material);
        entry.Overlay = entry.OverlayMaterial != null
            ? renderer.CreateOverlay(entry.OverlayMaterial)
            : null;
        return entry;
    }

    private static bool IsTransparent(IHighlightMaterial material)
    {
        if (material == null)
            return false;

        int queue = material.RenderQueue >= 0 ? material.RenderQueue : material.ShaderRenderQueue;
        // Keep the original threshold explicit: >= Transparent (3000).
        return queue >= HighlightMaterialHelper.TransparentRenderQueue;
    }

    public void Apply(ColorRgba color, float intensity)
    {
        if (!IsAlive)
            return;

        // Some enemies swap materials/renderers for special states (burrowing, shields, ...).
        // Re-evaluate the strategy when that happens instead of highlighting a stale material.
        if (MaterialsChanged())
            Rebuild();

        var highlight = HighlightMath.ScaleForHighlight(color, intensity);

        foreach (var entry in _entries)
        {
            if (entry.Source == null || !entry.Source.Exists)
                continue;

            if (entry.UseEmission)
            {
                // Merge with whatever the game put in the property block (hit flash, animation...).
                entry.Source.GetPropertyBlock(entry.Block);
                entry.Block.SetColor(entry.EmissionColorProperty, highlight);
                if (entry.EmissionMapProperty != null)
                    entry.Block.SetTexture(entry.EmissionMapProperty, _resources.WhiteTexture);
                entry.Source.SetPropertyBlock(entry.Block);
            }
            else if (entry.Overlay != null && entry.Overlay.Exists)
            {
                entry.Overlay.Enabled = entry.Source.Enabled && entry.Source.IsActiveInHierarchy;
                HighlightMaterialHelper.SetTint(entry.OverlayMaterial, highlight);

                if (entry.OverlayUsesClonedMaterial)
                {
                    // Keep shader-driven animation in sync with the original renderer.
                    _syncBlock ??= entry.Source.CreatePropertyBlock();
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
            if (entry.Source == null || !entry.Source.Exists ||
                !Equals(entry.Source.SharedMaterial, entry.SourceMaterial))
                return true;
        }

        return false;
    }

    public void Clear()
    {
        foreach (var entry in _entries)
        {
            if (entry.UseEmission && entry.Source != null && entry.Source.Exists && entry.Block != null)
            {
                entry.Source.GetPropertyBlock(entry.Block);
                entry.Block.SetColor(entry.EmissionColorProperty, new ColorRgba(0f, 0f, 0f, 0f));
                if (entry.EmissionMapProperty != null)
                {
                    var original = entry.Source.SharedMaterial;
                    IHighlightTexture texture = null;
                    if (original != null && original.HasProperty(entry.EmissionMapProperty))
                        texture = original.GetTexture(entry.EmissionMapProperty);
                    entry.Block.SetTexture(entry.EmissionMapProperty, texture);
                }
                entry.Source.SetPropertyBlock(entry.Block);
            }

            if (entry.Overlay != null && entry.Overlay.Exists)
                entry.Overlay.Destroy();
        }

        _entries.Clear();
        MeshRendererCount = 0;
        SkinnedRendererCount = 0;
        SkippedEffectCount = 0;
        UsedHitFlashList = false;
    }

    public string Describe()
    {
        int emission = 0;
        int overlay = 0;
        var shaders = new HashSet<string>();
        foreach (var entry in _entries)
        {
            if (entry.UseEmission) emission++; else overlay++;
            var material = entry.Source != null && entry.Source.Exists ? entry.Source.SharedMaterial : null;
            if (material != null && material.HasShader && material.ShaderName != null)
                shaders.Add(material.ShaderName);
        }

        string discovery = (Kind == HighlightKind.Enemy || Kind == HighlightKind.Ally)
            ? (UsedHitFlashList ? "hit-flash list" : "renderer scan")
            : "pickup scan";

        return $"{Kind.ToString().ToLowerInvariant()} '{_candidate.SourceName}' root '{_candidate.VisualRootName}' [{discovery}]: " +
               $"found {MeshRendererCount} mesh + {SkinnedRendererCount} skinned renderers " +
               $"({SkippedEffectCount} skipped) -> {_entries.Count} highlighted " +
               $"({emission} emission, {overlay} overlay), shaders: {string.Join(", ", shaders)}";
    }
}
