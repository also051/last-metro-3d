# Story 001: PlayerConfig ScriptableObject

> **Epic**: Player Controller
> **Status**: Complete
> **Layer**: Core
> **Type**: Config/Data
> **Estimate**: 1h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-12

## Context

**GDD**: `design/gdd/player-controller.md`
**Requirement**: TR-PC-001 (movement speeds), TR-PC-009 (camera settings)

**ADR Governing Implementation**: ADR-0005: Player Movement
**ADR Decision Summary**: CharacterController + 手动重力 + 指数平滑相机。所有参数通过 ScriptableObject 配置。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

---

## Acceptance Criteria

- [x] `PlayerConfig` ScriptableObject 定义所有移动参数
- [x] 移动速度: Walk 3.5, Sprint 5.5, Crouch 2.0, ForcedWalk 2.0 m/s
- [x] 耐力参数: MaxStamina 100, DrainRate 15/s, RecoveryIdle 20/s
- [x] 相机参数: MouseSensitivity, PitchMin/Max ±85°, CameraSmooth
- [x] 头部晃动参数: HeadBobAmplitude 0.02m, HeadBobFrequency 2Hz
- [x] 碰撞参数: StandingHeight 1.8m, CrouchHeight 1.0m
- [x] `[CreateAssetMenu]` 可在 Unity Editor 中创建

---

## Implementation Notes

```csharp
[CreateAssetMenu(menuName = "LastMetro/PlayerConfig")]
public class PlayerConfig : ScriptableObject
{
    [Header("Movement")]
    public float WalkSpeed = 3.5f;
    public float SprintSpeed = 5.5f;
    public float CrouchWalkSpeed = 2.0f;
    public float ForcedWalkSpeed = 2.0f;

    [Header("Stamina")]
    public float MaxStamina = 100f;
    public float StaminaDrainRate = 15f;
    public float StaminaRecoveryIdle = 20f;
    public float StaminaRecoveryWalk = 5f;
    public float StaminaExhaustionCooldown = 3f;

    [Header("Camera")]
    public float MouseSensitivity = 2.0f;
    public float PitchMin = -85f;
    public float PitchMax = 85f;
    public float CameraSmooth = 12f;

    [Header("Head Bob")]
    public bool HeadBobEnabled = true;
    public float HeadBobAmplitude = 0.02f;
    public float HeadBobFrequency = 2.0f;

    [Header("Collision")]
    public float StandingHeight = 1.8f;
    public float CrouchHeight = 1.0f;
    public float CrouchTransitionTime = 0.2f;

    [Header("Interaction")]
    public float InteractionRange = 2.5f;

    [Header("Frame Safety")]
    public float MaxFrameTime = 0.05f; // 20 FPS minimum
}
```

---

## Out of Scope

- Story 002-006: 实现代码

---

## QA Test Cases

- **TC-01**: PlayerConfig 可通过 `ScriptableObject.CreateInstance` 创建
- **TC-02**: 默认值符合 GDD 规格
- **TC-03**: 所有字段可序列化

---

## Dependencies

- Depends on: None
- Unlocks: Story 002-006
