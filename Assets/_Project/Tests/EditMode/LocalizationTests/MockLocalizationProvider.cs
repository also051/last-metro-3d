// ============================================================================
// MockLocalizationProvider.cs — Last Metro Tests
// ============================================================================
// In-memory mock for ILocalizationProvider.
// ============================================================================

using System.Collections.Generic;
using LastMetro.UI;

namespace LastMetro.Tests.EditMode.LocalizationTests
{
    /// <summary>
    /// Mock localization provider with pre-loaded test data.
    /// </summary>
    public class MockLocalizationProvider : ILocalizationProvider
    {
        private readonly Dictionary<Language, LanguagePack> _packs = new Dictionary<Language, LanguagePack>();

        public void AddPack(LanguagePack pack)
        {
            _packs[pack.Language] = pack;
        }

        public IReadOnlyList<LanguagePack> GetAvailableLanguages()
        {
            return new List<LanguagePack>(_packs.Values);
        }

        public LanguagePack GetLanguagePack(Language language)
        {
            return _packs.TryGetValue(language, out var pack) ? pack : null;
        }

        /// <summary>
        /// Register default zhCN + enUS test packs.
        /// </summary>
        public void RegisterDefaults()
        {
            var zhCN = new LanguagePack
            {
                Language = Language.zhCN,
                LanguageName = "简体中文",
                Entries = new Dictionary<string, string>
                {
                    { "game.title", "末班地铁" },
                    { "menu.start", "开始游戏" },
                    { "menu.settings", "设置" },
                    { "menu.quit", "退出" },
                    { "hud.sanity", "理智值" },
                    { "hud.floor", "第 {0} 层" },
                    { "item.battery", "电池" },
                    { "item.battery.desc", "为手电筒充电" },
                    { "msg.items_count", "你有 {0} 个物品" },
                    { "msg.deaths_0", "无死亡" },
                    { "msg.deaths_1", "死亡 {0} 次" },
                    { "rule.first", "不要回头看" },
                    { "rule.second", "听到脚步声时停下" }
                }
            };

            var enUS = new LanguagePack
            {
                Language = Language.enUS,
                LanguageName = "English (US)",
                Entries = new Dictionary<string, string>
                {
                    { "game.title", "Last Metro" },
                    { "menu.start", "Start Game" },
                    { "menu.settings", "Settings" },
                    { "menu.quit", "Quit" },
                    { "hud.sanity", "Sanity" },
                    { "hud.floor", "Floor {0}" },
                    { "item.battery", "Battery" },
                    { "item.battery.desc", "Recharges your flashlight" },
                    { "msg.items_count", "You have {0} items" },
                    { "msg.deaths_0", "No deaths" },
                    { "msg.deaths_1", "{0} deaths" }
                    // Note: rule.first and rule.second missing — tests fallback
                }
            };

            AddPack(zhCN);
            AddPack(enUS);
        }

        public void Reset()
        {
            _packs.Clear();
        }
    }
}
