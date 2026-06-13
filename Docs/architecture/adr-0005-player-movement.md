# ADR-0005: CharacterController vs Rigidbody for Player Movement

## Status
Accepted

## Date
2026-06-12

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 2022.3 LTS |
| **Domain** | Physics / Player |
| **Knowledge Risk** | LOW — CharacterController is stable Unity API |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `design/gdd/player-controller.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Verify CharacterController collision behavior with NavMesh agents (entity avoidance) |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (EventBus — state change events), ADR-0003 (PUN2 — multiplayer sync) |
| **Enables** | PlayerController implementation, InteractionSystem (raycast from camera), EntitySystem (player detection) |
| **Blocks** | PlayerController, PlayerState, InteractionSystem, WatcherGaze |
| **Ordering Note** | ADR-0001 and ADR-0003 should be Accepted before this ADR |

## Context

### Problem Statement
The player controller is the Foundation layer system that translates physical input (WASD, mouse, Shift, C, E) into game-world movement, camera rotation, and interaction. The GDD defines a first-person controller with walk/sprint/crouch/forced-walk states, stamina management, head bob, and interaction raycast. The core architectural decision is whether to use Unity's `CharacterController` component or `Rigidbody` physics for movement.

### Constraints
- First-person perspective — no visible character model needed for movement
- No jumping — Space key unbound (design decision: subway station setting)
- No physics interaction — player doesn't push objects, no ragdoll
- Precise speed control — walk 3.5 m/s, sprint 5.5 m/s, crouch 2.0 m/s (exact values)
- State machine driven — 8 movement states with defined transitions
- Multiplayer sync — position/rotation synced at 10Hz via PUN2
- Entity collision — player must collide with entities (NavMesh agents)

### Requirements
- Must support exact speed control per movement state
- Must support dynamic collision height (standing 1.8m → crouching 1.0m)
- Must detect ground contact for stamina recovery logic
- Must support ceiling detection for forced crouch in low tunnels
- Must integrate with PUN2 PhotonTransformView for multiplayer sync
- Must not require physics simulation (no gravity, no forces, no joints)

## Decision

Use Unity's **CharacterController** component for player movement. No Rigidbody physics.

### Why CharacterController over Rigidbody

| Criterion | CharacterController | Rigidbody |
|-----------|-------------------|-----------|
| Speed control | Direct `Move(velocity * deltaTime)` — exact | Forces/torques — indirect, requires drag tuning |
| Collision | Built-in capsule sweep, no physics response | Full physics — bouncing, sliding, stacking |
| Gravity | Manual (`isGrounded` check + custom gravity) | Automatic (but we don't want it) |
| Dynamic height | `controller.height = newHeight` | Requires collider swap or joint manipulation |
| Performance | Cheaper — no physics solver | More expensive — PhysX simulation |
| PUN2 sync | Direct position set via PhotonTransformView | Requires RigidbodyView or manual sync |
| Ground detection | `controller.isGrounded` | Raycast or collision callbacks |
| Entity collision | Capsule sweep against NavMesh obstacles | Full physics — may cause unwanted pushing |

**Key insight**: The GDD explicitly states "no jumping, no physics interaction, no ragdoll." The player is a camera on a capsule — CharacterController is the exact match for this use case.

### Movement Implementation

```csharp
public class PlayerController : MonoBehaviour, IPlayerController
{
    [SerializeField] private CharacterController _controller;
    [SerializeField] private Transform _cameraTransform;

    // Movement state
    private PlayerMovementState _currentState = PlayerMovementState.Idle;
    private Vector3 _velocity;
    private float _currentStamina = 100f;
    private float _cameraPitch;

    // Configuration (from ScriptableObject)
    [SerializeField] private PlayerConfig _config;

    private void Update()
    {
        if (_currentState == PlayerMovementState.Disabled) return;

        float dt = Mathf.Min(Time.deltaTime, _config.MaxFrameTime);

        // State machine update
        UpdateStateTransitions();
        ExecuteStateBehavior(dt);

        // Camera
        UpdateCamera(dt);

        // Apply movement
        _controller.Move(_velocity * dt);
    }

    private void ExecuteStateBehavior(float dt)
    {
        switch (_currentState)
        {
            case PlayerMovementState.Idle:
                RecoverStamina(dt, _config.StaminaRecoveryIdle);
                _velocity = Vector3.zero;
                break;

            case PlayerMovementState.Walking:
                _velocity = GetMovementDirection() * _config.WalkSpeed;
                RecoverStamina(dt, _config.StaminaRecoveryWalk);
                break;

            case PlayerMovementState.Running:
                _velocity = GetMovementDirection() * _config.SprintSpeed;
                ConsumeStamina(dt);
                break;

            case PlayerMovementState.CrouchWalking:
                _velocity = GetMovementDirection() * _config.CrouchWalkSpeed;
                break;

            case PlayerMovementState.Crouching:
                _velocity = Vector3.zero;
                break;

            case PlayerMovementState.ForcedWalk:
                _velocity = GetMovementDirection() * _config.ForcedWalkSpeed;
                RecoverStamina(dt, _config.StaminaRecoveryForced);
                CheckForcedWalkCooldown(dt);
                break;

            case PlayerMovementState.Interacting:
                _velocity = Vector3.zero;
                break;
        }
    }

    private Vector3 GetMovementDirection()
    {
        Vector2 input = GetInputVector(); // WASD
        Vector3 forward = _cameraTransform.forward;
        Vector3 right = _cameraTransform.right;
        forward.y = 0f; right.y = 0f;
        forward.Normalize(); right.Normalize();

        Vector3 dir = forward * input.y + right * input.x;
        return dir.sqrMagnitude > 1f ? dir.normalized : dir;
    }
}
```

### Dynamic Collision Height

```csharp
// Crouch transition: lerp controller height over 0.2s
private float _heightTransitionProgress = 1f;
private float _heightFrom, _heightTo;
private const float HeightTransitionDuration = 0.2f;

private void UpdateCollisionHeight(float dt)
{
    if (_heightTransitionProgress < 1f)
    {
        _heightTransitionProgress += dt / HeightTransitionDuration;
        _controller.height = Mathf.Lerp(_heightFrom, _heightTo, _heightTransitionProgress);
        _controller.center = new Vector3(0, _controller.height / 2f, 0);
    }
}

private void SetStandingHeight()
{
    _heightFrom = _controller.height;
    _heightTo = _config.StandingHeight; // 1.8m
    _heightTransitionProgress = 0f;
}

private void SetCrouchHeight()
{
    _heightFrom = _controller.height;
    _heightTo = _config.CrouchHeight; // 1.0m
    _heightTransitionProgress = 0f;
}
```

### Camera Implementation

```csharp
private void UpdateCamera(float dt)
{
    // Mouse input
    float mouseX = Input.GetAxis("Mouse X") * _config.MouseSensitivity * _config.DpiScale;
    float mouseY = Input.GetAxis("Mouse Y") * _config.MouseSensitivity * _config.DpiScale;

    // Yaw (horizontal) — applied to player body
    float targetYaw = transform.eulerAngles.y + mouseX;
    float smoothFactor = 1f - Mathf.Exp(-_config.CameraSmooth * dt);
    float currentYaw = Mathf.LerpAngle(transform.eulerAngles.y, targetYaw, smoothFactor);
    transform.rotation = Quaternion.Euler(0f, currentYaw, 0f);

    // Pitch (vertical) — applied to camera only
    _cameraPitch = Mathf.Clamp(_cameraPitch - mouseY, _config.PitchMin, _config.PitchMax);
    _cameraTransform.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);

    // Head bob — Hz to angular velocity: 2π × frequency
    float targetBobAmount = (_config.HeadBobEnabled && IsMoving()) ? 1f : 0f;
    _currentBobAmount = Mathf.MoveTowards(_currentBobAmount, targetBobAmount, dt * 5f); // blend over ~0.2s

    if (_currentBobAmount > 0.01f)
    {
        float speedRatio = _velocity.magnitude / _config.SprintSpeed;
        float phase = Time.time * _config.HeadBobFrequency * 2f * Mathf.PI;
        float bobY = Mathf.Sin(phase) * _config.HeadBobAmplitude * speedRatio * _currentBobAmount;
        float bobX = Mathf.Cos(phase * 0.5f) * _config.HeadBobAmplitude * 0.3f * speedRatio * _currentBobAmount;
        _cameraTransform.localPosition = new Vector3(bobX, GetEyeHeight() + bobY, 0f);
    }
    else
    {
        _cameraTransform.localPosition = new Vector3(0f, GetEyeHeight(), 0f);
    }
}
```

### Interaction Raycast

```csharp
private void UpdateInteraction()
{
    Ray ray = new Ray(_cameraTransform.position, _cameraTransform.forward);
    if (Physics.Raycast(ray, out RaycastHit hit, _config.InteractionRange, _config.InteractableLayer))
    {
        var interactable = hit.collider.GetComponent<IInteractable>();
        if (interactable != null)
        {
            _currentTarget = interactable;
            ShowInteractionPrompt(interactable);
            return;
        }
    }
    _currentTarget = null;
    HideInteractionPrompt();
}
```

### PUN2 Multiplayer Sync

```csharp
private Vector3 _networkPosition;
private Vector3 _previousNetworkPosition;
private float _networkRotationY;
private float _networkPitch;
private PlayerMovementState _networkState;
private float _timeSinceLastUpdate;

public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
{
    if (stream.IsWriting)
    {
        stream.SendNext(transform.position);
        stream.SendNext(transform.eulerAngles.y);
        stream.SendNext(_cameraPitch);
        stream.SendNext((int)_currentState);
    }
    else
    {
        _previousNetworkPosition = _networkPosition;
        _networkPosition = (Vector3)stream.ReceiveNext();
        _networkRotationY = (float)stream.ReceiveNext();
        _networkPitch = (float)stream.ReceiveNext();
        _networkState = (PlayerMovementState)(int)stream.ReceiveNext();
        _timeSinceLastUpdate = 0f;
    }
}

// Remote player interpolation — smooth lerp, no extrapolation
private void UpdateRemotePlayer()
{
    _timeSinceLastUpdate += Time.deltaTime;
    float t = Mathf.Clamp01(Time.deltaTime * 10f); // ~100ms interpolation
    transform.position = Vector3.Lerp(transform.position, _networkPosition, t);
    transform.rotation = Quaternion.Lerp(transform.rotation,
        Quaternion.Euler(0f, _networkRotationY, 0f), t);
}
```

### Architecture Diagram

```
┌─────────────────────────────────────────────────────────┐
│                  PlayerController                        │
│                                                         │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐  │
│  │ StateMachine │  │ Movement     │  │ Camera       │  │
│  │ (8 states)   │  │ (Character-  │  │ (yaw/pitch/  │  │
│  │              │  │  Controller) │  │  headBob)    │  │
│  └──────────────┘  └──────────────┘  └──────────────┘  │
│                                                         │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐  │
│  │ Stamina      │  │ Interaction  │  │ PUN2 Sync    │  │
│  │ (drain/recov)│  │ (raycast)    │  │ (10Hz)       │  │
│  └──────────────┘  └──────────────┘  └──────────────┘  │
└─────────────────────────────────────────────────────────┘

Input Flow:
  WASD → GetMovementDirection() → velocity
  Mouse → yaw/pitch → Camera rotation
  Shift → Sprint state (if stamina ≥ 10)
  C → Toggle crouch
  E → Interaction (if target in range)

Output Flow:
  CharacterController.Move(velocity * dt)
  → Collision detection (capsule sweep)
  → isGrounded check
  → Position sync via PUN2
```

### Key Interfaces

```csharp
public interface IPlayerController
{
    PlayerMovementState CurrentMovementState { get; }
    float CurrentStamina { get; }
    float NoiseLevel { get; }
    bool IsGrounded { get; }
    bool IsInteracting { get; }
    Transform CameraTransform { get; }
    Vector3 Velocity { get; }

    void DisableControls();
    void EnableControls();
    void ForceCrouch();
    void ForceStand();

    event Action<PlayerMovementState> OnStateChanged;
    event Action<float> OnStaminaChanged;
    event Action OnStaminaExhausted;
}
```

## Alternatives Considered

### Alternative 1: Rigidbody (Dynamic)
- **Description**: Use Rigidbody with forces for movement, PhysX for collision
- **Pros**: Realistic physics interactions (push objects, ragdoll), automatic gravity
- **Cons**: Indirect speed control (requires drag/force tuning), PhysX overhead, unwanted bouncing/sliding, harder PUN2 sync
- **Rejection Reason**: GDD explicitly states no jumping, no physics interaction, no ragdoll. Rigidbody's physics simulation is unnecessary overhead for a camera-on-capsule controller.

### Alternative 2: Kinematic Rigidbody
- **Description**: Rigidbody with `isKinematic = true`, manual `MovePosition` calls
- **Pros**: Rigidbody collision detection without physics simulation, works with PhysX triggers
- **Cons**: More complex than CharacterController for the same result, still requires manual ground detection, `MovePosition` has subtle interpolation behavior
- **Rejection Reason**: CharacterController provides the same functionality with simpler API. No benefit over CharacterController for this use case.

### Alternative 3: Custom Character Controller (Raycast-based)
- **Description**: Custom implementation using raycasts for collision detection
- **Pros**: Full control over collision behavior, no Unity component dependencies
- **Cons**: Significant development effort, must handle edge cases (step-up, slope, ground detection), maintenance burden
- - **Rejection Reason**: CharacterController handles all these edge cases. Custom implementation would take weeks to match CharacterController's robustness.

## Consequences

### Positive
- **Precise speed control**: `Move(velocity * dt)` — exact m/s control per state
- **Simple collision**: Built-in capsule sweep, no physics tuning needed
- **Dynamic height**: `controller.height` supports standing/crouching transition
- **Cheap performance**: No PhysX simulation, no rigidbody solver
- **PUN2 compatible**: Direct position set via PhotonTransformView, no physics sync issues

### Negative
- **No physics interaction**: Player cannot push objects, no ragdoll. If these are needed later, requires migration to Rigidbody.
- **Manual gravity**: Must implement gravity manually if vertical movement is ever needed (e.g., stairs, slopes)
- **Entity collision limitations**: CharacterController capsule sweep against NavMesh agents may have edge cases (entity pushing player through walls)
  - *Mitigation*: Use separate collision layer for entities, handle entity-player overlap via distance checks rather than physics
- **Legacy Input System**: The ADR uses `Input.GetAxis()` (legacy input). If the project later adopts the new Input System package, camera input code will need migration. Not a correctness issue for Unity 2022.3.
- **Client-authoritative position**: Player movement is client-authoritative (each client controls their own position via `IPunObservable`). This deviates from the architecture's Host-Authoritative principle for gameplay state mutations. This is a deliberate tradeoff: host-authoritative movement creates input lag that makes first-person controls feel sluggish. The tradeoff is accepted — speed hacking and wall clipping are tolerable in a cooperative PvE game.

### Risks
- **CharacterController + NavMesh conflict**: CharacterController and NavMeshAgent both try to control position. Entities using NavMeshAgent may clip through the player's CharacterController.
  - *Mitigation*: Use `Physics.IgnoreCollision` between player capsule and entity colliders. Entities must have an explicit collider component (capsule/box on a child object) — NavMeshAgent itself does not have a collider. Handle entity proximity via distance checks, not physics collision.
- **Slope handling**: CharacterController's default slope behavior may allow sliding on steep surfaces.
  - *Mitigation*: Set `controller.slopeLimit = 45` and use `StickToGround` method for gentle slopes.
- **Step-up behavior**: CharacterController automatically steps over small obstacles. This may be undesirable in some areas.
  - *Mitigation*: Set `controller.stepOffset = 0.3` (30cm step height). If needed, use invisible colliders to block unwanted step-ups.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| player-controller.md | CharacterController-based movement | Direct `CharacterController.Move()` implementation |
| player-controller.md | 8 movement states with defined transitions | State machine with dictionary-based callbacks |
| player-controller.md | Walk 3.5 / Sprint 5.5 / Crouch 2.0 / ForcedWalk 2.0 m/s | Exact velocity values per state |
| player-controller.md | Stamina drain 15/s, recovery varies by state | Stamina system integrated into state callbacks |
| player-controller.md | First-person camera with ±85° pitch | Camera attached to player, pitch clamped |
| player-controller.md | Head bob (2cm amplitude, 2Hz, toggleable) | Sinusoidal offset applied after camera smoothing |
| player-controller.md | Interaction raycast (2.5m, Interactable layer) | Physics.Raycast from camera center |
| player-controller.md | Dynamic collision height (standing 1.8m → crouch 1.0m) | `controller.height` lerp over 0.2s |
| player-controller.md | Ceiling detection for forced crouch | Raycast from crouch height upward |
| player-controller.md | PUN2 sync (position, rotation, state at 10Hz) | IPunObservable implementation |
| architecture.md | IPlayerController interface | Direct match |

## Performance Implications
- **CPU**: CharacterController.Move ~0.05ms/frame. Camera update ~0.01ms. Total <0.1ms.
- **Memory**: CharacterController component ~1KB. PlayerConfig ScriptableObject ~2KB.
- **Load Time**: Negligible — component initialization at spawn
- **Network**: Position + rotation + state = ~28 bytes × 10Hz = 280 bytes/s per player

## Migration Plan
1. Create `Assets/_Project/Scripts/Player/PlayerController.cs`
2. Create `Assets/_Project/Scripts/Player/PlayerConfig.cs` (ScriptableObject)
3. Create player prefab with CharacterController + Camera
4. Configure CharacterController (height, radius, stepOffset, slopeLimit)
5. Implement state machine, movement, camera, stamina, interaction
6. Add PUN2 PhotonView + PhotonTransformView for multiplayer sync

## Validation Criteria
- [ ] Walk speed = 3.5 m/s (measure with debug overlay)
- [ ] Sprint speed = 5.5 m/s (measure with debug overlay)
- [ ] Crouch speed = 2.0 m/s (measure with debug overlay)
- [ ] Stamina drains at 15/s during sprint (unit test)
- [ ] Stamina recovers at 20/s when idle (unit test)
- [ ] Stamina does NOT recover when crouching (unit test)
- [ ] ForcedWalk triggers at stamina = 0 (unit test)
- [ ] 3-second cooldown before re-sprint after exhaustion (unit test)
- [ ] Camera pitch clamped to ±85° (unit test)
- [ ] Head bob amplitude = 0.02m at walk speed (unit test)
- [ ] Interaction raycast detects objects at 2.5m (unit test)
- [ ] Crouch transition takes 0.2s (manual test)
- [ ] Forced crouch in low tunnels (unit test: ceiling raycast)
- [ ] Diagonal movement does not exceed state speed (unit test)
- [ ] PUN2 sync: remote player position interpolates smoothly (multiplayer test)

## Related Decisions
- ADR-0001 (EventBus) — state change events via EventBus
- ADR-0003 (Photon PUN2) — multiplayer position sync via PhotonTransformView
- ADR-0007 (Entity AI Sync) — entity collision with player CharacterController
