namespace LastMetro.Interaction
{
    using LastMetro.Station;

    public class AnomalyInteractable : InteractableBase
    {
        public override string InteractionPrompt => _anomaly.State switch
        {
            AnomalyInstanceState.Active => "调查异常",
            AnomalyInstanceState.Detected => "处理异常",
            _ => "异常"
        };

        public AnomalyInstance Anomaly => _anomaly;
        public AnomalySystem AnomalySystem => _anomalySystem;

        private readonly AnomalyInstance _anomaly;
        private readonly AnomalySystem _anomalySystem;

        public AnomalyInteractable(AnomalyInstance anomaly, AnomalySystem anomalySystem)
        {
            _anomaly = anomaly;
            _anomalySystem = anomalySystem;
        }

        public override bool CanInteract()
        {
            return base.CanInteract() &&
                   (_anomaly.State == AnomalyInstanceState.Active ||
                    _anomaly.State == AnomalyInstanceState.Detected);
        }

        public override void OnInteract()
        {
            if (_anomaly.State == AnomalyInstanceState.Active)
            {
                _anomalySystem.Detect(_anomaly.AnomalyId);
            }
        }
    }
}
