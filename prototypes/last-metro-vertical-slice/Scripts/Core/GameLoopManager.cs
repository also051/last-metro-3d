// VERTICAL SLICE - NOT FOR PRODUCTION
// Date: 2026-06-12
// Source: game-state-management GDD

using UnityEngine;
using LastMetro.Foundation;
using LastMetro.Events;

namespace LastMetro.Core
{
    /// <summary>
    /// Minimal game loop: MainMenu → Playing → (GameOver | Victory).
    /// Full FSM lives in production code.
    /// </summary>
    public class GameLoopManager : MonoBehaviour
    {
        private GameState _currentState = GameState.MainMenu;

        public GameState CurrentState => _currentState;

        private void OnEnable()
        {
            EventBus.Subscribe<StationExitedEvent>(OnStationExited);
            EventBus.Subscribe<SanityChangedEvent>(OnSanityChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<StationExitedEvent>(OnStationExited);
            EventBus.Unsubscribe<SanityChangedEvent>(OnSanityChanged);
        }

        public void StartGame()
        {
            TransitionTo(GameState.Playing);
            EventBus.Publish(new StationEnteredEvent(0, "EchoAlley"));
        }

        private void OnStationExited(StationExitedEvent evt)
        {
            TransitionTo(evt.Success ? GameState.Victory : GameState.GameOver);
        }

        private void OnSanityChanged(SanityChangedEvent evt)
        {
            if (evt.NewSanity <= 0f && _currentState == GameState.Playing)
                TransitionTo(GameState.GameOver);
        }

        private void TransitionTo(GameState newState)
        {
            if (_currentState == newState) return;
            var prev = _currentState;
            _currentState = newState;
            EventBus.Publish(new GameStateChangedEvent(prev, newState));
            Debug.Log($"[GameLoop] {prev} → {newState}");
        }
    }
}
