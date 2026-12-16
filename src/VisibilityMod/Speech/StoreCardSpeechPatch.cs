using HarmonyLib;

namespace VisibilityMod.Speech;

/// <summary>
/// Observes only the game's shared visual enlargement/focus signal. Keeping the patches
/// on these two non-virtual methods avoids detouring Unity's input interface methods.
/// </summary>
[HarmonyPatch(typeof(StoreCard))]
internal static class StoreCardSpeechPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(nameof(StoreCard.StartHighlight))]
    private static void AfterStartHighlight(StoreCard __instance)
    {
        CardSpeechController.NotifyCardHighlighted(__instance);
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(StoreCard.StopHighlight))]
    private static void AfterStopHighlight(StoreCard __instance)
    {
        CardSpeechController.NotifyCardHighlightStopped(__instance);
    }
}
