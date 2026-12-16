using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using VisibilityMod.Highlights;
using VisibilityMod.PingLines;
using VisibilityMod.Speech;

namespace VisibilityMod;

[BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
public class Plugin : BasePlugin
{
    internal static new ManualLogSource Log = null;
    internal static new ModConfig Config { get; private set; }

    public override void Load()
    {
        Log = base.Log;
        Config = new ModConfig(base.Config);

        // Injects the managed MonoBehaviours into IL2CPP so Unity can call Update/LateUpdate.
        ClassInjector.RegisterTypeInIl2Cpp<HighlightController>();
        ClassInjector.RegisterTypeInIl2Cpp<PingLineController>();

        var host = new GameObject("VisibilityMod.HighlightController");
        Object.DontDestroyOnLoad(host);
        host.AddComponent<HighlightController>();

        var pingHost = new GameObject("VisibilityMod.PingLineController");
        Object.DontDestroyOnLoad(pingHost);
        pingHost.AddComponent<PingLineController>();

        try
        {
            ClassInjector.RegisterTypeInIl2Cpp<CardSpeechController>();
            var speechHost = new GameObject("VisibilityMod.CardSpeechController");
            Object.DontDestroyOnLoad(speechHost);
            speechHost.AddComponent<CardSpeechController>();
            Harmony.CreateAndPatchAll(typeof(StoreCardSpeechPatch));
            Log.LogInfo("Card speech patches applied.");
        }
        catch (System.Exception e)
        {
            Log.LogError($"Failed to initialise card speech; the rest of the mod will still work: {e}");
        }

        try
        {
            Harmony.CreateAndPatchAll(typeof(PerformPingPatch));
            Log.LogInfo("Ping patch applied.");
        }
        catch (System.Exception e)
        {
            Log.LogError($"Failed to patch pings; ping lines will be unavailable: {e}");
        }

        Log.LogInfo($"{PluginInfo.PLUGIN_NAME} v{PluginInfo.PLUGIN_VERSION} loaded. " +
                    $"{Config.ToggleKey.Value} toggles visual effects, {Config.SpeechToggleKey.Value} toggles card speech, " +
                    $"{Config.SpeechRepeatKey.Value} repeats a card, {Config.DumpKey.Value} dumps diagnostics.");
    }
}
