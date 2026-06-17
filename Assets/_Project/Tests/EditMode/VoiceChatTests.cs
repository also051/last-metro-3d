// ============================================================================
// VoiceChatTests.cs — Last Metro Tests
// ============================================================================
// Tests for VoiceChatManager — proximity voice chat system.
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using LastMetro.Audio;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    // ====================================================================
    // Mock voice adapter
    // ====================================================================

    /// <summary>
    /// Mock voice adapter for testing.
    /// </summary>
    public class MockVoiceAdapter : IVoiceChatAdapter
    {
        public bool IsConnected { get; set; }
        public bool IsMicrophoneMuted { get; set; }
        public float LocalVoiceLevel { get; set; }
        public VoiceTransmitMode LastTransmitMode { get; private set; }

        public Dictionary<int, float> PlayerVolumes = new();
        public Dictionary<int, bool> PlayerMutedStates = new();
        public Dictionary<int, bool> PlayerSpeakingStates = new();

        public int ConnectCalls;
        public int DisconnectCalls;

        public void Connect()
        {
            ConnectCalls++;
            IsConnected = true;
        }

        public void Disconnect()
        {
            DisconnectCalls++;
            IsConnected = false;
        }

        public void SetMicrophoneMute(bool muted) => IsMicrophoneMuted = muted;
        public void SetTransmitMode(VoiceTransmitMode mode) => LastTransmitMode = mode;

        public void SetPlayerVolume(int actorId, float volume) => PlayerVolumes[actorId] = volume;
        public void SetPlayerMuted(int actorId, bool muted) => PlayerMutedStates[actorId] = muted;

        public float GetLocalVoiceLevel() => LocalVoiceLevel;
        public bool IsPlayerSpeaking(int actorId) =>
            PlayerSpeakingStates.TryGetValue(actorId, out var speaking) && speaking;

        public void Reset()
        {
            IsConnected = false;
            IsMicrophoneMuted = false;
            LocalVoiceLevel = 0f;
            PlayerVolumes.Clear();
            PlayerMutedStates.Clear();
            PlayerSpeakingStates.Clear();
            ConnectCalls = 0;
            DisconnectCalls = 0;
        }
    }

    // ====================================================================
    // VoiceChatManager tests
    // ====================================================================

    [TestFixture]
    public class VoiceChatManagerTests
    {
        private MockVoiceAdapter _adapter;
        private VoiceChatManager _manager;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _adapter = new MockVoiceAdapter();
            _manager = new VoiceChatManager(_adapter);
        }

        // ── Initialization ────────────────────────────────────────────

        [Test]
        public void Initialize_ConnectsAdapter()
        {
            _manager.Initialize(1, "Host");
            Assert.AreEqual(1, _adapter.ConnectCalls);
        }

        [Test]
        public void Initialize_SetsLocalPlayer()
        {
            _manager.Initialize(1, "Host");
            Assert.AreEqual(1, _manager.LocalActorId);
            Assert.IsNotNull(_manager.GetPlayer(1));
            Assert.AreEqual("Host", _manager.GetPlayer(1).PlayerName);
        }

        [Test]
        public void Initialize_PublishesConnectedEvent()
        {
            VoiceChatConnectedEvent received = default;
            EventBus.Subscribe<VoiceChatConnectedEvent>(evt => received = evt);

            _manager.Initialize(1, "Host");
            Assert.IsTrue(received.IsConnected);
        }

        [Test]
        public void Shutdown_DisconnectsAdapter()
        {
            _manager.Initialize(1, "Host");
            _manager.Shutdown();
            Assert.AreEqual(1, _adapter.DisconnectCalls);
        }

        [Test]
        public void Shutdown_ClearsPlayers()
        {
            _manager.Initialize(1, "Host");
            _manager.AddPlayer(2, "Guest");
            _manager.Shutdown();
            Assert.AreEqual(0, _manager.PlayerCount);
        }

        // ── Player management ─────────────────────────────────────────

        [Test]
        public void AddPlayer_IncrementsCount()
        {
            _manager.Initialize(1, "Host");
            _manager.AddPlayer(2, "Guest");
            Assert.AreEqual(2, _manager.PlayerCount);
        }

        [Test]
        public void AddPlayer_DuplicateIgnored()
        {
            _manager.Initialize(1, "Host");
            _manager.AddPlayer(2, "Guest");
            _manager.AddPlayer(2, "Guest2");
            Assert.AreEqual(2, _manager.PlayerCount);
        }

        [Test]
        public void RemovePlayer_DecrementsCount()
        {
            _manager.Initialize(1, "Host");
            _manager.AddPlayer(2, "Guest");
            Assert.IsTrue(_manager.RemovePlayer(2));
            Assert.AreEqual(1, _manager.PlayerCount);
        }

        [Test]
        public void RemovePlayer_NotFound_ReturnsFalse()
        {
            Assert.IsFalse(_manager.RemovePlayer(99));
        }

        [Test]
        public void GetPlayer_Exists_ReturnsState()
        {
            _manager.Initialize(1, "Host");
            Assert.IsNotNull(_manager.GetPlayer(1));
        }

        [Test]
        public void GetPlayer_NotExists_ReturnsNull()
        {
            Assert.IsNull(_manager.GetPlayer(99));
        }

        // ── Transmit mode ─────────────────────────────────────────────

        [Test]
        public void SetTransmitMode_UpdatesAdapter()
        {
            _manager.SetTransmitMode(VoiceTransmitMode.PushToTalk);
            Assert.AreEqual(VoiceTransmitMode.PushToTalk, _adapter.LastTransmitMode);
            Assert.AreEqual(VoiceTransmitMode.PushToTalk, _manager.TransmitMode);
        }

        [Test]
        public void PushToTalk_PressedReleased_Works()
        {
            _manager.PushToTalkPressed();
            _manager.PushToTalkReleased();
            // No assertion needed — just shouldn't throw
        }

        // ── Mute ──────────────────────────────────────────────────────

        [Test]
        public void SetMicrophoneMute_UpdatesAdapter()
        {
            _manager.Initialize(1, "Host");
            _manager.SetMicrophoneMute(true);
            Assert.IsTrue(_adapter.IsMicrophoneMuted);
        }

        [Test]
        public void SetMicrophoneMute_PublishesEvent()
        {
            VoicePlayerStateChangedEvent received = default;
            EventBus.Subscribe<VoicePlayerStateChangedEvent>(evt => received = evt);

            _manager.Initialize(1, "Host");
            _manager.SetMicrophoneMute(true);

            Assert.AreEqual(1, received.ActorId);
            Assert.IsTrue(received.IsMuted);
        }

        [Test]
        public void SetPlayerMuted_UpdatesState()
        {
            _manager.Initialize(1, "Host");
            _manager.AddPlayer(2, "Guest");
            _manager.SetPlayerMuted(2, true);

            Assert.IsTrue(_manager.GetPlayer(2).IsMuted);
        }

        [Test]
        public void TogglePlayerMute_Toggles()
        {
            _manager.Initialize(1, "Host");
            _manager.AddPlayer(2, "Guest");

            Assert.IsTrue(_manager.TogglePlayerMute(2));  // now muted
            Assert.IsTrue(_manager.GetPlayer(2).IsMuted);
            Assert.IsFalse(_manager.TogglePlayerMute(2)); // now unmuted
            Assert.IsFalse(_manager.GetPlayer(2).IsMuted);
        }

        // ── Proximity volume ──────────────────────────────────────────

        [Test]
        public void CalculateProximityVolume_AtZeroDistance_ReturnsMax()
        {
            Assert.AreEqual(1f, _manager.CalculateProximityVolume(0f), 0.01f);
        }

        [Test]
        public void CalculateProximityVolume_AtMaxDistance_ReturnsZero()
        {
            Assert.AreEqual(0f, _manager.CalculateProximityVolume(_manager.MaxHearDistance), 0.01f);
        }

        [Test]
        public void CalculateProximityVolume_AtHalfDistance_ReturnsMid()
        {
            float volume = _manager.CalculateProximityVolume(_manager.MaxHearDistance / 2f);
            Assert.Greater(volume, 0f);
            Assert.Less(volume, 1f);
        }

        [Test]
        public void CalculateProximityVolume_DecreasesWithDistance()
        {
            float near = _manager.CalculateProximityVolume(5f);
            float far = _manager.CalculateProximityVolume(20f);
            Assert.Greater(near, far);
        }

        [Test]
        public void CalculateProximityVolume_BeyondMax_ReturnsZero()
        {
            Assert.AreEqual(0f, _manager.CalculateProximityVolume(100f), 0.01f);
        }

        [Test]
        public void CalculateProximityVolume_RespectsMinVolume()
        {
            _manager.MinVolume = 0.1f;
            float volume = _manager.CalculateProximityVolume(_manager.MaxHearDistance - 1f);
            Assert.GreaterOrEqual(volume, 0.1f);
        }

        // ── Position updates ──────────────────────────────────────────

        [Test]
        public void UpdateLocalPosition_UpdatesState()
        {
            _manager.Initialize(1, "Host");
            _manager.UpdateLocalPosition(new Vector3(10, 0, 5));
            Assert.AreEqual(new Vector3(10, 0, 5), _manager.GetPlayer(1).Position);
        }

        [Test]
        public void UpdatePlayerPosition_UpdatesState()
        {
            _manager.Initialize(1, "Host");
            _manager.AddPlayer(2, "Guest");
            _manager.UpdatePlayerPosition(2, new Vector3(20, 0, 10));
            Assert.AreEqual(new Vector3(20, 0, 10), _manager.GetPlayer(2).Position);
        }

        // ── Tick ──────────────────────────────────────────────────────

        [Test]
        public void Tick_UpdatesDistances()
        {
            _manager.Initialize(1, "Host");
            _manager.AddPlayer(2, "Guest");

            _manager.UpdateLocalPosition(Vector3.zero);
            _manager.UpdatePlayerPosition(2, new Vector3(10, 0, 0));

            _manager.Tick();

            Assert.AreEqual(10f, _manager.GetPlayer(2).Distance, 0.01f);
        }

        [Test]
        public void Tick_UpdatesPlayerVolumes()
        {
            _manager.Initialize(1, "Host");
            _manager.AddPlayer(2, "Guest");

            _manager.UpdateLocalPosition(Vector3.zero);
            _manager.UpdatePlayerPosition(2, new Vector3(5, 0, 0));

            _manager.Tick();

            Assert.Greater(_adapter.PlayerVolumes[2], 0f);
        }

        [Test]
        public void Tick_DetectsLocalSpeaking_VAD()
        {
            _manager.Initialize(1, "Host");
            _manager.SetTransmitMode(VoiceTransmitMode.VoiceActivity);
            _adapter.LocalVoiceLevel = 0.5f; // Above threshold

            _manager.Tick();

            Assert.IsTrue(_manager.GetPlayer(1).IsSpeaking);
        }

        [Test]
        public void Tick_DetectsLocalSilence_VAD()
        {
            _manager.Initialize(1, "Host");
            _manager.SetTransmitMode(VoiceTransmitMode.VoiceActivity);
            _adapter.LocalVoiceLevel = 0.01f; // Below threshold

            _manager.Tick();

            Assert.IsFalse(_manager.GetPlayer(1).IsSpeaking);
        }

        [Test]
        public void Tick_PTT_NotSpeaking_WhenNotPressed()
        {
            _manager.Initialize(1, "Host");
            _manager.SetTransmitMode(VoiceTransmitMode.PushToTalk);
            _adapter.LocalVoiceLevel = 0.5f;

            _manager.Tick();

            Assert.IsFalse(_manager.GetPlayer(1).IsSpeaking);
        }

        [Test]
        public void Tick_PTT_Speaking_WhenPressed()
        {
            _manager.Initialize(1, "Host");
            _manager.SetTransmitMode(VoiceTransmitMode.PushToTalk);
            _adapter.LocalVoiceLevel = 0.5f;
            _manager.PushToTalkPressed();

            _manager.Tick();

            Assert.IsTrue(_manager.GetPlayer(1).IsSpeaking);
        }

        [Test]
        public void Tick_Muted_NotSpeaking()
        {
            _manager.Initialize(1, "Host");
            _adapter.IsMicrophoneMuted = true;
            _adapter.LocalVoiceLevel = 0.5f;

            _manager.Tick();

            Assert.IsFalse(_manager.GetPlayer(1).IsSpeaking);
        }

        // ── Hearing range ─────────────────────────────────────────────

        [Test]
        public void IsWithinHearingDistance_InRange_ReturnsTrue()
        {
            _manager.Initialize(1, "Host");
            _manager.AddPlayer(2, "Guest");
            _manager.UpdateLocalPosition(Vector3.zero);
            _manager.UpdatePlayerPosition(2, new Vector3(10, 0, 0));
            _manager.Tick();

            Assert.IsTrue(_manager.IsWithinHearingDistance(2));
        }

        [Test]
        public void IsWithinHearingDistance_OutOfRange_ReturnsFalse()
        {
            _manager.Initialize(1, "Host");
            _manager.AddPlayer(2, "Guest");
            _manager.UpdateLocalPosition(Vector3.zero);
            _manager.UpdatePlayerPosition(2, new Vector3(100, 0, 0));
            _manager.Tick();

            Assert.IsFalse(_manager.IsWithinHearingDistance(2));
        }

        [Test]
        public void GetPlayersInHearingRange_ReturnsInRange()
        {
            _manager.Initialize(1, "Host");
            _manager.AddPlayer(2, "Near");
            _manager.AddPlayer(3, "Far");
            _manager.UpdateLocalPosition(Vector3.zero);
            _manager.UpdatePlayerPosition(2, new Vector3(5, 0, 0));
            _manager.UpdatePlayerPosition(3, new Vector3(100, 0, 0));
            _manager.Tick();

            var inRange = _manager.GetPlayersInHearingRange().ToList();
            Assert.AreEqual(1, inRange.Count);
            Assert.AreEqual(2, inRange[0].ActorId);
        }

        // ── Query ─────────────────────────────────────────────────────

        [Test]
        public void GetSpeakingPlayers_ReturnsSpeaking()
        {
            _manager.Initialize(1, "Host");
            _manager.AddPlayer(2, "Guest");
            _adapter.PlayerSpeakingStates[2] = true;
            _manager.UpdateLocalPosition(Vector3.zero);
            _manager.UpdatePlayerPosition(2, Vector3.zero);
            _manager.Tick();

            var speaking = _manager.GetSpeakingPlayers().ToList();
            Assert.IsTrue(speaking.Any(p => p.ActorId == 2));
        }

        [Test]
        public void GetMutedPlayers_ReturnsMuted()
        {
            _manager.Initialize(1, "Host");
            _manager.AddPlayer(2, "Guest");
            _manager.SetPlayerMuted(2, true);

            var muted = _manager.GetMutedPlayers().ToList();
            Assert.AreEqual(1, muted.Count);
            Assert.AreEqual(2, muted[0].ActorId);
        }

        // ── Properties ────────────────────────────────────────────────

        [Test]
        public void MaxHearDistance_ClampsToMin()
        {
            _manager.MaxHearDistance = 0f;
            Assert.AreEqual(1f, _manager.MaxHearDistance);
        }

        [Test]
        public void MinVolume_ClampsToRange()
        {
            _manager.MinVolume = 2f;
            Assert.AreEqual(1f, _manager.MinVolume);
        }

        [Test]
        public void RolloffFactor_ClampsToMin()
        {
            _manager.RolloffFactor = 0f;
            Assert.AreEqual(0.1f, _manager.RolloffFactor);
        }

        // ── Constructor ───────────────────────────────────────────────

        [Test]
        public void Constructor_NullAdapter_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() => new VoiceChatManager(null));
        }
    }

    // ====================================================================
    // NullVoiceAdapter tests
    // ====================================================================

    [TestFixture]
    public class NullVoiceAdapterTests
    {
        [Test]
        public void IsConnected_AlwaysFalse()
        {
            var adapter = new NullVoiceAdapter();
            Assert.IsFalse(adapter.IsConnected);
        }

        [Test]
        public void IsMicrophoneMuted_AlwaysTrue()
        {
            var adapter = new NullVoiceAdapter();
            Assert.IsTrue(adapter.IsMicrophoneMuted);
        }

        [Test]
        public void GetLocalVoiceLevel_AlwaysZero()
        {
            var adapter = new NullVoiceAdapter();
            Assert.AreEqual(0f, adapter.GetLocalVoiceLevel());
        }

        [Test]
        public void IsPlayerSpeaking_AlwaysFalse()
        {
            var adapter = new NullVoiceAdapter();
            Assert.IsFalse(adapter.IsPlayerSpeaking(1));
        }
    }
}
