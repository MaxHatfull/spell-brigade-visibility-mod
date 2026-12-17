namespace VisibilityMod.Speech;

/// <summary>
/// Shared Windows speech output for every announcement (focused cards, objective starts, ...).
/// Using one synthesizer means a newer announcement consistently interrupts the previous one
/// instead of two voices speaking over each other.
/// </summary>
internal static class SpeechOutput
{
    private static WindowsSpeechService _service;

    public static WindowsSpeechService Service => _service ??= new WindowsSpeechService();

    public static void Shutdown()
    {
        _service?.Dispose();
        _service = null;
    }
}
