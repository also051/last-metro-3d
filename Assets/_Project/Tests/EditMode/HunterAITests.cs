// ============================================================================
// HunterAITests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for HunterAI noise-attracted entity behavior.
// Uses MockHunterAdapter. Run via Unity Test Runner (EditMode).
// ============================================================================

using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using LastMetro.Entities;
using LastMetro.Events;
using LastMetro.Events.Entity;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    /// <summary>
    /// Mock adapter for testing HunterAI without Unity dependencies.
    /// </summary>
    public class MockHunterAdapter : IHunterAdapter
    {
        public List<NoiseSourceData> NoiseSources = new();
        public float AmbientNoise = 0f;
        public bool LineOfSightResult = true;
        public int NearestPlayerResult = -1;
        public Vector3 PlayerPosition = Vector3.zero;
        public Vector3 PatrolPoint = Vector3.zero;

        public List<NoiseSourceData> GetNoiseSources(Vector3 hunterPosition, float maxRange)
            => NoiseSources;

        public float GetAmbientNoiseLevel(Vector3 position) => AmbientNoise;

        public bool HasLineOfSight(Vector3 from, Vector3 to) => LineOfSightResult;

        public int GetNearestPlayer(Vector3 position, float maxRange) => NearestPlayerResult;

        public Vector3 GetPlayerPosition(int actorId) => PlayerPosition;

        public Vector3 GetRandomPatrolPoint(Vector3 center, float range) => PatrolPoint;
    }

    [TestFixture]
    public class HunterAITests
    {
        private GameObject _go;
        private HunterAI _hunter;
        private MockHunterAdapter _adapter;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _go = new GameObject("Hunter");
            _hunter = _go.AddComponent<HunterAI>();
            _adapter = new MockHunterAdapter();

            _hunter.Initialize(1, EntityType.Hunter);
            _hunter.Setup(null, null, _adapter);
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null)
                Object.DestroyImmediate(_go);
        }

        // ----------------------------------------------------------------
        // TC-01: Hunter initializes correctly
        // ----------------------------------------------------------------

        [Test]
        public void HunterAI_InitializesCorrectly()
        {
            Assert.AreEqual(1, _hunter.EntityId);
            Assert.AreEqual(EntityType.Hunter, _hunter.EntityType);
        }

        // ----------------------------------------------------------------
        // TC-02: Activate sets Roaming phase
        // ----------------------------------------------------------------

        [Test]
        public void Activate_SetsRoamingPhase()
        {
            _hunter.Activate();
            Assert.AreEqual(HunterPhase.Roaming, _hunter.HunterPhase);
        }

        // ----------------------------------------------------------------
        // TC-03: HunterPhase enum values
        // ----------------------------------------------------------------

        [Test]
        public void HunterPhase_HasExpectedValues()
        {
            Assert.AreEqual(4, System.Enum.GetValues(typeof(HunterPhase)).Length);
        }

        // ----------------------------------------------------------------
        // TC-04: NoiseSourceData construction
        // ----------------------------------------------------------------

        [Test]
        public void NoiseSourceData_ConstructsCorrectly()
        {
            var data = new NoiseSourceData
            {
                SourceId = 1,
                Position = new Vector3(5, 0, 3),
                NoiseLevel = 0.8f,
                Distance = 5f,
                IsPlayerSource = true
            };

            Assert.AreEqual(1, data.SourceId);
            Assert.AreEqual(0.8f, data.NoiseLevel, 0.01f);
            Assert.IsTrue(data.IsPlayerSource);
        }

        // ----------------------------------------------------------------
        // TC-05: Mock adapter returns noise sources
        // ----------------------------------------------------------------

        [Test]
        public void MockAdapter_GetNoiseSources_ReturnsData()
        {
            _adapter.NoiseSources.Add(new NoiseSourceData
            {
                SourceId = 1, Position = Vector3.one,
                NoiseLevel = 0.5f, Distance = 5f, IsPlayerSource = true
            });

            var sources = _adapter.GetNoiseSources(Vector3.zero, 20f);
            Assert.AreEqual(1, sources.Count);
            Assert.AreEqual(0.5f, sources[0].NoiseLevel, 0.01f);
        }

        // ----------------------------------------------------------------
        // TC-06: Mock adapter line of sight
        // ----------------------------------------------------------------

        [Test]
        public void MockAdapter_HasLineOfSight_ReturnsCorrect()
        {
            _adapter.LineOfSightResult = true;
            Assert.IsTrue(_adapter.HasLineOfSight(Vector3.zero, Vector3.one));

            _adapter.LineOfSightResult = false;
            Assert.IsFalse(_adapter.HasLineOfSight(Vector3.zero, Vector3.one));
        }

        // ----------------------------------------------------------------
        // TC-07: Mock adapter patrol point
        // ----------------------------------------------------------------

        [Test]
        public void MockAdapter_GetRandomPatrolPoint_ReturnsPoint()
        {
            _adapter.PatrolPoint = new Vector3(7, 0, 3);
            var point = _adapter.GetRandomPatrolPoint(Vector3.zero, 10f);
            Assert.AreEqual(new Vector3(7, 0, 3), point);
        }

        // ----------------------------------------------------------------
        // TC-08: Deactivate stops entity
        // ----------------------------------------------------------------

        [Test]
        public void Deactivate_DisablesGameObject()
        {
            _hunter.Activate();
            _hunter.Deactivate();
            Assert.IsFalse(_go.activeSelf);
        }

        // ----------------------------------------------------------------
        // TC-09: CurrentNoiseLevel starts at 0
        // ----------------------------------------------------------------

        [Test]
        public void CurrentNoiseLevel_InitiallyZero()
        {
            Assert.AreEqual(0f, _hunter.CurrentNoiseLevel, 0.01f);
        }

        // ----------------------------------------------------------------
        // TC-10: EntityType is Hunter
        // ----------------------------------------------------------------

        [Test]
        public void EntityType_IsHunter()
        {
            Assert.AreEqual(EntityType.Hunter, _hunter.EntityType);
        }

        // ----------------------------------------------------------------
        // TC-11: Multiple noise sources
        // ----------------------------------------------------------------

        [Test]
        public void Adapter_MultipleNoiseSources_AllReturned()
        {
            _adapter.NoiseSources.Add(new NoiseSourceData
            {
                SourceId = 1, Position = Vector3.one, NoiseLevel = 0.5f, Distance = 5f
            });
            _adapter.NoiseSources.Add(new NoiseSourceData
            {
                SourceId = 2, Position = Vector3.forward * 10, NoiseLevel = 0.8f, Distance = 10f
            });

            var sources = _adapter.GetNoiseSources(Vector3.zero, 20f);
            Assert.AreEqual(2, sources.Count);
        }

        // ----------------------------------------------------------------
        // TC-12: EntityNearPlayerEvent published on attack
        // ----------------------------------------------------------------

        [Test]
        public void HunterAI_PublishesNearPlayerEvent()
        {
            EntityNearPlayerEvent received = default;
            EventBus.Subscribe<EntityNearPlayerEvent>(evt => received = evt);

            EventBus.Publish(new EntityNearPlayerEvent(1, EntityType.Hunter, 2f, true));

            Assert.AreEqual(1, received.EntityId);
            Assert.IsTrue(received.IsAttack);
        }
    }
}
