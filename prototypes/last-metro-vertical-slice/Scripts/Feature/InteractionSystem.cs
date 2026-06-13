// VERTICAL SLICE - NOT FOR PRODUCTION
// Date: 2026-06-12
// Source: interaction-system GDD

using UnityEngine;
using LastMetro.Foundation;
using LastMetro.Events;

namespace LastMetro.Feature
{
    /// <summary>
    /// Handles player interaction with world objects:
    /// - Rule signs (discovery)
    /// - Exit doors (station exit)
    /// - Anomaly triggers
    /// </summary>
    public class InteractionSystem : MonoBehaviour
    {
        [SerializeField] private RuleSystem _ruleSystem;
        [SerializeField] private SanitySystem _sanitySystem;

        private void OnEnable()
        {
            EventBus.Subscribe<PlayerInteractEvent>(OnPlayerInteract);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlayerInteractEvent>(OnPlayerInteract);
        }

        private void OnPlayerInteract(PlayerInteractEvent evt)
        {
            var target = evt.Target;
            if (target == null) return;

            // Rule sign interaction
            var ruleSign = target.GetComponent<RuleSign>();
            if (ruleSign != null)
            {
                EventBus.Publish(new RuleDiscoveredEvent(ruleSign.RuleId, ruleSign.RuleText));
                return;
            }

            // Exit door interaction
            var exitDoor = target.GetComponent<ExitDoor>();
            if (exitDoor != null)
            {
                EventBus.Publish(new StationExitedEvent(0, true));
                return;
            }

            // Anomaly trigger
            var anomaly = target.GetComponent<AnomalyTrigger>();
            if (anomaly != null)
            {
                EventBus.Publish(new AnomalyDetectedEvent(anomaly.AnomalyId, anomaly.Type));
                return;
            }
        }
    }

    // === Interactable Components ===

    public class RuleSign : MonoBehaviour
    {
        [SerializeField] private int _ruleId;
        [TextArea] [SerializeField] private string _ruleText;

        public int RuleId => _ruleId;
        public string RuleText => _ruleText;
    }

    public class ExitDoor : MonoBehaviour
    {
        // Exit trigger — interaction completes the station
    }

    public class AnomalyTrigger : MonoBehaviour
    {
        [SerializeField] private int _anomalyId;
        [SerializeField] private AnomalyType _type;

        public int AnomalyId => _anomalyId;
        public AnomalyType Type => _type;
    }
}
