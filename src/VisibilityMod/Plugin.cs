using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;

namespace VisibilityMod;

[BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
public class Plugin : BasePlugin
{
    internal static new ManualLogSource Log = null;

    public override void Load()
    {
        Log = base.Log;
        Log.LogInfo($"{PluginInfo.PLUGIN_NAME} v{PluginInfo.PLUGIN_VERSION} loaded.");
    }
}
