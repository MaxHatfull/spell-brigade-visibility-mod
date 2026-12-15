using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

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

        // Injects the managed MonoBehaviour into IL2CPP so Unity can call Update/LateUpdate.
        ClassInjector.RegisterTypeInIl2Cpp<HighlightController>();

        var host = new GameObject("VisibilityMod.HighlightController");
        Object.DontDestroyOnLoad(host);
        host.AddComponent<HighlightController>();

        Log.LogInfo($"{PluginInfo.PLUGIN_NAME} v{PluginInfo.PLUGIN_VERSION} loaded. " +
                    $"{Config.ToggleKey.Value} toggles highlights, {Config.DumpKey.Value} dumps diagnostics.");
    }
}
