// ============================================================================
// GameplayController.cs — Last Metro Core
// ============================================================================
// Handles player gameplay actions: interact, use item, detect anomaly,
// and report rule violations.  Bridges player input to game systems.
//
// Design:
//   - Action-based: each action checks preconditions before executing
//   - Cooldown-gated: prevents action spam
//   - Event-driven: publishes results via EventBus
//   - All dependencies injectable for testability
// ============================================================================

using System;
using LastMetro.Audio;
using LastMetro.Events.Audio;
using LastMetro.Foundation;
using LastMetro.Player;

namespace LastMetro.Core
{
    // ── Events ───────────────────────────────────────────────────────

    public readonly struct PlayerInteractEvent
    {
        public readonly int PlayerActorId;
        public readonly int TargetId;
        public readonly string TargetType;

        public PlayerInteractEvent(int playerActorId, int targetId, string targetType)
        {
            PlayerActorId = playerActorId;
            TargetId = targetId;
            TargetType = targetType;
        }
    }

    public readonly struct AnomalyDetectedEvent
    {
        public readonly int PlayerActorId;
        public readonly int AnomalyId;
        public readonly string DetectionMethod;

        public AnomalyDetectedEvent(int playerActorId, int anomalyId, string detectionMethod)
        {
            PlayerActorId = playerActorId;
            AnomalyId = anomalyId;
            DetectionMethod = detectionMethod;
        }
    }

    public readonly struct PlayerActionCooldownEvent
    {
        public readonly string ActionName;
        public readonly float CooldownRemaining;

        public PlayerActionCooldownEvent(string actionName, float cooldownRemaining)
        {
            ActionName = actionName;
            CooldownRemaining = cooldownRemaining;
        }
    }

    /// <summary>
    /// Result of a gameplay action.
    /// </summary>
    public enum ActionResult
    {
        Success,
        CooldownActive,
        NoTarget,
        InvalidState,
        InsufficientItems,
        AlreadyDetected
    }

    /// <summary>
    /// Handles player gameplay actions and routes them to appropriate systems.
    /// </summary>
    public class GameplayController
    {
        private readonly int _playerActorId;
        private readonly RunManager _runManager;
        private readonly InventoryManager _inventory;
        private readonly SanitySystem _sanitySystem;
        private readonly TerrorDirector _terrorDirector;

        // Cooldowns
        private readonly System.Collections.Generic.Dictionary<string, float> _cooldowns = new();
        private readonly Func<float> _timeSource;

        // State
        private int _currentRoomIndex = -1;
        private bool _isInteracting;

        // Cooldown durations
        private const float InteractCooldown = 0.5f;
        private const float UseItemCooldown = 0.3f;
        private const float DetectCooldown = 1.0f;

        public GameplayController(int playerActorId, RunManager runManager,
            InventoryManager inventory, SanitySystem sanitySystem,
            TerrorDirector terrorDirector, Func<float> timeSource = null)
        {
            _playerActorId = playerActorId;
            _runManager = runManager ?? throw new ArgumentNullException(nameof(runManager));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _sanitySystem = sanitySystem ?? throw new ArgumentNullException(nameof(sanitySystem));
            _terrorDirector = terrorDirector ?? throw new ArgumentNullException(nameof(terrorDirector));
            _timeSource = timeSource ?? (() => UnityEngine.Time.time);
        }

        // ── Properties ───────────────────────────────────────────────

        public int PlayerActorId => _playerActorId;
        public int CurrentRoomIndex => _currentRoomIndex;
        public bool IsInteracting => _isInteracting;

        // ── State ────────────────────────────────────────────────────

        /// <summary>
        /// Update current room (called by RoomController).
        /// </summary>
        public void SetCurrentRoom(int roomIndex)
        {
            _currentRoomIndex = roomIndex;
        }

        // ── Actions ──────────────────────────────────────────────────

        /// <summary>
        /// Interact with a target in the current room.
        /// </summary>
        public ActionResult Interact(int targetId, string targetType)
        {
            if (!CanAct("interact")) return ActionResult.CooldownActive;
            if (_runManager.Phase != RunPhase.Playing) return ActionResult.InvalidState;

            _isInteracting = true;
            SetCooldown("interact", InteractCooldown);

            EventBus.Publish(new PlayerInteractEvent(_playerActorId, targetId, targetType));

            _isInteracting = false;
            return ActionResult.Success;
        }

        /// <summary>
        /// Use an item from inventory by slot index.
        /// </summary>
        public ActionResult UseItem(int slotIndex)
        {
            if (!CanAct("useItem")) return ActionResult.CooldownActive;
            if (_runManager.Phase != RunPhase.Playing) return ActionResult.InvalidState;

            var slot = _inventory.GetSlot(slotIndex);
            if (slot == null || slot.IsEmpty) return ActionResult.NoTarget;

            string itemId = slot.Stack.ItemId;
            var result = _inventory.UseItem(slotIndex, _playerActorId);
            if (result == InventoryResult.Success)
            {
                SetCooldown("useItem", UseItemCooldown);

                // Some items trigger gameplay effects
                HandleItemSideEffects(itemId);
            }

            return result == InventoryResult.Success ? ActionResult.Success : ActionResult.InvalidState;
        }

        /// <summary>
        /// Attempt to detect anomalies in the current room.
        /// Player must be in a room with an anomaly.
        /// </summary>
        public ActionResult DetectAnomaly(int anomalyId, string detectionMethod = "visual")
        {
            if (!CanAct("detect")) return ActionResult.CooldownActive;
            if (_runManager.Phase != RunPhase.Playing) return ActionResult.InvalidState;
            if (_currentRoomIndex < 0) return ActionResult.NoTarget;

            SetCooldown("detect", DetectCooldown);

            // Sanity cost for anomaly detection
            _sanitySystem.OnAnomaly(0.5f);

            // Terror spike from anomaly encounter
            _terrorDirector.SetContribution(TerrorSource.Event, 20f);

            EventBus.Publish(new AnomalyDetectedEvent(_playerActorId, anomalyId, detectionMethod));

            // Update run stats
            _runManager.Data.AnomaliesDetected++;

            return ActionResult.Success;
        }

        /// <summary>
        /// Report a rule violation (player broke a rule).
        /// </summary>
        public ActionResult ReportRuleViolation(string ruleId, string consequence, float severity)
        {
            if (_runManager.Phase != RunPhase.Playing) return ActionResult.InvalidState;

            // Sanity penalty scales with severity
            _sanitySystem.OnRuleViolation(severity);

            // High severity → terror spike
            if (severity > 0.5f)
                _terrorDirector.SetContribution(TerrorSource.Event, severity * 25f);

            EventBus.Publish(new RuleViolationEvent(ruleId, consequence, severity));

            return ActionResult.Success;
        }

        // ── Cooldown queries ─────────────────────────────────────────

        /// <summary>
        /// Get remaining cooldown for an action.
        /// </summary>
        public float GetCooldown(string actionName)
        {
            if (!_cooldowns.TryGetValue(actionName, out float endTime)) return 0f;
            float remaining = endTime - _timeSource();
            return remaining > 0f ? remaining : 0f;
        }

        /// <summary>
        /// Check if an action is ready (no cooldown).
        /// </summary>
        public bool CanAct(string actionName)
        {
            return GetCooldown(actionName) <= 0f;
        }

        // ── Internal ─────────────────────────────────────────────────

        private void SetCooldown(string actionName, float duration)
        {
            _cooldowns[actionName] = _timeSource() + duration;
        }

        private void HandleItemSideEffects(string itemId)
        {
            // Medicine → sanity recovery
            if (itemId == "medicine")
                _sanitySystem.OnItemRecovery(20f);

            // Battery → no direct gameplay effect (recharges flashlight via use handler)
            // Keycard → door unlock is handled by interaction system
        }
    }
}
