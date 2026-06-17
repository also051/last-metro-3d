// ============================================================================
// AmbientManagerTests.cs — Last Metro Tests
// ============================================================================
// Tests for AmbientManager: profile management, layer activation,
// anomaly overlay, and volume control.
// ============================================================================

using System;
using NUnit.Framework;
using LastMetro.Audio;

namespace LastMetro.Tests.EditMode.AudioTests
{
    [TestFixture]
    public class AmbientManagerTests
    {
        private MockAudioAdapter _adapter;
        private AmbientManager _manager;

        [SetUp]
        public void SetUp()
        {
            _adapter = new MockAudioAdapter();
            _manager = new AmbientManager(_adapter);
        }

        // ── Profile registration ─────────────────────────────────────

        [Test]
        public void RegisterProfile_StoresProfile()
        {
            var profile = CreateProfile("modern");
            _manager.RegisterProfile(profile);
            Assert.IsTrue(_manager.HasProfile("modern"));
        }

        [Test]
        public void RegisterProfile_NullProfile_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _manager.RegisterProfile(null));
        }

        [Test]
        public void RegisterProfile_EmptyName_Throws()
        {
            var profile = new AmbientProfile { ProfileName = "" };
            Assert.Throws<ArgumentException>(() => _manager.RegisterProfile(profile));
        }

        [Test]
        public void RegisterProfile_DuplicateName_Replaces()
        {
            var profile1 = CreateProfile("modern", baseVol: 0.5f, includeDetails: false);
            var profile2 = CreateProfile("modern", baseVol: 0.8f, includeDetails: false);
            _manager.RegisterProfile(profile1);
            _manager.RegisterProfile(profile2);

            _manager.ActivateProfile("modern");
            Assert.AreEqual(1, _adapter.LoopStarts.Count);
            Assert.AreEqual(0.8f, _adapter.LoopStarts[0].volume, 0.01f);
        }

        // ── Profile activation ───────────────────────────────────────

        [Test]
        public void ActivateProfile_StartsBaseLayer()
        {
            _manager.RegisterProfile(CreateProfile("modern", includeDetails: false));
            _manager.ActivateProfile("modern");

            Assert.AreEqual(1, _adapter.LoopStarts.Count);
            Assert.AreEqual("station_hum", _adapter.LoopStarts[0].clipId);
            Assert.AreEqual(AudioCategory.Ambient, _adapter.LoopStarts[0].category);
            Assert.AreEqual("modern", _manager.ActiveProfileName);
        }

        [Test]
        public void ActivateProfile_StartsDetailLayers()
        {
            RegisterDefaultProfile();
            _manager.ActivateProfile("modern");

            // Base + 2 detail layers = 3 total
            Assert.AreEqual(3, _adapter.LoopStarts.Count);
            Assert.AreEqual("drips", _adapter.LoopStarts[1].clipId);
            Assert.AreEqual("creaks", _adapter.LoopStarts[2].clipId);
        }

        [Test]
        public void ActivateProfile_UnregisteredProfile_Throws()
        {
            Assert.Throws<ArgumentException>(() => _manager.ActivateProfile("nonexistent"));
        }

        [Test]
        public void ActivateProfile_StopsPreviousLayers()
        {
            RegisterDefaultProfile();
            _manager.ActivateProfile("modern");

            var profile2 = CreateProfile("horror", baseClip: "horror_ambience", includeDetails: false);
            _manager.RegisterProfile(profile2);
            _manager.ActivateProfile("horror");

            // Old 3 loops stopped + new 1 started
            Assert.AreEqual(3, _adapter.LoopStops.Count);
            Assert.AreEqual(4, _adapter.LoopStarts.Count); // 3 old + 1 new
        }

        [Test]
        public void ActivateProfile_StopLayersWithFade()
        {
            RegisterDefaultProfile();
            _manager.ActivateProfile("modern");

            var profile2 = CreateProfile("horror");
            _manager.RegisterProfile(profile2);
            _manager.ActivateProfile("horror", 2f);

            foreach (var stop in _adapter.LoopStops)
                Assert.AreEqual(2f, stop.fadeDuration, 0.01f);
        }

        // ── Stop all layers ──────────────────────────────────────────

        [Test]
        public void StopAllLayers_StopsEverything()
        {
            RegisterDefaultProfile();
            _manager.ActivateProfile("modern");
            _manager.StopAllLayers();

            Assert.AreEqual(3, _adapter.LoopStops.Count);
            Assert.IsNull(_manager.ActiveProfileName);
        }

        [Test]
        public void StopAllLayers_WithFadeDuration()
        {
            RegisterDefaultProfile();
            _manager.ActivateProfile("modern");
            _manager.StopAllLayers(1.5f);

            foreach (var stop in _adapter.LoopStops)
                Assert.AreEqual(1.5f, stop.fadeDuration, 0.01f);
        }

        // ── Anomaly overlay ──────────────────────────────────────────

        [Test]
        public void ActivateAnomalyOverlay_StartsOverlayLoop()
        {
            RegisterDefaultProfile();
            _manager.ActivateProfile("modern");
            _manager.ActivateAnomalyOverlay();

            Assert.IsTrue(_manager.IsAnomalyOverlayActive);
            Assert.AreEqual(4, _adapter.LoopStarts.Count); // base + 2 detail + overlay
            Assert.AreEqual("anomaly_drone", _adapter.LoopStarts[3].clipId);
        }

        [Test]
        public void ActivateAnomalyOverlay_FadesIn()
        {
            RegisterDefaultProfile();
            _manager.ActivateProfile("modern");
            _adapter.LoopStarts.Clear();
            _adapter.LoopVolumeSets.Clear();

            _manager.ActivateAnomalyOverlay(1f);

            Assert.AreEqual(1, _adapter.LoopStarts.Count);
            Assert.AreEqual(1, _adapter.LoopVolumeSets.Count);
            Assert.AreEqual(0.5f, _adapter.LoopVolumeSets[0].targetVolume, 0.01f);
        }

        [Test]
        public void ActivateAnomalyOverlay_NoProfile_DoesNothing()
        {
            _manager.ActivateAnomalyOverlay();
            Assert.IsFalse(_manager.IsAnomalyOverlayActive);
        }

        [Test]
        public void ActivateAnomalyOverlay_AlreadyActive_DoesNothing()
        {
            RegisterDefaultProfile();
            _manager.ActivateProfile("modern");
            _manager.ActivateAnomalyOverlay();

            int startCount = _adapter.LoopStarts.Count;
            _manager.ActivateAnomalyOverlay();

            Assert.AreEqual(startCount, _adapter.LoopStarts.Count);
        }

        [Test]
        public void StopAnomalyOverlay_StopsOverlay()
        {
            RegisterDefaultProfile();
            _manager.ActivateProfile("modern");
            _manager.ActivateAnomalyOverlay();
            _manager.StopAnomalyOverlay();

            Assert.IsFalse(_manager.IsAnomalyOverlayActive);
            // Overlay was stopped
            Assert.IsTrue(_adapter.LoopStops.Exists(s => s.fadeDuration == 0.5f));
        }

        [Test]
        public void StopAnomalyOverlay_NotActive_DoesNothing()
        {
            RegisterDefaultProfile();
            _manager.ActivateProfile("modern");
            int stopCount = _adapter.LoopStops.Count;

            _manager.StopAnomalyOverlay();
            Assert.AreEqual(stopCount, _adapter.LoopStops.Count);
        }

        // ── Volume control ───────────────────────────────────────────

        [Test]
        public void SetAmbientVolume_AdjustsBaseLayer()
        {
            RegisterDefaultProfile();
            _manager.ActivateProfile("modern");
            _adapter.LoopVolumeSets.Clear();

            _manager.SetAmbientVolume(0.3f, 0.5f);

            Assert.AreEqual(1, _adapter.LoopVolumeSets.Count);
            Assert.AreEqual(0.3f, _adapter.LoopVolumeSets[0].targetVolume, 0.01f);
        }

        [Test]
        public void SetAmbientVolume_NoActiveProfile_DoesNothing()
        {
            _manager.SetAmbientVolume(0.5f);
            Assert.AreEqual(0, _adapter.LoopVolumeSets.Count);
        }

        // ── Queries ──────────────────────────────────────────────────

        [Test]
        public void IsPlaying_ReturnsTrueWhenActive()
        {
            RegisterDefaultProfile();
            _manager.ActivateProfile("modern");
            Assert.IsTrue(_manager.IsPlaying);
        }

        [Test]
        public void IsPlaying_ReturnsFalseWhenStopped()
        {
            RegisterDefaultProfile();
            _manager.ActivateProfile("modern");
            _manager.StopAllLayers();
            Assert.IsFalse(_manager.IsPlaying);
        }

        [Test]
        public void ActiveDetailLayerCount_ReturnsCorrectCount()
        {
            RegisterDefaultProfile();
            _manager.ActivateProfile("modern");
            Assert.AreEqual(2, _manager.ActiveDetailLayerCount);
        }

        // ── Helpers ──────────────────────────────────────────────────

        private AmbientProfile CreateProfile(string name, string baseClip = "station_hum",
            float baseVol = 0.6f, bool includeDetails = true)
        {
            return new AmbientProfile
            {
                ProfileName = name,
                BaseLayerClipId = baseClip,
                DetailLayerClipIds = includeDetails
                    ? new System.Collections.Generic.List<string> { "drips", "creaks" }
                    : new System.Collections.Generic.List<string>(),
                AnomalyOverlayClipId = "anomaly_drone",
                BaseVolume = baseVol,
                DetailVolume = 0.3f,
                AnomalyOverlayVolume = 0.5f
            };
        }

        private void RegisterDefaultProfile()
        {
            _manager.RegisterProfile(CreateProfile("modern"));
        }
    }
}
