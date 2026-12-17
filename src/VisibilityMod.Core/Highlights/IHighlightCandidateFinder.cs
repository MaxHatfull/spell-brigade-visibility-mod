using System.Collections.Generic;

namespace VisibilityMod.Highlights;

/// <summary>
/// Game-world query that finds highlight candidates for one category (enemies,
/// allies, one pickup type, ...). Each concrete highlight source depends on its
/// own finder implementation.
/// </summary>
public interface IHighlightCandidateFinder
{
    IReadOnlyList<IHighlightCandidate> Find(HighlightSettings config);
}
