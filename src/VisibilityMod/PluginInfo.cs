using System.Runtime.Versioning;

// The game, BepInEx build and speech backend used by this mod are all Windows-only.
[assembly: SupportedOSPlatform("windows")]

namespace VisibilityMod;

internal static class PluginInfo
{
    public const string PLUGIN_GUID = "maxhatfull.spellbrigade.visibilitymod";
    public const string PLUGIN_NAME = "Visibility Mod";
    public const string PLUGIN_VERSION = "0.4.0";
}
