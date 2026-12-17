namespace VisibilityMod.Highlights;

/// <summary>Logging port so core diagnostics can be routed to BepInEx or tests.</summary>
public interface IHighlightLog
{
    void Info(string message);
    void Warning(string message);
    void Error(string message);
}
