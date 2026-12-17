using HarmonyLib;

namespace VisibilityMod.Speech;

/// <summary>
/// Observes the objective director's start notification, the same event used by the
/// game's objective popup and objective details UI. Never modifies the objective.
/// </summary>
[HarmonyPatch(typeof(ObjectiveDirector))]
internal static class ObjectiveSpeechPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(nameof(ObjectiveDirector.NotifyObjectiveStarted))]
    private static void AfterNotifyObjectiveStarted(IAmObjective objective)
    {
        ObjectiveSpeech.Announce(objective);
    }
}
