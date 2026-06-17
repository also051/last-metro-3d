namespace LastMetro.Interaction
{
    using LastMetro.Foundation;

    public class DoorInteractable : InteractableBase
    {
        public override string InteractionPrompt
        {
            get
            {
                if (_isLocked) return "门已锁";
                return _isOpen ? "关门" : "开门";
            }
        }

        public bool IsOpen => _isOpen;
        public bool IsLocked => _isLocked;

        private bool _isOpen;
        private bool _isLocked;
        private readonly int _doorId;

        public DoorInteractable(int doorId, bool locked = false)
        {
            _doorId = doorId;
            _isLocked = locked;
        }

        public override void OnInteract()
        {
            if (_isLocked) return;
            _isOpen = !_isOpen;
            EventBus.Publish(new DoorStateChangedEvent(_doorId, _isOpen));
        }

        public void SetLocked(bool locked) => _isLocked = locked;

        public void ForceOpen()
        {
            _isLocked = false;
            _isOpen = true;
            EventBus.Publish(new DoorStateChangedEvent(_doorId, true));
        }

        public void ForceClose()
        {
            _isOpen = false;
            EventBus.Publish(new DoorStateChangedEvent(_doorId, false));
        }
    }

    public struct DoorStateChangedEvent
    {
        public int DoorId;
        public bool IsOpen;

        public DoorStateChangedEvent(int doorId, bool isOpen)
        {
            DoorId = doorId;
            IsOpen = isOpen;
        }
    }
}
