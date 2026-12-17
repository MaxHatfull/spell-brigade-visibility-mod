using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.Rendering;
using VisibilityMod.Highlights;
using VisibilityMod.Lines.Sources;

namespace VisibilityMod.Lines;

/// <summary>
/// Shared world-space line renderer. Every <see cref="LineSource"/> only tracks which
/// transforms should have lines; this controller owns the local player lookup, materials
/// and LineRenderer lifecycle for all sources.
/// </summary>
public class WorldLineController : MonoBehaviour
{
    public static WorldLineController Instance { get; private set; }

    private readonly LineSource[] _sources =
    {
        new PingLineSource(),
        new ObjectiveLineSource(),
    };

    private readonly Dictionary<LineSource, Material> _materials = new();

    private PlayerMotor _localPlayer;
    private float _nextPlayerScan;
    private int _loggedErrors;

    public WorldLineController(IntPtr pointer) : base(pointer)
    {
    }

    private void Awake()
    {
        Instance = this;
        Plugin.Log.LogInfo("World line controller initialised.");
    }

    private void OnDestroy()
    {
        foreach (var source in _sources)
            source.ClearTargets();

        foreach (var material in _materials.Values)
        {
            if (material != null)
                Destroy(material);
        }
        _materials.Clear();

        if (Instance == this)
            Instance = null;
    }

    /// <summary>Called by the Harmony patch whenever anyone performs a ping.</summary>
    public static void NotifyPingPerformed(PingPerformer performer, float visibilityDuration)
    {
        if (Instance != null && Instance._sources[0] is PingLineSource pingSource)
            pingSource.NotifyPingPerformed(performer, visibilityDuration);
    }

    /// <summary>Called by the Harmony patch when the game starts pointing at an objective.</summary>
    public static void NotifyObjectivePointerStarted(ScreenPointerManager manager, Transform target)
    {
        if (Instance != null && Instance._sources[1] is ObjectiveLineSource objectiveSource)
            objectiveSource.NotifyPointerStarted(manager, target);
    }

    /// <summary>Called by the Harmony patch when the game stops pointing at a target.</summary>
    public static void NotifyObjectivePointerStopped(Transform target)
    {
        if (Instance != null && Instance._sources[1] is ObjectiveLineSource objectiveSource)
            objectiveSource.NotifyPointerStopped(target);
    }

    private void Update()
    {
        try
        {
            var config = Plugin.Config;
            float now = Time.unscaledTime;

            if (now >= _nextPlayerScan)
            {
                _nextPlayerScan = now + 0.5f;
                RefreshLocalPlayer();
            }

            foreach (var source in _sources)
            {
                source.Tick(config, now);
                source.PruneDeadTargets();
            }

            if (!config.Enabled.Value)
            {
                HideAllVisuals();
                return;
            }

            foreach (var source in _sources)
                RenderSource(source, config);
        }
        catch (Exception e)
        {
            LogThrottled(e);
        }
    }

    private void RenderSource(LineSource source, ModConfig config)
    {
        if (!source.IsEnabled(config) || _localPlayer == null)
        {
            source.HideAllVisuals();
            return;
        }

        if (source.Count == 0)
            return;

        var style = source.GetStyle(config);
        var material = GetMaterial(source, style);
        if (material == null)
        {
            source.HideAllVisuals();
            return;
        }

        var origin = _localPlayer.transform.position + Vector3.up * style.OriginHeightOffset;
        float width = Mathf.Max(0.005f, style.Width);

        foreach (var line in source.Targets)
        {
            var target = line.Target;
            if (target == null || !source.IsTargetVisible(line))
            {
                if (line.Renderer != null)
                    line.Renderer.enabled = false;
                continue;
            }

            if (line.Renderer == null)
                line.Renderer = CreateLine(width, material);
            else
            {
                line.Renderer.sharedMaterial = material;
                line.Renderer.enabled = true;
            }

            line.Renderer.startWidth = width;
            line.Renderer.endWidth = width;

            var destination = target.position + Vector3.up * style.TargetHeightOffset;
            line.Renderer.SetPosition(0, origin);
            line.Renderer.SetPosition(1, destination);
        }
    }

    private Material GetMaterial(LineSource source, LineStyle style)
    {
        float intensity = Mathf.Max(0f, style.Intensity);
        var tinted = new Color(style.Color.r * intensity, style.Color.g * intensity, style.Color.b * intensity, 1f);

        if (!_materials.TryGetValue(source, out var material) || material == null)
        {
            material = HighlightMaterials.CreateOverlayMaterial(null, tinted);
            if (material == null)
                return null;

            _materials[source] = material;
        }

        HighlightMaterials.SetTint(material, tinted);
        HighlightMaterials.TrySetSeeThrough(material, style.SeeThroughWalls);
        return material;
    }

    private static LineRenderer CreateLine(float width, Material material)
    {
        var lineObject = new GameObject("__VMWorldLine");
        var line = lineObject.AddComponent<LineRenderer>();

        line.useWorldSpace = true;
        line.positionCount = 2;
        line.startWidth = line.endWidth = width;
        line.alignment = LineAlignment.View; // always face the camera
        line.textureMode = LineTextureMode.Stretch;
        line.numCapVertices = 2;
        line.sharedMaterial = material;
        line.startColor = line.endColor = Color.white;

        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.lightProbeUsage = LightProbeUsage.Off;
        line.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return line;
    }

    private void RefreshLocalPlayer()
    {
        if (_localPlayer != null && _localPlayer.IsOwner)
            return;

        _localPlayer = null;
        foreach (var motor in FindObjectsOfType<PlayerMotor>())
        {
            if (motor != null && motor.IsOwner)
            {
                _localPlayer = motor;
                break;
            }
        }
    }

    private void HideAllVisuals()
    {
        foreach (var source in _sources)
            source.HideAllVisuals();
    }

    public void DumpDiagnostics()
    {
        Plugin.Log.LogInfo("--- World line diagnostics ---");
        string playerName = _localPlayer != null ? _localPlayer.name : "<none>";
        Plugin.Log.LogInfo($"Local player: '{playerName}'");

        foreach (var source in _sources)
        {
            Plugin.Log.LogInfo($"{source.DisplayName}: {source.Count} tracked (enabled={source.IsEnabled(Plugin.Config)})");
            source.DumpDiagnostics();
        }
    }

    [HideFromIl2Cpp]
    private void LogThrottled(Exception e)
    {
        if (_loggedErrors++ >= 5)
            return;

        Plugin.Log.LogError($"World line controller error: {e}");
        if (_loggedErrors == 5)
            Plugin.Log.LogError("Further world line errors will be suppressed.");
    }
}
