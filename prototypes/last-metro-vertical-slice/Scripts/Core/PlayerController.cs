// VERTICAL SLICE - NOT FOR PRODUCTION
// Date: 2026-06-12
// Source: ADR-0005 (CharacterController)

using UnityEngine;
using LastMetro.Foundation;
using LastMetro.Events;

namespace LastMetro.Core
{
    public enum PlayerMovementState { Idle, Walking, Running, Crouching, Disabled }

    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CharacterController _controller;
        [SerializeField] private Transform _cameraTransform;

        [Header("Movement Config")]
        [SerializeField] private float _walkSpeed = 3.0f;
        [SerializeField] private float _sprintSpeed = 5.5f;
        [SerializeField] private float _crouchSpeed = 1.5f;
        [SerializeField] private float _maxStamina = 100f;
        [SerializeField] private float _staminaDrain = 20f;
        [SerializeField] private float _staminaRecovery = 15f;
        [SerializeField] private float _maxFrameTime = 0.1f;

        [Header("Camera Config")]
        [SerializeField] private float _mouseSensitivity = 2.0f;
        [SerializeField] private float _cameraSmoothSpeed = 10f;
        [SerializeField] private float _maxPitch = 80f;

        [Header("Interaction")]
        [SerializeField] private float _interactRange = 2.5f;
        [SerializeField] private LayerMask _interactMask;

        // State
        private PlayerMovementState _state = PlayerMovementState.Idle;
        private float _currentStamina;
        private float _cameraPitch;
        private float _targetCameraPitch;
        private Vector3 _velocity;

        // Properties
        public PlayerMovementState MovementState => _state;
        public float Stamina => _currentStamina;
        public float StaminaRatio => _currentStamina / _maxStamina;

        private void Awake()
        {
            _currentStamina = _maxStamina;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            if (_state == PlayerMovementState.Disabled) return;

            float dt = Mathf.Min(Time.deltaTime, _maxFrameTime);

            HandleCamera(dt);
            HandleMovement(dt);
            HandleInteraction();

            _controller.Move(_velocity * dt);
        }

        private void HandleCamera(float dt)
        {
            float mouseX = Input.GetAxis("Mouse X") * _mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * _mouseSensitivity;

            // Horizontal rotation (direct, no smoothing for responsiveness)
            transform.Rotate(Vector3.up, mouseX);

            // Vertical rotation (smoothed)
            _targetCameraPitch = Mathf.Clamp(_targetCameraPitch - mouseY, -_maxPitch, _maxPitch);
            _cameraPitch = Mathf.Lerp(_cameraPitch, _targetCameraPitch, 1f - Mathf.Exp(-_cameraSmoothSpeed * dt));
            _cameraTransform.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
        }

        private void HandleMovement(float dt)
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector3 inputDir = (transform.right * h + transform.forward * v).normalized;

            bool wantsSprint = Input.GetKey(KeyCode.LeftShift) && _currentStamina > 0;
            bool wantsCrouch = Input.GetKey(KeyCode.LeftControl);

            // State transitions
            if (inputDir.sqrMagnitude < 0.01f)
            {
                _state = wantsCrouch ? PlayerMovementState.Crouching : PlayerMovementState.Idle;
            }
            else if (wantsCrouch)
            {
                _state = PlayerMovementState.Crouching;
            }
            else if (wantsSprint)
            {
                _state = PlayerMovementState.Running;
            }
            else
            {
                _state = PlayerMovementState.Walking;
            }

            // Speed + stamina
            switch (_state)
            {
                case PlayerMovementState.Idle:
                case PlayerMovementState.Crouching:
                    _velocity = Vector3.zero;
                    _currentStamina = Mathf.Min(_maxStamina, _currentStamina + _staminaRecovery * dt);
                    break;
                case PlayerMovementState.Walking:
                    _velocity = inputDir * _walkSpeed;
                    _currentStamina = Mathf.Min(_maxStamina, _currentStamina + _staminaRecovery * 0.5f * dt);
                    break;
                case PlayerMovementState.Running:
                    _velocity = inputDir * _sprintSpeed;
                    _currentStamina = Mathf.Max(0, _currentStamina - _staminaDrain * dt);
                    break;
            }

            // Gravity
            if (!_controller.isGrounded)
                _velocity += Physics.gravity * dt;
            else
                _velocity.y = -2f; // Small downward force to stay grounded
        }

        private void HandleInteraction()
        {
            if (!Input.GetKeyDown(KeyCode.E)) return;

            Ray ray = new Ray(_cameraTransform.position, _cameraTransform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, _interactRange, _interactMask))
            {
                EventBus.Publish(new PlayerInteractEvent(0, hit.collider.gameObject));
            }
        }

        /// <summary>
        /// Disable player input during cutscenes, loading, etc.
        /// </summary>
        public void SetEnabled(bool enabled)
        {
            _state = enabled ? PlayerMovementState.Idle : PlayerMovementState.Disabled;
            _velocity = Vector3.zero;
        }
    }
}
