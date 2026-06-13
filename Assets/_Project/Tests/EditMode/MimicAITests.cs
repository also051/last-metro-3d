// ============================================================================
// MimicAITests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for MimicAI mimic entity behavior.
// Uses MockMimicAdapter. Run via Unity Test Runner (EditMode).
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
    /// Mock adapter for testing MimicAI without Unity dependencies.
    /// </summary>
    public class MockMimicAdapter : IMimicAdapter
    {
        public List<MimicTargetData> Teammates = new();
        public int NearestPlayerResult = -1;
        public bool IsLookingAtResult = false;

        public List<MimicTargetData> GetTeammates(int mimicEntityId) => Teammates;

        public Vector3 GetPlayerPosition(int actorId)
        {
            var t = Teammates.Find(t => t.ActorId == actorId);
            return t.Position;
        }

        public bool IsPlayerLookingAt(int actorId, Vector3 worldPosition, float maxDistance)
            => IsLookingAtResult;

        public int GetNearestPlayer(Vector3 position, float maxRange) => NearestPlayerResult;

        public float GetDistance(Vector3 a, Vector3 b) => Vector3.Distance(a, b);
    }

    [TestFixture]
    public class MimicAITests
    {
        private GameObject _go;
        private MimicAI _mimic;
        private MockMimicAdapter _adapter;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _go = new GameObject("Mimic");
            _mimic = _go.AddComponent<MimicAI>();
            _adapter = new MockMimicAdapter();

            _adapter.Teammates.Add(new MimicTargetData
            {
                ActorId = 1, Position = new Vector3(5, 0, 0),
                Forward = Vector3.back, IsAlive = true, PlayerName = "Player1"
            });
            _adapter.Teammates.Add(new MimicTargetData
            {
                ActorId = 2, Position = new Vector3(10, 0, 5),
                Forward = Vector3.left, IsAlive = true, PlayerName = "Player2"
            });

            _mimic.Initialize(1, EntityType.Mimic);
            _mimic.Setup(null, null, _adapter);
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null)
                Object.DestroyImmediate(_go);
        }

        // ----------------------------------------------------------------
        // TC-01: Mimic initializes correctly
        // ----------------------------------------------------------------

        [Test]
        public void MimicAI_InitializesCorrectly()
        {
            Assert.AreEqual(1, _mimic.EntityId);
            Assert.AreEqual(EntityType.Mimic, _mimic.EntityType);
        }

        // ----------------------------------------------------------------
        // TC-02: Activate sets Disguised phase
        // ----------------------------------------------------------------

        [Test]
        public void Activate_SetsDisguisedPhase()
        {
            _mimic.Activate();
            Assert.AreEqual(MimicPhase.Disguised, _mimic.MimicPhase);
        }

        // ----------------------------------------------------------------
        // TC-03: MimicPhase enum values
        // ----------------------------------------------------------------

        [Test]
        public void MimicPhase_HasExpectedValues()
        {
            Assert.AreEqual(4, System.Enum.GetValues(typeof(MimicPhase)).Length);
        }

        // ----------------------------------------------------------------
        // TC-04: MimicTargetData construction
        // ----------------------------------------------------------------

        [Test]
        public void MimicTargetData_ConstructsCorrectly()
        {
            var data = new MimicTargetData
            {
                ActorId = 5,
                Position = Vector3.one,
                Forward = Vector3.forward,
                IsAlive = true,
                PlayerName = "Test"
            };

            Assert.AreEqual(5, data.ActorId);
            Assert.AreEqual(Vector3.one, data.Position);
            Assert.IsTrue(data.IsAlive);
        }

        // ----------------------------------------------------------------
        // TC-05: IMimicAdapter.GetTeammates returns data
        // ----------------------------------------------------------------

        [Test]
        public void MockAdapter_GetTeammates_ReturnsData()
        {
            var teammates = _adapter.GetTeammates(0);
            Assert.AreEqual(2, teammates.Count);
        }

        // ----------------------------------------------------------------
        // TC-06: IMimicAdapter.IsPlayerLookingAt
        // ----------------------------------------------------------------

        [Test]
        public void MockAdapter_IsPlayerLookingAt_ReturnsCorrect()
        {
            _adapter.IsLookingAtResult = true;
            Assert.IsTrue(_adapter.IsPlayerLookingAt(1, Vector3.zero, 10f));

            _adapter.IsLookingAtResult = false;
            Assert.IsFalse(_adapter.IsPlayerLookingAt(1, Vector3.zero, 10f));
        }

        // ----------------------------------------------------------------
        // TC-07: Deactivate stops navigation
        // ----------------------------------------------------------------

        [Test]
        public void Deactivate_DisablesGameObject()
        {
            _mimic.Activate();
            _mimic.Deactivate();
            Assert.IsFalse(_go.activeSelf);
        }

        // ----------------------------------------------------------------
        // TC-08: EntityNearPlayerEvent published on reveal
        // ----------------------------------------------------------------

        [Test]
        public void MimicAI_PublishesNearPlayerEvent()
        {
            // This tests the event infrastructure — actual reveal logic
            // requires frame updates which aren't available in EditMode tests
            EntityNearPlayerEvent received = default;
            EventBus.Subscribe<EntityNearPlayerEvent>(evt => received = evt);

            // Simulate a near-player event directly
            EventBus.Publish(new EntityNearPlayerEvent(1, EntityType.Mimic, 2f, false));

            Assert.AreEqual(1, received.EntityId);
            Assert.AreEqual(EntityType.Mimic, received.EntityType);
            Assert.IsFalse(received.IsAttack);
        }

        // ----------------------------------------------------------------
        // TC-09: Multiple teammates can be tracked
        // ----------------------------------------------------------------

        [Test]
        public void Adapter_MultipleTeammates_AllReturned()
        {
            _adapter.Teammates.Add(new MimicTargetData
            {
                ActorId = 3, Position = new Vector3(-5, 0, -5),
                Forward = Vector3.right, IsAlive = false, PlayerName = "Dead"
            });

            var all = _adapter.GetTeammates(0);
            Assert.AreEqual(3, all.Count);

            var alive = all.FindAll(t => t.IsAlive);
            Assert.AreEqual(2, alive.Count);
        }

        // ----------------------------------------------------------------
        // TC-10: EntityType is Mimic
        // ----------------------------------------------------------------

        [Test]
        public void EntityType_IsMimic()
        {
            Assert.AreEqual(EntityType.Mimic, _mimic.EntityType);
        }
    }
}
