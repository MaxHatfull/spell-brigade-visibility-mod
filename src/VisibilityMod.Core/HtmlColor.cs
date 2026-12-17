using System;
using System.Collections.Generic;

namespace VisibilityMod;

/// <summary>
/// Parses color strings the same way the mod's config expects: '#RGB', '#RGBA',
/// '#RRGGBB' or '#RRGGBBAA' for hex colors, or a supported literal color name
/// (matching UnityEngine.ColorUtility.TryParseHtmlString without Unity).
/// </summary>
public static class HtmlColor
{
    private static readonly Dictionary<string, ColorRgba> NamedColors =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["red"] = FromRgb(0xFF, 0x00, 0x00),
            ["cyan"] = FromRgb(0x00, 0xFF, 0xFF),
            ["blue"] = FromRgb(0x00, 0x00, 0xFF),
            ["darkblue"] = FromRgb(0x00, 0x00, 0x8B),
            ["lightblue"] = FromRgb(0xAD, 0xD8, 0xE6),
            ["purple"] = FromRgb(0x80, 0x00, 0x80),
            ["yellow"] = FromRgb(0xFF, 0xFF, 0x00),
            ["lime"] = FromRgb(0x00, 0xFF, 0x00),
            ["fuchsia"] = FromRgb(0xFF, 0x00, 0xFF),
            ["white"] = FromRgb(0xFF, 0xFF, 0xFF),
            ["silver"] = FromRgb(0xC0, 0xC0, 0xC0),
            ["grey"] = FromRgb(0x80, 0x80, 0x80),
            ["gray"] = FromRgb(0x80, 0x80, 0x80),
            ["black"] = FromRgb(0x00, 0x00, 0x00),
            ["orange"] = FromRgb(0xFF, 0xA5, 0x00),
            ["brown"] = FromRgb(0xA5, 0x2A, 0x2A),
            ["maroon"] = FromRgb(0x80, 0x00, 0x00),
            ["green"] = FromRgb(0x00, 0x80, 0x00),
            ["olive"] = FromRgb(0x80, 0x80, 0x00),
            ["navy"] = FromRgb(0x00, 0x00, 0x80),
            ["teal"] = FromRgb(0x00, 0x80, 0x80),
            ["aqua"] = FromRgb(0x00, 0xFF, 0xFF),
            ["magenta"] = FromRgb(0xFF, 0x00, 0xFF),
        };

    public static bool TryParse(string value, out ColorRgba color)
    {
        color = default;
        if (string.IsNullOrEmpty(value))
            return false;

        if (value[0] != '#')
            return NamedColors.TryGetValue(value, out color);

        int length = value.Length - 1;
        if (length != 3 && length != 4 && length != 6 && length != 8)
            return false;

        int start = 1;
        if (length == 3 || length == 4)
        {
            if (!TryParseNibble(value[start], out int r) ||
                !TryParseNibble(value[start + 1], out int g) ||
                !TryParseNibble(value[start + 2], out int b))
                return false;

            int a = 15;
            if (length == 4 && !TryParseNibble(value[start + 3], out a))
                return false;

            color = new ColorRgba(
                (r * 17) / 255f,
                (g * 17) / 255f,
                (b * 17) / 255f,
                (a * 17) / 255f);
            return true;
        }

        if (!TryParseByte(value, start, out int rr) ||
            !TryParseByte(value, start + 2, out int gg) ||
            !TryParseByte(value, start + 4, out int bb))
            return false;

        int aa = 255;
        if (length == 8 && !TryParseByte(value, start + 6, out aa))
            return false;

        color = new ColorRgba(rr / 255f, gg / 255f, bb / 255f, aa / 255f);
        return true;
    }

    private static ColorRgba FromRgb(int r, int g, int b) =>
        new(r / 255f, g / 255f, b / 255f, 1f);

    private static bool TryParseByte(string value, int index, out int result)
    {
        if (!TryParseHex(value[index], out int high) || !TryParseHex(value[index + 1], out int low))
        {
            result = 0;
            return false;
        }

        result = (high << 4) | low;
        return true;
    }

    private static bool TryParseNibble(char c, out int value)
    {
        if (TryParseHex(c, out value))
            return true;

        value = 0;
        return false;
    }

    private static bool TryParseHex(char c, out int value)
    {
        if (c >= '0' && c <= '9')
        {
            value = c - '0';
            return true;
        }

        if (c >= 'a' && c <= 'f')
        {
            value = c - 'a' + 10;
            return true;
        }

        if (c >= 'A' && c <= 'F')
        {
            value = c - 'A' + 10;
            return true;
        }

        value = 0;
        return false;
    }
}
