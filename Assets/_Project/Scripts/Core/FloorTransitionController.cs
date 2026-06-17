// ============================================================================
// FloorTransitionController.cs — Last Metro Core
// ============================================================================
// Controls the transition flow between floors. Manages loading sequence,
// station teardown/setup, and player state preservation during transitions.
//
// Transition sequence:
//   1. BeginTransition() — lock input, fade out
//   2. TeardownCurrentStation() — cleanup current floor
//   3. LoadNextStation() — generate/load next floor
//   4. SetupNextStation() — initialize station systems
//   5. CompleteTransition() — fade in, unlock input
//
// Dependencies:
//   - FloorManager: floor config and state
//   - RunManager: run phase management
//   - EventBus: publishes transition events
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Foundation;
using UnityEngine;

namespace LastMetro.Core
{
    /// <summary>
    /// Transition state.
    /// </summary>
    public enum TransitionState
    {
        Idle,           // 空闲
        FadingOut,      // 淡出中
        Unloading,      // 卸载当前站台
        Loading,        // 加载新站台
        SettingUp,      // 初始化站台系统
        FadingIn,       // 淡入中
        Complete        // 完成
    }

    /// <summary>
    /// Event published when transition state changes.
    /// </summary>
    public readonly struct TransitionStateChangedEvent
    {
        public readonly TransitionState OldState;
        public readonly TransitionState NewState;
        public readonly int FloorIndex;

        public TransitionStateChangedEvent(TransitionState oldState,
            TransitionState newState, int floorIndex)
        {
            OldState = oldState;
            NewState = newState;
            FloorIndex = floorIndex;
        }
    }

    /// <summary>
    /// Event published when fade effect should play.
    /// </summary>
    public readonly struct FadeRequestedEvent
    {
        public readonly bool IsFadeIn;
        public readonly float Duration;

        public FadeRequestedEvent(bool isFadeIn, float duration)
        {
            IsFadeIn = isFadeIn;
            Duration = duration;
        }
    }

    /// <summary>
    /// Callback interface for station lifecycle during transitions.
    /// </summary>
    public interface IStationLifecycle
    {
        /// <summary>Called to teardown the current station.</summary>
        void Teardown();

        /// <summary>Called to initialize a new station with config.</summary>
        void Setup(FloorConfig config);
    }

    /// <summary>
    /// Controls floor-to-floor transitions.
    /// </summary>
    public class FloorTransitionController
    {
        private TransitionState _state = TransitionState.Idle;
        private float _fadeDuration = 1.0f;
        private float _transitionStartTime;
        private int _targetFloorIndex;
        private bool _isTransitioning;

        // Dependencies
        private readonly FloorManager _floorManager;
        private readonly Func<float> _getTime;
        private IStationLifecycle _stationLifecycle;

        public FloorTransitionController(FloorManager floorManager,
            Func<float> getTime = null)
        {
            _floorManager = floorManager ?? throw new ArgumentNullException(nameof(floorManager));
            _getTime = getTime ?? (() => Time.time);
        }

        // ── Properties ───────────────────────────────────────────────

        /// <summary>Current transition state.</summary>
        public TransitionState State => _state;

        /// <summary>Whether a transition is in progress.</summary>
        public bool IsTransitioning => _isTransitioning;

        /// <summary>Target floor index for current transition.</summary>
        public int TargetFloor => _targetFloorIndex;

        /// <summary>Fade duration in seconds.</summary>
        public float FadeDuration
        {
            get => _fadeDuration;
            set => _fadeDuration = Mathf.Max(0.1f, value);
        }

        // ── Configuration ────────────────────────────────────────────

        /// <summary>
        /// Set the station lifecycle handler for teardown/setup.
        /// </summary>
        public void SetStationLifecycle(IStationLifecycle lifecycle)
        {
            _stationLifecycle = lifecycle;
        }

        // ── Transition control ───────────────────────────────────────

        /// <summary>
        /// Begin a floor transition. Returns false if already transitioning.
        /// </summary>
        /// <param name="targetFloor">Target floor index. If -1, uses CurrentFloor + 1.</param>
        public bool BeginTransition(int targetFloor = -1)
        {
            if (_isTransitioning) return false;
            if (!_floorManager.IsInitialized) return false;
            if (_floorManager.Result != RunResult.InProgress) return false;

            _isTransitioning = true;
            _targetFloorIndex = targetFloor >= 0
                ? targetFloor
                : _floorManager.CurrentFloor + 1;
            _transitionStartTime = _getTime();

            SetState(TransitionState.FadingOut);
            EventBus.Publish(new FadeRequestedEvent(false, _fadeDuration));

            return true;
        }

        /// <summary>
        /// Tick the transition. Call from Update() during transitions.
        /// Returns true when transition is complete.
        /// </summary>
        public bool Tick()
        {
            if (!_isTransitioning) return false;

            float elapsed = _getTime() - _transitionStartTime;

            switch (_state)
            {
                case TransitionState.FadingOut:
                    if (elapsed >= _fadeDuration)
                    {
                        SetState(TransitionState.Unloading);
                        TeardownCurrentStation();
                        SetState(TransitionState.Loading);
                        LoadNextStation();
                        SetState(TransitionState.SettingUp);
                        SetupNextStation();
                        SetState(TransitionState.FadingIn);
                        _transitionStartTime = _getTime();
                        EventBus.Publish(new FadeRequestedEvent(true, _fadeDuration));
                    }
                    break;

                case TransitionState.FadingIn:
                    if (elapsed >= _fadeDuration)
                    {
                        SetState(TransitionState.Complete);
                        _isTransitioning = false;
                        return true;
                    }
                    break;
            }

            return false;
        }

        /// <summary>
        /// Force-complete the transition (skip remaining fade).
        /// </summary>
        public void ForceComplete()
        {
            if (!_isTransitioning) return;

            SetState(TransitionState.Complete);
            _isTransitioning = false;
        }

        /// <summary>
        /// Cancel the transition and revert to idle.
        /// </summary>
        public void Cancel()
        {
            if (!_isTransitioning) return;

            SetState(TransitionState.Idle);
            _isTransitioning = false;
        }

        // ── Internals ────────────────────────────────────────────────

        private void SetState(TransitionState newState)
        {
            var oldState = _state;
            _state = newState;
            EventBus.Publish(new TransitionStateChangedEvent(
                oldState, newState, _targetFloorIndex));
        }

        private void TeardownCurrentStation()
        {
            _stationLifecycle?.Teardown();
        }

        private void LoadNextStation()
        {
            // Floor config is generated by FloorManager
            // Station loading is handled externally (SceneManager, Addressables)
        }

        private void SetupNextStation()
        {
            var config = _floorManager.GetFloorConfig(_targetFloorIndex);
            if (config != null)
            {
                _stationLifecycle?.Setup(config);
            }
        }

        // ── Reset ────────────────────────────────────────────────────

        /// <summary>
        /// Reset to idle state.
        /// </summary>
        public void Reset()
        {
            _state = TransitionState.Idle;
            _isTransitioning = false;
        }
    }
}
