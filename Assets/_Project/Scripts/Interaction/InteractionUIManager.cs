namespace LastMetro.Interaction
{
    using LastMetro.Player;

    public class InteractionUIManager
    {
        public InteractionPromptData CurrentPrompt { get; private set; }
        public bool IsVisible => CurrentPrompt.IsVisible;

        private string _currentActionKey = "E";

        public void ShowPrompt(string text, string actionKey = null)
        {
            if (actionKey != null) _currentActionKey = actionKey;
            CurrentPrompt = new InteractionPromptData(text, _currentActionKey, true);
        }

        public void HidePrompt()
        {
            CurrentPrompt = InteractionPromptData.Hidden;
        }

        public void UpdateFromTarget(IInteractable target)
        {
            if (target == null)
            {
                HidePrompt();
                return;
            }
            ShowPrompt(target.InteractionPrompt, _currentActionKey);
        }

        public void SetActionKey(string actionKey)
        {
            _currentActionKey = actionKey ?? "E";
        }
    }
}
