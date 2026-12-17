using UnityEngine;

namespace VisibilityMod.Highlights.Sources;

/// <summary>Health potions: only the bottle + fluid, not the ground circle/respawn effects.</summary>
internal sealed class HealthPotionHighlightSource : HighlightSource
{
    public HealthPotionHighlightSource() : base(HighlightKind.HealthPotion, "health potions")
    {
    }

    protected override bool IsEnabled(ModConfig config) => config.HighlightHealthPotions.Value;

    protected override void Discover()
    {
        foreach (var potion in Object.FindObjectsOfType<HealthPickup>())
        {
            if (potion == null)
                continue;

            var root = potion.transform.Find("Visual");
            AddTarget(potion, root != null ? root : potion.transform);
        }
    }

    protected override void GetHighlightColor(ModConfig config, float time, out Color color, out float intensity)
    {
        color = config.GetHealthPotionColor();
        if (config.RainbowHealthPotions.Value)
            color = ApplyRainbow(color, config, time);
        intensity = config.HealthPotionIntensity.Value;
    }
}

/// <summary>Scrolls / artifact chests, plus standalone scroll pickups.</summary>
internal sealed class ScrollHighlightSource : HighlightSource
{
    public ScrollHighlightSource() : base(HighlightKind.Scroll, "scrolls")
    {
    }

    protected override bool IsEnabled(ModConfig config) => config.HighlightScrolls.Value;

    protected override void Discover()
    {
        foreach (var chest in Object.FindObjectsOfType<ArtifactChestWithPickup>())
        {
            if (chest == null)
                continue;
            // Chests that are also enemies (cursed/mimic chests) keep their enemy highlight.
            if (chest.GetComponentInParent<Enemy>() != null)
                continue;

            AddTarget(chest, chest.transform);
        }

        foreach (var scroll in Object.FindObjectsOfType<ArtifactPickUp>())
        {
            if (scroll == null)
                continue;
            if (scroll.GetComponentInParent<ArtifactChestWithPickup>() != null)
                continue; // already covered through its chest
            if (scroll.GetComponentInParent<Enemy>() != null)
                continue;

            AddTarget(scroll, scroll.transform);
        }
    }

    protected override void GetHighlightColor(ModConfig config, float time, out Color color, out float intensity)
    {
        color = config.GetScrollColor();
        if (config.RainbowScrolls.Value)
            color = ApplyRainbow(color, config, time);
        intensity = config.ScrollIntensity.Value;
    }
}

/// <summary>Magnet pickups: the Magnet_ROOT model (core + rim).</summary>
internal sealed class MagnetHighlightSource : HighlightSource
{
    public MagnetHighlightSource() : base(HighlightKind.Magnet, "magnets")
    {
    }

    protected override bool IsEnabled(ModConfig config) => config.HighlightMagnets.Value;

    protected override void Discover()
    {
        foreach (var magnet in Object.FindObjectsOfType<MagnetPickup>())
        {
            if (magnet == null)
                continue;

            var root = magnet.transform.Find("Magnet_ROOT");
            AddTarget(magnet, root != null ? root : magnet.transform);
        }
    }

    protected override void GetHighlightColor(ModConfig config, float time, out Color color, out float intensity)
    {
        color = config.GetMagnetColor();
        if (config.RainbowMagnets.Value)
            color = ApplyRainbow(color, config, time);
        intensity = config.MagnetIntensity.Value;
    }
}
