// ============================================================================
// AudioManagerTests.cs — Last Metro Tests
// ============================================================================
// Tests for AudioManager facade and StationRuntime integration.
// ============================================================================

using NUnit.Framework;
using LastMetro.Audio;
using LastMetro.Core;
using LastMetro.Events.Audio;
using LastMetro.Station;
using UnityEngine;

namespace LastMetro.Tests.EditMode.AudioTests
{
    [TestFixture]
    public class AudioManagerTests
    {
        private MockAudioAdapter _adapter;
        private AudioManager _audio;

        [SetUp]
        public void SetUp()
        {
            _adapter = new MockAudioAdapter();
            _audio = new AudioManager(_adapter);
        }

        // ── Constructor ──────────────────────────────────────────────

        [Test]
        public void Constructor_CreatesAmbientManager()
        {
            Assert.IsNotNull(_audio.Ambient);
        }

        [Test]
        public void Constructor_CreatesTerrorDirector()
        {
            Assert.IsNotNull(_audio.Terror);
        }

        [Test]
        public void Constructor_CreatesMixer()
        {
            Assert.IsNotNull(_audio.Mixer);
        }

        [Test]
        public void Constructor_StoresAdapter()
        {
            Assert.AreSame(_adapter, _audio.Adapter);
        }

        // ── Update ───────────────────────────────────────────────────

        [Test]
        public void Update_DoesNotCrash()
        {
            _audio.Update(0.016f);
        }

        // ── Reset ────────────────────────────────────────────────────

        [Test]
        public void Reset_ClearsTerror()
        {
            _audio.Terror.SetContribution(TerrorSource.Anomaly, 50f);
            _audio.Reset();
            Assert.AreEqual(0f, _audio.Terror.TerrorLevel, 0.01f);
        }

        [Test]
        public void Reset_StopsAmbient()
        {
            _audio.Ambient.RegisterProfile(new AmbientProfile
            {
                ProfileName = "test",
                BaseLayerClipId = "base"
            });
            _audio.Ambient.ActivateProfile("test");
            _audio.Reset();
            Assert.IsNull(_audio.Ambient.ActiveProfileName);
        }

        // ── StationRuntime integration ───────────────────────────────

        [Test]
        public void StationRuntime_HasAudioManager()
        {
            var runtime = CreateRuntime();
            Assert.IsNotNull(runtime.Audio);
        }

        [Test]
        public void StationRuntime_Initialize_CreatesAudio()
        {
            var runtime = CreateRuntime();
            runtime.Initialize();
            Assert.IsNotNull(runtime.Audio.Ambient);
            Assert.IsNotNull(runtime.Audio.Terror);
        }

        [Test]
        public void StationRuntime_AudioAdapter_IsInjected()
        {
            var adapter = new MockAudioAdapter();
            var runtime = CreateRuntime(adapter);
            Assert.AreSame(adapter, runtime.Audio.Adapter);
        }

        [Test]
        public void StationRuntime_DefaultAdapter_IsNullAudioAdapter()
        {
            var runtime = CreateRuntime();
            Assert.IsInstanceOf<NullAudioAdapter>(runtime.Audio.Adapter);
        }

        private StationRuntime CreateRuntime(IAudioAdapter adapter = null)
        {
            var config = ScriptableObject.CreateInstance<StationConfig>();
            config.gridWidth = 10;
            config.gridHeight = 10;
            config.roomCount = 6;
            config.puzzleDensity = 0.5f;
            config.anomalyIntensity = 0.5f;
            config.seed = 42;

            var gen = new StationGenerator(config);
            var layout = gen.Generate();
            var anomalySystem = new AnomalySystem(config.anomalyIntensity, config.seed);
            var ruleSystem = new RuleSystem();

            return new StationRuntime(config, layout, anomalySystem, ruleSystem, adapter);
        }
    }
}
