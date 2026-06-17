// ============================================================================
// LobbyManager.cs — Last Metro Lobby
// ============================================================================
// Lobby manager implementation. Handles room create/join/leave, ready state,
// countdown, and kick. Uses INetworkAdapter for PUN2 abstraction.
// Publishes all state changes via EventBus.
//
// GDD: design/gdd/lobby-system.md
// ============================================================================

using System.Collections.Generic;
using UnityEngine;
using LastMetro.Foundation;
using LastMetro.Events.Lobby;
using LastMetro.Network;

namespace LastMetro.Lobby
{
    /// <summary>
    /// Lobby manager. Implements ILobbyManager.
    /// Uses INetworkAdapter for testability (no direct PUN2 dependency).
    /// </summary>
    public class LobbyManager : MonoBehaviour, ILobbyManager
    {
        // ================================================================
        // Dependencies
        // ================================================================

        private INetworkAdapter _network;
        private INetworkManager _networkManager;

        // ================================================================
        // State
        // ================================================================

        private bool _isInLobby;
        private bool _isHost;
        private bool _isLocalReady;
        private bool _isCountdownActive;
        private float _countdownRemaining;
        private LobbyRoomConfig _currentConfig;
        private readonly Dictionary<int, LobbyPlayerInfo> _players = new Dictionary<int, LobbyPlayerInfo>();

        // ================================================================
        // Anti-cheat / Anti-spam
        // ================================================================

        private float _joinCooldownTimer;
        private const float JoinCooldownSeconds = 3f;

        // ================================================================
        // ILobbyManager Properties
        // ================================================================

        public bool IsInLobby => _isInLobby;
        public bool IsHost => _isHost;
        public bool IsLocalReady => _isLocalReady;
        public bool IsCountdownActive => _isCountdownActive;
        public float CountdownRemaining => _countdownRemaining;
        public int OnlinePlayerCount => _players.Count;
        public int MinPlayersToStart => _currentConfig?.MinPlayersToStart ?? 2;

        public bool CanStart
        {
            get
            {
                if (_currentConfig == null) return false;
                return LobbyValidator.CanStartGame(
                    _players.Count,
                    _currentConfig.MinPlayersToStart,
                    AreAllReady(),
                    false); // hostForce is not a persistent state
            }
        }

        // ================================================================
        // Initialization
        // ================================================================

        public void Initialize(INetworkAdapter network, INetworkManager networkManager)
        {
            _network = network;
            _networkManager = networkManager;
        }

        // ================================================================
        // Room Management
        // ================================================================

        public void CreateRoom(LobbyRoomConfig config)
        {
            // Validate
            string nameError = LobbyValidator.ValidateRoomName(config.RoomName);
            if (nameError != null)
            {
                UnityEngine.Debug.LogError($"[Lobby] CreateRoom failed: {nameError}");
                return;
            }

            string pwError = LobbyValidator.ValidatePassword(config.Password);
            if (pwError != null)
            {
                UnityEngine.Debug.LogError($"[Lobby] CreateRoom failed: {pwError}");
                return;
            }

            // Check join cooldown
            if (_joinCooldownTimer > 0)
            {
                UnityEngine.Debug.LogWarning($"[Lobby] CreateRoom blocked: cooldown ({_joinCooldownTimer:F1}s remaining)");
                return;
            }

            _currentConfig = config;
            _networkManager.CreateRoom(config.RoomName, new RoomOptions
            {
                MaxPlayers = config.MaxPlayers,
                IsVisible = config.IsVisible,
                IsOpen = true,
                Password = config.Password
            });

            EnterLobby(config.RoomName, true);
        }

        public void JoinRoom(string roomName, string password = "")
        {
            // Validate
            string nameError = LobbyValidator.ValidateRoomName(roomName);
            if (nameError != null)
            {
                UnityEngine.Debug.LogError($"[Lobby] JoinRoom failed: {nameError}");
                return;
            }

            // Check join cooldown
            if (_joinCooldownTimer > 0)
            {
                UnityEngine.Debug.LogWarning($"[Lobby] JoinRoom blocked: cooldown ({_joinCooldownTimer:F1}s remaining)");
                return;
            }

            _networkManager.JoinRoom(roomName);
            EnterLobby(roomName, false);
        }

        public void LeaveRoom()
        {
            if (!_isInLobby) return;

            _networkManager.LeaveRoom();
            ExitLobby("Player left");

            // Start anti-spam cooldown
            _joinCooldownTimer = JoinCooldownSeconds;
        }

        public void CloseRoom()
        {
            if (!IsHost || !_isInLobby) return;

            // Kick all players (Host only)
            EventBus.Publish(new RoomClosedEvent());

            // TODO: Send RPC_KickRoomClose to all clients when PUN2 is integrated

            ExitLobby("Room closed by Host");
        }

        // ================================================================
        // Ready State
        // ================================================================

        public void ToggleReady()
        {
            if (!_isInLobby) return;

            _isLocalReady = !_isLocalReady;

            // Update local player info
            if (_players.ContainsKey(_network?.LocalActorId ?? 1))
            {
                var local = _players[_network?.LocalActorId ?? 1];
                _players[local.ActorId] = new LobbyPlayerInfo(
                    local.ActorId, local.PlayerName, _isLocalReady, local.IsHost, local.Ping);
            }

            // Publish event
            EventBus.Publish(new PlayerReadyChangedEvent(
                _network?.LocalActorId ?? 1, _isLocalReady));

            // TODO: Set PlayerPropertyKeys.IsReady via PUN2 when integrated

            // Check if countdown should start or cancel
            CheckCountdownState();
        }

        // ================================================================
        // Countdown
        // ================================================================

        public void StartCountdown()
        {
            if (!IsHost || !_isInLobby || _isCountdownActive) return;

            if (!CanStart)
            {
                UnityEngine.Debug.LogWarning("[Lobby] Cannot start: conditions not met");
                return;
            }

            _isCountdownActive = true;
            _countdownRemaining = _currentConfig?.LobbyCountdown ?? 5f;

            EventBus.Publish(new CountdownStartedEvent(_countdownRemaining));

            // TODO: Send RPC_LobbyCountdownStart to all clients
        }

        public void CancelCountdown()
        {
            if (!_isCountdownActive) return;

            _isCountdownActive = false;
            _countdownRemaining = 0;

            EventBus.Publish(new CountdownCancelledEvent("Host cancelled"));

            // TODO: Send RPC_LobbyCountdownCancel to all clients
        }

        // ================================================================
        // Kick
        // ================================================================

        public void KickPlayer(int actorId, string reason)
        {
            if (!IsHost || !_isInLobby) return;
            if (actorId == (_network?.LocalActorId ?? 1))
            {
                UnityEngine.Debug.LogWarning("[Lobby] Cannot kick yourself");
                return;
            }

            // Remove from player list
            _players.Remove(actorId);

            // Cancel countdown if active
            if (_isCountdownActive)
                CancelCountdown();

            EventBus.Publish(new PlayerKickedEvent(actorId, reason));

            // TODO: Send RPC_KickPlayer to target client
        }

        // ================================================================
        // State Queries
        // ================================================================

        public LobbyPlayerInfo[] GetAllPlayers()
        {
            var result = new LobbyPlayerInfo[_players.Count];
            _players.Values.CopyTo(result, 0);
            return result;
        }

        public LobbyPlayerInfo GetLocalPlayer()
        {
            int localId = _network?.LocalActorId ?? 1;
            if (_players.TryGetValue(localId, out var info))
                return info;
            return new LobbyPlayerInfo(localId, "Player", false, true, 0);
        }

        // ================================================================
        // Internal
        // ================================================================

        private void EnterLobby(string roomName, bool isHost)
        {
            _isInLobby = true;
            _isHost = isHost;
            _isLocalReady = false;
            _players.Clear();

            // Add local player
            int localId = _network?.LocalActorId ?? 1;
            _players[localId] = new LobbyPlayerInfo(localId, "Player", false, isHost, 0);

            EventBus.Publish(new LobbyEnteredEvent(roomName, isHost));
        }

        private void ExitLobby(string reason)
        {
            _isInLobby = false;
            _isHost = false;
            _isLocalReady = false;
            _isCountdownActive = false;
            _countdownRemaining = 0;
            _players.Clear();
            _currentConfig = null;

            EventBus.Publish(new LobbyExitedEvent());
        }

        private bool AreAllReady()
        {
            foreach (var player in _players.Values)
            {
                if (!player.IsReady) return false;
            }
            return true;
        }

        private void CheckCountdownState()
        {
            if (!IsHost) return;

            if (CanStart && !_isCountdownActive)
            {
                StartCountdown();
            }
            else if (_isCountdownActive && !CanStart)
            {
                CancelCountdown();
                EventBus.Publish(new CountdownCancelledEvent("Player unready"));
            }
        }

        // ================================================================
        // Unity Lifecycle
        // ================================================================

        private void Update()
        {
            // Join cooldown timer
            if (_joinCooldownTimer > 0)
            {
                _joinCooldownTimer -= Time.deltaTime;
                if (_joinCooldownTimer < 0) _joinCooldownTimer = 0;
            }

            // Countdown timer
            if (_isCountdownActive)
            {
                _countdownRemaining -= Time.deltaTime;
                if (_countdownRemaining <= 0)
                {
                    _isCountdownActive = false;
                    _countdownRemaining = 0;

                    // Game starts!
                    int seed = Random.Range(0, int.MaxValue);
                    EventBus.Publish(new GameStartedEvent(seed, "station_01"));

                    // TODO: Send RPC_GameStart to all clients
                }
            }
        }
    }
}
