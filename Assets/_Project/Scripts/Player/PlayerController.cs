// ============================================================================
// PlayerController.cs — Last Metro Player
// ============================================================================
// First-person player controller with state machine, CharacterController
// movement, camera-relative WASD input, and manual gravity.
// ADR-0005: Player Movement — core implementation.
// ============================================================================

using System;
using UnityEngine;
using LastMetro.Foundation;
using LastMetro.Events;

namespace LastMetro.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour, IPlayerController
    {
        // ================================================================
        // Inspector References
        // ================================================================

        [Header("References")]
        [SerializeField] private PlayerConfig _config;
        [SerializeField] private Transform _cameraTransform;

        // ================================================================
        // State
        // ================================================================

        private PlayerMovementState _currentState = PlayerMovementState.Idle;
        private Vector3 _velocity;
        private float _currentStamina;
        private float _gravityVelocity;
        private bool _isCrouching;
        private bool _controlsDisabled;
        private float _exhaustionCooldownTimer;

        // ================================================================
        // Components
        // ================================================================

        private CharacterController _controller;

        // Camera state
        private float _cameraPitch;
        private float _currentBobAmount;
        private Vector3 _cameraBasePosition;

        // Interaction state
        private IInteractable _currentTarget;
        private IInteractable _activeInteraction;

        // ================================================================
        // IPlayerController Implementation
        // ================================================================

        public PlayerMovementState CurrentMovementState => _currentState;
        public float CurrentStamina => _currentStamina;
        public float NoiseLevel => GetCurrentNoiseLevel();
        public bool IsGrounded => _controller != null && _controller.isGrounded;
        public bool IsInteracting => _currentState == PlayerMovementState.Interacting;
        public Transform CameraTransform => _cameraTransform;
        public Vector3 Velocity => _velocity;

        public event Action<PlayerMovementState> OnStateChanged;
        public event Action<float> OnStaminaChanged;
        public event Action OnStaminaExhausted;

        // ================================================================
        // Unity Lifecycle
        // ================================================================

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _currentStamina = _config != null ? _config.MaxStamina : 100f;

            if (_cameraTransform != null)
                _cameraBasePosition = _cameraTransform.localPosition;
        }

        private void Update()
        {
            if (_currentState == PlayerMovementState.Disabled) return;

            float dt = Mathf.Min(Time.deltaTime, _config.MaxFrameTime);

            UpdateExhaustionCooldown(dt);
            UpdateInteraction();
            UpdateStateTransitions();
            ExecuteStateBehavior(dt);
            UpdateCamera(dt);
            ApplyGravity(dt);

            _controller.Move(_velocity * dt);
        }

        // ================================================================
        // State Transitions
        // ================================================================

        private void UpdateStateTransitions()
        {
            bool hasMovementInput = GetMovementInput().sqrMagnitude > 0.01f;
            bool sprintRequested = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            bool crouchPressed = Input.GetKeyDown(KeyCode.C);

            // Crouch toggle — available in most states
            if (crouchPressed && CanToggleCrouch())
            {
                _isCrouching = !_isCrouching;
                UpdateCollisionHeight();
            }

            PlayerMovementState newState = _currentState;

            switch (_currentState)
            {
                case PlayerMovementState.Idle:
                    if (hasMovementInput)
                        newState = _isCrouching ? PlayerMovementState.CrouchWalking : PlayerMovementState.Walking;
                    break;

                case PlayerMovementState.Walking:
                    if (!hasMovementInput)
                        newState = PlayerMovementState.Idle;
                    else if (sprintRequested && _currentStamina > 0 && !_isCrouching && _exhaustionCooldownTimer <= 0)
                        newState = PlayerMovementState.Running;
                    break;

                case PlayerMovementState.Running:
                    if (!hasMovementInput)
                        newState = PlayerMovementState.Idle;
                    else if (!sprintRequested)
                        newState = PlayerMovementState.Walking;
                    else if (_currentStamina <= 0)
                        newState = PlayerMovementState.ForcedWalk;
                    break;

                case PlayerMovementState.Crouching:
                    if (hasMovementInput)
                        newState = PlayerMovementState.CrouchWalking;
                    break;

                case PlayerMovementState.CrouchWalking:
                    if (!hasMovementInput)
                        newState = PlayerMovementState.Crouching;
                    break;

                case PlayerMovementState.ForcedWalk:
                    if (_exhaustionCooldownTimer <= 0)
                    {
                        newState = hasMovementInput ? PlayerMovementState.Walking : PlayerMovementState.Idle;
                    }
                    break;

                case PlayerMovementState.Interacting:
                    // Exited via EnableControls()
                    break;
            }

            if (newState != _currentState)
                TransitionToState(newState);
        }

        private void TransitionToState(PlayerMovementState newState)
        {
            var oldState = _currentState;
            _currentState = newState;

            // Reset velocity on state transitions that stop movement
            if (newState == PlayerMovementState.Idle ||
                newState == PlayerMovementState.Crouching ||
                newState == PlayerMovementState.Interacting ||
                newState == PlayerMovementState.Disabled)
            {
                _velocity = Vector3.zero;
            }

            OnStateChanged?.Invoke(newState);
        }

        private bool CanToggleCrouch()
        {
            return _currentState != PlayerMovementState.Interacting &&
                   _currentState != PlayerMovementState.Disabled &&
                   _currentState != PlayerMovementState.Running;
        }

        // ================================================================
        // State Behavior
        // ================================================================

        private void ExecuteStateBehavior(float dt)
        {
            Vector3 moveDir = GetCameraRelativeDirection();

            switch (_currentState)
            {
                case PlayerMovementState.Idle:
                    _velocity = Vector3.zero;
                    RecoverStamina(dt, _config.StaminaRecoveryIdle);
                    break;

                case PlayerMovementState.Walking:
                    _velocity = moveDir * _config.WalkSpeed;
                    RecoverStamina(dt, _config.StaminaRecoveryWalk);
                    break;

                case PlayerMovementState.Running:
                    _velocity = moveDir * _config.SprintSpeed;
                    ConsumeStamina(dt);
                    break;

                case PlayerMovementState.Crouching:
                    _velocity = Vector3.zero;
                    // Stamina does NOT recover when crouching (GDD)
                    break;

                case PlayerMovementState.CrouchWalking:
                    _velocity = moveDir * _config.CrouchWalkSpeed;
                    break;

                case PlayerMovementState.ForcedWalk:
                    _velocity = moveDir * _config.ForcedWalkSpeed;
                    RecoverStamina(dt, _config.StaminaRecoveryIdle);
                    break;

                case PlayerMovementState.Interacting:
                case PlayerMovementState.Disabled:
                    _velocity = Vector3.zero;
                    break;
            }
        }

        // ================================================================
        // Movement Direction
        // ================================================================

        private Vector2 GetMovementInput()
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            return new Vector2(h, v);
        }

        private Vector3 GetCameraRelativeDirection()
        {
            Vector2 input = GetMovementInput();
            if (input.sqrMagnitude < 0.001f) return Vector3.zero;

            // Camera-relative movement
            Vector3 forward = _cameraTransform.forward;
            Vector3 right = _cameraTransform.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();

            Vector3 dir = forward * input.y + right * input.x;

            // Normalize diagonal movement to prevent exceeding state speed
            if (dir.sqrMagnitude > 1f)
                dir.Normalize();

            return dir;
        }

        // ================================================================
        // Stamina
        // ================================================================

        private void ConsumeStamina(float dt)
        {
            float previous = _currentStamina;
            _currentStamina = Mathf.Max(0f, _currentStamina - _config.StaminaDrainRate * dt);

            if (Mathf.Abs(_currentStamina - previous) > 0.01f)
            {
                OnStaminaChanged?.Invoke(_currentStamina);
                EventBus.Publish(new StaminaChangedEvent(0, Mathf.RoundToInt(_currentStamina), Mathf.RoundToInt(_config.MaxStamina)));
            }

            if (_currentStamina <= 0f && previous > 0f)
            {
                OnStaminaExhausted?.Invoke();
                EventBus.Publish(new StaminaExhaustedEvent(0));
                _exhaustionCooldownTimer = _config.StaminaExhaustionCooldown;
                TransitionToState(PlayerMovementState.ForcedWalk);
            }
        }

        private void RecoverStamina(float dt, float rate)
        {
            float previous = _currentStamina;
            _currentStamina = Mathf.Min(_config.MaxStamina, _currentStamina + rate * dt);

            if (Mathf.Abs(_currentStamina - previous) > 0.01f)
            {
                OnStaminaChanged?.Invoke(_currentStamina);
                EventBus.Publish(new StaminaChangedEvent(0, Mathf.RoundToInt(_currentStamina), Mathf.RoundToInt(_config.MaxStamina)));
            }
        }

        private void UpdateExhaustionCooldown(float dt)
        {
            if (_exhaustionCooldownTimer > 0f)
                _exhaustionCooldownTimer -= dt;
        }

        // ================================================================
        // Gravity
        // ================================================================

        private void ApplyGravity(float dt)
        {
            if (_controller.isGrounded && _gravityVelocity < 0f)
            {
                _gravityVelocity = -2f; // Small downward force to stay grounded
            }
            else
            {
                _gravityVelocity += Physics.gravity.y * dt;
            }

            _velocity.y = _gravityVelocity;
        }

        // ================================================================
        // Collision Height
        // ================================================================

        private void UpdateCollisionHeight()
        {
            if (_controller == null) return;

            float targetHeight = _isCrouching ? _config.CrouchHeight : _config.StandingHeight;
            _controller.height = targetHeight;
            _controller.center = new Vector3(0f, targetHeight / 2f, 0f);
        }

        // ================================================================
        // Camera
        // ================================================================

        private void UpdateCamera(float dt)
        {
            if (_cameraTransform == null || _config == null) return;

            // Mouse input
            float mouseX = Input.GetAxis("Mouse X") * _config.MouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * _config.MouseSensitivity;

            // Yaw (horizontal) — applied to player body
            float targetYaw = transform.eulerAngles.y + mouseX;
            float smoothFactor = 1f - Mathf.Exp(-_config.CameraSmooth * dt);
            float currentYaw = Mathf.LerpAngle(transform.eulerAngles.y, targetYaw, smoothFactor);
            transform.rotation = Quaternion.Euler(0f, currentYaw, 0f);

            // Pitch (vertical) — applied to camera only
            _cameraPitch = Mathf.Clamp(_cameraPitch - mouseY, _config.PitchMin, _config.PitchMax);
            _cameraTransform.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);

            // Head bob
            UpdateHeadBob(dt);
        }

        private void UpdateHeadBob(float dt)
        {
            if (_cameraTransform == null || _config == null) return;

            bool shouldBob = _config.HeadBobEnabled && IsMovingForHeadBob();
            float targetBobAmount = shouldBob ? 1f : 0f;
            _currentBobAmount = Mathf.MoveTowards(_currentBobAmount, targetBobAmount, dt * 5f);

            float eyeHeight = _isCrouching ? _config.CrouchHeight * 0.9f : _config.StandingHeight * 0.9f;

            if (_currentBobAmount > 0.01f)
            {
                float speedRatio = _velocity.magnitude / _config.SprintSpeed;
                float phase = Time.time * _config.HeadBobFrequency * 2f * Mathf.PI;
                float bobY = Mathf.Sin(phase) * _config.HeadBobAmplitude * speedRatio * _currentBobAmount;
                float bobX = Mathf.Cos(phase * 0.5f) * _config.HeadBobAmplitude * 0.3f * speedRatio * _currentBobAmount;
                _cameraTransform.localPosition = new Vector3(bobX, eyeHeight + bobY, 0f);
            }
            else
            {
                _cameraTransform.localPosition = new Vector3(0f, eyeHeight, 0f);
            }
        }

        private bool IsMovingForHeadBob()
        {
            return _currentState == PlayerMovementState.Walking ||
                   _currentState == PlayerMovementState.Running ||
                   _currentState == PlayerMovementState.CrouchWalking ||
                   _currentState == PlayerMovementState.ForcedWalk;
        }

        // ================================================================
        // Interaction
        // ================================================================

        private void UpdateInteraction()
        {
            if (_cameraTransform == null) return;

            // Raycast from camera center
            Ray ray = new Ray(_cameraTransform.position, _cameraTransform.forward);
            int layerMask = LayerMask.GetMask("Interactable");

            // If no Interactable layer defined, use default raycast
            if (layerMask == 0)
                layerMask = ~0; // Hit everything as fallback

            if (Physics.Raycast(ray, out RaycastHit hit, _config.InteractionRange, layerMask))
            {
                var interactable = hit.collider.GetComponent<IInteractable>();
                if (interactable != null)
                {
                    _currentTarget = interactable;
                }
                else
                {
                    _currentTarget = null;
                }
            }
            else
            {
                _currentTarget = null;
            }

            // E key — start interaction
            if (Input.GetKeyDown(KeyCode.E))
            {
                if (_currentTarget != null && _currentState != PlayerMovementState.Interacting)
                {
                    StartInteraction(_currentTarget);
                }
            }

            // Cancel interaction with E or Escape
            if (_currentState == PlayerMovementState.Interacting)
            {
                if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape))
                {
                    CompleteInteraction();
                }
            }
        }

        private void StartInteraction(IInteractable target)
        {
            _activeInteraction = target;
            TransitionToState(PlayerMovementState.Interacting);
            EventBus.Publish(new InteractionStartedEvent(0));
            target.OnInteract();
        }

        private void CompleteInteraction()
        {
            _activeInteraction = null;
            TransitionToState(PlayerMovementState.Idle);
            EventBus.Publish(new InteractionCompletedEvent(0));
        }

        // ================================================================
        // Noise Level
        // ================================================================

        private float GetCurrentNoiseLevel()
        {
            return _currentState switch
            {
                PlayerMovementState.Walking => _config.NoiseWalking,
                PlayerMovementState.Running => _config.NoiseSprinting,
                PlayerMovementState.CrouchWalking => _config.NoiseCrouchWalking,
                PlayerMovementState.ForcedWalk => _config.NoiseForcedWalk,
                _ => 0f
            };
        }

        // ================================================================
        // IPlayerController Controls
        // ================================================================

        public void DisableControls()
        {
            _controlsDisabled = true;
            TransitionToState(PlayerMovementState.Disabled);
        }

        public void EnableControls()
        {
            _controlsDisabled = false;
            TransitionToState(PlayerMovementState.Idle);
        }

        public void ForceCrouch()
        {
            _isCrouching = true;
            UpdateCollisionHeight();
        }

        public void ForceStand()
        {
            _isCrouching = false;
            UpdateCollisionHeight();
        }
    }
}
