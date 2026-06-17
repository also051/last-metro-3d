// ============================================================================
// AccessibilitySettingsTests — 无障碍设置测试
// ============================================================================

using NUnit.Framework;
using LastMetro.UI;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class AccessibilitySettingsTests
    {
        private AccessibilitySettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = new AccessibilitySettings();
        }

        [Test]
        public void Default_TextSizeIsMedium()
        {
            Assert.AreEqual(TextSizeLevel.Medium, _settings.TextSize);
        }

        [Test]
        public void Default_ColorblindIsNone()
        {
            Assert.AreEqual(ColorblindType.None, _settings.ColorblindMode);
        }

        [Test]
        public void Default_SubtitlesEnabled()
        {
            Assert.IsTrue(_settings.SubtitlesEnabled);
        }

        [Test]
        public void Default_ScreenShakeIsNormal()
        {
            Assert.AreEqual(ScreenShakeLevel.Normal, _settings.ScreenShake);
        }

        [Test]
        public void TextSize_Set_FiresEvent()
        {
            TextSizeLevel? received = null;
            _settings.OnTextSizeChanged += v => received = v;
            _settings.TextSize = TextSizeLevel.Large;
            Assert.AreEqual(TextSizeLevel.Large, received);
        }

        [Test]
        public void TextSize_SetSame_DoesNotFire()
        {
            int count = 0;
            _settings.OnTextSizeChanged += _ => count++;
            _settings.TextSize = TextSizeLevel.Medium;
            Assert.AreEqual(0, count);
        }

        [Test]
        public void TextSize_MarksDirty()
        {
            _settings.ClearDirty();
            _settings.TextSize = TextSizeLevel.Large;
            Assert.IsTrue(_settings.IsDirty);
        }

        [Test]
        public void ColorblindMode_Set_FiresEvent()
        {
            ColorblindType? received = null;
            _settings.OnColorblindChanged += v => received = v;
            _settings.ColorblindMode = ColorblindType.Protanopia;
            Assert.AreEqual(ColorblindType.Protanopia, received);
        }

        [Test]
        public void ColorblindIntensity_Clamped()
        {
            _settings.ColorblindIntensity = 2f;
            Assert.AreEqual(1f, _settings.ColorblindIntensity);
            _settings.ColorblindIntensity = -1f;
            Assert.AreEqual(0f, _settings.ColorblindIntensity);
        }

        [Test]
        public void HUDScale_Clamped()
        {
            _settings.HUDScale = 3f;
            Assert.AreEqual(2f, _settings.HUDScale);
            _settings.HUDScale = 0.1f;
            Assert.AreEqual(0.5f, _settings.HUDScale);
        }

        [Test]
        public void SubtitlesEnabled_Toggle_FiresEvent()
        {
            bool? received = null;
            _settings.OnSubtitlesToggled += v => received = v;
            _settings.SubtitlesEnabled = false;
            Assert.IsFalse(received);
        }

        [Test]
        public void SubtitleFontSize_Clamped()
        {
            _settings.SubtitleFontSize = 5f;
            Assert.AreEqual(12f, _settings.SubtitleFontSize);
            _settings.SubtitleFontSize = 100f;
            Assert.AreEqual(48f, _settings.SubtitleFontSize);
        }

        [Test]
        public void StickDeadzone_Clamped()
        {
            _settings.StickDeadzone = 1f;
            Assert.AreEqual(0.5f, _settings.StickDeadzone);
            _settings.StickDeadzone = -0.1f;
            Assert.AreEqual(0f, _settings.StickDeadzone);
        }

        [Test]
        public void MasterVolumeBoost_Clamped()
        {
            _settings.MasterVolumeBoost = 2f;
            Assert.AreEqual(1f, _settings.MasterVolumeBoost);
        }

        [Test]
        public void Apply_UpdatesAllSettings()
        {
            var data = AccessibilityData.Default;
            data.TextSize = TextSizeLevel.ExtraLarge;
            data.ColorblindMode = ColorblindType.Tritanopia;
            data.SubtitlesEnabled = false;
            _settings.Apply(data);

            Assert.AreEqual(TextSizeLevel.ExtraLarge, _settings.TextSize);
            Assert.AreEqual(ColorblindType.Tritanopia, _settings.ColorblindMode);
            Assert.IsFalse(_settings.SubtitlesEnabled);
        }

        [Test]
        public void Apply_FiresEvent()
        {
            bool fired = false;
            _settings.OnSettingsChanged += _ => fired = true;
            _settings.Apply(AccessibilityData.Default);
            Assert.IsTrue(fired);
        }

        [Test]
        public void ClearDirty_ResetsFlag()
        {
            _settings.TextSize = TextSizeLevel.Large;
            Assert.IsTrue(_settings.IsDirty);
            _settings.ClearDirty();
            Assert.IsFalse(_settings.IsDirty);
        }

        [Test]
        public void ResetToDefaults_ResetsAll()
        {
            _settings.TextSize = TextSizeLevel.ExtraLarge;
            _settings.ColorblindMode = ColorblindType.Protanopia;
            _settings.SubtitlesEnabled = false;
            _settings.ResetToDefaults();

            Assert.AreEqual(TextSizeLevel.Medium, _settings.TextSize);
            Assert.AreEqual(ColorblindType.None, _settings.ColorblindMode);
            Assert.IsTrue(_settings.SubtitlesEnabled);
        }

        [Test]
        public void ResetToDefaults_MarksDirty()
        {
            _settings.ClearDirty();
            _settings.ResetToDefaults();
            Assert.IsTrue(_settings.IsDirty);
        }

        [Test]
        public void GetTextScaleMultiplier_Small()
        {
            _settings.TextSize = TextSizeLevel.Small;
            Assert.AreEqual(0.85f, _settings.GetTextScaleMultiplier(), 0.001f);
        }

        [Test]
        public void GetTextScaleMultiplier_Medium()
        {
            Assert.AreEqual(1f, _settings.GetTextScaleMultiplier(), 0.001f);
        }

        [Test]
        public void GetTextScaleMultiplier_Large()
        {
            _settings.TextSize = TextSizeLevel.Large;
            Assert.AreEqual(1.25f, _settings.GetTextScaleMultiplier(), 0.001f);
        }

        [Test]
        public void GetTextScaleMultiplier_ExtraLarge()
        {
            _settings.TextSize = TextSizeLevel.ExtraLarge;
            Assert.AreEqual(1.5f, _settings.GetTextScaleMultiplier(), 0.001f);
        }

        [Test]
        public void IsScreenShakeEnabled_WhenOff()
        {
            _settings.ScreenShake = ScreenShakeLevel.Off;
            Assert.IsFalse(_settings.IsScreenShakeEnabled);
        }

        [Test]
        public void IsScreenShakeEnabled_WhenNormal()
        {
            Assert.IsTrue(_settings.IsScreenShakeEnabled);
        }

        [Test]
        public void ScreenShakeMultiplier_Off()
        {
            _settings.ScreenShake = ScreenShakeLevel.Off;
            Assert.AreEqual(0f, _settings.ScreenShakeMultiplier);
        }

        [Test]
        public void ScreenShakeMultiplier_Reduced()
        {
            _settings.ScreenShake = ScreenShakeLevel.Reduced;
            Assert.AreEqual(0.5f, _settings.ScreenShakeMultiplier);
        }

        [Test]
        public void ScreenShakeMultiplier_Normal()
        {
            Assert.AreEqual(1f, _settings.ScreenShakeMultiplier);
        }

        [Test]
        public void OnSettingsChanged_FiredForEveryProperty()
        {
            int count = 0;
            _settings.OnSettingsChanged += _ => count++;
            _settings.TextSize = TextSizeLevel.Large;
            _settings.ColorblindMode = ColorblindType.Protanopia;
            _settings.SubtitlesEnabled = false;
            Assert.AreEqual(3, count);
        }
    }
}
