using System.Collections.Generic;
using VisibilityMod.Highlights;

namespace VisibilityMod.Highlights.Adapters.Discovery;

/// <summary>Finds enemies from the game's own static enemies list.</summary>
internal sealed class EnemyFinder : IHighlightCandidateFinder
{
    public IReadOnlyList<IHighlightCandidate> Find(HighlightSettings config)
    {
        var result = new List<IHighlightCandidate>();
        var enemies = Enemy.AllEnemies;
        if (enemies == null)
            return result;

        foreach (var enemy in enemies)
        {
            if (enemy == null)
                continue;

            var root = enemy.visualsRoot != null ? enemy.visualsRoot : enemy.transform;
            result.Add(new HighlightCandidate(enemy, root));
        }

        return result;
    }
}
