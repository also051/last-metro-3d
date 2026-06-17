namespace LastMetro.Interaction
{
    using LastMetro.Foundation;

    public class SwitchInteractable : InteractableBase
    {
        public override string InteractionPrompt => _isOn ? "关闭" : "开启";

        public bool IsOn => _isOn;

        private bool _isOn;
        private readonly int _switchId;

        public SwitchInteractable(int switchId, bool initialState = false)
        {
            _switchId = switchId;
            _isOn = initialState;
        }

        public override void OnInteract()
        {
            _isOn = !_isOn;
            EventBus.Publish(new SwitchStateChangedEvent(_switchId, _isOn));
        }

        public void SetState(bool on)
        {
            if (_isOn == on) return;
            _isOn = on;
            EventBus.Publish(new SwitchStateChangedEvent(_switchId, _isOn));
        }
    }

    public struct SwitchStateChangedEvent
    {
        public int SwitchId;
        public bool IsOn;

        public SwitchStateChangedEvent(int switchId, bool isOn)
        {
            SwitchId = switchId;
            IsOn = isOn;
        }
    }
}
