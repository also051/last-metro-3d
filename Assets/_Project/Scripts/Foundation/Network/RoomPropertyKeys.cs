// ============================================================================
// RoomPropertyKeys.cs — Last Metro Foundation
// ============================================================================
// Room Custom Property keys for Photon PUN2 synchronization.
// Short keys (2-3 chars) for bandwidth efficiency.
// Host (MasterClient) writes these — clients read only.
//
// ADR-0003: Custom Properties Schema.
// ADR-0013: Network Sync Strategy.
// ============================================================================

namespace LastMetro.Network
{
    /// <summary>
    /// Room Custom Property keys. Short keys for bandwidth efficiency.
    /// Host (MasterClient) writes these. Clients read only.
    /// </summary>
    public static class RoomPropertyKeys
    {
        /// <summary>GameState enum (int). Maps to LastMetro.Events.GameState.</summary>
        public const string GameState = "gs";

        /// <summary>AnomalyState enum (int). Maps to LastMetro.Events.AnomalyState.</summary>
        public const string AnomalyState = "as";

        /// <summary>Current station ID (string).</summary>
        public const string StationId = "sid";

        /// <summary>Difficulty level (int).</summary>
        public const string Difficulty = "diff";

        /// <summary>Game start ServerTimestamp (int). Used for timer restoration after host migration.</summary>
        public const string GameStartTime = "gst";

        /// <summary>Run random seed (int). Ensures deterministic station generation.</summary>
        public const string RunSeed = "seed";
    }
}
