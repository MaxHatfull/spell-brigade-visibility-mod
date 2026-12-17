using System.Collections.Generic;
using UnityEngine;
using VisibilityMod.Highlights;

namespace VisibilityMod.Highlights.Adapters.Discovery;

/// <summary>Finds allied wizards via PlayerMotor components.</summary>
internal sealed class AllyFinder : IHighlightCandidateFinder
{
    public IReadOnlyList<IHighlightCandidate> Find(HighlightSettings config)
    {
        var result = new List<IHighlightCandidate>();
        bool includeLocalPlayer = config.HighlightLocalPlayer;

        foreach (var player in Object.FindObjectsOfType<PlayerMotor>())
        {
            if (player == null)
                continue;
            if (!includeLocalPlayer && player.IsOwner)
                continue;

            result.Add(new HighlightCandidate(player, player.transform));
        }

        return result;
    }
}
