using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace VisibilityMod.Highlights;

internal sealed class UnityHighlightHost : IHighlightHost
{
    public float UnscaledTime => Time.unscaledTime;
    public int FrameCount => Time.frameCount;

    public bool WasKeyPressed(string keyName)
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return false;
        if (!Enum.TryParse(keyName, true, out Key key))
            return false;

        return keyboard[key].wasPressedThisFrame;
    }
}
