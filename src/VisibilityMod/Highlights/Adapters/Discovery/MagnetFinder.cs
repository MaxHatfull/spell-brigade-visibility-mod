using System.Collections.Generic;
using UnityEngine;
using VisibilityMod.Highlights;

namespace VisibilityMod.Highlights.Adapters.Discovery;

/// <summary>Finds magnet pickups and highlights their Magnet_ROOT model.</summary>
internal sealed class MagnetFinder : IHighlightCandidateFinder
{
    public IReadOnlyList<IHighlightCandidate> Find(HighlightSettings config)
    {
        var result = new List<IHighlightCandidate>();
        foreach (var magnet in Object.FindObjectsOfType<MagnetPickup>())
        {
            if (magnet == null)
                continue;

            var root = magnet.transform.Find("Magnet_ROOT");
            result.Add(new HighlightCandidate(magnet, root != null ? root : magnet.transform));
        }

        return result;
    }
}
