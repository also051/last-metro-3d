// ============================================================================
// NetworkRPCs.cs — Last Metro Foundation
// ============================================================================
// RPC name constants for Photon PUN2.
// All RPC names prefixed with "RPC_" for clarity and collision avoidance.
// Centralizes all RPC strings — prevents typos causing silent failures.
//
// ADR-0003: RPC Naming Convention.
// ============================================================================

namespace LastMetro.Network
{
    /// <summary>
    /// RPC name constants. All prefixed with "RPC_".
    /// Use these instead of raw strings to prevent typos.
    /// </summary>
    public static class NetworkRPCs
    {
        // ================================================================
        // Room Management
        // ================================================================

        /// <summary>Player signals ready state in lobby.</summary>
        public const string PlayerReady = "RPC_PlayerReady";

        /// <summary>Host signals game start.</summary>
        public const string GameStart = "RPC_GameStart";

        /// <summary>Host signals game end.</summary>
        public const string GameEnd = "RPC_GameEnd";

        // ================================================================
        // Game State
        // ================================================================

        /// <summary>Host broadcasts game state change.</summary>
        public const string StateChange = "RPC_StateChange";

        /// <summary>Host initiates anomaly switch on a station.</summary>
        public const string AnomalySwitch = "RPC_AnomalySwitch";

        /// <summary>Client confirms anomaly switch animation complete.</summary>
        public const string AnomalySwitchComplete = "RPC_AnomalySwitchComplete";

        // ================================================================
        // Item Operations (request-confirm pattern)
        // ================================================================

        /// <summary>Client requests item pickup. Host validates.</summary>
        public const string RequestPickup = "RPC_RequestPickup";

        /// <summary>Host confirms item pickup.</summary>
        public const string ConfirmPickup = "RPC_ConfirmPickup";

        /// <summary>Host denies item pickup (invalid/out of range).</summary>
        public const string DenyPickup = "RPC_DenyPickup";

        /// <summary>Client requests item use. Host validates.</summary>
        public const string RequestUseItem = "RPC_RequestUseItem";

        /// <summary>Host confirms item use.</summary>
        public const string ConfirmUseItem = "RPC_ConfirmUseItem";

        /// <summary>Client drops item. Host broadcasts.</summary>
        public const string DropItem = "RPC_DropItem";

        // ================================================================
        // Entity Events
        // ================================================================

        /// <summary>Host broadcasts entity attack on player.</summary>
        public const string EntityAttack = "RPC_EntityAttack";

        /// <summary>Host broadcasts entity state change.</summary>
        public const string EntityStateChange = "RPC_EntityStateChange";

        // ================================================================
        // Player Events
        // ================================================================

        /// <summary>Host broadcasts player took damage.</summary>
        public const string PlayerDamaged = "RPC_PlayerDamaged";

        /// <summary>Host broadcasts player death.</summary>
        public const string PlayerDeath = "RPC_PlayerDeath";

        /// <summary>Host broadcasts player sanity change.</summary>
        public const string PlayerSanityChange = "RPC_PlayerSanityChange";

        // ================================================================
        // Reconnection
        // ================================================================

        /// <summary>Reconnecting client requests full game state.</summary>
        public const string RequestGameState = "RPC_RequestGameState";

        /// <summary>Host sends full game state snapshot to reconnecting client.</summary>
        public const string GameStateSnapshot = "RPC_GameStateSnapshot";

        // ================================================================
        // Lobby
        // ================================================================

        /// <summary>Host starts departure countdown.</summary>
        public const string LobbyCountdownStart = "RPC_LobbyCountdownStart";

        /// <summary>Host cancels departure countdown.</summary>
        public const string LobbyCountdownCancel = "RPC_LobbyCountdownCancel";

        /// <summary>Host kicks a player from the lobby.</summary>
        public const string KickPlayer = "RPC_KickPlayer";
    }
}
