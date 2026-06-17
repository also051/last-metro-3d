namespace LastMetro.Interaction
{
    public readonly struct InteractionPromptData
    {
        public readonly string PromptText;
        public readonly string ActionKey;
        public readonly bool IsVisible;

        public InteractionPromptData(string promptText, string actionKey, bool isVisible)
        {
            PromptText = promptText;
            ActionKey = actionKey;
            IsVisible = isVisible;
        }

        public static InteractionPromptData Hidden => new InteractionPromptData(string.Empty, "E", false);

        public override string ToString()
        {
            if (!IsVisible) return string.Empty;
            return $"[{ActionKey}] {PromptText}";
        }
    }
}
