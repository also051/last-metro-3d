// ============================================================================
// PlayerPropertyKeys.cs — Last Metro Foundation
// ============================================================================
// Player Custom Property keys for Photon PUN2 synchronization.
// Short keys (2-3 chars) for bandwidth efficiency.
//
// Authority model:
//   Local-client authoritative: PlayerName, IsReady (lobby only)
//   Host authoritative: Sanity, IsAlive, InventorySlots, CurrentRoomId
//     Host writes these for ALL players. Clients read only.
//
// ADR-0003: Custom Properties Schema.
// ADR-0013: Network Sync Strategy.
// ============================================================================

namespace LastMetro.Network
{
    /// <summary>
    /// Player Custom Property keys. Short keys for bandwidth efficiency.
    /// Authority: PlayerName/IsReady = local client; others = Host.
    /// </summary>
    public static class PlayerPropertyKeys
    {
        /// <summary>Player display name (string). Local client sets.</summary>
        public const string PlayerName = "pn";

        /// <summary>Ready state (bool). Local client sets. Lobby only.</summary>
        public const string IsReady = "rdy";

        /// <summary>Sanity 0-100 (float). Host sets for all players.</summary>
        public const string Sanity = "san";

        /// <summary>Is alive (bool). Host sets for all players.</summary>
        public const string IsAlive = "alive";

        /// <summary>Inventory slot IDs (int[]). Host sets for all players.</summary>
        public const string InventorySlots = "inv";

        /// <summary>Current room/area ID (string). Host sets for all players.</summary>
        public const string CurrentRoomId = "rid";
    }
}
