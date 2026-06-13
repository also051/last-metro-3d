// ============================================================================
// SanitySystem.cs — Last Metro Core
// ============================================================================
// Player sanity system — sanity decreases from anomalies, darkness, entity
// proximity, and player death. Thresholds trigger penalties. Recovery requires
// specific actions (light, safe zone, puzzle solve).
// ============================================================================

using System.Collections.Generic;
using LastMetro.Events;
using LastMetro.Foundation;
using UnityEngine;

namespace LastMetro.Core
{
    /// <summary>
    /// Source of sanity change.
    /// </summary>
    public enum SanitySource
    {
        Anomaly,        // 异常 — seeing/being near anomalies
        Darkness,       // 黑暗 — being in dark areas
        EntityProximity,// 实体接近 — entity nearby
        PlayerDeath,    // 同伴死亡 — teammate dies
        RuleViolation,  // 违反规则 — breaking station rules
        SafeZone,       // 安全区 — recovery in safe areas
        PuzzleSolved,   // 解谜 — puzzle completion recovery
        ItemRecovery    // 道具 — recovery item usage
    }

    /// <summary>
    /// Event published when sanity changes.
    /// </summary>
    public readonly struct SanityChangedEvent
    {
        public readonly int PlayerActorId;
        public readonly float OldSanity;
        public readonly float NewSanity;
        public readonly float Delta;
        public readonly SanitySource Source;

        public SanityChangedEvent(int playerActorId, float oldSanity, float newSanity,
            float delta, SanitySource source)
        {
            PlayerActorId = playerActorId;
            OldSanity = oldSanity;
            NewSanity = newSanity;
            Delta = delta;
            Source = source;
        }
    }

    /// <summary>
    /// Event published when sanity tier changes.
    /// </summary>
    public readonly struct SanityTierChangedEvent
    {
        public readonly int PlayerActorId;
        public readonly SanityTier OldTier;
        public readonly SanityTier NewTier;

        public SanityTierChangedEvent(int playerActorId, SanityTier oldTier, SanityTier newTier)
        {
            PlayerActorId = playerActorId;
            OldTier = oldTier;
            NewTier = newTier;
        }
    }

    /// <summary>
    /// Event published when sanity penalty triggers.
    /// </summary>
    public readonly struct SanityPenaltyEvent
    {
        public readonly int PlayerActorId;
        public readonly SanityTier Tier;
        public readonly string PenaltyType;

        public SanityPenaltyEvent(int playerActorId, SanityTier tier, string penaltyType)
        {
            PlayerActorId = playerActorId;
            Tier = tier;
            PenaltyType = penaltyType;
        }
    }

    /// <summary>
    /// Manages sanity for a single player.
    /// </summary>
    public class SanitySystem
    {
        public const float MaxSanity = 100f;
        public const float MinSanity = 0f;

        // Tier thresholds
        private const float AlertThreshold = 70f;
        private const float PanicThreshold = 50f;
        private const float EdgeThreshold = 30f;
        private const float CollapsedThreshold = 10f;

        // Base drain rates per event
        private const float AnomalyDrain = 10f;
        private const float DarknessDrainPerSecond = 2f;
        private const float EntityProximityDrain = 15f;
        private const float PlayerDeathDrain = 25f;
        private const float RuleViolationDrain = 12f;

        // Recovery
        private const float SafeZoneRecoveryPerSecond = 3f;
        private const float PuzzleSolvedRecovery = 20f;
        private const float ItemRecovery = 30f;

        // Penalty cooldown (seconds)
        private const float PenaltyCooldown = 5f;

        private readonly int _playerActorId;
        private float _sanity;
        private SanityTier _tier;
        private float _lastPenaltyTime;
        private readonly System.Func<float> _getTime;
        private readonly System.Func<float> _drainMultiplier;

        /// <summary>
        /// Creates a sanity system for a player.
        /// </summary>
        /// <param name="playerActorId">Photon actor ID.</param>
        /// <param name="getTime">Time source for cooldowns.</param>
        /// <param name="drainMultiplier">Difficulty scaling factor.</param>
        public SanitySystem(int playerActorId,
            System.Func<float> getTime = null,
            System.Func<float> drainMultiplier = null)
        {
            _playerActorId = playerActorId;
            _getTime = getTime ?? (() => Time.time);
            _drainMultiplier = drainMultiplier ?? (() => 1f);
            _sanity = MaxSanity;
            _tier = SanityTier.Normal;
        }

        // ----------------------------------------------------------------
        // State
        // ----------------------------------------------------------------

        /// <summary>Current sanity value (0-100).</summary>
        public float Current => _sanity;

        /// <summary>Current sanity tier.</summary>
        public SanityTier Tier => _tier;

        /// <summary>Player actor ID.</summary>
        public int PlayerActorId => _playerActorId;

        /// <summary>Is the player in a critical state?</summary>
        public bool IsCritical => _tier == SanityTier.Edge || _tier == SanityTier.Collapsed;

        /// <summary>Is the player collapsed (sanity ≤ 10)?</summary>
        public bool IsCollapsed => _tier == SanityTier.Collapsed;

        /// <summary>Normalized sanity (0.0 to 1.0).</summary>
        public float Normalized => _sanity / MaxSanity;

        // ----------------------------------------------------------------
        // Drain
        // ----------------------------------------------------------------

        /// <summary>
        /// Drains sanity from an anomaly event.
        /// </summary>
        public void OnAnomaly(float multiplier = 1f)
        {
            ApplyDrain(AnomalyDrain * multiplier, SanitySource.Anomaly);
        }

        /// <summary>
        /// Drains sanity per second from darkness. Call from Update().
        /// </summary>
        public void OnDarkness(float deltaTime)
        {
            float drain = DarknessDrainPerSecond * deltaTime * _drainMultiplier();
            ApplyDrain(drain, SanitySource.Darkness);
        }

        /// <summary>
        /// Drains sanity from entity proximity.
        /// </summary>
        public void OnEntityProximity(float multiplier = 1f)
        {
            ApplyDrain(EntityProximityDrain * multiplier, SanitySource.EntityProximity);
        }

        /// <summary>
        /// Drains sanity from a teammate death.
        /// </summary>
        public void OnPlayerDeath()
        {
            ApplyDrain(PlayerDeathDrain, SanitySource.PlayerDeath);
        }

        /// <summary>
        /// Drains sanity from a rule violation.
        /// </summary>
        public void OnRuleViolation(float multiplier = 1f)
        {
            ApplyDrain(RuleViolationDrain * multiplier, SanitySource.RuleViolation);
        }

        // ----------------------------------------------------------------
        // Recovery
        // ----------------------------------------------------------------

        /// <summary>
        /// Recovers sanity per second in a safe zone. Call from Update().
        /// </summary>
        public void OnSafeZone(float deltaTime)
        {
            float recovery = SafeZoneRecoveryPerSecond * deltaTime;
            ApplyRecovery(recovery, SanitySource.SafeZone);
        }

        /// <summary>
        /// Recovers sanity from solving a puzzle.
        /// </summary>
        public void OnPuzzleSolved()
        {
            ApplyRecovery(PuzzleSolvedRecovery, SanitySource.PuzzleSolved);
        }

        /// <summary>
        /// Recovers sanity from using an item.
        /// </summary>
        public void OnItemRecovery(float amount = ItemRecovery)
        {
            ApplyRecovery(amount, SanitySource.ItemRecovery);
        }

        // ----------------------------------------------------------------
        // Direct manipulation
        // ----------------------------------------------------------------

        /// <summary>
        /// Sets sanity to a specific value. Used for initialization/testing.
        /// </summary>
        public void SetSanity(float value)
        {
            float oldSanity = _sanity;
            _sanity = Mathf.Clamp(value, MinSanity, MaxSanity);
            UpdateTier();

            if (!Mathf.Approximately(oldSanity, _sanity))
            {
                EventBus.Publish(new SanityChangedEvent(
                    _playerActorId, oldSanity, _sanity,
                    _sanity - oldSanity, SanitySource.ItemRecovery));
            }
        }

        // ----------------------------------------------------------------
        // Internals
        // ----------------------------------------------------------------

        private void ApplyDrain(float amount, SanitySource source)
        {
            if (amount <= 0f) return;

            float scaled = amount * _drainMultiplier();
            float oldSanity = _sanity;
            _sanity = Mathf.Clamp(_sanity - scaled, MinSanity, MaxSanity);

            EventBus.Publish(new SanityChangedEvent(
                _playerActorId, oldSanity, _sanity, -scaled, source));

            UpdateTier();
            CheckPenalty();
        }

        private void ApplyRecovery(float amount, SanitySource source)
        {
            if (amount <= 0f) return;

            float oldSanity = _sanity;
            _sanity = Mathf.Clamp(_sanity + amount, MinSanity, MaxSanity);

            EventBus.Publish(new SanityChangedEvent(
                _playerActorId, oldSanity, _sanity, amount, source));

            UpdateTier();
        }

        private void UpdateTier()
        {
            var newTier = CalculateTier(_sanity);
            if (newTier != _tier)
            {
                var oldTier = _tier;
                _tier = newTier;
                EventBus.Publish(new SanityTierChangedEvent(_playerActorId, oldTier, newTier));
            }
        }

        private void CheckPenalty()
        {
            // Cooldown to prevent penalty spam
            float now = _getTime();
            if (now - _lastPenaltyTime < PenaltyCooldown) return;

            string penalty = _tier switch
            {
                SanityTier.Panic => "visual_distortion",
                SanityTier.Edge => "hallucination",
                SanityTier.Collapsed => "incapacitated",
                _ => null
            };

            if (penalty != null)
            {
                _lastPenaltyTime = now;
                EventBus.Publish(new SanityPenaltyEvent(_playerActorId, _tier, penalty));
            }
        }

        private static SanityTier CalculateTier(float sanity)
        {
            if (sanity > AlertThreshold) return SanityTier.Normal;
            if (sanity > PanicThreshold) return SanityTier.Alert;
            if (sanity > EdgeThreshold) return SanityTier.Panic;
            if (sanity > CollapsedThreshold) return SanityTier.Edge;
            return SanityTier.Collapsed;
        }
    }
}
