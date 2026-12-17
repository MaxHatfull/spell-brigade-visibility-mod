using System.Net;
using System.Text.RegularExpressions;

namespace VisibilityMod.Speech;

/// <summary>Shared cleanup for text read from the game's UI and localization strings.</summary>
internal static class SpeechText
{
    private static readonly Regex RichTextTags = new("<[^>]+>", RegexOptions.Compiled);
    private static readonly Regex RepeatedWhitespace = new(@"\s+", RegexOptions.Compiled);
    private static readonly Regex WhitespaceBeforePunctuation = new(@"\s+([.,!?;:%])", RegexOptions.Compiled);

    public static string Clean(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        value = RichTextTags.Replace(value, "");
        value = WebUtility.HtmlDecode(value);
        value = value.Replace("\u200b", "")
            .Replace("\u200e", "")
            .Replace("\u200f", "")
            .Replace("\ufeff", "");
        value = RepeatedWhitespace.Replace(value, " ").Trim();
        return WhitespaceBeforePunctuation.Replace(value, "$1");
    }
}
