// ============================================================================
// IMimicAdapter.cs — Last Metro Entities
// ============================================================================
// Interface for MimicAI to query player/teammate data.
// Abstracts Unity dependencies for testability.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

namespace LastMetro.Entities
{
    /// <summary>
    /// Data for a potential mimic target (teammate to impersonate).
    /// </summary>
    public struct MimicTargetData
    {
        public int ActorId;
        public Vector3 Position;
        public Vector3 Forward;
        public bool IsAlive;
        public string PlayerName;
    }

    /// <summary>
    /// Interface for MimicAI to query game state.
    /// </summary>
    public interface IMimicAdapter
    {
        /// <summary>
        /// Gets all teammates that the mimic can impersonate.
        /// Excludes the mimic's own position.
        /// </summary>
        List<MimicTargetData> GetTeammates(int mimicEntityId);

        /// <summary>
        /// Gets the position of a specific player.
        /// </summary>
        Vector3 GetPlayerPosition(int actorId);

        /// <summary>
        /// Checks if a specific player is looking at a world position.
        /// </summary>
        bool IsPlayerLookingAt(int actorId, Vector3 worldPosition, float maxDistance);

        /// <summary>
        /// Gets the nearest player to a world position.
        /// Returns -1 if no players found.
        /// </summary>
        int GetNearestPlayer(Vector3 position, float maxRange);

        /// <summary>
        /// Distance between two positions.
        /// </summary>
        float GetDistance(Vector3 a, Vector3 b);
    }
}
