using System;
using System.Text;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace VisibilityMod.Speech;

/// <summary>
/// Reads out the localized name of an objective when the game starts it.
/// Driven by the Harmony postfix in <see cref="ObjectiveSpeechPatch"/>.
/// </summary>
internal static class ObjectiveSpeech
{
    private const string LocalizationTable = "Localization_Strings";
    private const float AnnouncementVolumeMultiplier = 2f;
    private static int _localizationLookupErrors;
    private static int _loggedErrors;
    private static string _lastTerm;
    private static string _lastAnnouncement;

    public static void Announce(IAmObjective objective)
    {
        if (objective == null)
            return;

        try
        {
            if (!Plugin.Config.SpeechEnabled.Value || !Plugin.Config.SpeechAnnounceObjectives.Value)
            {
                Plugin.Log.LogInfo("Objective started; objective speech is disabled.");
                return;
            }

            string term = ReadNameTerm(objective);
            string name = ResolveName(objective, ref term);
            if (string.IsNullOrEmpty(name))
            {
                Plugin.Log.LogWarning(
                    $"Objective started, but no readable name was found (name term '{term ?? "<null>"}').");
                return;
            }

            _lastTerm = term;
            _lastAnnouncement = name;
            Plugin.Log.LogInfo(
                $"Speaking objective start (name term '{term ?? "<null>"}', volume {AnnouncementVolumeMultiplier.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}x): {name}");
            SpeechOutput.Service.Speak(name, AnnouncementVolumeMultiplier);
        }
        catch (Exception e)
        {
            LogThrottled(e);
        }
    }

    private static string ReadNameTerm(IAmObjective objective)
    {
        try
        {
            return CleanTerm(objective.GetNameTerm());
        }
        catch (Exception e)
        {
            if (_localizationLookupErrors++ == 0)
                Plugin.Log.LogWarning($"Objective name lookup failed for {objective.GetType().Name}: {e.Message}");
            return null;
        }
    }

    private static string ResolveName(IAmObjective objective, ref string term)
    {
        string localized = LocalizeTerm(term);
        if (!string.IsNullOrEmpty(localized))
            return localized;

        // Fall back to the objective's configuration entry if the manager's own
        // name term was missing or did not resolve.
        string configTerm = null;
        try
        {
            var configuration = objective.GetConfiguration();
            configTerm = CleanTerm(configuration != null ? configuration.NameEntry : null);
        }
        catch (Exception e)
        {
            if (_localizationLookupErrors++ == 0)
                Plugin.Log.LogWarning($"Objective configuration lookup failed for {objective.GetType().Name}: {e.Message}");
        }

        if (!string.IsNullOrEmpty(configTerm) && !string.Equals(configTerm, term, StringComparison.Ordinal))
        {
            localized = LocalizeTerm(configTerm);
            if (!string.IsNullOrEmpty(localized))
            {
                term = configTerm;
                return localized;
            }
        }

        // If the localization lookup produced nothing, GetNameTerm may already be a
        // display string; otherwise humanise the raw term as a best-effort fallback.
        string fallback = term ?? configTerm;
        return HumanizeFallback(fallback);
    }

    private static string LocalizeTerm(string term)
    {
        if (string.IsNullOrWhiteSpace(term))
            return null;

        string key = term.Trim();
        try
        {
            var database = LocalizationSettings.StringDatabase;
            if (database != null)
            {
                string localized = database.GetLocalizedString(
                    (TableReference)LocalizationTable,
                    (TableEntryReference)key);
                localized = CardSpeechController.CleanText(localized);
                if (!string.IsNullOrEmpty(localized) &&
                    !string.Equals(localized, key, StringComparison.OrdinalIgnoreCase))
                    return localized;
            }
        }
        catch (Exception e)
        {
            if (_localizationLookupErrors++ == 0)
                Plugin.Log.LogWarning($"Objective name localization lookup failed for '{key}': {e.Message}");
        }

        return null;
    }

    private static string CleanTerm(string value)
    {
        string cleaned = CardSpeechController.CleanText(value);
        return string.IsNullOrWhiteSpace(cleaned) ? null : cleaned;
    }

    private static string HumanizeFallback(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        // A natural-language display string is already readable as-is.
        if (value.IndexOf(' ') >= 0)
            return value;

        // Localization keys look like Objective_Name_Collect or Enemy_Hydra.
        int lastUnderscore = value.LastIndexOf('_');
        string tail = lastUnderscore >= 0 && lastUnderscore < value.Length - 1
            ? value.Substring(lastUnderscore + 1)
            : value;

        var result = new StringBuilder(tail.Length + 4);
        for (int i = 0; i < tail.Length; i++)
        {
            char c = tail[i];
            if (i > 0 && char.IsUpper(c))
            {
                char previous = tail[i - 1];
                bool previousIsWordChar = char.IsLower(previous) || char.IsDigit(previous);
                bool nextIsLower = i + 1 < tail.Length && char.IsLower(tail[i + 1]);
                if (previousIsWordChar || (char.IsUpper(previous) && nextIsLower))
                    result.Append(' ');
            }
            result.Append(c);
        }
        return result.ToString();
    }

    public static void DumpDiagnostics()
    {
        Plugin.Log.LogInfo("--- Objective speech diagnostics ---");
        Plugin.Log.LogInfo(
            $"Objective speech enabled: {Plugin.Config.SpeechEnabled.Value && Plugin.Config.SpeechAnnounceObjectives.Value} " +
            $"(Speech.Enabled={Plugin.Config.SpeechEnabled.Value}, Speech.AnnounceObjectives={Plugin.Config.SpeechAnnounceObjectives.Value})");
        Plugin.Log.LogInfo($"Objective announcement volume multiplier: {AnnouncementVolumeMultiplier.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}x");
        Plugin.Log.LogInfo($"Last objective name term: {_lastTerm ?? "<none>"}");
        Plugin.Log.LogInfo($"Last objective announcement: {_lastAnnouncement ?? "<none>"}");
    }

    private static void LogThrottled(Exception e)
    {
        if (_loggedErrors++ >= 5)
            return;

        Plugin.Log.LogError($"Objective speech error: {e}");
        if (_loggedErrors == 5)
            Plugin.Log.LogError("Further objective speech errors will be suppressed.");
    }
}
