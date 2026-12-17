using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Il2CppInterop.Runtime.Attributes;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace VisibilityMod.Speech;

/// <summary>
/// Speaks the card that currently has the game's enlarged/highlighted focus state.
/// Unity input remains entirely owned by the game; the Harmony hooks only observe it.
/// </summary>
public class CardSpeechController : MonoBehaviour
{
    private static readonly Regex RichTextTags = new("<[^>]+>", RegexOptions.Compiled);
    private static readonly Regex RepeatedWhitespace = new(@"\s+", RegexOptions.Compiled);
    private static readonly Regex WhitespaceBeforePunctuation = new(@"\s+([.,!?;:%])", RegexOptions.Compiled);
    private const string LocalizationTable = "Localization_Strings";
    private static int _localizationLookupErrors;

    public static CardSpeechController Instance { get; private set; }

    private static WindowsSpeechService Speech => SpeechOutput.Service;
    private StoreCard _currentCard;
    private float _lastHighlightTime = -100f;
    private string _lastAnnouncement;
    private int _loggedErrors;

    public CardSpeechController(IntPtr pointer) : base(pointer)
    {
    }

    private void Awake()
    {
        Instance = this;
        Plugin.Log.LogInfo("Card speech controller initialised.");
    }

    private void OnDestroy()
    {
        SpeechOutput.Shutdown();
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Called after StoreCard focus/highlight callbacks; never changes game input.</summary>
    public static void NotifyCardHighlighted(StoreCard card)
    {
        if (Instance == null || card == null)
            return;

        try
        {
            if (!Plugin.Config.SpeechEnabled.Value)
            {
                Instance._currentCard = card; // F10 can announce this card if still focused.
                return;
            }

            Instance.OnCardHighlighted(card);
        }
        catch (Exception e)
        {
            Instance.LogThrottled(e);
        }
    }

    /// <summary>Stops speech when the game's enlarged focus state is removed.</summary>
    public static void NotifyCardHighlightStopped(StoreCard card)
    {
        if (Instance == null || card == null)
            return;

        try
        {
            if (Instance._currentCard == card &&
                (!Plugin.Config.SpeechEnabled.Value || !card.IsHighlighted))
                Instance.ClearCurrentCard();
        }
        catch (Exception e)
        {
            Instance.LogThrottled(e);
        }
    }

    private void OnCardHighlighted(StoreCard card)
    {
        Plugin.Log.LogInfo($"Card focus callback: {DescribeCardType(card)} '{card.name}'.");

        // Suppress a burst of equivalent focus notifications, but allow a later
        // re-focus of the same card to speak again.
        if (_currentCard == card && Time.unscaledTime - _lastHighlightTime < 0.25f)
            return;

        _currentCard = card;
        _lastHighlightTime = Time.unscaledTime;
        _lastAnnouncement = null;

        if (Plugin.Config.SpeechEnabled.Value)
            SpeakCurrentCard();
    }

    private void Update()
    {
        try
        {
            HandleHotkeys();

            // Card instances are pooled/destroyed when the store closes. Do not let a
            // description continue after its card has disappeared.
            if (!ReferenceEquals(_currentCard, null) && !HasUsableCurrentCard())
                ClearCurrentCard();
        }
        catch (Exception e)
        {
            LogThrottled(e);
        }
    }

    private void HandleHotkeys()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard[Plugin.Config.GetSpeechToggleKey()].wasPressedThisFrame)
        {
            Plugin.Config.SpeechEnabled.Value = !Plugin.Config.SpeechEnabled.Value;
            bool enabled = Plugin.Config.SpeechEnabled.Value;
            Plugin.Log.LogInfo($"Speech announcements {(enabled ? "enabled" : "disabled")}.");

            if (enabled)
                SpeakCurrentCard();
            else
                Speech.Cancel();
        }

        if (keyboard[Plugin.Config.GetSpeechRepeatKey()].wasPressedThisFrame)
        {
            if (!Plugin.Config.SpeechEnabled.Value)
                Plugin.Log.LogInfo("Speech is disabled.");
            else if (HasUsableCurrentCard())
                SpeakCurrentCard();
            else
                Plugin.Log.LogInfo("There is no active level-up card to repeat.");
        }

        if (keyboard[Plugin.Config.GetDumpKey()].wasPressedThisFrame)
            DumpDiagnostics();
    }

    private void SpeakCurrentCard()
    {
        if (!Plugin.Config.SpeechEnabled.Value || !HasUsableCurrentCard())
            return;

        Plugin.Log.LogInfo("Extracting focused card text.");
        string announcement = BuildAnnouncement(_currentCard);
        if (string.IsNullOrEmpty(announcement))
        {
            Plugin.Log.LogWarning($"No readable text found on focused card '{_currentCard.name}'.");
            DumpCardLabels(_currentCard);
            return;
        }

        _lastAnnouncement = announcement;
        Plugin.Log.LogInfo($"Speaking {DescribeCardType(_currentCard)}: {announcement}");
        Speech.Speak(announcement);
    }

    private bool HasUsableCurrentCard()
    {
        return !ReferenceEquals(_currentCard, null) && _currentCard != null &&
               _currentCard.gameObject.activeInHierarchy;
    }

    private void ClearCurrentCard()
    {
        _currentCard = null;
        _lastAnnouncement = null;
        Speech.Cancel();
    }

    private string BuildAnnouncement(StoreCard card)
    {
        var parts = new List<string>();
        if (!AddPreferredCardText(card, parts))
            AddAllVisibleCardText(card, parts); // fallback for future/new card types

        // Position is navigation metadata, so keep it after the card's actual content.
        if (Plugin.Config.SpeechAnnounceCardPosition.Value)
            AddCardPosition(card, parts);

        var announcement = new StringBuilder();
        foreach (string part in parts)
        {
            if (announcement.Length > 0)
                announcement.Append(' ');
            announcement.Append(EnsureSentence(part));
        }
        return announcement.ToString();
    }

    private bool AddPreferredCardText(StoreCard card, List<string> parts)
    {
        // Harmony supplies the base managed wrapper even though the native object is a
        // derived card. TryCast checks the native type; a normal C# 'is' check does not.
        // LocalizeStringEvent normally sits beside the TMP component it updates.
        var spellImprovement = card.TryCast<SpellImprovementCard>();
        if (spellImprovement != null)
        {
            AddSpellName(spellImprovement.Spell, parts);
            AddLocalizedText(parts, spellImprovement.localizedTitle);
            AddSpellLevel(card, spellImprovement.Spell, parts);
            AddText(parts, spellImprovement.rarityText);
            AddLocalizedText(parts, spellImprovement.localizedDescription);
            return true;
        }

        var characterImprovement = card.TryCast<CharacterImprovementCard>();
        if (characterImprovement != null)
        {
            AddLocalizedText(parts, characterImprovement.localizedTitle);
            AddText(parts, characterImprovement.rarityText);
            AddLocalizedText(parts, characterImprovement.localizedDescription);
            return true;
        }

        var spell = card.TryCast<SpellCard>();
        if (spell != null)
        {
            AddCardName(parts, card, spell.newSpellText);
            AddLocalizedText(parts, spell.localizedTitle);
            AddLocalizedText(parts, spell.localizedDescription);
            return true;
        }

        var infusion = card.TryCast<SpellInfusionCard>();
        if (infusion != null)
        {
            AddSpellName(infusion.Spell, parts);
            AddLocalizedText(parts, infusion.localizedTitle);
            AddSpellLevel(card, infusion.Spell, parts);
            AddLocalizedText(parts, infusion.localizedDescription);
            return true;
        }

        var variant = card.TryCast<SpellVariantCard>();
        if (variant != null)
        {
            AddSpellName(variant.Spell, parts);
            AddLocalizedText(parts, variant.localizedTitle);
            AddSpellLevel(card, variant.Spell, parts);
            AddLocalizedText(parts, variant.localizedDescription);
            return true;
        }

        var artifact = card.TryCast<ArtifactCard>();
        if (artifact != null)
        {
            AddCardName(parts, card);
            AddLocalizedText(parts, artifact.localizedTitle);
            AddLocalizedText(parts, artifact.localizedDescription);
            return true;
        }

        var revive = card.TryCast<ReviveCard>();
        if (revive != null)
        {
            AddCardName(parts, card, revive.reviveText);
            AddLocalizedText(parts, revive.localizedTitle);
            AddLocalizedText(parts, revive.localizedDescription);
            return true;
        }

        return false;
    }

    private static void AddSpellName(SpellType spell, List<string> parts)
    {
        AddValue(parts, GetLocalizedSpellName(spell));
    }

    private static string GetLocalizedSpellName(SpellType spell)
    {
        string key = $"SpellName_{spell}";
        try
        {
            var database = LocalizationSettings.StringDatabase;
            if (database != null)
            {
                string localized = database.GetLocalizedString(
                    (TableReference)LocalizationTable,
                    (TableEntryReference)key);
                localized = CleanText(localized);
                if (!string.IsNullOrEmpty(localized) &&
                    !string.Equals(localized, key, StringComparison.OrdinalIgnoreCase))
                    return localized;
            }
        }
        catch (Exception e)
        {
            if (_localizationLookupErrors++ == 0)
                Plugin.Log.LogWarning($"Spell name localization lookup failed for {spell}: {e.Message}");
        }

        // Fallback for an unexpected missing table entry; normally the game's
        // own localized spell name is used.
        return HumanizeSpellType(spell);
    }

    private static string HumanizeSpellType(SpellType spell)
    {
        string value = spell.ToString();
        var result = new StringBuilder(value.Length + 4);
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (i > 0 && char.IsUpper(c))
            {
                char previous = value[i - 1];
                bool previousIsWordChar = char.IsLower(previous) || char.IsDigit(previous);
                bool nextIsLower = i + 1 < value.Length && char.IsLower(value[i + 1]);
                if (previousIsWordChar || (char.IsUpper(previous) && nextIsLower))
                    result.Append(' ');
            }
            result.Append(c);
        }
        return result.ToString();
    }

    private static void AddSpellLevel(StoreCard card, SpellType spell, List<string> parts)
    {
        var spellInformation = card.SpellInformationProvider;
        if (spellInformation == null)
            return;

        int level = spellInformation.GetLevel(spell);
        if (level > 0)
            AddValue(parts, $"Level {level}");
    }

    private static string DescribeCardType(StoreCard card)
    {
        if (card.TryCast<SpellImprovementCard>() != null)
            return nameof(SpellImprovementCard);
        if (card.TryCast<CharacterImprovementCard>() != null)
            return nameof(CharacterImprovementCard);
        if (card.TryCast<SpellCard>() != null)
            return nameof(SpellCard);
        if (card.TryCast<SpellInfusionCard>() != null)
            return nameof(SpellInfusionCard);
        if (card.TryCast<SpellVariantCard>() != null)
            return nameof(SpellVariantCard);
        if (card.TryCast<ArtifactCard>() != null)
            return nameof(ArtifactCard);
        if (card.TryCast<ReviveCard>() != null)
            return nameof(ReviveCard);
        return card.GetType().Name;
    }

    private static void AddCardName(List<string> parts, StoreCard card, TMP_Text label = null)
    {
        string value = ReadVisibleText(label);
        if (string.IsNullOrEmpty(value))
        {
            value = card.storeType switch
            {
                StoreGenerationType.Improvement => "Upgrade",
                StoreGenerationType.NewSpell => "New spell",
                StoreGenerationType.Infusion => "Infusion",
                StoreGenerationType.Variant => "Variant",
                StoreGenerationType.Artifact => "Artifact",
                _ => null,
            };
        }
        AddValue(parts, value);
    }

    private static void AddCardPosition(StoreCard card, List<string> parts)
    {
        // Cards are spawned under one container. Avoid a global FindObjectsOfType call
        // here: it is unnecessary and generic IL2CPP object searches are best avoided.
        var parent = card.transform.parent;
        int total = parent != null ? parent.childCount : 0;
        if (total > 1 && card.orderIndex >= 0 && card.orderIndex < total)
            parts.Add($"{card.orderIndex + 1} of {total}");
    }

    private static void AddAllVisibleCardText(StoreCard card, List<string> parts)
    {
        foreach (var text in card.GetComponentsInChildren<TextMeshProUGUI>(false))
            AddText(parts, text);
    }

    private static void AddLocalizedText(List<string> parts, LocalizeStringEvent localizer)
    {
        if (localizer != null)
            AddText(parts, localizer.GetComponent<TextMeshProUGUI>());
    }

    private static void AddText(List<string> parts, TMP_Text text)
    {
        AddValue(parts, ReadVisibleText(text));
    }

    private static void AddValue(List<string> parts, string value)
    {
        if (string.IsNullOrEmpty(value))
            return;

        // Some cards expose both a headline and a smaller duplicate of the same text.
        foreach (string existing in parts)
        {
            if (string.Equals(existing, value, StringComparison.OrdinalIgnoreCase))
                return;
        }
        parts.Add(value);
    }

    private static string ReadVisibleText(TMP_Text text)
    {
        if (text == null || !text.isActiveAndEnabled)
            return null;

        // Raw TMP text already contains localized values. Cleaning its rich-text tags
        // ourselves avoids the virtual GetParsedText call and its text-info dependency.
        return CleanText(text.text);
    }

    internal static string CleanText(string value)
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

    private static string EnsureSentence(string value)
    {
        char last = value[value.Length - 1];
        return last is '.' or '!' or '?' ? value : value + ".";
    }

    private void DumpDiagnostics()
    {
        Plugin.Log.LogInfo("--- Card speech diagnostics ---");
        Plugin.Log.LogInfo($"Speech enabled: {Plugin.Config.SpeechEnabled.Value}");
        Plugin.Log.LogInfo($"Current card: {(_currentCard != null ? DescribeCardType(_currentCard) : "<none>")}");
        Plugin.Log.LogInfo($"Last announcement: {_lastAnnouncement ?? "<none>"}");
        ObjectiveSpeech.DumpDiagnostics();
        Speech.DumpInstalledVoices();
        if (HasUsableCurrentCard())
            DumpCardLabels(_currentCard);
    }

    private static void DumpCardLabels(StoreCard card)
    {
        Plugin.Log.LogInfo($"Text labels on '{card.name}':");
        foreach (var text in card.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            Plugin.Log.LogInfo(
                $"  {GetHierarchyPath(card.transform, text.transform)}: '{text.text}' => '{CleanText(text.text)}'");
        }
    }

    private static string GetHierarchyPath(Transform root, Transform current)
    {
        string path = current.name;
        while (current != root && current.parent != null)
        {
            current = current.parent;
            path = current.name + "/" + path;
        }
        return path;
    }

    [HideFromIl2Cpp]
    private void LogThrottled(Exception e)
    {
        if (_loggedErrors++ >= 5)
            return;

        Plugin.Log.LogError($"Card speech controller error: {e}");
        if (_loggedErrors == 5)
            Plugin.Log.LogError("Further card speech controller errors will be suppressed.");
    }
}
