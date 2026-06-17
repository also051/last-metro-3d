// ============================================================================
// AudioMixerManagerTests.cs — Last Metro Tests
// ============================================================================
// Tests for AudioMixerManager: immediate volume, fade transitions,
// persistence, and reset.
// ============================================================================

using System;
using NUnit.Framework;
using LastMetro.Audio;

namespace LastMetro.Tests.EditMode.AudioTests
{
    [TestFixture]
    public class AudioMixerManagerTests
    {
        private MockAudioAdapter _adapter;
        private AudioMixerManager _mixer;
        private float _mockTime;

        [SetUp]
        public void SetUp()
        {
            _adapter = new MockAudioAdapter();
            _mockTime = 100f;
            _mixer = new AudioMixerManager(_adapter, () => _mockTime);
        }

        // ── Initial state ────────────────────────────────────────────

        [Test]
        public void InitialSettings_AreDefaults()
        {
            var s = _mixer.Settings;
            Assert.AreEqual(1f, s.Master, 0.01f);
            Assert.AreEqual(0.8f, s.BGM, 0.01f);
            Assert.AreEqual(1f, s.SFX, 0.01f);
            Assert.AreEqual(0.7f, s.Ambient, 0.01f);
            Assert.AreEqual(1f, s.Voice, 0.01f);
            Assert.AreEqual(0.8f, s.UI, 0.01f);
        }

        [Test]
        public void IsFading_FalseInitially()
        {
            Assert.IsFalse(_mixer.IsFading);
        }

        // ── Immediate volume control ─────────────────────────────────

        [Test]
        public void SetMasterVolume_UpdatesImmediately()
        {
            _mixer.SetMasterVolume(0.5f);
            Assert.AreEqual(0.5f, _mixer.Settings.Master, 0.01f);
            Assert.AreEqual(1, _adapter.MasterVolumeSets.Count);
        }

        [Test]
        public void SetMasterVolume_ClampsToRange()
        {
            _mixer.SetMasterVolume(-0.1f);
            Assert.AreEqual(0f, _mixer.Settings.Master, 0.01f);

            _mixer.SetMasterVolume(1.5f);
            Assert.AreEqual(1f, _mixer.Settings.Master, 0.01f);
        }

        [Test]
        public void SetCategoryVolume_UpdatesImmediately()
        {
            _mixer.SetCategoryVolume(AudioCategory.BGM, 0.3f);
            Assert.AreEqual(0.3f, _mixer.Settings.BGM, 0.01f);
            Assert.AreEqual(1, _adapter.CategoryVolumeSets.Count);
            Assert.AreEqual(AudioCategory.BGM, _adapter.CategoryVolumeSets[0].category);
        }

        [Test]
        public void SetCategoryVolume_ClampsToRange()
        {
            _mixer.SetCategoryVolume(AudioCategory.SFX, -0.5f);
            Assert.AreEqual(0f, _mixer.Settings.SFX, 0.01f);
        }

        // ── Fade transitions ─────────────────────────────────────────

        [Test]
        public void FadeMaster_StartsFade()
        {
            _mixer.FadeMaster(0.2f, 2f);
            Assert.IsTrue(_mixer.IsFading);
        }

        [Test]
        public void FadeMaster_ZeroDuration_SetsImmediately()
        {
            _mixer.FadeMaster(0.2f, 0f);
            Assert.IsFalse(_mixer.IsFading);
            Assert.AreEqual(0.2f, _mixer.Settings.Master, 0.01f);
        }

        [Test]
        public void FadeMaster_CompletesOverTime()
        {
            _mixer.FadeMaster(0f, 2f);

            // Advance 1 second (halfway)
            _mockTime += 1f;
            _mixer.Tick();
            Assert.AreEqual(0.5f, _mixer.Settings.Master, 0.01f);
            Assert.IsTrue(_mixer.IsFading);

            // Advance 1 more second (complete)
            _mockTime += 1f;
            _mixer.Tick();
            Assert.AreEqual(0f, _mixer.Settings.Master, 0.01f);
            Assert.IsFalse(_mixer.IsFading);
        }

        [Test]
        public void FadeMaster_ReplacesExistingFade()
        {
            _mixer.FadeMaster(0f, 4f);
            _mockTime += 1f;
            _mixer.Tick();

            // Replace with new fade
            _mixer.FadeMaster(1f, 2f);
            _mockTime += 2f;
            _mixer.Tick();

            Assert.AreEqual(1f, _mixer.Settings.Master, 0.01f);
            Assert.IsFalse(_mixer.IsFading);
        }

        [Test]
        public void FadeCategory_CompletesOverTime()
        {
            _mixer.FadeCategory(AudioCategory.BGM, 0f, 2f);

            _mockTime += 2f;
            _mixer.Tick();

            Assert.AreEqual(0f, _mixer.Settings.BGM, 0.01f);
            Assert.IsFalse(_mixer.IsFading);
        }

        [Test]
        public void FadeCategory_IndependentPerCategory()
        {
            _mixer.FadeCategory(AudioCategory.BGM, 0f, 2f);
            _mixer.FadeCategory(AudioCategory.SFX, 0.5f, 1f);

            Assert.IsTrue(_mixer.IsFading);

            _mockTime += 1f;
            _mixer.Tick();

            // SFX done, BGM halfway
            Assert.AreEqual(0.5f, _mixer.Settings.SFX, 0.01f);
            Assert.AreEqual(0.4f, _mixer.Settings.BGM, 0.01f);
            Assert.IsTrue(_mixer.IsFading);

            _mockTime += 1f;
            _mixer.Tick();

            Assert.IsFalse(_mixer.IsFading);
            Assert.AreEqual(0f, _mixer.Settings.BGM, 0.01f);
        }

        // ── Persistence ──────────────────────────────────────────────

        [Test]
        public void RegisterPersistence_SaveAndLoad()
        {
            AudioVolumeSettings? saved = null;
            _mixer.RegisterPersistence(
                s => saved = s,
                () => new AudioVolumeSettings { Master = 0.42f, BGM = 0.5f, SFX = 0.6f, Ambient = 0.7f, Voice = 0.8f, UI = 0.9f }
            );

            _mixer.SaveSettings();
            Assert.IsNotNull(saved);
            Assert.AreEqual(1f, saved.Value.Master, 0.01f); // Default

            _mixer.LoadSettings();
            Assert.AreEqual(0.42f, _mixer.Settings.Master, 0.01f);
            Assert.AreEqual(0.5f, _mixer.Settings.BGM, 0.01f);
        }

        [Test]
        public void SaveSettings_NoCallback_DoesNotCrash()
        {
            _mixer.SaveSettings(); // No-op
        }

        [Test]
        public void LoadSettings_NoCallback_DoesNotCrash()
        {
            _mixer.LoadSettings(); // No-op
        }

        [Test]
        public void ApplyAndSave_AppliesAndSaves()
        {
            AudioVolumeSettings? saved = null;
            _mixer.RegisterPersistence(s => saved = s, null);

            var settings = new AudioVolumeSettings
            {
                Master = 0.5f, BGM = 0.5f, SFX = 0.5f,
                Ambient = 0.5f, Voice = 0.5f, UI = 0.5f
            };
            _mixer.ApplyAndSave(settings);

            Assert.AreEqual(0.5f, _mixer.Settings.Master, 0.01f);
            Assert.IsNotNull(saved);
            Assert.AreEqual(1, _adapter.AppliedSettings.Count);
        }

        // ── Reset ────────────────────────────────────────────────────

        [Test]
        public void ResetToDefaults_RestoresDefaults()
        {
            _mixer.SetMasterVolume(0.2f);
            _mixer.SetCategoryVolume(AudioCategory.BGM, 0.1f);

            _mixer.ResetToDefaults();

            Assert.AreEqual(1f, _mixer.Settings.Master, 0.01f);
            Assert.AreEqual(0.8f, _mixer.Settings.BGM, 0.01f);
            Assert.IsFalse(_mixer.IsFading);
        }

        [Test]
        public void ResetToDefaults_AppliesToAdapter()
        {
            _mixer.ResetToDefaults();
            Assert.AreEqual(1, _adapter.AppliedSettings.Count); // Only Reset (constructor doesn't call adapter)
        }

        // ── Tick with no fades ───────────────────────────────────────

        [Test]
        public void Tick_NoFades_DoesNotCrash()
        {
            _mixer.Tick(); // No-op
            Assert.IsFalse(_mixer.IsFading);
        }
    }
}
