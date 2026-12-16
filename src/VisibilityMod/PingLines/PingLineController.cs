using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.Rendering;
using VisibilityMod.Highlights;

namespace VisibilityMod.PingLines;

/// <summary>
/// Draws a world-space line from the local wizard to every active ping.
/// Pings are reported by <see cref="PerformPingPatch"/> (both object and location pings
/// go through <see cref="PingPerformer.PerformPing"/>), and last as long as the game's
/// own ping visibility duration.
/// </summary>
public class PingLineController : MonoBehaviour
{
    private sealed class ActivePing
    {
        public PingPerformer Performer;
        public float ExpiresAt;
        public LineRenderer Line;
    }

    public static PingLineController Instance { get; private set; }

    private readonly List<ActivePing> _pings = new();
    private PlayerMotor _localPlayer;
    private float _nextPlayerScan;
    private Material _lineMaterial;
    private int _loggedErrors;

    public PingLineController(IntPtr pointer) : base(pointer)
    {
    }

    private void Awake()
    {
        Instance = this;
        Plugin.Log.LogInfo("Ping line controller initialised.");
    }

    private void OnDestroy()
    {
        ClearAll();
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Called by the Harmony patch whenever anyone performs a ping.</summary>
    public static void NotifyPingPerformed(PingPerformer performer, float visibilityDuration)
    {
        if (Instance != null)
            Instance.RegisterPing(performer, visibilityDuration);
    }

    private void RegisterPing(PingPerformer performer, float visibilityDuration)
    {
        if (performer == null || !Plugin.Config.PingLinesEnabled.Value)
            return;

        float expiresAt = Time.unscaledTime + Mathf.Max(1f, visibilityDuration);
        foreach (var ping in _pings)
        {
            if (ping.Performer == performer)
            {
                ping.ExpiresAt = expiresAt; // re-pinged: extend instead of duplicating
                return;
            }
        }

        _pings.Add(new ActivePing { Performer = performer, ExpiresAt = expiresAt });
        Plugin.Log.LogInfo($"Ping line to '{performer.name}' for {visibilityDuration:0.#}s.");
    }

    private void Update()
    {
        try
        {
            if (!Plugin.Config.Enabled.Value || !Plugin.Config.PingLinesEnabled.Value)
            {
                ClearAll();
                return;
            }

            if (Time.unscaledTime >= _nextPlayerScan)
            {
                _nextPlayerScan = Time.unscaledTime + 0.5f;
                RefreshLocalPlayer();
            }

            UpdateLines();
        }
        catch (Exception e)
        {
            LogThrottled(e);
        }
    }

    private void RefreshLocalPlayer()
    {
        if (_localPlayer != null && _localPlayer.IsOwner)
            return;

        _localPlayer = null;
        foreach (var motor in UnityEngine.Object.FindObjectsOfType<PlayerMotor>())
        {
            if (motor != null && motor.IsOwner)
            {
                _localPlayer = motor;
                break;
            }
        }
    }

    private void UpdateLines()
    {
        var config = Plugin.Config;
        EnsureLineMaterial();

        for (int i = _pings.Count - 1; i >= 0; i--)
        {
            var ping = _pings[i];
            bool expired = ping.Performer == null || ping.Performer.IsDeactivated ||
                           Time.unscaledTime > ping.ExpiresAt || _localPlayer == null;
            if (expired)
            {
                DestroyLine(ping);
                _pings.RemoveAt(i);
                continue;
            }

            if (ping.Line == null)
                ping.Line = CreateLine();

            var origin = _localPlayer.transform.position + Vector3.up * 1.1f;
            var target = GetPingPosition(ping.Performer) + Vector3.up * 0.6f;
            ping.Line.SetPosition(0, origin);
            ping.Line.SetPosition(1, target);
        }
    }

    private static Vector3 GetPingPosition(PingPerformer performer)
    {
        // Pingable objects can expose a dedicated transform to aim at; location pings
        // simply sit at the pinged world position.
        var target = performer.pingableTransform != null ? performer.pingableTransform : performer.transform;
        return target.position;
    }

    private void EnsureLineMaterial()
    {
        var color = Plugin.Config.GetPingLineColor();
        float intensity = Mathf.Max(0f, Plugin.Config.PingLineIntensity.Value);
        var tinted = new Color(color.r * intensity, color.g * intensity, color.b * intensity, 1f);

        if (_lineMaterial == null)
        {
            _lineMaterial = HighlightMaterials.CreateOverlayMaterial(null, tinted);
            if (_lineMaterial != null && Plugin.Config.PingLineSeeThrough.Value)
                HighlightMaterials.TrySetSeeThrough(_lineMaterial);
        }
        else
        {
            HighlightMaterials.SetTint(_lineMaterial, tinted);
        }
    }

    private LineRenderer CreateLine()
    {
        var lineObject = new GameObject("__VMPingLine");
        var line = lineObject.AddComponent<LineRenderer>();

        line.useWorldSpace = true;
        line.positionCount = 2;
        line.startWidth = line.endWidth = Mathf.Max(0.005f, Plugin.Config.PingLineWidth.Value);
        line.alignment = LineAlignment.View; // always face the camera
        line.textureMode = LineTextureMode.Stretch;
        line.numCapVertices = 2;
        line.sharedMaterial = _lineMaterial;
        line.startColor = line.endColor = Color.white;

        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.lightProbeUsage = LightProbeUsage.Off;
        line.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return line;
    }

    private static void DestroyLine(ActivePing ping)
    {
        if (ping.Line != null)
            UnityEngine.Object.Destroy(ping.Line.gameObject);
        ping.Line = null;
    }

    private void ClearAll()
    {
        foreach (var ping in _pings)
            DestroyLine(ping);
        _pings.Clear();
    }

    [HideFromIl2Cpp]
    private void LogThrottled(Exception e)
    {
        if (_loggedErrors++ >= 5)
            return;

        Plugin.Log.LogError($"Ping line controller error: {e}");
        if (_loggedErrors == 5)
            Plugin.Log.LogError("Further ping line errors will be suppressed.");
    }
}
