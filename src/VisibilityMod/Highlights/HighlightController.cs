using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace VisibilityMod.Highlights;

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

            // One shared hue per frame, so all rainbow pickups shift together.
            float rainbowHue = Mathf.Repeat(
                Time.unscaledTime / Mathf.Max(0.05f, config.RainbowCycleDuration.Value), 1f);

            foreach (var target in _targets)
            {
                GetHighlight(target.Kind, rainbowHue, out var color, out float intensity);
                target.Apply(color, intensity);
            }
        }
        catch (Exception e)
        {
            LogThrottled(e);
        }
    }

    private static void GetHighlight(HighlightKind kind, float rainbowHue, out Color color, out float intensity)
    {
        var config = Plugin.Config;
        switch (kind)
        {
            case HighlightKind.HealthPotion:
                color = config.GetHealthPotionColor();
                intensity = config.HealthPotionIntensity.Value;
                break;
            case HighlightKind.Scroll:
                color = config.GetScrollColor();
                intensity = config.ScrollIntensity.Value;
                break;
            case HighlightKind.Magnet:
                color = config.GetMagnetColor();
                intensity = config.MagnetIntensity.Value;
                break;
            case HighlightKind.Ally:
                color = config.GetAllyColor();
                intensity = config.Intensity.Value;
                break;
            default:
                color = config.GetEnemyColor();
                intensity = config.Intensity.Value;
                break;
        }

        intensity = Mathf.Max(0f, intensity);

        if (config.IsRainbowEnabled(kind))
        {
            // Rotate the hue but keep the configured saturation/brightness.
            Color.RGBToHSV(color, out _, out float saturation, out float value);
            color = Color.HSVToRGB(rainbowHue, saturation, value);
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
                    AddTarget(enemy, root, HighlightKind.Enemy);
                }
            }
        }
        else
        {
            RemoveTargets(HighlightKind.Enemy);
        }

        if (config.HighlightAllies.Value)
        {
            foreach (var player in UnityEngine.Object.FindObjectsOfType<PlayerMotor>())
            {
                if (player == null)
                    continue;
                if (!config.HighlightLocalPlayer.Value && player.IsOwner)
                    continue;

                AddTarget(player, player.transform, HighlightKind.Ally);
            }
        }
        else
        {
            RemoveTargets(HighlightKind.Ally);
        }

        if (config.HighlightHealthPotions.Value)
        {
            foreach (var potion in UnityEngine.Object.FindObjectsOfType<HealthPickup>())
            {
                if (potion == null)
                    continue;

                // Only the bottle itself, not the ground circle/respawn cylinder effects.
                var root = potion.transform.Find("Visual");
                AddTarget(potion, root != null ? root : potion.transform, HighlightKind.HealthPotion);
            }
        }
        else
        {
            RemoveTargets(HighlightKind.HealthPotion);
        }

        if (config.HighlightScrolls.Value)
        {
            foreach (var chest in UnityEngine.Object.FindObjectsOfType<ArtifactChestWithPickup>())
            {
                if (chest == null)
                    continue;
                // Chests that are also enemies (cursed/mimic chests) keep their enemy highlight.
                if (chest.GetComponentInParent<Enemy>() != null)
                    continue;

                AddTarget(chest, chest.transform, HighlightKind.Scroll);
            }

            foreach (var scroll in UnityEngine.Object.FindObjectsOfType<ArtifactPickUp>())
            {
                if (scroll == null)
                    continue;
                if (scroll.GetComponentInParent<ArtifactChestWithPickup>() != null)
                    continue; // already covered through its chest
                if (scroll.GetComponentInParent<Enemy>() != null)
                    continue;

                AddTarget(scroll, scroll.transform, HighlightKind.Scroll);
            }
        }
        else
        {
            RemoveTargets(HighlightKind.Scroll);
        }

        if (config.HighlightMagnets.Value)
        {
            foreach (var magnet in UnityEngine.Object.FindObjectsOfType<MagnetPickup>())
            {
                if (magnet == null)
                    continue;

                // Only the magnet model itself (core + rim), not any ground effects.
                var root = magnet.transform.Find("Magnet_ROOT");
                AddTarget(magnet, root != null ? root : magnet.transform, HighlightKind.Magnet);
            }
        }
        else
        {
            RemoveTargets(HighlightKind.Magnet);
        }

        if (_targets.Count != _lastTrackedCount)
        {
            _lastTrackedCount = _targets.Count;
            int enemies = 0, allies = 0, potions = 0, scrolls = 0, magnets = 0;
            foreach (var target in _targets)
            {
                switch (target.Kind)
                {
                    case HighlightKind.Enemy: enemies++; break;
                    case HighlightKind.Ally: allies++; break;
                    case HighlightKind.HealthPotion: potions++; break;
                    case HighlightKind.Scroll: scrolls++; break;
                    case HighlightKind.Magnet: magnets++; break;
                }
            }

            Plugin.Log.LogInfo($"Tracking {_targets.Count} objects ({enemies} enemies, {allies} allies, {potions} health potions, {scrolls} scrolls, {magnets} magnets).");
        }
    }

    private void AddTarget(Component source, Transform visualRoot, HighlightKind kind)
    {
        if (source == null || visualRoot == null)
            return;

        foreach (var target in _targets)
        {
            if (target.Source == source && target.Kind == kind)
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

        var created = new HighlightTarget(source, visualRoot, kind);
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

    private void RemoveTargets(HighlightKind kind)
    {
        for (int i = _targets.Count - 1; i >= 0; i--)
        {
            if (_targets[i].Kind != kind)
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
