using System;

namespace VisibilityMod;

/// <summary>Case-insensitive enum-name parsing with a fallback for invalid values.</summary>
public static class EnumParsing
{
    public static TEnum ParseOrDefault<TEnum>(string value, TEnum fallback)
        where TEnum : struct
    {
        return !string.IsNullOrEmpty(value) && Enum.TryParse(value, true, out TEnum parsed)
            ? parsed
            : fallback;
    }
}
