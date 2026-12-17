using UnityEngine;

namespace VisibilityMod.Highlights.Sources;

/// <summary>Enemies, from the game's own static <see cref="Enemy.AllEnemies"/> list.</summary>
internal sealed class EnemyHighlightSource : HighlightSource
{
    public EnemyHighlightSource() : base(HighlightKind.Enemy, "enemies")
    {
    }

    protected override bool IsEnabled(ModConfig config) => config.HighlightEnemies.Value;

    protected override void Discover()
    {
        var enemies = Enemy.AllEnemies;
        if (enemies == null)
            return;

        foreach (var enemy in enemies)
        {
            if (enemy == null)
                continue;

            AddTarget(enemy, enemy.visualsRoot != null ? enemy.visualsRoot : enemy.transform);
        }
    }

    protected override void GetHighlightColor(ModConfig config, float time, out Color color, out float intensity)
    {
        color = config.GetEnemyColor();
        intensity = config.Intensity.Value;
    }
}

/// <summary>Allied wizards (including your own, unless configured otherwise).</summary>
internal sealed class AllyHighlightSource : HighlightSource
{
    public AllyHighlightSource() : base(HighlightKind.Ally, "allies")
    {
    }

    protected override bool IsEnabled(ModConfig config) => config.HighlightAllies.Value;

    protected override void Discover()
    {
        bool includeLocalPlayer = Plugin.Config.HighlightLocalPlayer.Value;

        foreach (var player in Object.FindObjectsOfType<PlayerMotor>())
        {
            if (player == null)
                continue;
            if (!includeLocalPlayer && player.IsOwner)
                continue;

            AddTarget(player, player.transform);
        }
    }

    protected override void GetHighlightColor(ModConfig config, float time, out Color color, out float intensity)
    {
        color = config.GetAllyColor();
        intensity = config.Intensity.Value;
    }
}
