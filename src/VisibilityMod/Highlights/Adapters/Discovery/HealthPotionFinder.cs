using System.Collections.Generic;
using UnityEngine;
using VisibilityMod.Highlights;

namespace VisibilityMod.Highlights.Adapters.Discovery;

/// <summary>Finds health potions and highlights only their Visual subtree.</summary>
internal sealed class HealthPotionFinder : IHighlightCandidateFinder
{
    public IReadOnlyList<IHighlightCandidate> Find(HighlightSettings config)
    {
        var result = new List<IHighlightCandidate>();
        foreach (var potion in Object.FindObjectsOfType<HealthPickup>())
        {
            if (potion == null)
                continue;

            var root = potion.transform.Find("Visual");
            result.Add(new HighlightCandidate(potion, root != null ? root : potion.transform));
        }

        return result;
    }
}
