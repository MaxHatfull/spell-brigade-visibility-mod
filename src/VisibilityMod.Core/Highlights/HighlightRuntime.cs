using System;
using System.Collections.Generic;
using System.Text;

namespace VisibilityMod.Highlights;

/// <summary>
/// Owns the highlight lifecycle: hotkeys, the once-per-frame apply (right before
/// camera rendering) and the periodic rescan. Engine callbacks and input are
/// provided by <see cref="IHighlightHost"/>; the mod's MonoBehaviour is a thin
/// adapter that forwards Unity lifecycle methods here.
/// </summary>
public sealed class HighlightRuntime
{
    private readonly IReadOnlyList<IHighlightSource> _sources;
    private readonly IHighlightRenderResources _resources;
    private readonly IHighlightLog _log;
    private readonly IHighlightHost _host;
    private readonly Func<HighlightSettings> _readSettings;
    private readonly Action<bool> _setEnabled;

    private float _nextScan;
    private int _loggedErrors;
    private bool _loggedFirstUpdate;
    private int _lastTrackedCount = -1;
    private int _lastApplyFrame = -1;
    private int _lastCameraCallbackFrame = -1;
    private bool _srpCallbackLogged;

    public HighlightRuntime(
        IReadOnlyList<IHighlightSource> sources,
        IHighlightRenderResources resources,
        IHighlightLog log,
        IHighlightHost host,
        Func<HighlightSettings> readSettings,
        Action<bool> setEnabled)
    {
        _sources = sources ?? throw new ArgumentNullException(nameof(sources));
        _resources = resources ?? throw new ArgumentNullException(nameof(resources));
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _readSettings = readSettings ?? throw new ArgumentNullException(nameof(readSettings));
        _setEnabled = setEnabled ?? throw new ArgumentNullException(nameof(setEnabled));
    }

    public void Update()
    {
        try
        {
            if (!_loggedFirstUpdate)
            {
                _loggedFirstUpdate = true;
                _log.Info("Highlight controller Update loop running.");
            }

            HandleHotkeys();

            var config = _readSettings();
            if (!config.Enabled)
            {
                ClearTargets();
                return;
            }

            if (_host.UnscaledTime >= _nextScan)
            {
                _nextScan = _host.UnscaledTime + MathF.Max(0.1f, config.RescanInterval);
                Rescan(config);
            }
        }
        catch (Exception e)
        {
            LogThrottled(e);
        }
    }

    public void LateUpdate()
    {
        // Fallback for when the SRP callback is not firing; otherwise the highlight is
        // (re)applied in OnBeginCameraRendering, after all game scripts had their turn.
        if (_lastCameraCallbackFrame < _host.FrameCount - 1)
            ApplyHighlights();
    }

    public void OnBeginCameraRendering()
    {
        _lastCameraCallbackFrame = _host.FrameCount;
        if (!_srpCallbackLogged)
        {
            _srpCallbackLogged = true;
            _log.Info("Applying highlights just before camera rendering (SRP callback active).");
        }

        ApplyHighlights();
    }

    public void Shutdown()
    {
        ClearTargets();
    }

    private void ApplyHighlights()
    {
        var config = _readSettings();
        if (_lastApplyFrame == _host.FrameCount || !config.Enabled)
            return;
        _lastApplyFrame = _host.FrameCount;

        try
        {
            float time = _host.UnscaledTime;
            foreach (var source in _sources)
                source.Apply(config, time);
        }
        catch (Exception e)
        {
            LogThrottled(e);
        }
    }

    private void HandleHotkeys()
    {
        var config = _readSettings();

        if (_host.WasKeyPressed(config.ToggleKey))
        {
            bool newEnabled = !config.Enabled;
            _setEnabled(newEnabled);
            _log.Info($"Highlights {(newEnabled ? "enabled" : "disabled")}.");
            if (!newEnabled)
                ClearTargets();
        }
    }

    private void Rescan(HighlightSettings config)
    {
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

        var parts = new StringBuilder();
        foreach (var source in _sources)
        {
            if (parts.Length > 0)
                parts.Append(", ");
            parts.Append(source.Count).Append(' ').Append(source.DisplayName);
        }

        _log.Info($"Tracking {total} objects ({parts}).");
    }

    private void ClearTargets()
    {
        foreach (var source in _sources)
            source.ClearTargets();
        _lastTrackedCount = -1;
    }

    /// <summary>Writes highlight diagnostics to the log.</summary>
    public void DumpDiagnostics()
    {
        var config = _readSettings();
        _log.Info("--- Visibility Mod diagnostics ---");
        _log.Info($"Enabled: {config.Enabled}");
        _log.Info($"Additive overlay shader: {(_resources.AdditiveShaderName ?? "<none>")}");

        foreach (var source in _sources)
        {
            _log.Info($"{source.DisplayName}: {source.Count} tracked");
            source.DumpDiagnostics();
        }
    }

    private void LogThrottled(Exception e)
    {
        if (_loggedErrors++ >= 5)
            return;

        _log.Error($"Highlight controller error: {e}");
        if (_loggedErrors == 5)
            _log.Error("Further highlight errors will be suppressed.");
    }
}
