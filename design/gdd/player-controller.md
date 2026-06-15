# 玩家控制器 (Player Controller) — 系统 #9

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 悬疑探索（第一人称沉浸感）
> **层**: Foundation（无上游依赖）

## 概述

**玩家控制器**是末班地铁的第一人称操控核心。它将玩家的物理输入（WASD、鼠标、Shift、C）转化为游戏世界中的移动、视角和交互行为。作为 Foundation 层系统，它是几乎所有下游系统的操作基础——实体系统需要相机方向判断注视、恐怖导演需要移动状态决定音效、语音接近聊天需要位置计算距离衰减。

**设计决策（已确认）**：

| 决策 | 选择 | 设计理由 |
|------|------|---------|
| 跳跃 | **无跳跃** | 地铁站台场景不需要垂直机动；消除跳跃解谜和跳跃bug；强化被困感 |
| 冲刺 | **耐力制冲刺** | 耐力耗尽→被迫慢走+沉重呼吸/大声→制造紧张的资源管理决策 |
| 头部晃动 | **微弱头部晃动 + 可关闭设置** | 增强沉浸感但尊重眩晕敏感玩家 |
| 蹲伏 | **切换蹲伏（Toggle）** | 长按蹲伏在恐怖游戏中手指疲劳；切换模式更舒适 |

**核心体验目标**：玩家操作手感应像"一个普通人在地铁站里走路"——不超人、不笨拙、有重量感。冲刺是有限资源而非默认状态，蹲伏是主动选择而非应激反应。

## 玩家体验

**情感锚点**：耐力条归零的那一刻。你正在被追猎者追赶，Shift 键按到底，但耐力条清空——角色开始大口喘气，脚步变慢，呼吸声在空旷的站台里回荡。你知道自己暴露了，但你无法加速。这就是本系统想要制造的恐惧：**不是操作恐惧，而是资源耗尽的无力感**。

**操作节奏**：
- **探索阶段**：行走为主，偶尔蹲伏通过低矮区域，鼠标缓慢扫视环境
- **紧张阶段**：冲刺逃跑，耐力条快速消耗，需要判断何时停下恢复
- **躲藏阶段**：蹲伏在柱子/桌下，屏息观察，不敢移动
- **交互阶段**：面对物品/告示牌，停止移动，专注操作

**与恐怖设计的联动**：
- 冲刺产生额外噪音 → 吸引追猎者（系统 #4）
- 蹲伏减小被注视者发现的概率（系统 #5）
- 相机朝向决定玩家是否"注视"注视者（系统 #5）
- 耐力耗尽时的沉重呼吸 → 在语音接近聊天中传播更远（系统 #18）

## 详细设计

### 1. 核心规则

#### 1.1 移动模型

移动基于 Unity `CharacterController` 组件，不使用 Rigidbody 物理模拟。原因：
- CharacterController 提供可控的碰撞检测
- 不需要物理弹跳、滑动等"真实"物理行为
- 更容易实现精确的速度控制和状态切换

**移动方式**：

| 移动状态 | 速度 | 触发条件 | 耐力效果 | 噪音等级 |
|---------|------|---------|---------|---------|
| 行走 (Walk) | 3.5 m/s | 默认移动 | 无消耗 | 低 (0.3) |
| 冲刺 (Sprint) | 5.5 m/s | 按住 Shift + 有耐力 | 持续消耗 | 高 (1.0) |
| 蹲伏行走 (CrouchWalk) | 2.0 m/s | 蹲伏状态 + 移动 | 无消耗 | 极低 (0.1) |
| 蹲伏静止 (CrouchIdle) | 0 m/s | 蹲伏状态 + 不移动 | 无消耗 | 无声 (0.0) |
| 被迫慢走 (ForcedWalk) | 2.0 m/s | 耐力耗尽后移动 | 耐力恢复中 | 高 (0.8) |
| 静止 (Idle) | 0 m/s | 不移动 | 恢复中 | 无声 (0.0) |

**噪音等级**说明：0.0 = 完全无声，1.0 = 最大噪音。追猎者系统使用此值判断是否被吸引。

**移动方向**：
- 基于相机朝向的相对移动（W = 前进，S = 后退，A = 左移，D = 右移）
- 支持斜向移动（W+A 等），标准化后对角线速度不超速
- 后退速度不打折（设计选择：恐怖游戏中后退观察很重要）

**强制规则**：
- 无跳跃——Space 键不绑定任何动作
- 耐力耗尽时禁止冲刺——Shift 键无效，角色自动进入 ForcedWalk
- 蹲伏状态下禁止冲刺——必须先站起再冲刺
- 交互状态下禁止移动——面向交互对象时锁定位置

#### 1.2 相机模型

第一人称相机，挂载在玩家 GameObject 的头部位置（Y = 1.6m 站立，Y = 1.0m 蹲伏）。

**旋转控制**：
- 鼠标 X 轴 → 角色 Y 轴旋转（左右转身）
- 鼠标 Y 轴 → 相机 X 轴旋转（上下看）
- 角色身体跟随相机 Y 轴旋转（无独立身体转向）

**俯仰角限制**：
- 向上看：+85 度
- 向下看：-85 度
- 设计理由：对称限制，给予玩家充分的上下视野自由度

**头部晃动**：
- 仅在行走/冲刺时激活
- 蹲伏/静止时无晃动
- 可通过设置菜单关闭
- 晃动强度随移动速度线性增长

**相机平滑**：
- 鼠标输入应用平滑插值（Lerp），防止突然转向的不适感
- 平滑系数可调节（敏感度设置）

#### 1.3 交互模型

**交互检测**：
- 从相机中心发射射线（Raycast）
- 检测范围：2.5 米
- 检测层：`Interactable` 层
- 射线频率：每帧检测（性能开销极低）

**交互触发**：
- 按 E 键触发交互
- 仅在有可交互对象在范围内时有效
- 交互期间锁定移动（进入 Interacting 状态）

**可交互对象类型**：
- 物品拾取（电池、药丸、钥匙卡等）
- 告示牌/规则阅读
- 门/开关
- NPC 对话
- 谜题装置

#### 1.4 耐力系统

耐力是玩家的有限资源，管理冲刺能力。

**核心规则**：
- 最大耐力值：100
- 冲刺消耗：15/秒
- 静止恢复：20/秒
- 行走恢复：8/秒
- 被迫慢走恢复：12/秒（比行走快，鼓励玩家接受慢走而非原地等待）
- 蹲伏恢复：0/秒（蹲伏不恢复耐力——蹲伏是躲藏手段而非休息手段，强制玩家在安全时站起来恢复）
- 耐力耗尽阈值：0
- 冲刺最低启动耐力：10（防止反复点击 Shift 在 0 附近闪烁）

**耐力耗尽惩罚**：
- 耐力降至 0 时，自动退出冲刺状态
- 进入 ForcedWalk 状态（2.0 m/s，比正常行走慢）
- 播放沉重呼吸音效（音量大，传播距离远）
- 持续 3 秒 ForcedWalk 后才允许再次冲刺（需耐力恢复到 10 以上）
- 耐力条 UI 变红闪烁，提示玩家

### 2. 状态与转换

#### 2.1 状态枚举

```csharp
public enum PlayerMovementState
{
    Idle,           // 静止站立
    Walking,        // 正常行走
    Running,        // 冲刺中
    Crouching,      // 蹲伏静止
    CrouchWalking,  // 蹲伏行走
    ForcedWalk,     // 耐力耗尽强制慢走
    Interacting,    // 交互中（锁定移动）
    Disabled        // 无法操作（过场、死亡、加载等）
}
```

#### 2.2 状态转换图

```
                        ┌──────────────────────────────────────────┐
                        │                                          │
                        ▼                                          │
    ┌───────┐  W键   ┌────────┐  Shift  ┌─────────┐               │
    │ Idle  │──────→│Walking │──────→│Running  │               │
    │       │←──────│        │←──────│         │               │
    └───┬───┘  停止  └───┬────┘  释放  └────┬────┘               │
        │               │                   │                     │
        │ C键           │ C键               │ 耐力=0              │
        ▼               ▼                   ▼                     │
    ┌───────┐      ┌──────────┐       ┌───────────┐              │
    │Crouch │←────→│CrouchWalk│       │ForcedWalk │              │
    │(静止) │ 移动  │(蹲伏行走)│       │(强制慢走) │              │
    └───┬───┘      └────┬─────┘       └─────┬─────┘              │
        │ C键           │ C键               │ 耐力≥10 + 3秒后   │
        └───────────────┴───────────────────┘                     │
                        │                                          │
                        │ E键 (可交互对象)                          │
                        ▼                                          │
                  ┌────────────┐     交互完成                      │
                  │Interacting │──────────────────────────────────→│
                  │ (锁定移动) │                                   │
                  └────────────┘                                   │
                        │                                          │
                        │ 外部系统 (过场/死亡/加载)                  │
                        ▼                                          │
                  ┌──────────┐                                     │
                  │ Disabled │─────────────────────────────────────┘
                  │(无法操作)│     外部系统恢复
                  └──────────┘
```

#### 2.3 转换条件表

| 源状态 | 目标状态 | 触发条件 | 优先级 |
|--------|---------|---------|-------|
| 任意（除 Disabled） | Disabled | 外部系统调用 `DisableControls()` | 最高 |
| Disabled | 前一状态 | 外部系统调用 `EnableControls()` | 最高 |
| 任意（除 Disabled） | Interacting | 按 E + 可交互对象在范围内 | 高 |
| Interacting | Idle | 交互完成/取消 | 高 |
| Idle | Walking | 按下移动键（W/A/S/D） | 中 |
| Walking | Idle | 释放所有移动键 | 中 |
| Walking | Running | 按住 Shift + 耐力 ≥ 10 + 非蹲伏 | 中 |
| Running | Walking | 释放 Shift 或 耐力 = 0 | 中 |
| Running | ForcedWalk | 耐力降至 0 | 中 |
| ForcedWalk | Walking | 耐力 ≥ 10 且已过 3 秒冷却 | 中 |
| Idle | Crouching | 按 C 键（切换） | 中 |
| Crouching | Idle | 按 C 键（切换） | 中 |
| Walking | CrouchWalking | 按 C 键（切换） | 中 |
| CrouchWalking | Walking | 按 C 键（切换） | 中 |
| Crouching | CrouchWalking | 按下移动键 | 低 |
| CrouchWalking | Crouching | 释放所有移动键 | 低 |
| Running | Crouching | 按 C 键（切换，强制停止冲刺） | 中 |
| ForcedWalk | Crouching | 按 C 键（切换） | 中 |

**转换规则**：
- `Disabled` 状态只能由外部系统（GameManager 过场、死亡事件等）进出
- `Interacting` 状态只能在交互完成后自动退出
- `Running` → `Crouching` 是强制转换（蹲伏优先于冲刺）
- 蹲伏状态下禁止冲刺——必须先站起

#### 2.4 状态行为

```csharp
public class PlayerStateCallbacks
{
    public Action OnEnter;
    public Action OnExit;
    public Action<float> OnUpdate; // 参数为 deltaTime
}

// 状态行为注册
private Dictionary<PlayerMovementState, PlayerStateCallbacks> _stateBehaviors = new()
{
    { PlayerMovementState.Idle, new PlayerStateCallbacks {
        OnEnter = () => { /* 恢复站立高度，播放呼吸恢复音效 */ },
        OnUpdate = (dt) => { RecoverStamina(dt, StaminaRecoveryRate.Idle); },
        OnExit = () => { }
    }},
    { PlayerMovementState.Walking, new PlayerStateCallbacks {
        OnEnter = () => { /* 播放行走脚步声循环 */ },
        OnUpdate = (dt) => { MovePlayer(dt, WalkSpeed); RecoverStamina(dt, StaminaRecoveryRate.Walking); UpdateFootsteps(dt); },
        OnExit = () => { /* 停止脚步声 */ }
    }},
    { PlayerMovementState.Running, new PlayerStateCallbacks {
        OnEnter = () => { /* 播放冲刺脚步声循环 */ },
        OnUpdate = (dt) => { MovePlayer(dt, SprintSpeed); ConsumeStamina(dt); UpdateFootsteps(dt); },
        OnExit = () => { /* 停止冲刺脚步声 */ }
    }},
    { PlayerMovementState.ForcedWalk, new PlayerStateCallbacks {
        OnEnter = () => { /* 播放沉重呼吸音效，脚步声切换为拖沓 */ },
        OnUpdate = (dt) => { MovePlayer(dt, ForcedWalkSpeed); RecoverStamina(dt, StaminaRecoveryRate.ForcedWalk); CheckForcedWalkCooldown(dt); },
        OnExit = () => { /* 停止沉重呼吸音效 */ }
    }},
    { PlayerMovementState.Crouching, new PlayerStateCallbacks {
        OnEnter = () => { /* 降低相机高度到 CrouchEyeHeight，缩小碰撞体 */ },
        OnUpdate = (dt) => { RecoverStamina(dt, StaminaRecoveryRate.Crouching); },
        OnExit = () => { /* 恢复相机高度和碰撞体 */ }
    }},
    { PlayerMovementState.CrouchWalking, new PlayerStateCallbacks {
        OnEnter = () => { /* 降低相机高度，播放蹲伏脚步声 */ },
        OnUpdate = (dt) => { MovePlayer(dt, CrouchWalkSpeed); RecoverStamina(dt, StaminaRecoveryRate.Crouching); UpdateFootsteps(dt); },
        OnExit = () => { /* 停止脚步声 */ }
    }},
    { PlayerMovementState.Interacting, new PlayerStateCallbacks {
        OnEnter = () => { /* 锁定移动，面向交互对象 */ },
        OnUpdate = (dt) => { /* 等待交互完成 */ },
        OnExit = () => { /* 解锁移动 */ }
    }},
    { PlayerMovementState.Disabled, new PlayerStateCallbacks {
        OnEnter = () => { /* 禁用所有输入，停止移动 */ },
        OnUpdate = (dt) => { /* 无操作 */ },
        OnExit = () => { /* 重新启用输入 */ }
    }}
};
```

### 3. 移动公式

#### 3.1 速度计算

移动速度使用 CharacterController 的 `Move()` 方法，基于 deltaTime 计算位移。

**基础位移公式**：

```
ΔP = D × V × Δt
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| ΔP | Vector3 | 无界 | 本帧位移向量（世界空间） |
| D | Vector3 | 单位向量 (magnitude=1) | 输入方向（基于相机朝向计算） |
| V | float | 0–5.5 | 当前移动速度 (m/s) |
| Δt | float | 0–0.05 | 帧间隔时间 (秒)，受 `Time.deltaTime` 限制 |

**速度取值**：

| 状态 | V (m/s) | 说明 |
|------|---------|------|
| Idle | 0 | 无位移 |
| Walking | 3.5 | 正常行走 |
| Running | 5.5 | 冲刺 |
| Crouching | 0 | 无位移 |
| CrouchWalking | 2.0 | 蹲伏行走 |
| ForcedWalk | 2.0 | 耐力耗尽强制慢走 |

**方向计算**：

```csharp
Vector3 GetMovementDirection(Vector2 input)
{
    // input.x = A/D (-1 to 1), input.y = W/S (-1 to 1)
    Vector3 forward = _cameraTransform.forward;
    Vector3 right = _cameraTransform.right;

    // 忽略 Y 分量（不允许飞行）
    forward.y = 0f;
    right.y = 0f;
    forward.Normalize();
    right.Normalize();

    Vector3 direction = (forward * input.y + right * input.x);

    // 标准化防止对角线超速
    if (direction.sqrMagnitude > 1f)
        direction.Normalize();

    return direction;
}
```

**输出范围**：ΔP 的 magnitude 最大为 `V × Δt`，即 5.5 × 0.05 = 0.275 米/帧（60fps 时）。不会被 clamp，因为 CharacterController 的碰撞检测自然限制穿墙。

**Worked Example**：
- 玩家按 W 向前冲刺，Δt = 0.016s (60fps)
- D = (0, 0, 1)（相机朝向的前方），V = 5.5
- ΔP = (0, 0, 1) × 5.5 × 0.016 = (0, 0, 0.088) 米
- 本帧玩家向前移动 8.8 厘米

#### 3.2 加速/减速曲线

本设计不使用渐进加速。原因：
- 恐怖游戏需要即时响应——按下 W 应立即移动
- 渐进加速会增加"滑行感"，降低操控精确度
- 冲刺的"加速感"由耐力消耗而非速度变化实现

**状态切换速度过渡**：
- Walking → Running：即时切换（0 帧延迟）
- Running → Walking：即时切换
- Walking → CrouchWalking：0.2 秒线性插值（模拟蹲下的物理过程）
- 任意 → ForcedWalk：即时切换（强调突然失去控制的恐慌感）

```csharp
// 蹲伏过渡的速度插值
private float _transitionProgress = 1f; // 1 = 完成
private float _transitionDuration = 0.2f;
private float _transitionFromSpeed;
private float _transitionToSpeed;

private float GetCurrentSpeed(float targetSpeed)
{
    if (_transitionProgress < 1f)
    {
        _transitionProgress += Time.deltaTime / _transitionDuration;
        return Mathf.Lerp(_transitionFromSpeed, _transitionToSpeed, _transitionProgress);
    }
    return targetSpeed;
}
```

#### 3.3 耐力消耗/恢复公式

**耐力消耗**：

```
S(t+Δt) = S(t) - R_consume × Δt
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| S(t) | float | 0–100 | 当前耐力值 |
| R_consume | float | 15.0 | 冲刺消耗速率 (耐力/秒) |
| Δt | float | 0–0.05 | 帧间隔时间 (秒) |

**耐力恢复**：

```
S(t+Δt) = min(S_max, S(t) + R_recover × Δt)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| S_max | float | 100 | 最大耐力值 |
| R_recover | float | 取决于状态 | 恢复速率 (耐力/秒) |

**恢复速率表**：

| 状态 | R_recover (耐力/秒) | 设计理由 |
|------|---------------------|---------|
| Idle (静止) | 20.0 | 静止恢复最快，鼓励玩家停下 |
| Walking | 8.0 | 移动中恢复较慢，但不停止 |
| Crouching (蹲伏静止) | 0.0 | 蹲伏不恢复耐力——蹲伏是躲藏手段，不是休息手段 |
| CrouchWalking | 0.0 | 蹲伏行走同样不恢复耐力 |
| ForcedWalk | 12.0 | 被迫慢走恢复较快，减少惩罚时间 |
| Running | 0.0 | 冲刺不恢复 |
| Interacting | 20.0 | 交互时静止，按 Idle 恢复 |
| Disabled | 0.0 | 禁用状态不更新耐力 |

**设计意图**：蹲伏状态下耐力恢复为 0，这意味着蹲伏是纯粹的躲藏行为而非恢复手段。玩家必须在安全时站起来（Idle 或 Walking）才能恢复耐力。这创造了更紧张的决策——你是躲在桌子下等追猎者走开，还是冒着被发现的风险站起来恢复耐力以便逃跑？

**耐力耗尽流程**：

```
耐力降至 0
    │
    ▼
强制退出 Running 状态
    │
    ▼
进入 ForcedWalk 状态
    │
    ├── 播放沉重呼吸音效（音量 0.8，传播距离 15m）
    ├── 耐力条 UI 变红 + 脉冲闪烁
    ├── 禁止冲刺输入（Shift 无效）
    │
    ▼
开始 ForcedWalk 冷却计时器（3 秒）
    │
    ▼
3 秒后 + 耐力 ≥ 10
    │
    ▼
解除 ForcedWalk，恢复正常状态
    │
    ├── 停止沉重呼吸音效
    ├── 耐力条 UI 恢复正常颜色
    └── 允许再次冲刺
```

**冲刺最低启动耐力**：10

- 当耐力 < 10 时，按 Shift 不会进入 Running 状态
- 防止玩家在耐力 1-9 之间反复"闪烁"冲刺（按一下 Shift 立即耗尽）
- Worked Example：耐力 = 8，按 Shift → 无效，继续行走恢复

**输出范围**：S(t) 被 clamp 在 [0, 100] 之间。不会出现负值或超过最大值。

**Worked Example**：
- 玩家耐力 = 100，开始冲刺
- 第 1 秒：100 - 15 = 85
- 第 2 秒：85 - 15 = 70
- ...
- 第 6.67 秒：100 - (15 × 6.67) = 0 → 耐力耗尽
- 进入 ForcedWalk，3 秒后耐力恢复到 0 + (12 × 3) = 36
- 耐力 36 ≥ 10 且冷却已过 → 允许再次冲刺

**蹲伏恢复 Worked Example**：
- 玩家耐力 = 30，蹲伏躲藏在桌下
- 蹲伏 10 秒后：30 + (0 × 10) = 30（耐力不变）
- 玩家必须站起来（Idle）才能恢复：30 + (20 × 1) = 50（站立 1 秒后）

### 4. 相机公式

#### 4.1 鼠标灵敏度

**原始输入处理**：

```
Δyaw   = mouseX × Sensitivity × DPI_Scale
Δpitch = mouseY × Sensitivity × DPI_Scale
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| mouseX | float | -∞ to +∞ | 鼠标 X 轴原始输入（帧间像素差） |
| mouseY | float | -∞ to +∞ | 鼠标 Y 轴原始输入（帧间像素差） |
| Sensitivity | float | 0.1–2.0 | 玩家设置的灵敏度（默认 1.0） |
| DPI_Scale | float | 0.001–0.01 | DPI 归一化系数（默认 0.005） |

**灵敏度设置范围**：

| 设置项 | 最小值 | 默认值 | 最大值 | 步进 |
|--------|--------|--------|--------|------|
| 鼠标灵敏度 | 0.1 | 1.0 | 2.0 | 0.1 |
| 瞄准灵敏度倍率 | 0.1 | 1.0 | 2.0 | 0.1 |

**DPI_Scale 说明**：将像素差转换为角度增量。默认值 0.005 意味着 800 DPI 鼠标移动 1 英寸产生 800 × 0.005 = 4 度旋转。灵敏度 1.0 时为 4 度/英寸。

#### 4.2 俯仰角限制

```
pitch(t+Δt) = clamp(pitch(t) + Δpitch, PitchMin, PitchMax)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| pitch(t) | float | -85 to +85 | 当前俯仰角（度） |
| Δpitch | float | 取决于鼠标输入 | 本帧俯仰增量（度） |
| PitchMin | float | -85 | 最大向下看角度（度） |
| PitchMax | float | +85 | 最大向上看角度（度） |

**对称设计理由**：
- 向下看 -85 度：玩家需要低头看地面物品、阅读低处告示牌、检查蹲伏时的环境
- 向上看 +85 度：玩家偶尔需要看天花板（灯管、通风口），对称限制给予充分自由度
- 对称 ±85 度在恐怖游戏中提供足够的视野探索范围，同时保留 5 度的安全余量防止完全翻转

**Yaw 无限制**：水平旋转自由 360 度，无 clamp。

#### 4.3 相机平滑插值

**平滑公式**：

```
yaw_actual(t+Δt)   = lerp(yaw_actual(t), yaw_target(t), 1 - e^(-Smooth × Δt))
pitch_actual(t+Δt) = lerp(pitch_actual(t), pitch_target(t), 1 - e^(-Smooth × Δt))
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| yaw_actual | float | 无界 | 实际应用的偏航角 |
| yaw_target | float | 无界 | 目标偏航角（直接从鼠标输入累积） |
| pitch_actual | float | -85 to +85 | 实际应用的俯仰角 |
| pitch_target | float | -85 to +85 | 目标俯仰角（clamp 后） |
| Smooth | float | 10–50 | 平滑系数（默认 25） |
| Δt | float | 0–0.05 | 帧间隔时间 |

**指数衰减 Lerp 理由**：比线性 Lerp 更自然——初始快速跟随，接近目标时减速。帧率无关（使用 `1 - e^(-k×dt)` 而非 `k×dt`）。

**平滑系数效果**：

| Smooth 值 | 感受 | 适用场景 |
|-----------|------|---------|
| 10 | 非常平滑，有延迟感 | 不推荐（操控迟钝） |
| 25 | 适度平滑，无明显延迟 | 默认值 |
| 50 | 几乎无平滑，非常直接 | 高精度玩家 |

**Worked Example**：
- 当前 yaw_actual = 0，鼠标输入使 yaw_target = 10
- Smooth = 25，Δt = 0.016s (60fps)
- 增量 = 1 - e^(-25 × 0.016) = 1 - e^(-0.4) ≈ 1 - 0.67 = 0.33
- yaw_actual = lerp(0, 10, 0.33) = 3.3 度（本帧）
- 下一帧继续向 10 靠近，逐渐逼近

#### 4.4 头部晃动

**启用条件**：
- 玩家设置中 `HeadBobEnabled = true`
- 当前状态为 Walking、Running 或 CrouchWalking
- 静止/蹲伏静止/交互/禁用状态下无晃动

**晃动公式**：

```
bob_offset_y = sin(t × BobFrequency) × BobAmplitude × SpeedRatio
bob_offset_x = cos(t × BobFrequency × 0.5) × BobAmplitude × 0.3 × SpeedRatio
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| t | float | 0 to ∞ | 累积时间（秒，从移动开始计时） |
| BobFrequency | float | 1.0–3.0 | 晃动频率 (Hz)，默认 2.0 |
| BobAmplitude | float | 0.01–0.05 | 晃动振幅 (米)，默认 0.02 |
| SpeedRatio | float | 0–1 | 当前速度/最大速度的比值 |
| bob_offset_y | float | -0.05 to +0.05 | 相机 Y 轴偏移（垂直晃动） |
| bob_offset_x | float | -0.015 to +0.015 | 相机 X 轴偏移（水平晃动，幅度为垂直的 30%） |

**SpeedRatio 计算**：

```
SpeedRatio = CurrentSpeed / SprintSpeed
```

| 状态 | CurrentSpeed | SpeedRatio | 晃动效果 |
|------|-------------|------------|---------|
| Walking | 3.5 | 0.64 | 中等晃动 |
| Running | 5.5 | 1.0 | 最大晃动 |
| CrouchWalking | 2.0 | 0.36 | 微弱晃动 |

**晃动参数表**：

| 参数 | 最小值 | 默认值 | 最大值 | 说明 |
|------|--------|--------|--------|------|
| BobFrequency | 1.0 Hz | 2.0 Hz | 3.0 Hz | 晃动快慢 |
| BobAmplitude | 0.01 m | 0.02 m | 0.05 m | 晃动幅度 |
| BobEnabled | false | true | true | 设置开关 |

**设计意图**：微弱头部晃动模拟行走时的自然视角起伏。幅度很小（2cm），不会造成眩晕，但能让玩家感知到"身体在移动"。X 轴使用 cos 且频率减半，模拟行走时的轻微左右摇摆。

**Worked Example**：
- 玩家以 Walking 速度移动，t = 1.0 秒
- BobFrequency = 2.0，BobAmplitude = 0.02，SpeedRatio = 0.64
- bob_offset_y = sin(1.0 × 2.0) × 0.02 × 0.64 = sin(2.0) × 0.0128 ≈ 0.0116 米
- bob_offset_x = cos(1.0 × 1.0) × 0.02 × 0.3 × 0.64 = cos(1.0) × 0.00384 ≈ 0.0021 米
- 相机向上偏移 11.6mm，向右偏移 2.1mm（几乎不可察觉但有存在感）

### 5. 边界情况

| # | 边界情况 | 触发条件 | 处理策略 |
|---|---------|---------|---------|
| 1 | **耐力耗尽时的行为** | 冲刺中耐力降至 0 | 强制进入 ForcedWalk，播放沉重呼吸音效（音量 0.8，FMOD 传播距离 15m），3 秒冷却后且耐力 ≥ 10 才允许再次冲刺。此音效会吸引追猎者 |
| 2 | **狭窄空间强制蹲伏** | 碰撞体检测到头顶有障碍物（通道高度 < 站立高度 1.8m） | 自动进入 Crouching 状态，禁止站立（C 键无效）。离开狭窄空间后自动恢复站立。通过头顶射线检测（距离 0.3m）判断 |
| 3 | **状态转换期间的输入处理** | 蹲伏→站立过渡期间按 Shift | 过渡动画期间（0.2s）输入被缓存但不执行。过渡完成后检查缓存输入并执行（如果仍有效） |
| 4 | **耐力闪烁防护** | 玩家反复按 Shift 在耐力 1-9 之间 | 冲刺最低启动耐力 = 10。耐力 < 10 时 Shift 无效，强制行走恢复 |
| 5 | **蹲伏空间检测** | 站立状态按 C，但头顶空间不足 | 显示提示"空间不足，无法站立"（如果从蹲伏尝试站立）或允许蹲伏（如果从站立尝试蹲伏）。蹲伏总是允许的 |
| 6 | **交互期间外部事件** | 交互中触发恐怖事件/实体接近 | 交互状态优先级低于 Disabled（过场/死亡），但高于其他状态。恐怖事件不中断交互，但可播放音效提示 |
| 7 | **Disabled 恢复后的状态** | 过场动画结束后恢复控制 | 恢复到 Disabled 之前的状态（通常为 Idle）。如果之前在冲刺中，不恢复冲刺——从 Idle 开始 |
| 8 | **帧率极端波动** | Δt > 0.05 秒（< 20fps） | 将 Δt clamp 到 0.05，防止一帧移动过远。耐力计算也使用 clamped Δt |
| 9 | **多人状态同步** | 网络延迟导致其他玩家看到的状态不一致 | 同步目标位置 + 状态枚举，客户端做插值预测。不同步耐力值（本地计算，仅同步耗尽事件用于音效） |
| 10 | **斜向移动超速** | 同时按 W+A 对角线移动 | 方向向量标准化后再乘以速度，确保对角线速度不超过设定值 |
| 11 | **相机平滑与头部晃动叠加** | 平滑插值中的相机旋转 + 头部晃动偏移 | 头部晃动在平滑之后叠加。最终相机旋转 = 平滑后旋转 + 晃动偏移。两者独立计算，不互相干扰 |
| 12 | **蹲伏状态下的相机高度过渡** | 快速切换蹲伏 | 相机高度使用 0.2 秒线性插值过渡（站立 1.6m ↔ 蹲伏 1.0m），防止突然跳变。过渡期间不处理新的蹲伏输入 |
| 13 | **耐力耗尽时蹲伏** | ForcedWalk 状态按 C | 允许蹲伏。蹲伏恢复速率为 0/秒，不会加速恢复，但可以躲藏。玩家需要在 ForcedWalk 中等待冷却结束后站起来恢复 |
| 14 | **网络同步帧率差异** | 主机 60fps，客户端 30fps | 使用 `Time.deltaTime` 而非固定步长。网络同步使用插值平滑，不依赖帧率一致性 |
| 15 | **蹲伏躲藏与耐力管理冲突** | 蹲伏在桌下躲藏，但耐力很低 | 蹲伏不恢复耐力。玩家面临决策：继续躲藏（安全但耐力不恢复）还是站起来恢复（有风险但能恢复耐力以备逃跑）。这是有意的设计张力 |

#### 狭窄空间检测详细机制

```csharp
private bool IsCeilingLow()
{
    // 从角色中心向上发射射线，检测头顶障碍物
    float checkDistance = _standingHeight - _crouchHeight + 0.3f; // 0.6 + 0.3 = 0.9m
    return Physics.Raycast(
        transform.position + Vector3.up * _crouchHeight,
        Vector3.up,
        checkDistance,
        _ceilingLayer
    );
}

// 每帧检查（仅站立状态下）
if (_currentState == PlayerMovementState.Walking ||
    _currentState == PlayerMovementState.Running ||
    _currentState == PlayerMovementState.Idle)
{
    if (IsCeilingLow())
    {
        ForceTransitionTo(PlayerMovementState.Crouching);
        _autoCrouchForced = true; // 标记为强制蹲伏
    }
}

// 离开狭窄空间后自动恢复
if (_autoCrouchForced && !IsCeilingLow())
{
    _autoCrouchForced = false;
    ForceTransitionTo(PlayerMovementState.Idle);
}
```

### 6. 与其他系统的交互

#### 6.1 上游依赖

无硬依赖。玩家控制器是 Foundation 层系统。

软依赖：
- GameManager (系统 #22)：查询 `CurrentState` 判断是否在 Playing 状态，非 Playing 时禁用输入

#### 6.2 下游被依赖

| 系统 | 依赖类型 | 数据接口 |
|------|---------|---------|
| 玩家状态 (12) | 硬依赖 | 查询 `CurrentMovementState`、`CurrentStamina`、`IsGrounded` |
| 交互系统 (11) | 硬依赖 | 查询 `IsInteracting`、`InteractionTarget`；调用 `StartInteraction()`/`EndInteraction()` |
| 背包系统 (10) | 软依赖 | 交互状态锁定移动期间可打开背包 |
| 注视者视线检测 (5) | 硬依赖 | 读取 `CameraTransform`（位置+朝向）用于射线检测 |
| 语音接近聊天 (18) | 软依赖 | 读取 `Transform.position` 计算距离衰减 |
| 手电筒系统 (34) | 软依赖 | 读取 `CameraTransform.forward` 确定光照方向 |
| 恐怖导演 (21) | 软依赖 | 读取 `CurrentMovementState` 和 `NoiseLevel` 决定音效触发 |

#### 6.3 公开接口

```csharp
public class PlayerController : MonoBehaviour
{
    // === 只读属性 ===
    public PlayerMovementState CurrentMovementState { get; }
    public float CurrentStamina { get; }            // 0-100
    public float NoiseLevel { get; }                // 0-1
    public bool IsGrounded { get; }
    public bool IsInteracting { get; }
    public Transform CameraTransform { get; }       // 相机位置+朝向
    public Vector3 Velocity { get; }                // 当前速度向量

    // === 外部控制方法 ===
    public void DisableControls();                  // 进入 Disabled 状态
    public void EnableControls();                   // 恢复到之前的状态
    public void ForceCrouch();                      // 强制蹲伏（狭窄空间）
    public void ForceStand();                       // 强制站立（如果空间允许）

    // === 事件 ===
    public event Action<PlayerMovementState> OnStateChanged;
    public event Action<float> OnStaminaChanged;    // 参数为新耐力值
    public event Action OnStaminaExhausted;         // 耐力耗尽事件
}
```

#### 6.4 多人同步策略

使用 Photon PUN2 同步：

**同步数据**：

| 数据 | 同步方式 | 频率 | 说明 |
|------|---------|------|------|
| Position | `IPunObservable` | 每秒 10 次 | 位置插值同步 |
| Rotation (Y) | `IPunObservable` | 每秒 10 次 | 水平朝向同步 |
| MovementState | `IPunObservable` | 状态变化时 | 枚举同步（触发动画） |
| CameraPitch | `IPunObservable` | 每秒 10 次 | 俯仰角（其他玩家看到头部转动） |

**不同步数据**：
- 耐力值：本地计算。仅同步 `OnStaminaExhausted` 事件（用于播放呼吸音效）
- 鼠标输入：本地处理
- 头部晃动：本地计算（其他玩家不需要看到精确的晃动）

**客户端预测**：
- 其他玩家的位置使用 `Vector3.Lerp` 插值平滑
- 状态切换立即生效（不插值）
- 插值缓冲具体参数为 Phase 2 实现阶段细节（缓冲大小、延迟补偿策略等需根据实际网络环境调优）

```csharp
// Photon 同步示例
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
        _networkPosition = (Vector3)stream.ReceiveNext();
        _networkRotationY = (float)stream.ReceiveNext();
        _networkPitch = (float)stream.ReceiveNext();
        _networkState = (PlayerMovementState)(int)stream.ReceiveNext();

        // 插值缓冲
        float lag = Mathf.Abs((float)(PhotonNetwork.Time - info.SentServerTimestamp));
        _networkPosition += _networkVelocity * lag;
    }
}
```

### 7. 调节旋钮

**MVP 阶段核心旋钮**：walkSpeed, sprintSpeed, crouchSpeed, staminaMax, staminaDrainRate, staminaRecoveryRate, sprintRecoveryRate, mouseSensitivity, interactionRange（共 9 个）。其余旋钮在 Phase 2/3 实现阶段再调优。

| 旋钮 | 类型 | 默认值 | 范围 | 说明 |
|------|------|--------|------|------|
| WalkSpeed | float | 3.5 m/s | 2.0–5.0 | 行走速度 |
| SprintSpeed | float | 5.5 m/s | 4.0–8.0 | 冲刺速度 |
| CrouchWalkSpeed | float | 2.0 m/s | 1.0–3.0 | 蹲伏行走速度 |
| ForcedWalkSpeed | float | 2.0 m/s | 1.0–3.0 | 耗尽强制慢走速度 |
| MaxStamina | float | 100 | 50–200 | 最大耐力值 |
| StaminaDrainRate | float | 15/s | 5–30 | 冲刺耐力消耗速率 |
| StaminaRecoveryIdle | float | 20/s | 10–40 | 静止恢复速率 |
| StaminaRecoveryWalk | float | 8/s | 4–16 | 行走恢复速率 |
| StaminaRecoveryCrouch | float | 0/s | 0–0 | 蹲伏恢复速率（固定为 0） |
| StaminaRecoveryForced | float | 12/s | 6–24 | 被迫慢走恢复速率 |
| StaminaMinToSprint | float | 10 | 5–20 | 冲刺最低启动耐力 |
| ForcedWalkCooldown | float | 3s | 1–5 | 耗尽后冷却时间 |
| MouseSensitivity | float | 1.0 | 0.1–2.0 | 鼠标灵敏度 |
| PitchMin | float | -85° | -90 to -60 | 最大向下看角度 |
| PitchMax | float | +85° | 60 to 90 | 最大向上看角度 |
| CameraSmooth | float | 25 | 10–50 | 相机平滑系数 |
| HeadBobEnabled | bool | true | — | 头部晃动开关 |
| HeadBobFrequency | float | 2.0 Hz | 1.0–3.0 | 晃动频率 |
| HeadBobAmplitude | float | 0.02 m | 0.01–0.05 | 晃动振幅 |
| InteractionRange | float | 2.5 m | 1.5–4.0 | 交互射线检测距离 |
| CrouchTransitionTime | float | 0.2s | 0.1–0.5 | 蹲伏过渡动画时间 |
| EyeHeightStanding | float | 1.6 m | 1.5–1.8 | 站立时眼睛高度 |
| EyeHeightCrouching | float | 1.0 m | 0.8–1.2 | 蹲伏时眼睛高度 |
| MaxFrameTime | float | 0.05s | — | 最大帧时间 clamp（防止大 delta） |

### 8. 视觉/音频需求

**音频事件**：

| 事件 | 触发条件 | FMOD 事件 | 传播距离 | 说明 |
|------|---------|----------|---------|------|
| 脚步声-行走 | Walking 状态，按节拍 | `SFX/Player/Footstep_Walk` | 5m | 轻微，不吸引追猎者 |
| 脚步声-冲刺 | Running 状态，按节拍 | `SFX/Player/Footstep_Run` | 15m | 响亮，吸引追猎者。传播距离 15m 与追猎者感知范围对齐——冲刺玩家刚好进入追猎者探测半径 |
| 脚步声-蹲伏 | CrouchWalking 状态 | `SFX/Player/Footstep_Crouch` | 2m | 极轻，几乎无声 |
| 呼吸恢复 | ForcedWalk 进入 | `SFX/Player/Breathing_Heavy` | 15m | 3 秒持续，大声 |
| 呼吸正常 | 静止恢复耐力 | `SFX/Player/Breathing_Normal` | 5m | 轻声，环境音 |
| 蹲伏音效 | 进入/退出蹲伏 | `SFX/Player/Crouch_UpDown` | 3m | 衣物摩擦声 |

**视觉效果**：

| 效果 | 触发条件 | 实现方式 | 说明 |
|------|---------|---------|------|
| 耐力条变红 | 耐力 < 20 | UI 颜色插值 | 白→红渐变 |
| 耐力条闪烁 | ForcedWalk 状态 | UI 脉冲动画 | 提示危险 |
| 耐力耗尽屏幕效果 | ForcedWalk 进入 | URP Vignette 加强 | 边缘变暗，暗示体力不支 |
| 蹲伏视角降低 | 进入蹲伏 | 相机 Y 插值 | 平滑过渡到低视角 |

### 9. UI 需求

| UI 元素 | 位置 | 内容 | 可见性 |
|---------|------|------|--------|
| 耐力条 | 屏幕左下角 | 圆弧条，当前耐力/最大耐力 | 始终可见（可设置隐藏） |
| 交互提示 | 屏幕中央下方 | "按 E 与 [对象名] 交互" | 有可交互对象时显示 |
| 蹲伏状态指示 | 屏幕左下角（耐力条旁） | 蹲伏图标 | 蹲伏时显示 |
| 空间不足提示 | 屏幕中央 | "空间不足，无法站立" | 强制蹲伏且尝试站立时 |

### 10. 验收标准

**GIVEN** 玩家按 WASD **WHEN** 游戏处于 Playing 状态 **THEN** 角色以 3.5 m/s 行走，方向基于相机朝向

**GIVEN** 玩家按住 Shift + W **WHEN** 耐力 ≥ 10 **THEN** 角色以 5.5 m/s 冲刺，耐力以 15/秒 消耗

**GIVEN** 玩家冲刺中耐力降至 0 **WHEN** 耗尽发生 **THEN** 角色立即进入 ForcedWalk (2.0 m/s)，播放沉重呼吸音效，3 秒内禁止再次冲刺

**GIVEN** 耐力耗尽冷却 3 秒后 **WHEN** 耐力恢复到 ≥ 10 **THEN** 允许再次冲刺

**GIVEN** 玩家按 C **WHEN** 非交互/禁用状态 **THEN** 切换蹲伏状态，相机高度在 0.2 秒内过渡

**GIVEN** 玩家蹲伏中按 C **WHEN** 头顶空间不足 **THEN** 显示"空间不足"提示，保持蹲伏

**GIVEN** 玩家蹲伏中按 C **WHEN** 头顶空间充足 **THEN** 切换为站立，相机高度恢复

**GIVEN** 玩家移动中 **WHEN** HeadBobEnabled = true **THEN** 相机产生微弱正弦波偏移（振幅 2cm，频率 2Hz）

**GIVEN** 玩家设置 HeadBobEnabled = false **WHEN** 移动 **THEN** 无头部晃动

**GIVEN** 玩家移动鼠标 **WHEN** 游戏处于 Playing 状态 **THEN** 相机平滑旋转，俯仰角限制在 [-85°, +85°]

**GIVEN** 玩家面对可交互对象（2.5m 内）**WHEN** 按 E **THEN** 进入 Interacting 状态，锁定移动，触发交互逻辑

**GIVEN** 玩家同时按 W+A **WHEN** 移动 **THEN** 对角线速度不超过设定值（方向向量标准化）

**GIVEN** 帧率降至 15fps (Δt=0.067) **WHEN** 计算位移 **THEN** Δt 被 clamp 到 0.05，防止穿墙

**GIVEN** 多人游戏中 **WHEN** 主机玩家冲刺 **THEN** 客户端玩家看到主机玩家的 Running 状态动画和位置（插值同步），但不看到耐力值

**GIVEN** 玩家在 Disabled 状态 **WHEN** 外部系统调用 EnableControls() **THEN** 恢复到 Disabled 之前的状态（如果之前是 Running，恢复为 Idle，不恢复冲刺）

**GIVEN** 玩家蹲伏在桌下 **WHEN** 等待 10 秒 **THEN** 耐力值不变（蹲伏恢复 = 0），必须站起来才能恢复耐力

### 11. 开放问题

| # | 问题 | 影响 | 建议 |
|---|------|------|------|
| 1 | **冲刺速度是否应该随耐力降低而减慢？** | 影响冲刺手感和耐力管理策略 | 建议 MVP 不实现——纯"有/无"二元更清晰。Phase 3 可考虑在耐力 < 30 时线性减速至 80% |
| 2 | **蹲伏是否应该有独立的碰撞体尺寸？** | 影响蹲伏躲藏的可靠性 | **已决定**：蹲伏时 `CharacterController.height` 减半（2.0m → 1.0m），`center` 下移（0 → -0.5m），确保能躲在桌下/柱后。站立恢复时还原 |
| 3 | **交互期间是否允许取消？** | 影响紧急情况下的操控感 | 建议允许——按 ESC 或移动键取消交互，回到 Idle 状态。交互进度不保留 |
| 4 | **多人游戏中强制蹲伏状态如何同步？** | 狭窄空间对不同玩家可能不同 | 建议狭窄空间检测基于服务器权威（主机），客户端收到同步后执行蹲伏 |
| 5 | **耐力系统是否应该与理智系统联动？** | 低理智时耐力恢复变慢？ | 建议 Phase 3 考虑，MVP 保持独立。可能的设计：理智 < 30 时耐力恢复速率 ×0.7 |

---

*文档结束。下一步：实现 PlayerController.cs 脚本。*
