using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using VisibilityMod.Highlights;
using VisibilityMod.PingLines;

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
            Harmony.CreateAndPatchAll(typeof(PerformPingPatch));
            Log.LogInfo("Ping patch applied.");
        }
        catch (System.Exception e)
        {
            Log.LogError($"Failed to patch pings; ping lines will be unavailable: {e}");
        }

        Log.LogInfo($"{PluginInfo.PLUGIN_NAME} v{PluginInfo.PLUGIN_VERSION} loaded. " +
                    $"{Config.ToggleKey.Value} toggles highlights, {Config.DumpKey.Value} dumps diagnostics.");
    }
}
