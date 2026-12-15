using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace VisibilityMod;

/// <summary>
/// Injected MonoBehaviour that discovers characters and keeps their highlights up to date.
/// </summary>
public class HighlightController : MonoBehaviour
{
    public static HighlightController Instance { get; private set; }

    private readonly List<HighlightTarget> _targets = new();
    private float _nextScan;
    private int _loggedErrors;
    private bool _loggedFirstUpdate;
    private int _lastTrackedCount = -1;
    private int _lastApplyFrame = -1;
    private int _lastCameraCallbackFrame = -1;
    private bool _srpCallbackLogged;

    public HighlightController(IntPtr pointer) : base(pointer)
    {
    }

    private void Awake()
    {
        Instance = this;
        RenderPipelineManager.beginCameraRendering += (Action<ScriptableRenderContext, Camera>)OnBeginCameraRendering;
        Plugin.Log.LogInfo("Highlight controller initialised.");
    }

    private void OnDestroy()
    {
        RenderPipelineManager.beginCameraRendering -= (Action<ScriptableRenderContext, Camera>)OnBeginCameraRendering;
        ClearTargets();
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        try
        {
            if (!_loggedFirstUpdate)
            {
                _loggedFirstUpdate = true;
                Plugin.Log.LogInfo("Highlight controller Update loop running.");
            }

            HandleHotkeys();

            if (!Plugin.Config.Enabled.Value)
            {
                if (_targets.Count > 0)
                    ClearTargets();
                return;
            }

            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + Mathf.Max(0.1f, Plugin.Config.RescanInterval.Value);
                Rescan();
            }
        }
        catch (Exception e)
        {
            LogThrottled(e);
        }
    }

    private void LateUpdate()
    {
        // Fallback for when the SRP callback is not firing; otherwise the highlight is
        // (re)applied in OnBeginCameraRendering, after all game scripts had their turn.
        if (_lastCameraCallbackFrame < Time.frameCount - 1)
            ApplyHighlights();
    }

    private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        _lastCameraCallbackFrame = Time.frameCount;
        if (!_srpCallbackLogged)
        {
            _srpCallbackLogged = true;
            Plugin.Log.LogInfo("Applying highlights just before camera rendering (SRP callback active).");
        }

        ApplyHighlights();
    }

    private void ApplyHighlights()
    {
        if (_lastApplyFrame == Time.frameCount || !Plugin.Config.Enabled.Value)
            return;
        _lastApplyFrame = Time.frameCount;

        try
        {
            var config = Plugin.Config;
            var enemyColor = config.GetEnemyColor();
            var allyColor = config.GetAllyColor();
            float intensity = Mathf.Max(0f, config.Intensity.Value);

            foreach (var target in _targets)
                target.Apply(target.IsEnemy ? enemyColor : allyColor, intensity);
        }
        catch (Exception e)
        {
            LogThrottled(e);
        }
    }

    private void HandleHotkeys()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard[Plugin.Config.GetToggleKey()].wasPressedThisFrame)
        {
            Plugin.Config.Enabled.Value = !Plugin.Config.Enabled.Value;
            Plugin.Log.LogInfo($"Highlights {(Plugin.Config.Enabled.Value ? "enabled" : "disabled")}.");
            if (!Plugin.Config.Enabled.Value)
                ClearTargets();
        }

        if (keyboard[Plugin.Config.GetDumpKey()].wasPressedThisFrame)
            DumpDiagnostics();
    }

    private void Rescan()
    {
        PruneDeadTargets();
        var config = Plugin.Config;

        if (config.HighlightEnemies.Value)
        {
            var enemies = Enemy.AllEnemies;
            if (enemies != null)
            {
                foreach (var enemy in enemies)
                {
                    if (enemy == null)
                        continue;

                    var root = enemy.visualsRoot != null ? enemy.visualsRoot : enemy.transform;
                    AddTarget(enemy, root, true);
                }
            }
        }
        else
        {
            RemoveTargets(true);
        }

        if (config.HighlightAllies.Value)
        {
            foreach (var player in UnityEngine.Object.FindObjectsOfType<PlayerMotor>())
            {
                if (player == null)
                    continue;
                if (!config.HighlightLocalPlayer.Value && player.IsOwner)
                    continue;

                AddTarget(player, player.transform, false);
            }
        }
        else
        {
            RemoveTargets(false);
        }

        if (_targets.Count != _lastTrackedCount)
        {
            _lastTrackedCount = _targets.Count;
            int enemies = 0;
            foreach (var target in _targets)
            {
                if (target.IsEnemy)
                    enemies++;
            }

            Plugin.Log.LogInfo($"Tracking {_targets.Count} characters ({enemies} enemies, {_targets.Count - enemies} allies).");
        }
    }

    private void AddTarget(Component source, Transform visualRoot, bool isEnemy)
    {
        if (source == null || visualRoot == null)
            return;

        foreach (var target in _targets)
        {
            if (target.Source == source && target.IsEnemy == isEnemy)
            {
                // Visuals can be instantiated after the character itself; keep retrying
                // until we actually found renderers to highlight.
                if (target.RendererCount == 0)
                {
                    target.Rebuild();
                    if (target.RendererCount > 0)
                        Plugin.Log.LogInfo(target.Describe());
                }
                return;
            }
        }

        var created = new HighlightTarget(source, visualRoot, isEnemy);
        _targets.Add(created);
        if (created.RendererCount > 0)
            Plugin.Log.LogInfo(created.Describe());
        else
            Plugin.Log.LogWarning($"No highlightable renderers yet for '{source.name}' under '{visualRoot.name}'.");
    }

    private void PruneDeadTargets()
    {
        for (int i = _targets.Count - 1; i >= 0; i--)
        {
            if (_targets[i].IsAlive)
                continue;

            _targets[i].Clear();
            _targets.RemoveAt(i);
        }
    }

    private void RemoveTargets(bool enemies)
    {
        for (int i = _targets.Count - 1; i >= 0; i--)
        {
            if (_targets[i].IsEnemy != enemies)
                continue;

            _targets[i].Clear();
            _targets.RemoveAt(i);
        }
    }

    private void ClearTargets()
    {
        foreach (var target in _targets)
            target.Clear();
        _targets.Clear();
    }

    private void DumpDiagnostics()
    {
        Plugin.Log.LogInfo($"--- Visibility Mod diagnostics ---");
        Plugin.Log.LogInfo($"Enabled: {Plugin.Config.Enabled.Value}, tracked characters: {_targets.Count}");
        Plugin.Log.LogInfo($"Additive overlay shader: {(HighlightMaterials.AdditiveShader != null ? HighlightMaterials.AdditiveShader.name : "<none>")}");

        int shown = 0;
        foreach (var target in _targets)
        {
            if (shown++ >= 8)
            {
                Plugin.Log.LogInfo($"... and {_targets.Count - shown + 1} more");
                break;
            }

            Plugin.Log.LogInfo(target.IsAlive ? target.Describe() : "<dead target>");
        }
    }

    [HideFromIl2Cpp]
    private void LogThrottled(Exception e)
    {
        if (_loggedErrors++ >= 5)
            return;

        Plugin.Log.LogError($"Highlight controller error: {e}");
        if (_loggedErrors == 5)
            Plugin.Log.LogError("Further highlight errors will be suppressed.");
    }
}
