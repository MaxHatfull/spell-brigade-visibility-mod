using System;
using System.Collections.Generic;

namespace VisibilityMod.Highlights;

/// <summary>Owns a source's tracked targets and their add/prune/apply lifecycle.</summary>
public sealed class HighlightTargetList<TTarget>
    where TTarget : class, IHighlightTarget
{
    private readonly List<TTarget> _targets = new();

    public int Count => _targets.Count;
    public IReadOnlyList<TTarget> Targets => _targets;

    public TTarget Find(object sourceKey)
    {
        foreach (var target in _targets)
        {
            if (Equals(target.SourceKey, sourceKey))
                return target;
        }

        return null;
    }

    public TTarget AddOrUpdate(object sourceKey, Func<TTarget> factory, out bool created, out bool rebuilt)
    {
        created = false;
        rebuilt = false;

        var existing = Find(sourceKey);
        if (existing != null)
        {
            if (existing.RendererCount == 0)
            {
                existing.Rebuild();
                rebuilt = true;
            }

            return existing;
        }

        var target = factory();
        if (target == null)
            return null;

        _targets.Add(target);
        created = true;
        return target;
    }

    public void Prune()
    {
        for (int i = _targets.Count - 1; i >= 0; i--)
        {
            if (_targets[i].IsAlive)
                continue;

            _targets[i].Clear();
            _targets.RemoveAt(i);
        }
    }

    public void Apply(ColorRgba color, float intensity)
    {
        foreach (var target in _targets)
            target.Apply(color, intensity);
    }

    public void Clear()
    {
        foreach (var target in _targets)
            target.Clear();
        _targets.Clear();
    }
}
