using System;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using VisibilityMod.Highlights.Sources;
using VisibilityMod.Lines;

namespace VisibilityMod.Highlights;

/// <summary>
/// Owns the highlight lifecycle: hotkeys, the once-per-frame apply (right before camera
/// rendering) and the periodic rescan. The actual discovery of each kind of object lives
/// in the <see cref="HighlightSource"/> implementations, one per category.
/// </summary>
public class HighlightController : MonoBehaviour
{
    public static HighlightController Instance { get; private set; }

    private readonly HighlightSource[] _sources =
    {
        new EnemyHighlightSource(),
        new AllyHighlightSource(),
        new HealthPotionHighlightSource(),
        new ScrollHighlightSource(),
        new MagnetHighlightSource(),
    };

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

            foreach (var source in _sources)
                source.Apply(config, rainbowHue);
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
        var config = Plugin.Config;
        foreach (var source in _sources)
            source.Rescan(config);

        LogTrackingCounts();
    }

    private void LogTrackingCounts()
    {
        int total = 0;
        foreach (var source in _sources)
            total += source.Count;

        if (total == _lastTrackedCount)
            return;
        _lastTrackedCount = total;

        var parts = new System.Text.StringBuilder();
        foreach (var source in _sources)
        {
            if (parts.Length > 0)
                parts.Append(", ");
            parts.Append(source.Count).Append(' ').Append(source.DisplayName);
        }

        Plugin.Log.LogInfo($"Tracking {total} objects ({parts}).");
    }

    private void ClearTargets()
    {
        foreach (var source in _sources)
            source.ClearTargets();
        _lastTrackedCount = -1;
    }

    private void DumpDiagnostics()
    {
        Plugin.Log.LogInfo("--- Visibility Mod diagnostics ---");
        Plugin.Log.LogInfo($"Enabled: {Plugin.Config.Enabled.Value}");
        Plugin.Log.LogInfo($"Additive overlay shader: {(HighlightMaterials.AdditiveShader != null ? HighlightMaterials.AdditiveShader.name : "<none>")}");

        foreach (var source in _sources)
        {
            Plugin.Log.LogInfo($"{source.DisplayName}: {source.Count} tracked");
            source.DumpDiagnostics();
        }

        if (WorldLineController.Instance != null)
            WorldLineController.Instance.DumpDiagnostics();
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
