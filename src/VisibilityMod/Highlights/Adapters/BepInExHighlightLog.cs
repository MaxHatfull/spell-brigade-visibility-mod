using BepInEx.Logging;

namespace VisibilityMod.Highlights;

internal sealed class BepInExHighlightLog : IHighlightLog
{
    private readonly ManualLogSource _log;

    public BepInExHighlightLog(ManualLogSource log)
    {
        _log = log;
    }

    public void Info(string message) => _log.LogInfo(message);

    public void Warning(string message) => _log.LogWarning(message);

    public void Error(string message) => _log.LogError(message);
}
