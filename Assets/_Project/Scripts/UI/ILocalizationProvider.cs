// ============================================================================
// ILocalizationProvider.cs — Last Metro UI
// ============================================================================
// Interface for localization data sources.  Production uses JSON/CSV
// asset loading; tests use in-memory mock data.
// ============================================================================

using System.Collections.Generic;

namespace LastMetro.UI
{
    /// <summary>
    /// Provides language pack data to LocalizationManager.
    /// </summary>
    public interface ILocalizationProvider
    {
        /// <summary>
        /// Get all available language packs.
        /// </summary>
        IReadOnlyList<LanguagePack> GetAvailableLanguages();

        /// <summary>
        /// Get a specific language pack. Returns null if not available.
        /// </summary>
        LanguagePack GetLanguagePack(Language language);
    }
}
