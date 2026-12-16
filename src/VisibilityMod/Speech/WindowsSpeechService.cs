using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Speech.Synthesis;

namespace VisibilityMod.Speech;

/// <summary>
/// Small, lazily initialised wrapper around Windows SAPI. Keeping this separate from
/// the Unity controller means a speech initialisation failure cannot break card focus.
/// </summary>
internal sealed class WindowsSpeechService : IDisposable
{
    private SpeechSynthesizer _synth;
    private bool _initialiseAttempted;
    private bool _unavailable;
    private int _loggedErrors;
    private float _lastRate = float.MinValue;
    private int _lastVolume = -1;

    public void Speak(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || !EnsureReady())
            return;

        try
        {
            float rate = Math.Clamp(Plugin.Config.SpeechRate.Value, 0.5f, 4f);
            int volume = Math.Clamp(Plugin.Config.SpeechVolume.Value, 0, 100);
            if (rate != _lastRate || volume != _lastVolume)
            {
                Plugin.Log.LogInfo(
                    $"Windows card speech settings: rate {rate.ToString("0.##", CultureInfo.InvariantCulture)}x, volume {volume}.");
                _lastRate = rate;
                _lastVolume = volume;
            }

            // Prosody provides a real multiplier. Neutralise the older logarithmic Rate
            // property so the two speed controls are not applied on top of one another.
            _synth.Rate = 0;
            _synth.Volume = volume;

            // Navigation should feel responsive: the newest focused card always wins.
            _synth.SpeakAsyncCancelAll();
            _synth.SpeakSsmlAsync(BuildSsml(text, rate));
        }
        catch (Exception e)
        {
            LogThrottled(e);
        }
    }

    private static string BuildSsml(string text, float rate)
    {
        string language = CultureInfo.CurrentUICulture.Name;
        if (string.IsNullOrEmpty(language))
            language = "en-US";

        return "<speak version=\"1.0\" xmlns=\"http://www.w3.org/2001/10/synthesis\" xml:lang=\"" +
               language + "\"><prosody rate=\"" + rate.ToString("0.##", CultureInfo.InvariantCulture) +
               "\">" + WebUtility.HtmlEncode(text) + "</prosody></speak>";
    }

    public void Cancel()
    {
        if (_synth == null)
            return;

        try
        {
            _synth.SpeakAsyncCancelAll();
        }
        catch (Exception e)
        {
            LogThrottled(e);
        }
    }

    public void DumpInstalledVoices()
    {
        if (!EnsureReady())
            return;

        try
        {
            var names = new List<string>();
            foreach (var voice in _synth.GetInstalledVoices())
            {
                if (voice.Enabled)
                    names.Add(voice.VoiceInfo.Name);
            }

            Plugin.Log.LogInfo($"Installed Windows speech voices: {string.Join(", ", names)}");
        }
        catch (Exception e)
        {
            LogThrottled(e);
        }
    }

    private bool EnsureReady()
    {
        if (_synth != null)
            return true;
        if (_initialiseAttempted || _unavailable)
            return false;

        _initialiseAttempted = true;
        try
        {
            _synth = new SpeechSynthesizer();
            _synth.SetOutputToDefaultAudioDevice();

            string requestedVoice = Plugin.Config.SpeechVoice.Value?.Trim();
            string selectedVoice = "system default";
            if (!string.IsNullOrEmpty(requestedVoice))
            {
                try
                {
                    _synth.SelectVoice(requestedVoice);
                    selectedVoice = requestedVoice;
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning(
                        $"Windows speech voice '{requestedVoice}' is unavailable; using the system default. {e.Message}");
                }
            }

            Plugin.Log.LogInfo($"Windows card speech initialised with voice '{selectedVoice}'.");
            return true;
        }
        catch (Exception e)
        {
            _unavailable = true;
            Plugin.Log.LogError(
                $"Windows card speech is unavailable. Card highlights and the rest of the mod will still work: {e}");
            if (_synth != null)
            {
                _synth.Dispose();
                _synth = null;
            }
            return false;
        }
    }

    private void LogThrottled(Exception e)
    {
        if (_loggedErrors++ >= 3)
            return;

        Plugin.Log.LogError($"Windows card speech error: {e}");
        if (_loggedErrors == 3)
            Plugin.Log.LogError("Further Windows card speech errors will be suppressed.");
    }

    public void Dispose()
    {
        if (_synth == null)
            return;

        try
        {
            _synth.SpeakAsyncCancelAll();
            _synth.Dispose();
        }
        catch (Exception e)
        {
            Plugin.Log.LogWarning($"Error while shutting down Windows card speech: {e.Message}");
        }
        finally
        {
            _synth = null;
        }
    }
}
