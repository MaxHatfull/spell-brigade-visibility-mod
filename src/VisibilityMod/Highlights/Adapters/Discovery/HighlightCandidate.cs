using System.Collections.Generic;
using UnityEngine;
using VisibilityMod.Highlights;

namespace VisibilityMod.Highlights.Adapters.Discovery;

/// <summary>Thin adapter over one discovered game object and its visual root.</summary>
internal sealed class HighlightCandidate : IHighlightCandidate
{
    private readonly Component _source;
    private readonly Transform _visualRoot;

    public HighlightCandidate(Component source, Transform visualRoot)
    {
        _source = source;
        _visualRoot = visualRoot;
    }

    public object SourceKey => _source;
    public string SourceName => _source.name;
    public string VisualRootName => _visualRoot.name;
    public bool IsAlive => _source != null && _visualRoot != null;

    public IReadOnlyList<IHighlightRenderer> FindHitFlashRenderers()
    {
        var result = new List<IHighlightRenderer>();
        var hitEffects = _visualRoot.GetComponentsInChildren<HitEffectVisualizer>(true);
        if (hitEffects.Length == 0 && _source != null)
            hitEffects = _source.GetComponentsInChildren<HitEffectVisualizer>(true);

        foreach (var hitEffect in hitEffects)
        {
            if (hitEffect == null || hitEffect.flashableRenderers == null)
                continue;

            foreach (var renderer in hitEffect.flashableRenderers)
            {
                if (renderer != null)
                    result.Add(new UnityHighlightRenderer(renderer));
            }
        }

        return result;
    }

    public IReadOnlyList<IHighlightRenderer> FindMeshRenderers()
    {
        var result = new List<IHighlightRenderer>();
        foreach (var renderer in _visualRoot.GetComponentsInChildren<MeshRenderer>(true))
            result.Add(new UnityHighlightRenderer(renderer));
        return result;
    }

    public IReadOnlyList<IHighlightRenderer> FindSkinnedRenderers()
    {
        var result = new List<IHighlightRenderer>();
        foreach (var renderer in _visualRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            result.Add(new UnityHighlightRenderer(renderer));
        return result;
    }

    public IReadOnlyList<string> GetTransformNamesUntilVisualRoot(IHighlightRenderer renderer)
    {
        var result = new List<string>();
        if (renderer is not UnityHighlightRenderer unityRenderer)
            return result;

        var current = unityRenderer.Raw.transform;
        while (current != null && current != _visualRoot)
        {
            result.Add(current.name);
            current = current.parent;
        }

        return result;
    }
}
