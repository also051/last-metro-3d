// ============================================================================
// LocalizationManager.cs — Last Metro UI
// ============================================================================
// Manages language switching, string lookup, formatting, and fallback.
//
// Design:
//   - Key-value lookup with fallback chain: current → zhCN → [key]
//   - Format parameters: "Hello {0}, you have {1} items" → string.Format
//   - Plural rules: {plural:key:count} → rule-based selection
//   - Event-driven: publishes LanguageChangedEvent on switch
//   - Injectable provider for testability
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Foundation;

namespace LastMetro.UI
{
    // ── Events ───────────────────────────────────────────────────────

    /// <summary>
    /// Published when the active language changes.
    /// </summary>
    public readonly struct LanguageChangedEvent
    {
        public readonly Language OldLanguage;
        public readonly Language NewLanguage;

        public LanguageChangedEvent(Language oldLang, Language newLang)
        {
            OldLanguage = oldLang;
            NewLanguage = newLang;
        }
    }

    /// <summary>
    /// Manages localization: language switching, string lookup with
    /// fallback, format parameters, and plural rules.
    /// </summary>
    public class LocalizationManager
    {
        private readonly ILocalizationProvider _provider;
        private Language _currentLanguage = Language.zhCN;
        private LanguagePack _currentPack;
        private LanguagePack _fallbackPack;

        // Plural rule delegates per language
        private static readonly Dictionary<Language, Func<int, int>> PluralRules = new Dictionary<Language, Func<int, int>>
        {
            // Chinese/Japanese: no plural forms → always 0
            { Language.zhCN, _ => 0 },
            { Language.zhTW, _ => 0 },
            { Language.jaJP, _ => 0 },
            // English: 1=singular, else=plural (CLDR standard)
            { Language.enUS, count => count == 1 ? 0 : 1 }
        };

        public LocalizationManager(ILocalizationProvider provider, Language initialLanguage = Language.zhCN)
        {
            _provider = provider ?? throw new ArgumentNullException(nameof(provider));
            _currentLanguage = initialLanguage;
            LoadPacks();
        }

        // ── Properties ───────────────────────────────────────────────

        /// <summary>
        /// Current active language.
        /// </summary>
        public Language CurrentLanguage => _currentLanguage;

        /// <summary>
        /// Number of entries in the current language pack.
        /// </summary>
        public int EntryCount => _currentPack?.Entries?.Count ?? 0;

        // ── Language switching ────────────────────────────────────────

        /// <summary>
        /// Switch to a new language. Publishes LanguageChangedEvent.
        /// </summary>
        public void SetLanguage(Language language)
        {
            if (language == _currentLanguage) return;

            Language old = _currentLanguage;
            _currentLanguage = language;
            LoadPacks();

            EventBus.Publish(new LanguageChangedEvent(old, language));
        }

        // ── String lookup ────────────────────────────────────────────

        /// <summary>
        /// Get a localized string by key. Falls back to zhCN, then returns [key].
        /// </summary>
        public string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;

            // Try current language
            if (_currentPack != null && _currentPack.Entries.TryGetValue(key, out string value))
                return value;

            // Try fallback (zhCN)
            if (_fallbackPack != null && _fallbackPack != _currentPack &&
                _fallbackPack.Entries.TryGetValue(key, out string fallback))
                return fallback;

            // Not found — return key in brackets
            return $"[{key}]";
        }

        /// <summary>
        /// Get a localized string with format parameters.
        /// "Hello {0}, floor {1}" → string.Format(result, args)
        /// </summary>
        public string GetFormatted(string key, params object[] args)
        {
            string template = Get(key);
            try
            {
                return string.Format(template, args);
            }
            catch (FormatException)
            {
                return template;
            }
        }

        /// <summary>
        /// Get a localized string with plural handling.
        /// Looks up "{key}_0", "{key}_1", etc. based on plural rule.
        /// </summary>
        public string GetPlural(string key, int count)
        {
            int form = GetPluralForm(count);

            // For count=0, prefer form 0 (zero/special) if it exists
            if (count == 0)
            {
                string zeroKey = $"{key}_0";
                if (Get(zeroKey) != $"[{zeroKey}]")
                    form = 0;
            }
            // If GetPluralForm returned singular (form 0) but count > 0,
            // prefer form 1 (count template) if it exists.
            // Only promote when language has real plural rules (GetPluralForm(2) != 0),
            // otherwise Chinese (always returns 0) would incorrectly promote.
            else if (form == 0 && GetPluralForm(2) != 0)
            {
                string altKey = $"{key}_1";
                if (Get(altKey) != $"[{altKey}]")
                    form = 1;
            }

            string pluralKey = $"{key}_{form}";
            string result = Get(pluralKey);

            // If plural form not found, try base key with count substitution
            if (result == $"[{pluralKey}]")
            {
                result = Get(key);
                if (result != $"[{key}]")
                {
                    try { return string.Format(result, count); }
                    catch (FormatException) { return result; }
                }

                // Both plural key and base key missing — return [[key_form]]
                return $"[[{pluralKey}]]";
            }

            // Format {0} with count if present
            try { return string.Format(result, count); }
            catch (FormatException) { return result; }
        }

        /// <summary>
        /// Get a structured LocalizedString with metadata.
        /// </summary>
        public LocalizedString GetLocalized(string key)
        {
            string value = Get(key);
            bool found = value != $"[{key}]";
            return new LocalizedString(key, value, found);
        }

        /// <summary>
        /// Check if a key exists in the current or fallback language.
        /// </summary>
        public bool HasKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;

            if (_currentPack != null && _currentPack.Entries.ContainsKey(key))
                return true;

            if (_fallbackPack != null && _fallbackPack != _currentPack &&
                _fallbackPack.Entries.ContainsKey(key))
                return true;

            return false;
        }

        /// <summary>
        /// Get all keys in the current language pack.
        /// </summary>
        public IEnumerable<string> GetAllKeys()
        {
            if (_currentPack?.Entries == null) return Array.Empty<string>();
            return _currentPack.Entries.Keys;
        }

        // ── Plural rules ─────────────────────────────────────────────

        /// <summary>
        /// Get the plural form index for a count in the current language.
        /// </summary>
        public int GetPluralForm(int count)
        {
            if (PluralRules.TryGetValue(_currentLanguage, out var rule))
                return rule(count);
            return 0;
        }

        // ── Internal ─────────────────────────────────────────────────

        private void LoadPacks()
        {
            _currentPack = _provider.GetLanguagePack(_currentLanguage);
            _fallbackPack = _provider.GetLanguagePack(Language.zhCN);
        }
    }
}
