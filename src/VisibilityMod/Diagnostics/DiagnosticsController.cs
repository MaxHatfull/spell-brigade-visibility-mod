using System;
using UnityEngine;
using UnityEngine.InputSystem;
using VisibilityMod.Highlights;
using VisibilityMod.Lines;
using VisibilityMod.Speech;

namespace VisibilityMod.Diagnostics;

/// <summary>
/// Mod-level diagnostics coordinator: owns the dump key and dispatches it to
/// each feature, so highlight, line and speech controllers don't need to know
/// about each other.
/// </summary>
public class DiagnosticsController : MonoBehaviour
{
    private int _loggedErrors;

    public DiagnosticsController(IntPtr pointer) : base(pointer)
    {
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (!keyboard[Plugin.Config.GetDumpKey()].wasPressedThisFrame)
            return;

        try
        {
            if (HighlightController.Instance != null)
                HighlightController.Instance.DumpDiagnostics();
            if (WorldLineController.Instance != null)
                WorldLineController.Instance.DumpDiagnostics();
            if (CardSpeechController.Instance != null)
                CardSpeechController.Instance.DumpDiagnostics();
        }
        catch (Exception e)
        {
            if (_loggedErrors++ >= 5)
                return;

            Plugin.Log.LogError($"Diagnostics controller error: {e}");
            if (_loggedErrors == 5)
                Plugin.Log.LogError("Further diagnostics errors will be suppressed.");
        }
    }
}
