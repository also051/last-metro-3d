// ============================================================================
// LocalizationManagerTests.cs — Last Metro Tests
// ============================================================================
// Tests for LocalizationManager: language switching, string lookup,
// fallback, formatting, plural rules, and key enumeration.
// ============================================================================

using System;
using System.Linq;
using NUnit.Framework;
using LastMetro.UI;

namespace LastMetro.Tests.EditMode.LocalizationTests
{
    [TestFixture]
    public class LocalizationManagerTests
    {
        private MockLocalizationProvider _provider;
        private LocalizationManager _mgr;

        [SetUp]
        public void SetUp()
        {
            _provider = new MockLocalizationProvider();
            _provider.RegisterDefaults();
            _mgr = new LocalizationManager(_provider, Language.zhCN);
        }

        // ── Initial state ────────────────────────────────────────────

        [Test]
        public void InitialLanguage_IszhCN()
        {
            Assert.AreEqual(Language.zhCN, _mgr.CurrentLanguage);
        }

        [Test]
        public void EntryCount_ReturnsPackSize()
        {
            Assert.AreEqual(13, _mgr.EntryCount);
        }

        [Test]
        public void Constructor_NullProvider_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new LocalizationManager(null));
        }

        // ── Language switching ────────────────────────────────────────

        [Test]
        public void SetLanguage_ChangesLanguage()
        {
            _mgr.SetLanguage(Language.enUS);
            Assert.AreEqual(Language.enUS, _mgr.CurrentLanguage);
        }

        [Test]
        public void SetLanguage_SameLanguage_NoChange()
        {
            _mgr.SetLanguage(Language.zhCN);
            Assert.AreEqual(Language.zhCN, _mgr.CurrentLanguage);
            // No event published — just verify no crash
        }

        [Test]
        public void SetLanguage_UpdatesEntryCount()
        {
            // enUS has 11 entries (missing rule.first, rule.second)
            _mgr.SetLanguage(Language.enUS);
            Assert.AreEqual(11, _mgr.EntryCount);
        }

        // ── String lookup ────────────────────────────────────────────

        [Test]
        public void Get_ExistingKey_ReturnsValue()
        {
            Assert.AreEqual("末班地铁", _mgr.Get("game.title"));
        }

        [Test]
        public void Get_MissingKey_ReturnsBracketedKey()
        {
            Assert.AreEqual("[nonexistent]", _mgr.Get("nonexistent"));
        }

        [Test]
        public void Get_NullKey_ReturnsEmpty()
        {
            Assert.AreEqual(string.Empty, _mgr.Get(null));
        }

        [Test]
        public void Get_EmptyKey_ReturnsEmpty()
        {
            Assert.AreEqual(string.Empty, _mgr.Get(""));
        }

        [Test]
        public void Get_AfterLanguageSwitch_ReturnsNewLanguage()
        {
            _mgr.SetLanguage(Language.enUS);
            Assert.AreEqual("Last Metro", _mgr.Get("game.title"));
        }

        // ── Fallback ─────────────────────────────────────────────────

        [Test]
        public void Get_MissingInCurrent_FallsBackTozhCN()
        {
            // enUS is missing rule.first, rule.second
            _mgr.SetLanguage(Language.enUS);
            Assert.AreEqual("不要回头看", _mgr.Get("rule.first"));
        }

        [Test]
        public void Get_MissingInBoth_ReturnsBracketedKey()
        {
            _mgr.SetLanguage(Language.enUS);
            Assert.AreEqual("[totally_missing]", _mgr.Get("totally_missing"));
        }

        [Test]
        public void Get_CurrentIszhCN_NoFallbackLoop()
        {
            // When current is zhCN, fallback is the same pack — no infinite loop
            Assert.AreEqual("末班地铁", _mgr.Get("game.title"));
        }

        // ── Format parameters ────────────────────────────────────────

        [Test]
        public void GetFormatted_SubstitutesArgs()
        {
            string result = _mgr.GetFormatted("hud.floor", 3);
            Assert.AreEqual("第 3 层", result);
        }

        [Test]
        public void GetFormatted_MultipleArgs()
        {
            string result = _mgr.GetFormatted("msg.items_count", 5);
            Assert.AreEqual("你有 5 个物品", result);
        }

        [Test]
        public void GetFormatted_MissingKey_ReturnsBracketed()
        {
            string result = _mgr.GetFormatted("[missing]", 1);
            Assert.AreEqual("[[missing]]", result);
        }

        [Test]
        public void GetFormatted_BadFormat_ReturnsTemplate()
        {
            // "game.title" has no {0} — extra arg is ignored gracefully
            string result = _mgr.GetFormatted("game.title", "extra");
            Assert.AreEqual("末班地铁", result);
        }

        // ── Plural rules ─────────────────────────────────────────────

        [Test]
        public void GetPlural_Chinese_AlwaysForm0()
        {
            // Chinese has no plural distinction → always _0
            Assert.AreEqual("无死亡", _mgr.GetPlural("msg.deaths", 0));
            Assert.AreEqual("无死亡", _mgr.GetPlural("msg.deaths", 1));
            Assert.AreEqual("无死亡", _mgr.GetPlural("msg.deaths", 5));
        }

        [Test]
        public void GetPlural_English_SingularForm()
        {
            _mgr.SetLanguage(Language.enUS);
            // msg.deaths_0 = "No deaths", msg.deaths_1 = "{0} deaths"
            Assert.AreEqual("No deaths", _mgr.GetPlural("msg.deaths", 0));
            Assert.AreEqual("1 deaths", _mgr.GetPlural("msg.deaths", 1));
        }

        [Test]
        public void GetPlural_English_PluralForm()
        {
            _mgr.SetLanguage(Language.enUS);
            Assert.AreEqual("5 deaths", _mgr.GetPlural("msg.deaths", 5));
        }

        [Test]
        public void GetPlural_MissingPluralForm_FallsBackToBase()
        {
            // If _0/_1 forms don't exist, falls back to base key
            string result = _mgr.GetPlural("game.title", 3);
            // game.title = "末班地铁" (no {0} → just returns as-is)
            Assert.AreEqual("末班地铁", result);
        }

        [Test]
        public void GetPlural_MissingKey_ReturnsBracketed()
        {
            Assert.AreEqual("[[missing_0]]", _mgr.GetPlural("missing", 1));
        }

        // ── GetPluralForm ────────────────────────────────────────────

        [Test]
        public void GetPluralForm_Chinese_AlwaysZero()
        {
            Assert.AreEqual(0, _mgr.GetPluralForm(0));
            Assert.AreEqual(0, _mgr.GetPluralForm(1));
            Assert.AreEqual(0, _mgr.GetPluralForm(100));
        }

        [Test]
        public void GetPluralForm_English_Singular()
        {
            _mgr.SetLanguage(Language.enUS);
            Assert.AreEqual(0, _mgr.GetPluralForm(1));
        }

        [Test]
        public void GetPluralForm_English_Plural()
        {
            _mgr.SetLanguage(Language.enUS);
            Assert.AreEqual(1, _mgr.GetPluralForm(0));
            Assert.AreEqual(1, _mgr.GetPluralForm(2));
            Assert.AreEqual(1, _mgr.GetPluralForm(100));
        }

        // ── GetLocalized ─────────────────────────────────────────────

        [Test]
        public void GetLocalized_ExistingKey_FoundTrue()
        {
            var ls = _mgr.GetLocalized("game.title");
            Assert.IsTrue(ls.Found);
            Assert.AreEqual("末班地铁", ls.Value);
            Assert.AreEqual("game.title", ls.Key);
        }

        [Test]
        public void GetLocalized_MissingKey_FoundFalse()
        {
            var ls = _mgr.GetLocalized("nonexistent");
            Assert.IsFalse(ls.Found);
            Assert.AreEqual("[nonexistent]", ls.Value);
        }

        // ── HasKey ───────────────────────────────────────────────────

        [Test]
        public void HasKey_ExistingKey_True()
        {
            Assert.IsTrue(_mgr.HasKey("game.title"));
        }

        [Test]
        public void HasKey_MissingKey_False()
        {
            Assert.IsFalse(_mgr.HasKey("nonexistent"));
        }

        [Test]
        public void HasKey_NullKey_False()
        {
            Assert.IsFalse(_mgr.HasKey(null));
        }

        [Test]
        public void HasKey_InFallbackLanguage_True()
        {
            _mgr.SetLanguage(Language.enUS);
            // rule.first exists in zhCN but not enUS
            Assert.IsTrue(_mgr.HasKey("rule.first"));
        }

        // ── GetAllKeys ───────────────────────────────────────────────

        [Test]
        public void GetAllKeys_ReturnsCurrentLanguageKeys()
        {
            var keys = _mgr.GetAllKeys().ToList();
            Assert.Contains("game.title", keys);
            Assert.Contains("menu.start", keys);
            Assert.AreEqual(13, keys.Count);
        }

        [Test]
        public void GetAllKeys_AfterLanguageSwitch_Updates()
        {
            _mgr.SetLanguage(Language.enUS);
            var keys = _mgr.GetAllKeys().ToList();
            Assert.AreEqual(11, keys.Count);
            Assert.IsFalse(keys.Contains("rule.first")); // Missing in enUS
        }

        // ── ToString ─────────────────────────────────────────────────

        [Test]
        public void LocalizedString_ToString_ReturnsValue()
        {
            var ls = _mgr.GetLocalized("game.title");
            Assert.AreEqual("末班地铁", ls.ToString());
        }

        [Test]
        public void LocalizedString_ToString_Missing_ReturnsBracketedKey()
        {
            var ls = _mgr.GetLocalized("nonexistent");
            Assert.AreEqual("[nonexistent]", ls.ToString());
        }
    }
}
