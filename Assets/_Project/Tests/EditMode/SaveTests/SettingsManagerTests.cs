// ============================================================================
// SettingsManagerTests.cs — Last Metro Tests
// ============================================================================
// Tests for SettingsManager: settings modification, dirty tracking,
// persistence, defaults, and AudioVolumeSettings integration.
// ============================================================================

using System;
using NUnit.Framework;
using LastMetro.Audio;
using LastMetro.Core;

namespace LastMetro.Tests.EditMode.SaveTests
{
    [TestFixture]
    public class SettingsManagerTests
    {
        private MockSaveAdapter _adapter;
        private SettingsManager _manager;

        [SetUp]
        public void SetUp()
        {
            _adapter = new MockSaveAdapter();
            _manager = new SettingsManager(_adapter);
        }

        // ── Initial state ────────────────────────────────────────────

        [Test]
        public void InitialSettings_AreDefaults()
        {
            var s = _manager.Settings;
            Assert.AreEqual(1f, s.MasterVolume, 0.01f);
            Assert.AreEqual(0.8f, s.BGMVolume, 0.01f);
            Assert.AreEqual(1f, s.SFXVolume, 0.01f);
            Assert.AreEqual(0.7f, s.AmbientVolume, 0.01f);
            Assert.AreEqual(GraphicsQuality.High, s.Quality);
            Assert.IsTrue(s.VSync);
            Assert.AreEqual(60, s.TargetFPS);
            Assert.AreEqual("zh-CN", s.Language);
            Assert.IsTrue(s.Subtitles);
            Assert.IsTrue(s.AutoSave);
        }

        [Test]
        public void IsDirty_FalseInitially()
        {
            Assert.IsFalse(_manager.IsDirty);
        }

        [Test]
        public void Constructor_NullAdapter_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new SettingsManager(null));
        }

        // ── Audio settings ───────────────────────────────────────────

        [Test]
        public void SetMasterVolume_UpdatesAndMarksDirty()
        {
            _manager.SetMasterVolume(0.5f);
            Assert.AreEqual(0.5f, _manager.Settings.MasterVolume, 0.01f);
            Assert.IsTrue(_manager.IsDirty);
        }

        [Test]
        public void SetMasterVolume_ClampsToRange()
        {
            _manager.SetMasterVolume(-0.1f);
            Assert.AreEqual(0f, _manager.Settings.MasterVolume, 0.01f);

            _manager.SetMasterVolume(1.5f);
            Assert.AreEqual(1f, _manager.Settings.MasterVolume, 0.01f);
        }

        [Test]
        public void SetBGMVolume_Updates()
        {
            _manager.SetBGMVolume(0.3f);
            Assert.AreEqual(0.3f, _manager.Settings.BGMVolume, 0.01f);
        }

        [Test]
        public void SetSFXVolume_Updates()
        {
            _manager.SetSFXVolume(0.6f);
            Assert.AreEqual(0.6f, _manager.Settings.SFXVolume, 0.01f);
        }

        [Test]
        public void SetAmbientVolume_Updates()
        {
            _manager.SetAmbientVolume(0.4f);
            Assert.AreEqual(0.4f, _manager.Settings.AmbientVolume, 0.01f);
        }

        [Test]
        public void SetVoiceVolume_Updates()
        {
            _manager.SetVoiceVolume(0.9f);
            Assert.AreEqual(0.9f, _manager.Settings.VoiceVolume, 0.01f);
        }

        [Test]
        public void SetUIVolume_Updates()
        {
            _manager.SetUIVolume(0.2f);
            Assert.AreEqual(0.2f, _manager.Settings.UIVolume, 0.01f);
        }

        // ── Graphics settings ────────────────────────────────────────

        [Test]
        public void SetQuality_Updates()
        {
            _manager.SetQuality(GraphicsQuality.Low);
            Assert.AreEqual(GraphicsQuality.Low, _manager.Settings.Quality);
            Assert.IsTrue(_manager.IsDirty);
        }

        [Test]
        public void SetVSync_Updates()
        {
            _manager.SetVSync(false);
            Assert.IsFalse(_manager.Settings.VSync);
        }

        [Test]
        public void SetTargetFPS_ClampsToRange()
        {
            _manager.SetTargetFPS(30);
            Assert.AreEqual(30, _manager.Settings.TargetFPS);

            _manager.SetTargetFPS(10);
            Assert.AreEqual(15, _manager.Settings.TargetFPS);

            _manager.SetTargetFPS(300);
            Assert.AreEqual(240, _manager.Settings.TargetFPS);
        }

        [Test]
        public void SetFullScreen_Updates()
        {
            _manager.SetFullScreen(false);
            Assert.IsFalse(_manager.Settings.FullScreen);
        }

        // ── Controls settings ────────────────────────────────────────

        [Test]
        public void SetMouseSensitivity_ClampsToRange()
        {
            _manager.SetMouseSensitivity(2.5f);
            Assert.AreEqual(2.5f, _manager.Settings.MouseSensitivity, 0.01f);

            _manager.SetMouseSensitivity(0.01f);
            Assert.AreEqual(0.1f, _manager.Settings.MouseSensitivity, 0.01f);

            _manager.SetMouseSensitivity(10f);
            Assert.AreEqual(5f, _manager.Settings.MouseSensitivity, 0.01f);
        }

        [Test]
        public void SetInvertY_Updates()
        {
            _manager.SetInvertY(true);
            Assert.IsTrue(_manager.Settings.InvertY);
        }

        // ── Language settings ────────────────────────────────────────

        [Test]
        public void SetLanguage_Updates()
        {
            _manager.SetLanguage("en-US");
            Assert.AreEqual("en-US", _manager.Settings.Language);
            Assert.IsTrue(_manager.IsDirty);
        }

        [Test]
        public void SetLanguage_Empty_Throws()
        {
            Assert.Throws<ArgumentException>(() => _manager.SetLanguage(""));
        }

        [Test]
        public void SetLanguage_Null_Throws()
        {
            Assert.Throws<ArgumentException>(() => _manager.SetLanguage(null));
        }

        // ── Gameplay settings ────────────────────────────────────────

        [Test]
        public void SetSubtitles_Updates()
        {
            _manager.SetSubtitles(false);
            Assert.IsFalse(_manager.Settings.Subtitles);
        }

        [Test]
        public void SetSubtitleSize_ClampsToRange()
        {
            _manager.SetSubtitleSize(1.5f);
            Assert.AreEqual(1.5f, _manager.Settings.SubtitleSize, 0.01f);

            _manager.SetSubtitleSize(0.1f);
            Assert.AreEqual(0.5f, _manager.Settings.SubtitleSize, 0.01f);

            _manager.SetSubtitleSize(3f);
            Assert.AreEqual(2f, _manager.Settings.SubtitleSize, 0.01f);
        }

        [Test]
        public void SetShowDamageNumbers_Updates()
        {
            _manager.SetShowDamageNumbers(false);
            Assert.IsFalse(_manager.Settings.ShowDamageNumbers);
        }

        [Test]
        public void SetAutoSave_Updates()
        {
            _manager.SetAutoSave(false);
            Assert.IsFalse(_manager.Settings.AutoSave);
        }

        // ── Bulk operations ──────────────────────────────────────────

        [Test]
        public void ApplySettings_ReplacesAll()
        {
            var newSettings = new GameSettings
            {
                MasterVolume = 0.3f,
                Quality = GraphicsQuality.Low,
                Language = "en-US"
            };
            _manager.ApplySettings(newSettings);

            Assert.AreEqual(0.3f, _manager.Settings.MasterVolume, 0.01f);
            Assert.AreEqual(GraphicsQuality.Low, _manager.Settings.Quality);
            Assert.AreEqual("en-US", _manager.Settings.Language);
            Assert.IsTrue(_manager.IsDirty);
        }

        [Test]
        public void ApplySettings_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _manager.ApplySettings(null));
        }

        [Test]
        public void ResetToDefaults_RestoresDefaults()
        {
            _manager.SetMasterVolume(0.1f);
            _manager.SetQuality(GraphicsQuality.Low);
            _manager.ResetToDefaults();

            Assert.AreEqual(1f, _manager.Settings.MasterVolume, 0.01f);
            Assert.AreEqual(GraphicsQuality.High, _manager.Settings.Quality);
            Assert.IsTrue(_manager.IsDirty);
        }

        // ── AudioVolumeSettings integration ──────────────────────────

        [Test]
        public void ToAudioVolumeSettings_MapsCorrectly()
        {
            _manager.SetMasterVolume(0.5f);
            _manager.SetBGMVolume(0.6f);
            _manager.SetSFXVolume(0.7f);
            _manager.SetAmbientVolume(0.8f);
            _manager.SetVoiceVolume(0.9f);
            _manager.SetUIVolume(0.4f);

            var audio = _manager.ToAudioVolumeSettings();
            Assert.AreEqual(0.5f, audio.Master, 0.01f);
            Assert.AreEqual(0.6f, audio.BGM, 0.01f);
            Assert.AreEqual(0.7f, audio.SFX, 0.01f);
            Assert.AreEqual(0.8f, audio.Ambient, 0.01f);
            Assert.AreEqual(0.9f, audio.Voice, 0.01f);
            Assert.AreEqual(0.4f, audio.UI, 0.01f);
        }

        [Test]
        public void FromAudioVolumeSettings_MapsCorrectly()
        {
            var audio = new AudioVolumeSettings
            {
                Master = 0.1f,
                BGM = 0.2f,
                SFX = 0.3f,
                Ambient = 0.4f,
                Voice = 0.5f,
                UI = 0.6f
            };
            _manager.FromAudioVolumeSettings(audio);

            Assert.AreEqual(0.1f, _manager.Settings.MasterVolume, 0.01f);
            Assert.AreEqual(0.2f, _manager.Settings.BGMVolume, 0.01f);
            Assert.AreEqual(0.3f, _manager.Settings.SFXVolume, 0.01f);
            Assert.AreEqual(0.4f, _manager.Settings.AmbientVolume, 0.01f);
            Assert.AreEqual(0.5f, _manager.Settings.VoiceVolume, 0.01f);
            Assert.AreEqual(0.6f, _manager.Settings.UIVolume, 0.01f);
            Assert.IsTrue(_manager.IsDirty);
        }

        // ── Persistence ──────────────────────────────────────────────

        [Test]
        public void Save_WhenDirty_SavesToAdapter()
        {
            _manager.SetMasterVolume(0.5f);
            bool result = _manager.Save();

            Assert.IsTrue(result);
            Assert.AreEqual(1, _adapter.SaveCount);
            Assert.IsFalse(_manager.IsDirty);
        }

        [Test]
        public void Save_WhenNotDirty_ReturnsFalse()
        {
            bool result = _manager.Save();
            Assert.IsFalse(result);
            Assert.AreEqual(0, _adapter.SaveCount);
        }

        [Test]
        public void Load_FromAdapter_RestoresSettings()
        {
            // Save first
            _manager.SetMasterVolume(0.5f);
            _manager.SetQuality(GraphicsQuality.Low);
            _manager.Save();

            // New manager loads
            var manager2 = new SettingsManager(_adapter);
            bool result = manager2.Load();

            Assert.IsTrue(result);
            Assert.AreEqual(0.5f, manager2.Settings.MasterVolume, 0.01f);
            Assert.AreEqual(GraphicsQuality.Low, manager2.Settings.Quality);
            Assert.IsFalse(manager2.IsDirty);
        }

        [Test]
        public void Load_NoData_ReturnsFalse()
        {
            bool result = _manager.Load();
            Assert.IsFalse(result);
        }

        [Test]
        public void Load_CorruptedData_ReturnsFalse()
        {
            _adapter.Save("GameSettings", "not valid json{{{");
            bool result = _manager.Load();
            Assert.IsFalse(result);
        }

        [Test]
        public void DeleteSaved_RemovesFromAdapter()
        {
            _manager.SetMasterVolume(0.5f);
            _manager.Save();
            _manager.DeleteSaved();

            Assert.IsFalse(_adapter.HasKey("GameSettings"));
        }

        // ── Dirty flag ───────────────────────────────────────────────

        [Test]
        public void Save_ClearsDirtyFlag()
        {
            _manager.SetMasterVolume(0.5f);
            Assert.IsTrue(_manager.IsDirty);
            _manager.Save();
            Assert.IsFalse(_manager.IsDirty);
        }

        [Test]
        public void Load_ClearsDirtyFlag()
        {
            _manager.SetMasterVolume(0.5f);
            _manager.Save();
            _manager.SetBGMVolume(0.3f);
            Assert.IsTrue(_manager.IsDirty);

            var manager2 = new SettingsManager(_adapter);
            manager2.Load();
            Assert.IsFalse(manager2.IsDirty);
        }
    }
}
