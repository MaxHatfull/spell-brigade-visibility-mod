using System.Collections.Generic;
using UnityEngine;
using VisibilityMod.Highlights;

namespace VisibilityMod.Highlights.Adapters.Discovery;

/// <summary>Finds artifact chests and standalone scroll pickups, skipping enemy chests.</summary>
internal sealed class ScrollFinder : IHighlightCandidateFinder
{
    public IReadOnlyList<IHighlightCandidate> Find(HighlightSettings config)
    {
        var result = new List<IHighlightCandidate>();
        foreach (var chest in Object.FindObjectsOfType<ArtifactChestWithPickup>())
        {
            if (chest == null)
                continue;
            // Chests that are also enemies (cursed/mimic chests) keep their enemy highlight.
            if (chest.GetComponentInParent<Enemy>() != null)
                continue;

            result.Add(new HighlightCandidate(chest, chest.transform));
        }

        foreach (var scroll in Object.FindObjectsOfType<ArtifactPickUp>())
        {
            if (scroll == null)
                continue;
            if (scroll.GetComponentInParent<ArtifactChestWithPickup>() != null)
                continue; // already covered through its chest
            if (scroll.GetComponentInParent<Enemy>() != null)
                continue;

            result.Add(new HighlightCandidate(scroll, scroll.transform));
        }

        return result;
    }
}
