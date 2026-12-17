namespace VisibilityMod.Highlights;

/// <summary>Non-generic source surface used by the runtime and diagnostics.</summary>
public interface IHighlightSource
{
    HighlightKind Kind { get; }
    string DisplayName { get; }
    int Count { get; }

    void Rescan(HighlightSettings config);
    void Apply(HighlightSettings config, float time);
    void ClearTargets();
    void DumpDiagnostics(int maxTargets = 8);
}
