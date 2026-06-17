// ============================================================================
// TerrorDirectorTests.cs — Last Metro Tests
// ============================================================================
// Tests for TerrorDirector: terror level calculation, tier transitions,
// BGM switching, stinger triggers, and contribution management.
// ============================================================================

using System;
using NUnit.Framework;
using LastMetro.Audio;
using LastMetro.Events.Audio;

namespace LastMetro.Tests.EditMode.AudioTests
{
    [TestFixture]
    public class TerrorDirectorTests
    {
        private MockAudioAdapter _adapter;
        private AmbientManager _ambient;
        private TerrorDirector _director;
        private float _mockTime;

        [SetUp]
        public void SetUp()
        {
            _adapter = new MockAudioAdapter();
            _ambient = new AmbientManager(_adapter);
            _mockTime = 100f;
            _director = new TerrorDirector(_adapter, _ambient, () => _mockTime);

            // Register a profile so anomaly overlay can activate
            _ambient.RegisterProfile(new AmbientProfile
            {
                ProfileName = "test",
                BaseLayerClipId = "base",
                AnomalyOverlayClipId = "drone"
            });
            _ambient.ActivateProfile("test");
        }

        // ── Initial state ────────────────────────────────────────────

        [Test]
        public void InitialTerrorLevel_IsZero()
        {
            Assert.AreEqual(0f, _director.TerrorLevel, 0.01f);
        }

        [Test]
        public void InitialTier_IsCalm()
        {
            Assert.AreEqual(TerrorTier.Calm, _director.CurrentTier);
        }

        // ── Contribution management ──────────────────────────────────

        [Test]
        public void SetContribution_IncreasesTerror()
        {
            _director.SetContribution(TerrorSource.Anomaly, 30f);
            Assert.AreEqual(30f, _director.TerrorLevel, 0.01f);
        }

        [Test]
        public void SetContribution_MultipleSources_Sums()
        {
            _director.SetContribution(TerrorSource.Anomaly, 20f);
            _director.SetContribution(TerrorSource.Entity, 15f);
            Assert.AreEqual(35f, _director.TerrorLevel, 0.01f);
        }

        [Test]
        public void SetContribution_CapsAt100()
        {
            _director.SetContribution(TerrorSource.Anomaly, 60f);
            _director.SetContribution(TerrorSource.Entity, 50f);
            Assert.AreEqual(100f, _director.TerrorLevel, 0.01f);
        }

        [Test]
        public void SetContribution_RespectsMaxContribution()
        {
            _director.MaxContribution = 40f;
            _director.SetContribution(TerrorSource.Anomaly, 60f);
            Assert.AreEqual(40f, _director.GetContribution(TerrorSource.Anomaly), 0.01f);
        }

        [Test]
        public void ClearContribution_RemovesSource()
        {
            _director.SetContribution(TerrorSource.Anomaly, 30f);
            _director.ClearContribution(TerrorSource.Anomaly);
            Assert.AreEqual(0f, _director.TerrorLevel, 0.01f);
        }

        [Test]
        public void GetContribution_ReturnsZeroForUnknown()
        {
            Assert.AreEqual(0f, _director.GetContribution(TerrorSource.Darkness));
        }

        // ── Tier transitions ─────────────────────────────────────────

        [Test]
        public void Tier_Uneasy_At25()
        {
            _director.SetContribution(TerrorSource.Anomaly, 25f);
            Assert.AreEqual(TerrorTier.Uneasy, _director.CurrentTier);
        }

        [Test]
        public void Tier_Tense_At50()
        {
            _director.SetContribution(TerrorSource.Anomaly, 50f);
            Assert.AreEqual(TerrorTier.Tense, _director.CurrentTier);
        }

        [Test]
        public void Tier_Panic_At75()
        {
            _director.SetContribution(TerrorSource.Anomaly, 75f);
            Assert.AreEqual(TerrorTier.Panic, _director.CurrentTier);
        }

        // ── BGM switching ────────────────────────────────────────────

        [Test]
        public void TierChange_Tense_SwitchesBGM()
        {
            _director.SetBGMConfig(new TerrorBGMConfig
            {
                CalmTrackId = "calm_bgm",
                TenseTrackId = "tense_bgm",
                CrossfadeDuration = 2f
            });

            _director.SetContribution(TerrorSource.Anomaly, 50f);

            Assert.AreEqual(1, _adapter.BGMPlays.Count);
            Assert.AreEqual("tense_bgm", _adapter.BGMPlays[0].trackId);
            Assert.AreEqual(2f, _adapter.BGMPlays[0].fadeDuration, 0.01f);
        }

        [Test]
        public void TierChange_Panic_SwitchesToPanicBGM()
        {
            _director.SetBGMConfig(new TerrorBGMConfig
            {
                CalmTrackId = "calm_bgm",
                PanicTrackId = "panic_bgm"
            });

            _director.SetContribution(TerrorSource.Anomaly, 80f);

            Assert.AreEqual(1, _adapter.BGMPlays.Count);
            Assert.AreEqual("panic_bgm", _adapter.BGMPlays[0].trackId);
        }

        [Test]
        public void TierChange_SameTrack_DoesNotRestart()
        {
            _director.SetBGMConfig(new TerrorBGMConfig
            {
                TenseTrackId = "tense_bgm"
            });

            _director.SetContribution(TerrorSource.Anomaly, 50f);
            Assert.AreEqual(1, _adapter.BGMPlays.Count);

            // Change within same tier
            _director.SetContribution(TerrorSource.Entity, 10f);
            Assert.AreEqual(1, _adapter.BGMPlays.Count); // No new play
        }

        [Test]
        public void TierChange_NoConfig_DoesNotCrash()
        {
            _director.SetContribution(TerrorSource.Anomaly, 50f);
            Assert.AreEqual(0, _adapter.BGMPlays.Count);
        }

        [Test]
        public void TierChange_EmptyTrackId_DoesNotPlay()
        {
            _director.SetBGMConfig(new TerrorBGMConfig { TenseTrackId = "" });
            _director.SetContribution(TerrorSource.Anomaly, 50f);
            Assert.AreEqual(0, _adapter.BGMPlays.Count);
        }

        // ── Anomaly overlay ──────────────────────────────────────────

        [Test]
        public void Tier_Tense_ActivatesAnomalyOverlay()
        {
            _director.SetContribution(TerrorSource.Anomaly, 50f);
            Assert.IsTrue(_ambient.IsAnomalyOverlayActive);
        }

        [Test]
        public void Tier_Calm_DeactivatesAnomalyOverlay()
        {
            _director.SetContribution(TerrorSource.Anomaly, 50f);
            Assert.IsTrue(_ambient.IsAnomalyOverlayActive);

            _director.ClearContribution(TerrorSource.Anomaly);
            Assert.IsFalse(_ambient.IsAnomalyOverlayActive);
        }

        // ── Stingers ─────────────────────────────────────────────────

        [Test]
        public void Stinger_TriggersAtThreshold()
        {
            _director.AddStinger(new TerrorStinger
            {
                SfxId = "jumpscare",
                TriggerThreshold = 60f,
                CooldownSeconds = 5f,
                RequiredSource = TerrorSource.None
            });

            _director.SetContribution(TerrorSource.Anomaly, 65f);

            Assert.AreEqual(1, _adapter.SFXCalls.Count);
            Assert.AreEqual("jumpscare", _adapter.SFXCalls[0].clipId);
        }

        [Test]
        public void Stinger_BelowThreshold_DoesNotTrigger()
        {
            _director.AddStinger(new TerrorStinger
            {
                SfxId = "jumpscare",
                TriggerThreshold = 60f,
                CooldownSeconds = 5f
            });

            _director.SetContribution(TerrorSource.Anomaly, 40f);
            Assert.AreEqual(0, _adapter.SFXCalls.Count);
        }

        [Test]
        public void Stinger_CooldownPreventsRetrigger()
        {
            _director.AddStinger(new TerrorStinger
            {
                SfxId = "jumpscare",
                TriggerThreshold = 50f,
                CooldownSeconds = 5f
            });

            // First trigger
            _director.SetContribution(TerrorSource.Anomaly, 55f);
            Assert.AreEqual(1, _adapter.SFXCalls.Count);

            // Change contribution but still above threshold
            _director.SetContribution(TerrorSource.Entity, 10f);
            // Should not trigger again due to cooldown
            Assert.AreEqual(1, _adapter.SFXCalls.Count);
        }

        [Test]
        public void Stinger_CooldownExpires_AllowsRetrigger()
        {
            _director.AddStinger(new TerrorStinger
            {
                SfxId = "jumpscare",
                TriggerThreshold = 50f,
                CooldownSeconds = 3f
            });

            _director.SetContribution(TerrorSource.Anomaly, 55f);
            Assert.AreEqual(1, _adapter.SFXCalls.Count);

            // Advance time past cooldown
            _mockTime += 4f;
            _director.Tick();

            // Trigger again by changing contribution
            _director.SetContribution(TerrorSource.Entity, 10f);
            Assert.AreEqual(2, _adapter.SFXCalls.Count);
        }

        [Test]
        public void Stinger_RequiredSource_FilteredCorrectly()
        {
            _director.AddStinger(new TerrorStinger
            {
                SfxId = "entity_stinger",
                TriggerThreshold = 30f,
                CooldownSeconds = 5f,
                RequiredSource = TerrorSource.Entity
            });

            // Anomaly pushes above threshold but stinger requires Entity
            _director.SetContribution(TerrorSource.Anomaly, 40f);
            Assert.AreEqual(0, _adapter.SFXCalls.Count);

            // Entity contribution triggers it
            _director.SetContribution(TerrorSource.Entity, 5f);
            Assert.AreEqual(1, _adapter.SFXCalls.Count);
        }

        // ── Reset ────────────────────────────────────────────────────

        [Test]
        public void Reset_ClearsAllState()
        {
            _director.SetBGMConfig(new TerrorBGMConfig { TenseTrackId = "tense" });
            _director.AddStinger(new TerrorStinger { SfxId = "scare", TriggerThreshold = 50f, CooldownSeconds = 5f });
            _director.SetContribution(TerrorSource.Anomaly, 60f);

            _director.Reset();

            Assert.AreEqual(0f, _director.TerrorLevel, 0.01f);
            Assert.AreEqual(TerrorTier.Calm, _director.CurrentTier);
            Assert.AreEqual(0f, _director.GetContribution(TerrorSource.Anomaly), 0.01f);
        }

        // ── MaxContribution ──────────────────────────────────────────

        [Test]
        public void MaxContribution_ClampedToRange()
        {
            _director.MaxContribution = -10f;
            Assert.AreEqual(0f, _director.MaxContribution, 0.01f);

            _director.MaxContribution = 200f;
            Assert.AreEqual(100f, _director.MaxContribution, 0.01f);
        }
    }
}
