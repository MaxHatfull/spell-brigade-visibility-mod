using HarmonyLib;
using UnityEngine;

namespace VisibilityMod.Lines.Patches;

/// <summary>The main quest objective's edge-of-screen marker was created.</summary>
[HarmonyPatch(typeof(ScreenPointerManager), nameof(ScreenPointerManager.StartPointingTowardsObjective))]
internal static class ObjectivePointerStartPatch
{
    private static void Postfix(ScreenPointerManager __instance, Transform target)
    {
        WorldLineController.NotifyObjectivePointerStarted(__instance, target);
    }
}

/// <summary>An objective component's marker (pushable ball, destructible statue, ...) was created.</summary>
[HarmonyPatch(typeof(ScreenPointerManager), nameof(ScreenPointerManager.StartPointingTowardsObjectiveComponent))]
internal static class ObjectivePointerComponentStartPatch
{
    private static void Postfix(ScreenPointerManager __instance, Transform target)
    {
        WorldLineController.NotifyObjectivePointerStarted(__instance, target);
    }
}

/// <summary>An objective component's hint marker (e.g. a pushable ball out of its zone) was created.</summary>
[HarmonyPatch(typeof(ScreenPointerManager), nameof(ScreenPointerManager.StartHintPointingTowardsObjectiveComponent))]
internal static class ObjectivePointerHintStartPatch
{
    private static void Postfix(ScreenPointerManager __instance, Transform target)
    {
        WorldLineController.NotifyObjectivePointerStarted(__instance, target);
    }
}

/// <summary>A screen pointer (including objective markers) was removed for a target.</summary>
[HarmonyPatch(typeof(ScreenPointerManager), nameof(ScreenPointerManager.StopPointing))]
internal static class ObjectivePointerStopPatch
{
    private static void Postfix(Transform target)
    {
        WorldLineController.NotifyObjectivePointerStopped(target);
    }
}
