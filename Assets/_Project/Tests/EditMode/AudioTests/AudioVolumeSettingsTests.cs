// ============================================================================
// AudioVolumeSettingsTests.cs — Last Metro Tests
// ============================================================================
// Tests for AudioVolumeSettings: effective volume calculation and defaults.
// ============================================================================

using NUnit.Framework;
using LastMetro.Audio;

namespace LastMetro.Tests.EditMode.AudioTests
{
    [TestFixture]
    public class AudioVolumeSettingsTests
    {
        [Test]
        public void GetEffective_MasterTimesCategory()
        {
            var settings = new AudioVolumeSettings
            {
                Master = 0.5f,
                BGM = 0.8f,
                SFX = 1f,
                Ambient = 0.6f,
                Voice = 0.9f,
                UI = 0.7f
            };

            Assert.AreEqual(0.4f, settings.GetEffective(AudioCategory.BGM), 0.01f);
            Assert.AreEqual(0.5f, settings.GetEffective(AudioCategory.SFX), 0.01f);
            Assert.AreEqual(0.3f, settings.GetEffective(AudioCategory.Ambient), 0.01f);
            Assert.AreEqual(0.45f, settings.GetEffective(AudioCategory.Voice), 0.01f);
            Assert.AreEqual(0.35f, settings.GetEffective(AudioCategory.UI), 0.01f);
        }

        [Test]
        public void GetEffective_MasterZero_SilencesAll()
        {
            var settings = AudioVolumeSettings.Default;
            settings.Master = 0f;

            Assert.AreEqual(0f, settings.GetEffective(AudioCategory.BGM), 0.01f);
            Assert.AreEqual(0f, settings.GetEffective(AudioCategory.SFX), 0.01f);
            Assert.AreEqual(0f, settings.GetEffective(AudioCategory.Ambient), 0.01f);
        }

        [Test]
        public void Default_HasReasonableValues()
        {
            var settings = AudioVolumeSettings.Default;
            Assert.AreEqual(1f, settings.Master, 0.01f);
            Assert.AreEqual(0.8f, settings.BGM, 0.01f);
            Assert.AreEqual(1f, settings.SFX, 0.01f);
            Assert.AreEqual(0.7f, settings.Ambient, 0.01f);
            Assert.AreEqual(1f, settings.Voice, 0.01f);
            Assert.AreEqual(0.8f, settings.UI, 0.01f);
        }

        [Test]
        public void GetEffective_AllAtMax_ReturnsCategoryVolume()
        {
            var settings = new AudioVolumeSettings
            {
                Master = 1f,
                BGM = 1f,
                SFX = 1f,
                Ambient = 1f,
                Voice = 1f,
                UI = 1f
            };

            Assert.AreEqual(1f, settings.GetEffective(AudioCategory.BGM), 0.01f);
            Assert.AreEqual(1f, settings.GetEffective(AudioCategory.SFX), 0.01f);
        }
    }
}
