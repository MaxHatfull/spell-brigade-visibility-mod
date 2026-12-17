using HarmonyLib;

namespace VisibilityMod.Lines.Patches;

/// <summary>
/// Notifies the line controller whenever a ping is performed. Both pings on
/// pingable objects and ground/location pings go through this method on every client.
/// </summary>
[HarmonyPatch(typeof(PingPerformer), "PerformPing")]
internal static class PerformPingPatch
{
    private static void Postfix(PingPerformer __instance, float pingVisibilityDuration)
    {
        WorldLineController.NotifyPingPerformed(__instance, pingVisibilityDuration);
    }
}
