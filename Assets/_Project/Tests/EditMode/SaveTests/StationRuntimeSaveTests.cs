// ============================================================================
// StationRuntimeSaveTests.cs — Last Metro Tests
// ============================================================================
// Tests for StationRuntime save/load integration.
// ============================================================================

using NUnit.Framework;
using LastMetro.Audio;
using LastMetro.Core;
using LastMetro.Station;
using LastMetro.Tests.EditMode.AudioTests;
using UnityEngine;

namespace LastMetro.Tests.EditMode.SaveTests
{
    [TestFixture]
    public class StationRuntimeSaveTests
    {
        [Test]
        public void ToSaveData_PreservesSeed()
        {
            var runtime = CreateRuntime();
            runtime.Initialize();
            var data = runtime.ToSaveData();
            Assert.AreEqual(42, data.Seed);
        }

        [Test]
        public void ToSaveData_PreservesFloor()
        {
            var runtime = CreateRuntime();
            runtime.Initialize();
            var data = runtime.ToSaveData();
            Assert.AreEqual(0, data.CurrentFloor);
        }

        [Test]
        public void ToSaveData_PreservesRoomCount()
        {
            var runtime = CreateRuntime();
            runtime.Initialize();
            var data = runtime.ToSaveData();
            Assert.Greater(data.RoomCount, 0);
        }

        [Test]
        public void ToSaveData_PreservesTerrorLevel()
        {
            var adapter = new MockAudioAdapter();
            var runtime = CreateRuntime(adapter);
            runtime.Initialize();
            runtime.Audio.Terror.SetContribution(LastMetro.Events.Audio.TerrorSource.Anomaly, 50f);

            var data = runtime.ToSaveData();
            Assert.AreEqual(50f, data.TerrorLevel, 0.01f);
        }

        [Test]
        public void ToSaveData_SerializesAnomalies()
        {
            var runtime = CreateRuntime();
            runtime.Initialize();
            var data = runtime.ToSaveData();
            // Anomalies may or may not be injected depending on config
            Assert.IsNotNull(data.Anomalies);
        }

        [Test]
        public void ToSaveData_SerializesPuzzles()
        {
            var runtime = CreateRuntime();
            runtime.Initialize();
            var data = runtime.ToSaveData();
            Assert.IsNotNull(data.Puzzles);
            Assert.Greater(data.Puzzles.Count, 0);
        }

        [Test]
        public void RoundTrip_PreservesState()
        {
            var adapter = new MockAudioAdapter();
            var runtime = CreateRuntime(adapter);
            runtime.Initialize();
            runtime.Audio.Terror.SetContribution(LastMetro.Events.Audio.TerrorSource.Anomaly, 30f);

            var data = runtime.ToSaveData();

            // Create new runtime and restore
            var runtime2 = CreateRuntime(adapter);
            runtime2.Initialize();
            runtime2.LoadFromSaveData(data);

            Assert.AreEqual(data.TerrorLevel, runtime2.Audio.Terror.TerrorLevel, 0.01f);
        }

        [Test]
        public void LoadFromSaveData_Null_Throws()
        {
            var runtime = CreateRuntime();
            Assert.Throws<System.ArgumentNullException>(() => runtime.LoadFromSaveData(null));
        }

        [Test]
        public void ToSaveData_Null_Throws()
        {
            StationRuntime runtime = null;
            Assert.Throws<System.ArgumentNullException>(() => runtime.ToSaveData());
        }

        [Test]
        public void StationSaveData_DefaultValues()
        {
            var data = new StationSaveData();
            Assert.AreEqual(0, data.Seed);
            Assert.AreEqual(0, data.CurrentFloor);
            Assert.AreEqual(0, data.TerrorLevel);
            Assert.IsNotNull(data.Anomalies);
            Assert.IsNotNull(data.Puzzles);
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
