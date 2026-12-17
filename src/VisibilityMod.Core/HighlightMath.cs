using System;

namespace VisibilityMod;

/// <summary>Pure color/intensity math used by the highlight system.</summary>
public static class HighlightMath
{
    public const float MinRainbowCycleDuration = 0.05f;

    /// <summary>
    /// Rotates the hue of the base color over time, keeping its saturation and
    /// brightness. Matches the mod's existing rainbow behavior: hue starts at 0
    /// at <paramref name="time"/> = 0 and the result is opaque.
    /// </summary>
    public static ColorRgba ApplyRainbow(ColorRgba baseColor, float time, float cycleDuration)
    {
        float duration = MathF.Max(MinRainbowCycleDuration, cycleDuration);
        float hue = time / duration;
        hue -= MathF.Floor(hue);

        RgbToHsv(baseColor, out _, out float saturation, out float value);
        return HsvToRgb(hue, saturation, value);
    }

    public static float ClampIntensity(float intensity) => MathF.Max(0f, intensity);

    /// <summary>Builds the HDR highlight color: RGB scaled by intensity, alpha forced to 1.</summary>
    public static ColorRgba ScaleForHighlight(ColorRgba color, float intensity)
    {
        return new ColorRgba(color.R * intensity, color.G * intensity, color.B * intensity, 1f);
    }

    public static void RgbToHsv(ColorRgba color, out float hue, out float saturation, out float value)
    {
        float r = color.R;
        float g = color.G;
        float b = color.B;

        float max = MathF.Max(r, MathF.Max(g, b));
        float min = MathF.Min(r, MathF.Min(g, b));
        float delta = max - min;

        if (delta > 0f)
        {
            if (max == r)
                hue = (g - b) / delta;
            else if (max == g)
                hue = (b - r) / delta + 2f;
            else
                hue = (r - g) / delta + 4f;

            hue *= 60f;
            if (hue < 0f)
                hue += 360f;
        }
        else
        {
            hue = 0f;
        }

        saturation = max == 0f ? 0f : delta / max;
        value = max;
        hue /= 360f;
    }

    public static ColorRgba HsvToRgb(float hue, float saturation, float value)
    {
        if (saturation == 0f)
            return new ColorRgba(value, value, value, 1f);
        if (value == 0f)
            return new ColorRgba(0f, 0f, 0f, 1f);

        float h = hue * 6f;
        if (h == 6f)
            h = 0f;

        int i = (int)MathF.Floor(h);
        float f = h - i;
        float p = value * (1f - saturation);
        float q = value * (1f - saturation * f);
        float t = value * (1f - saturation * (1f - f));

        switch (i)
        {
            case 0: return new ColorRgba(value, t, p, 1f);
            case 1: return new ColorRgba(q, value, p, 1f);
            case 2: return new ColorRgba(p, value, t, 1f);
            case 3: return new ColorRgba(p, q, value, 1f);
            case 4: return new ColorRgba(t, p, value, 1f);
            default: return new ColorRgba(value, p, q, 1f);
        }
    }
}
