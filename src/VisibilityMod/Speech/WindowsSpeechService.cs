using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Speech.Synthesis;

namespace VisibilityMod.Speech;

/// <summary>
/// Small, lazily initialised wrapper around Windows SAPI. Keeping this separate from
/// the Unity controllers means a speech initialisation failure cannot break card focus
/// or objective start handling.
/// </summary>
internal sealed class WindowsSpeechService : IDisposable
{
    private const uint SndAsync = 0x0001;
    private const uint SndNoDefault = 0x0002;
    private const uint SndMemory = 0x0004;
    private const float BoostThreshold = 1.0001f;

    [DllImport("winmm.dll", SetLastError = true)]
    private static extern bool PlaySound(IntPtr pszSound, IntPtr hmod, uint fdwSound);

    private SpeechSynthesizer _synth;
    private bool _initialiseAttempted;
    private bool _unavailable;
    private int _loggedErrors;
    private int _loggedPlaybackErrors;
    private float _lastRate = float.MinValue;
    private int _lastVolume = -1;
    private IntPtr _playbackBuffer;

    public void Speak(string text, float volumeMultiplier = 1f)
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
                    $"Windows speech settings: rate {rate.ToString("0.##", CultureInfo.InvariantCulture)}x, volume {volume}.");
                _lastRate = rate;
                _lastVolume = volume;
            }

            // The newest announcement always wins, whichever playback path it uses.
            StopBoostedPlayback();
            _synth.SpeakAsyncCancelAll();

            // Prosody provides a real multiplier. Neutralise the older logarithmic Rate
            // property so the two speed controls are not applied on top of one another.
            _synth.Rate = 0;
            _synth.Volume = volume;

            if (volumeMultiplier > BoostThreshold && volume > 0)
            {
                SpeakBoosted(text, rate, volumeMultiplier);
                return;
            }

            _synth.SpeakSsmlAsync(BuildSsml(text, rate));
        }
        catch (Exception e)
        {
            LogThrottled(e);
        }
    }

    private void SpeakBoosted(string text, float rate, float volumeMultiplier)
    {
        // SAPI's SSML prosody volume cannot amplify above the synthesizer's Volume
        // (which is capped at 100). Synthesise the phrase to a PCM WAV at the configured
        // volume, scale the samples, and play that through winmm instead.
        using var stream = new MemoryStream();
        _synth.SetOutputToWaveStream(stream);
        try
        {
            _synth.SpeakSsml(BuildSsml(text, rate));
        }
        finally
        {
            // Restore the default output so later card announcements still use SAPI
            // asynchronous playback to the audio device.
            _synth.SetOutputToDefaultAudioDevice();
        }

        byte[] wav = stream.ToArray();
        if (!TryApplyGain(wav, volumeMultiplier))
        {
            if (_loggedPlaybackErrors++ == 0)
                Plugin.Log.LogWarning(
                    "Could not apply the speech volume boost to the synthesised WAV; playing it at normal volume.");
        }

        PlayWav(wav);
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

    private static bool TryApplyGain(byte[] wav, float gain)
    {
        if (wav == null || wav.Length < 44 ||
            wav[0] != (byte)'R' || wav[1] != (byte)'I' || wav[2] != (byte)'F' || wav[3] != (byte)'F' ||
            wav[8] != (byte)'W' || wav[9] != (byte)'A' || wav[10] != (byte)'V' || wav[11] != (byte)'E')
            return false;

        int format = -1;
        int bitsPerSample = 0;
        int dataOffset = -1;
        int dataLength = 0;
        int pos = 12;
        while (pos + 8 <= wav.Length)
        {
            int chunkSize = BitConverter.ToInt32(wav, pos + 4);
            int payload = pos + 8;
            if (chunkSize < 0)
                break;

            bool isFmt = wav[pos] == (byte)'f' && wav[pos + 1] == (byte)'m' && wav[pos + 2] == (byte)'t' && wav[pos + 3] == (byte)' ';
            bool isData = wav[pos] == (byte)'d' && wav[pos + 1] == (byte)'a' && wav[pos + 2] == (byte)'t' && wav[pos + 3] == (byte)'a';

            if (isFmt && chunkSize >= 16 && payload + 16 <= wav.Length)
            {
                format = BitConverter.ToUInt16(wav, payload);
                bitsPerSample = BitConverter.ToUInt16(wav, payload + 14);
            }
            else if (isData)
            {
                dataOffset = payload;
                dataLength = payload + chunkSize <= wav.Length ? chunkSize : wav.Length - payload;
            }

            long next = (long)payload + chunkSize + (chunkSize & 1);
            if (next > wav.Length)
                break;
            pos = (int)next;
        }

        if (format != 1 || dataOffset < 0 || dataLength <= 0) // PCM only
            return false;

        const int max16 = short.MaxValue;
        const int min16 = short.MinValue;
        if (bitsPerSample == 16)
        {
            int end = dataOffset + dataLength;
            for (int i = dataOffset; i + 1 < end; i += 2)
            {
                short sample = (short)(wav[i] | (wav[i + 1] << 8));
                int scaled = (int)Math.Round(sample * (double)gain);
                if (scaled > max16) scaled = max16;
                else if (scaled < min16) scaled = min16;
                wav[i] = (byte)(scaled & 0xFF);
                wav[i + 1] = (byte)((scaled >> 8) & 0xFF);
            }
            return true;
        }

        if (bitsPerSample == 8)
        {
            int end = dataOffset + dataLength;
            for (int i = dataOffset; i < end; i++)
            {
                int centered = wav[i] - 128;
                int scaled = 128 + (int)Math.Round(centered * (double)gain);
                if (scaled > 255) scaled = 255;
                else if (scaled < 0) scaled = 0;
                wav[i] = (byte)scaled;
            }
            return true;
        }

        return false;
    }

    private void PlayWav(byte[] wav)
    {
        StopBoostedPlayback();
        IntPtr buffer = Marshal.AllocHGlobal(wav.Length);
        Marshal.Copy(wav, 0, buffer, wav.Length);
        _playbackBuffer = buffer;

        if (!PlaySound(_playbackBuffer, IntPtr.Zero, SndAsync | SndMemory | SndNoDefault))
        {
            int error = Marshal.GetLastWin32Error();
            if (_loggedPlaybackErrors++ == 0)
                Plugin.Log.LogWarning($"Windows speech audio playback failed (Win32 error {error}).");
            StopBoostedPlayback();
        }
    }

    private void StopBoostedPlayback()
    {
        if (_playbackBuffer == IntPtr.Zero)
            return;

        PlaySound(IntPtr.Zero, IntPtr.Zero, 0);
        Marshal.FreeHGlobal(_playbackBuffer);
        _playbackBuffer = IntPtr.Zero;
    }

    public void Cancel()
    {
        StopBoostedPlayback();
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

            Plugin.Log.LogInfo($"Windows speech initialised with voice '{selectedVoice}'.");
            return true;
        }
        catch (Exception e)
        {
            _unavailable = true;
            Plugin.Log.LogError(
                $"Windows speech is unavailable. Highlights, pointers and the rest of the mod will still work: {e}");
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

        Plugin.Log.LogError($"Windows speech error: {e}");
        if (_loggedErrors == 3)
            Plugin.Log.LogError("Further Windows speech errors will be suppressed.");
    }

    public void Dispose()
    {
        StopBoostedPlayback();
        if (_synth == null)
            return;

        try
        {
            _synth.SpeakAsyncCancelAll();
            _synth.Dispose();
        }
        catch (Exception e)
        {
            Plugin.Log.LogWarning($"Error while shutting down Windows speech: {e.Message}");
        }
        finally
        {
            _synth = null;
        }
    }
}
