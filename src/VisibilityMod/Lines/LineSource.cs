using System.Collections.Generic;
using UnityEngine;

namespace VisibilityMod.Lines;

/// <summary>
/// One category of things to draw lines to (pings, objective markers, ...).
/// A source only tracks its active targets and describes its style; the shared
/// <see cref="WorldLineController"/> owns the actual LineRenderer/material drawing.
/// </summary>
internal abstract class LineSource
{
    private readonly List<LineTarget> _targets = new();

    protected LineSource(string displayName)
    {
        DisplayName = displayName;
    }

    public string DisplayName { get; }
    public int Count => _targets.Count;
    public IReadOnlyList<LineTarget> Targets => _targets;

    /// <summary>Whether this source should currently be drawn (from config).</summary>
    public abstract bool IsEnabled(ModConfig config);

    /// <summary>The configured color/intensity/width/offsets for this source.</summary>
    public abstract LineStyle GetStyle(ModConfig config);

    /// <summary>Advance source-specific lifetime tracking. Runs every frame even while disabled.</summary>
    public virtual void Tick(ModConfig config, float unscaledTime)
    {
    }

    /// <summary>
    /// Whether a tracked target should actually be drawn right now. Sources that mirror a
    /// game indicator (such as a ScreenPointer) override this so lines only appear while
    /// that indicator is visible.
    /// </summary>
    public virtual bool IsTargetVisible(LineTarget line) => true;

    public virtual void DumpDiagnostics()
    {
        foreach (var line in _targets)
        {
            var target = line.Target;
            string name = target != null ? target.name : "<destroyed>";
            string renderer = line.Renderer == null ? "none" : (line.Renderer.enabled ? "enabled" : "disabled");
            Plugin.Log.LogInfo($"  '{name}' visible={IsTargetVisible(line)} renderer={renderer}");
        }
    }

    /// <summary>Drops targets whose Unity transform has been destroyed.</summary>
    public void PruneDeadTargets()
    {
        for (int i = _targets.Count - 1; i >= 0; i--)
        {
            if (_targets[i].Target != null)
                continue;

            RemoveAt(i);
        }
    }

    /// <summary>Destroys line visuals but keeps tracking targets (used while disabled/hidden).</summary>
    public void HideAllVisuals()
    {
        foreach (var target in _targets)
            target.DestroyVisual();
    }

    public void ClearTargets()
    {
        for (int i = 0; i < _targets.Count; i++)
            _targets[i].DestroyVisual();
        _targets.Clear();
    }

    protected LineTarget FindByOwner(object owner)
    {
        if (owner == null)
            return null;

        foreach (var target in _targets)
        {
            if (ReferenceEquals(target.Owner, owner))
                return target;
        }

        return null;
    }

    protected LineTarget FindByTransform(Transform transform)
    {
        if (transform == null)
            return null;

        foreach (var target in _targets)
        {
            if (target.Target == transform)
                return target;
        }

        return null;
    }

    protected LineTarget AddTarget(Transform target, object owner = null, float expiresAt = float.PositiveInfinity)
    {
        if (target == null)
            return null;

        var existing = owner != null ? FindByOwner(owner) : FindByTransform(target);
        if (existing != null)
        {
            existing.Target = target;
            existing.ExpiresAt = expiresAt;
            return existing;
        }

        var created = new LineTarget
        {
            Target = target,
            Owner = owner,
            ExpiresAt = expiresAt,
        };
        _targets.Add(created);
        return created;
    }

    protected bool RemoveTarget(Transform target)
    {
        for (int i = 0; i < _targets.Count; i++)
        {
            if (_targets[i].Target != target)
                continue;

            RemoveAt(i);
            return true;
        }

        return false;
    }

    protected void RemoveAt(int index)
    {
        _targets[index].DestroyVisual();
        _targets.RemoveAt(index);
    }
}
