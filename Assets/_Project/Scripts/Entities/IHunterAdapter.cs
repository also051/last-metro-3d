// ============================================================================
// IHunterAdapter.cs — Last Metro Entities
// ============================================================================
// Interface for HunterAI to query noise sources.
// Abstracts Unity dependencies for testability.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

namespace LastMetro.Entities
{
    /// <summary>
    /// Data for a noise source that attracts the hunter.
    /// </summary>
    public struct NoiseSourceData
    {
        public int SourceId;        // Unique ID (player actor ID or environmental)
        public Vector3 Position;
        public float NoiseLevel;    // 0.0 (silent) to 1.0 (maximum)
        public float Distance;
        public bool IsPlayerSource; // true = player made the noise
    }

    /// <summary>
    /// Interface for HunterAI to query noise environment.
    /// </summary>
    public interface IHunterAdapter
    {
        /// <summary>
        /// Gets all active noise sources within range, sorted by loudness.
        /// </summary>
        List<NoiseSourceData> GetNoiseSources(Vector3 hunterPosition, float maxRange);

        /// <summary>
        /// Gets the noise level at a specific position (from all sources combined).
        /// </summary>
        float GetAmbientNoiseLevel(Vector3 position);

        /// <summary>
        /// Checks line-of-sight from hunter to a noise source position.
        /// Returns true if clear (no obstruction).
        /// </summary>
        bool HasLineOfSight(Vector3 from, Vector3 to);

        /// <summary>
        /// Gets the nearest player within range.
        /// Returns -1 if no player found.
        /// </summary>
        int GetNearestPlayer(Vector3 position, float maxRange);

        /// <summary>
        /// Gets the position of a specific player by actor ID.
        /// </summary>
        Vector3 GetPlayerPosition(int actorId);

        /// <summary>
        /// Gets a random patrol point within range of the hunter.
        /// Used when no noise source is detected.
        /// </summary>
        Vector3 GetRandomPatrolPoint(Vector3 center, float range);
    }
}
