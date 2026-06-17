namespace LastMetro.Interaction
{
    using LastMetro.Station;

    public class PuzzleInteractable : InteractableBase
    {
        public override string InteractionPrompt => _puzzle.State switch
        {
            PuzzleState.Available => "开始解谜",
            PuzzleState.InProgress => "继续解谜",
            PuzzleState.Failed => "重试解谜",
            _ => "谜题"
        };

        public PuzzleBase Puzzle => _puzzle;

        private readonly PuzzleBase _puzzle;
        private readonly int _playerActorId;

        public PuzzleInteractable(PuzzleBase puzzle, int playerActorId = 0)
        {
            _puzzle = puzzle;
            _playerActorId = playerActorId;
        }

        public override bool CanInteract()
        {
            return base.CanInteract() &&
                   (_puzzle.State == PuzzleState.Available ||
                    _puzzle.State == PuzzleState.InProgress ||
                    _puzzle.State == PuzzleState.Failed);
        }

        public override void OnInteract()
        {
            if (_puzzle.State == PuzzleState.Available || _puzzle.State == PuzzleState.Failed)
            {
                _puzzle.StartInteraction(_playerActorId);
            }
        }
    }
}
