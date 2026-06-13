// VERTICAL SLICE - NOT FOR PRODUCTION
// Date: 2026-06-12
// Source: run-flow GDD

using UnityEngine;
using LastMetro.Foundation;
using LastMetro.Events;

namespace LastMetro.Core
{
    /// <summary>
    /// Minimal run flow for VS: single station, win by reaching exit, lose by sanity=0.
    /// Full multi-station run in production.
    /// </summary>
    public class RunFlowManager : MonoBehaviour
    {
        [SerializeField] private float _stationTimeLimit = 300f; // 5 min

        private float _elapsedTime;
        private bool _active;

        private void OnEnable()
        {
            EventBus.Subscribe<StationEnteredEvent>(OnStationEntered);
            EventBus.Subscribe<StationExitedEvent>(OnStationExited);
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<StationEnteredEvent>(OnStationEntered);
            EventBus.Unsubscribe<StationExitedEvent>(OnStationExited);
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void Update()
        {
            if (!_active) return;
            _elapsedTime += Time.deltaTime;

            if (_elapsedTime >= _stationTimeLimit)
            {
                EventBus.Publish(new StationExitedEvent(0, false));
            }
        }

        private void OnStationEntered(StationEnteredEvent evt)
        {
            _elapsedTime = 0;
            _active = true;
            Debug.Log($"[RunFlow] Entered station: {evt.StationName}");
        }

        private void OnStationExited(StationExitedEvent evt)
        {
            _active = false;
            EventBus.Publish(new RunCompletedEvent(evt.Success));
            Debug.Log($"[RunFlow] Station exited. Success: {evt.Success}");
        }

        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.GameOver || evt.NewState == GameState.Victory)
                _active = false;
        }

        public float TimeRemaining => Mathf.Max(0, _stationTimeLimit - _elapsedTime);
        public float TimeRatio => _elapsedTime / _stationTimeLimit;
    }
}
