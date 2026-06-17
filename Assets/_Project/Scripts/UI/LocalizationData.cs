// ============================================================================
// LocalizationData.cs — Last Metro UI
// ============================================================================
// Data structures for the localization system.
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.UI
{
    /// <summary>
    /// Supported languages.
    /// </summary>
    public enum Language
    {
        zhCN = 0,  // 简体中文
        zhTW = 1,  // 繁体中文
        enUS = 2,  // English (US)
        jaJP = 3   // 日本語
    }

    /// <summary>
    /// A single language pack containing all translated strings.
    /// </summary>
    [Serializable]
    public class LanguagePack
    {
        public Language Language;
        public string LanguageName; // Display name, e.g. "简体中文"
        public Dictionary<string, string> Entries = new Dictionary<string, string>();
    }

    /// <summary>
    /// Localization key with optional metadata for complex formatting.
    /// </summary>
    [Serializable]
    public class LocalizationEntry
    {
        public string Key;
        public string Value;
        public string Context; // Optional: translator notes
    }

    /// <summary>
    /// Result of a localization lookup.
    /// </summary>
    public readonly struct LocalizedString
    {
        public readonly string Key;
        public readonly string Value;
        public readonly bool Found;

        public LocalizedString(string key, string value, bool found)
        {
            Key = key;
            Value = value;
            Found = found;
        }

        public override string ToString() => Found ? Value : $"[{Key}]";
    }
}
