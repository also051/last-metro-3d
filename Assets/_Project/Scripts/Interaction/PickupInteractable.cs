namespace LastMetro.Interaction
{
    using LastMetro.Foundation;

    public class PickupInteractable : InteractableBase
    {
        public override string InteractionPrompt => $"拾取 {_itemName}";

        public int ItemId => _itemId;
        public string ItemName => _itemName;
        public bool IsPickedUp { get; private set; }

        private readonly int _itemId;
        private readonly string _itemName;

        public PickupInteractable(int itemId, string itemName)
        {
            _itemId = itemId;
            _itemName = itemName ?? "物品";
        }

        public override bool CanInteract() => base.CanInteract() && !IsPickedUp;

        public override void OnInteract()
        {
            if (IsPickedUp) return;
            IsPickedUp = true;
            EventBus.Publish(new ItemPickedUpEvent(_itemId, _itemName));
            SetEnabled(false);
        }
    }

    public struct ItemPickedUpEvent
    {
        public int ItemId;
        public string ItemName;

        public ItemPickedUpEvent(int itemId, string itemName)
        {
            ItemId = itemId;
            ItemName = itemName;
        }
    }
}
