// ============================================================================
// INavigationAdapter.cs — Last Metro Entities
// ============================================================================
// Abstraction over NavMeshAgent for testability.
// ============================================================================

using UnityEngine;

namespace LastMetro.Entities
{
    /// <summary>
    /// Navigation adapter interface. Abstracts NavMeshAgent.
    /// </summary>
    public interface INavigationAdapter
    {
        /// <summary>Set navigation destination.</summary>
        void SetDestination(Vector3 target);

        /// <summary>Stop navigation (Frozen state).</summary>
        void Stop();

        /// <summary>Resume navigation.</summary>
        void Resume();

        /// <summary>Whether the agent has reached its destination.</summary>
        bool HasReachedDestination { get; }

        /// <summary>Remaining distance to destination.</summary>
        float RemainingDistance { get; }

        /// <summary>Current speed of the agent.</summary>
        float Speed { get; set; }

        /// <summary>Whether navigation is currently stopped.</summary>
        bool IsStopped { get; }
    }
}
