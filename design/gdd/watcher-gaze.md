# 注视者视线检测 (Watcher Gaze Detection) — 系统 #5

> **状态**: 已设计
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 悬疑探索（被注视的恐惧）、都市怪谈（不能回头的规则）
> **层**: Layer 2 — Feature（上游：实体系统 #4、玩家控制器 #9）

## 概述

**注视者视线检测**是末班地铁"不看它才动"机制的技术实现。系统实时检测每个玩家的相机是否正对注视者，综合判定"注视"状态——只有当玩家的视野锥包含注视者、两者之间无遮挡、且距离在有效范围内时，才算"注视"。注视者视线检测的结果直接驱动注视者 AI 的 Frozen/Hunting 状态切换，是注视者实体存在的核心逻辑基础。

**玩家幻想**：你转过走廊，看到一个人形轮廓站在尽头。你盯着它——它停了。你试着慢慢移开视线——它又动了。你必须看着它才能活，但你不能一直看着它，因为你身后可能还有别的东西。"注视即生存"——这就是视线检测系统要传递给玩家的核心体验。

## 玩家体验

**情感锚点**：你和队友分散探索。转角时，你看到走廊尽头站着一个不应该存在的人形——注视者。你本能地盯着它，它停了。队友在对讲机里说"我这边也有一个"。你必须前进，但你不敢把视线从它身上移开。你慢慢后退，用余光找掩体——它纹丝不动。就在你眨眼的那一瞬间，它似乎微微前倾了。你不确定。你不敢确认。你只能继续盯着它。

**核心恐惧**："不要回头看"是都市传说中最经典的规则之一。视线检测系统将这条规则转化为游戏机制——你看它，它停；你不看它，它动。这种设计制造了一种独特的恐怖：**你必须面对恐惧才能生存**。与传统恐怖游戏"跑就完了"不同，注视者迫使你停下来、盯着威胁、与恐惧对峙。但你不能一直盯着它，因为你身后还有别的东西。

**操作节奏**：
- **发现阶段**：转角遇到注视者，本能地盯着它。"它停了？"——玩家开始理解规则
- **对峙阶段**：玩家与注视者僵持。需要前进但不敢移开视线。通过声音和队友的描述判断周围环境
- **决策阶段**：选择策略——蹲伏慢慢绕行（视野变窄但更安全）、背对后退（风险高但快速脱离）、让队友帮忙看住（社交协作）
- **脱身阶段**：成功移开视线而不被追上，或犯错后注视者开始移动，恐慌逃跑

**涌现玩法**：
- **多人接力**：两个玩家交替注视同一个注视者——"我看三秒，你接上"
- **分散注意力**：多个注视者迫使玩家分配注意力——"你看着这个，我看着那个"
- **蹲伏博弈**：蹲伏缩小 FOV，更难注视注视者，但也更难被发现（如果注视者有其他感知方式，Phase 3）
- **规则冲突**：规则怪谈系统可能要求你不看某个方向，但那里恰好有注视者——你必须违反规则还是面对注视者？

## 详细设计

### 1. 设计目标

构建一个高效的注视判定系统，实时检测每个玩家是否正在"注视"注视者实体。判定结果驱动注视者的 Frozen/Hunting 状态切换。

**核心原则**：

| 原则 | 说明 |
|------|------|
| **三层过滤** | 距离剔除 → 视野锥判定 → 射线检测，逐层排除减少计算量 |
| **Host 权威 AI 判定** | 注视状态用于驱动 AI，Host 使用同步的相机数据做判定 |
| **客户端本地视觉反馈** | 各客户端本地计算自己的注视状态，用于即时视觉/音频反馈 |
| **任意玩家冻结** | 只要任意一个玩家注视注视者，注视者即被冻结 |
| **即时响应** | 注视建立/解除无人为延迟，但 Frozen 状态有宽限期防抖动 |
| **性能优先** | 每帧检测 4 玩家 × N 注视者，通过分层过滤控制开销 |

### 2. 多人权威模型

```
Host 客户端                                其他客户端
    │                                          │
    ├─ 接收所有客户端的相机数据 (10次/秒)      │
    ├─ 计算所有玩家对所有注视者的注视状态      ├─ 计算本地玩家的注视状态
    ├─ 驱动注视者 AI 状态切换                  ├─ 用于本地视觉反馈（屏幕效果）
    ├─ 同步注视者状态到所有客户端              ├─ 接收注视者状态
    │                                          │
    └─ 判定结果 → Frozen/Hunting               └─ 判定结果 → 视觉/音频反馈
```

**数据流**：
1. 每个客户端每秒 10 次同步相机位置 + 朝向（已有，来自玩家控制器 #9 的 `IPunObservable`）
2. Host 收到所有客户端的相机数据后，执行注视判定算法
3. Host 将注视者状态（Frozen/Hunting）同步到所有客户端
4. 各客户端本地对自己的相机做一次注视判定（用于即时反馈，如屏幕边缘效果）

**为什么不用客户端上报？**
- 减少 RPC 数量（每帧可能有多次状态变化）
- Host 已有所有需要的数据（相机位置+朝向已同步）
- 100ms 的相机同步延迟在游戏中几乎不可感知（玩家转头到注视者停止有 0.1 秒延迟，符合"反应时间"的直觉）

### 3. 注视判定算法

#### 3.1 算法概览

对每个注视者-玩家对，执行三层过滤：

```
Layer 1: 距离剔除    — D > maxDistance? → 跳过
    ↓ 通过
Layer 2: 视野锥判定  — 角度 > halfFOV? → 跳过
    ↓ 通过
Layer 3: 射线检测    — 有遮挡物? → 跳过
    ↓ 通过
结果: 注视成立
```

#### 3.2 Layer 1: 距离剔除

```csharp
float distance = Vector3.Distance(playerCamera.position, watcher.transform.position);
bool withinRange = distance <= gazeMaxDistance;
```

**设计理由**：最廉价的检测。距离超过 maxDistance 的注视者直接跳过，不执行后续角度和射线检测。使用 `sqrMagnitude` 优化（避免开方运算）。

```csharp
// 优化版本
Vector3 delta = watcher.transform.position - playerCamera.position;
float sqrDist = delta.sqrMagnitude;
bool withinRange = sqrDist <= gazeMaxDistance * gazeMaxDistance;
```

#### 3.3 Layer 2: 视野锥判定

判断注视者是否在玩家相机的视野锥内。

```csharp
Vector3 dirToWatcher = (watcher.transform.position - playerCamera.position).normalized;
float dot = Vector3.Dot(playerCamera.forward, dirToWatcher);
float cosHalfFOV = Mathf.Cos(halfFOVRadians);
bool withinFOV = dot >= cosHalfFOV;
```

**视野锥参数**：
- 站立状态：FOV = 60°，halfFOV = 30°
- 蹲伏状态：FOV = 40°，halfFOV = 20°

**为什么用 Dot 积而不是 Vector3.Angle？**
- `Vector3.Angle` 内部使用 `acos`，计算开销大
- Dot 积直接比较 `cos(halfFOV)`，避免三角函数（cos 值预计算）
- 性能差异在 4×N 次检测中显著

#### 3.4 Layer 3: 射线检测

确认玩家相机与注视者之间无遮挡物。

```csharp
Vector3 origin = playerCamera.position;
Vector3 target = watcher.transform.position + Vector3.up * watcherCenterOffset;
Vector3 direction = (target - origin).normalized;
float maxDist = Vector3.Distance(origin, target);

bool unobstructed = !Physics.Raycast(
    origin,
    direction,
    maxDist,
    obstructionLayerMask  // 包含墙壁、柱子、门等环境层
);
```

**射线参数**：
- **起点**：玩家相机位置（眼睛位置）
- **终点**：注视者碰撞体中心（底部偏移 `watcherCenterOffset`，默认 1.0m，注视者约 2m 高）
- **遮挡层**：环境层（墙壁、柱子、门、桌子等），不包含玩家层和实体层
- **射线模式**：`Physics.Raycast`（单射线，检测第一个碰撞点）

**为什么不使用 SphereCast？**
- SphereCast 更宽容（允许部分遮挡），但增加计算开销
- 注视者的视觉设计是"人形轮廓"，即使只露出一部分也应该算注视
- 但 SphereCast 会导致"透过墙角看住"的问题
- **折中方案**：使用单 Raycast 但射线指向注视者碰撞体中心而非精确位置。如果注视者身体任何部分可见（从中心发射的射线不被遮挡），即判定为注视。在大多数场景中，如果能看到注视者的任何部分，中心射线不会被完全遮挡

**特殊情况**：注视者被柱子/桌腿部分遮挡时，如果中心射线被遮挡但边缘可见，会漏判。这是可接受的——玩家需要看到注视者的"主体"才算注视。

#### 3.5 完整判定流程

```csharp
public bool IsPlayerWatchingWatcher(PlayerController player, WatcherEntity watcher)
{
    Transform cam = player.CameraTransform;

    // Layer 1: 距离剔除
    Vector3 delta = watcher.transform.position - cam.position;
    float sqrDist = delta.sqrMagnitude;
    if (sqrDist > _config.gazeMaxDistance * _config.gazeMaxDistance)
        return false;

    // Layer 2: 视野锥判定
    Vector3 dirToWatcher = delta.normalized;
    float dot = Vector3.Dot(cam.forward, dirToWatcher);
    float halfFOV = player.IsCrouching
        ? _config.gazeHalfFOVCrouching
        : _config.gazeHalfFOVStanding;
    if (dot < halfFOV)
        return false;

    // Layer 3: 射线检测
    Vector3 origin = cam.position;
    Vector3 target = watcher.transform.position + Vector3.up * _config.watcherCenterOffset;
    float dist = Mathf.Sqrt(sqrDist);
    bool blocked = Physics.Raycast(origin, (target - origin).normalized, dist, _config.obstructionMask);

    return !blocked;
}
```

#### 3.6 注视者聚合判定

对每个注视者，检查是否有任意玩家正在注视它：

```csharp
public bool IsWatcherBeingWatched(WatcherEntity watcher)
{
    foreach (var player in _activePlayers)
    {
        if (player.SanityState == SanityState.Breakdown)
            continue; // 崩溃玩家不参与注视判定

        if (IsPlayerWatchingWatcher(player, watcher))
            return true;
    }
    return false;
}
```

**崩溃玩家排除**：与实体系统一致，崩溃状态的玩家不参与注视判定。设计理由：崩溃玩家已经处于极端弱势状态，如果注视者因崩溃玩家"不看"而移动，惩罚过重。

### 4. Frozen 状态宽限期

为防止玩家快速扫视导致注视者抖动（频繁切换 Frozen/Hunting），引入宽限期机制：

```
注视者状态转换：
  Hunting → Frozen：即时（任意玩家开始注视）
  Frozen → Hunting：延迟（所有玩家停止注视后，等待 gracePeriod）
```

```csharp
private float _unwatchedTimer;

public void UpdateGazeState(bool isBeingWatched)
{
    if (isBeingWatched)
    {
        _unwatchedTimer = 0f;
        SetState(EntityState.Frozen);
    }
    else
    {
        _unwatchedTimer += Time.deltaTime;
        if (_unwatchedTimer >= _config.gazeGracePeriod)
        {
            SetState(EntityState.Hunting);
        }
        // 宽限期内保持 Frozen
    }
}
```

**宽限期默认值**：0.15 秒。

**设计理由**：
- 玩家转头时，视线可能短暂离开注视者（经过中间区域）
- 0.15 秒的宽限期让注视者不会因玩家正常的转头动作而"闪烁"
- 宽限期足够短，不会让玩家感觉"我明明移开视线了它怎么还在冻着"
- 如果在宽限期内有其他玩家开始注视，计时器重置

### 5. FOV 与蹲伏交互

| 玩家状态 | FOV (度) | halfFOV (度) | cos(halfFOV) | 设计效果 |
|---------|----------|-------------|-------------|---------|
| 站立 | 60 | 30 | 0.866 | 标准视野，容易注视注视者 |
| 蹲伏 | 40 | 20 | 0.940 | 视野变窄，需要更精确地对准注视者 |

**蹲伏 FOV 的设计意图**：
- 蹲伏时视野变窄，玩家更难同时注视注视者和观察周围环境
- 创造蹲伏的风险/收益决策：蹲伏更安全（不易被发现），但更难保持注视
- 在狭窄空间（如管道、桌下）蹲伏时，可能完全无法看到站立的注视者

### 6. 检测频率与性能

| 检测类型 | 频率 | 说明 |
|---------|------|------|
| Host AI 注视判定 | 每帧 | 驱动 Frozen/Hunting 状态切换，需要即时响应 |
| 客户端视觉反馈 | 每帧 | 本地玩家的注视状态，用于屏幕效果 |
| 距离剔除 | 每帧 | 极低成本（sqrMagnitude 比较） |
| 视野锥判定 | 每帧 | 低成本（Dot 积比较） |
| 射线检测 | 仅通过前两层的对 | 较高成本，但数量极少 |

**性能预算**：
- 最大配置：4 玩家 × 2 注视者 = 8 个注视对
- 距离剔除后：通常 2-4 个对进入视野锥判定
- 视野锥剔除后：通常 1-2 个对需要射线检测
- 每帧最多 2 次 `Physics.Raycast`，开销可忽略

**优化策略**：
- 使用 `sqrMagnitude` 代替 `Vector3.Distance`（避免开方）
- 预计算 `cos(halfFOV)` 而非每帧计算 `Mathf.Cos`
- 注视者被完全冻结超过 5 秒后，降低检测频率到每 5 帧一次（节省射线检测）
- 如果注视者数量增加到 4+，考虑使用 `Physics.RaycastNonAlloc` 批量检测
- 注视判定结果缓存一帧，下一帧复用（减少射线检测次数）

## 公式

### 1. 视野锥判定（Dot 积）

```
dot = normalize(P_watcher - P_camera) · F_camera
isWithinFOV = dot ≥ cos(θ_half)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| P_watcher | Vector3 | 世界空间 | 注视者位置 |
| P_camera | Vector3 | 世界空间 | 玩家相机位置 |
| F_camera | Vector3 | 单位向量 | 玩家相机前方朝向 |
| dot | float | -1 to 1 | 方向向量与相机前方的点积 |
| θ_half | float | 20°–30° | 视野锥半角（站立 30°，蹲伏 20°） |
| cos(θ_half) | float | 0.940–0.866 | 预计算的余弦阈值 |
| isWithinFOV | bool | true/false | 注视者是否在视野锥内 |

**输出范围**：布尔值。dot 值越接近 1，注视者越接近视野中心；dot = 1 表示注视者在相机正前方。

**设计理由**：使用点积而非 `Vector3.Angle` 可避免每帧调用 `acos`，性能更优。阈值 `cos(θ_half)` 可预计算存入配置。

**Worked Example**：
- 玩家站立，相机朝向 (0, 0, 1)，注视者在玩家正前方偏右 25°
- normalize(P_watcher - P_camera) ≈ (0.42, 0, 0.91)
- dot = (0.42 × 0) + (0 × 0) + (0.91 × 1) = 0.91
- cos(30°) = 0.866
- 0.91 ≥ 0.866 → isWithinFOV = true（在视野锥内）
- 如果注视者偏右 35°，dot ≈ 0.82 < 0.866 → isWithinFOV = false（在视野锥外）

### 2. 距离剔除

```
isWithinRange = ‖P_watcher - P_camera‖² ≤ D_max²
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| P_watcher | Vector3 | 世界空间 | 注视者位置 |
| P_camera | Vector3 | 世界空间 | 玩家相机位置 |
| D_max | float | 10–100 | 最大注视距离 (米)，默认 30 |
| isWithinRange | bool | true/false | 注视者是否在有效距离内 |

**输出范围**：布尔值。使用平方距离比较（`sqrMagnitude`）避免开方运算。

**Worked Example**：
- P_camera = (5, 1.6, 10)，P_watcher = (25, 0, 30)
- delta = (20, -1.6, 20)，sqrDist = 400 + 2.56 + 400 = 802.56
- D_max = 30，D_max² = 900
- 802.56 ≤ 900 → isWithinRange = true
- 如果注视者在 (35, 0, 40)，sqrDist = 900 + 2.56 + 900 = 1802.56 > 900 → false

### 3. 射线遮挡检测

```
isUnobstructed = ¬Physics.Raycast(P_camera, normalize(P_center - P_camera), ‖P_center - P_camera‖, LayerMask)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| P_camera | Vector3 | 世界空间 | 射线起点（玩家眼睛位置） |
| P_center | Vector3 | 世界空间 | 射线终点（注视者碰撞体中心，底部偏移 watcherCenterOffset） |
| LayerMask | bitmask | 环境层 | 遮挡物层（墙壁、柱子、门等） |
| isUnobstructed | bool | true/false | 视线是否畅通 |

**输出范围**：布尔值。`Physics.Raycast` 返回 true 表示有遮挡物，取反后为"视线畅通"。

**Worked Example**：
- P_camera = (5, 1.6, 10)，P_center = (8, 1.0, 15)（注视者 2m 高，中心偏移 1.0m）
- direction = normalize((3, -0.6, 5)) ≈ (0.51, -0.10, 0.85)
- distance = ‖(3, -0.6, 5)‖ ≈ 5.87m
- 射线从 (5, 1.6, 10) 沿 (0.51, -0.10, 0.85) 方向发射 5.87m
- 如果中间有柱子遮挡 → isUnobstructed = false
- 如果无遮挡 → isUnobstructed = true

### 4. 注视者聚合判定（多人冻结）

```
isFrozen = OR(IsPlayerWatching(p₁, w), IsPlayerWatching(p₂, w), ..., IsPlayerWatching(pₙ, w))
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| p₁...pₙ | PlayerController | 活跃玩家列表 | 所有非崩溃状态的玩家 |
| w | WatcherEntity | — | 目标注视者 |
| IsPlayerWatching(p, w) | bool | true/false | 单个玩家是否注视该注视者 |
| isFrozen | bool | true/false | 注视者是否应处于冻结状态 |

**输出范围**：布尔值。任意玩家注视即为 true（OR 逻辑）。当所有玩家都不注视时为 false。

**Worked Example**：
- 4 名玩家，注视者 A
- Player 1：注视（FOV + 射线通过）→ true
- Player 2：不注视（背对）→ false
- Player 3：不注视（太远）→ false
- Player 4：崩溃状态 → 跳过
- isFrozen = OR(true, false, false) = true → 注视者 A 冻结

### 5. Frozen 宽限期

```
T_remaining = max(0, gracePeriod - T_sinceLastWatched)
transitionToHunting = (T_remaining == 0) ∧ (¬isFrozen)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| gracePeriod | float | 0.05–0.5 | 宽限时间 (秒)，默认 0.15 |
| T_sinceLastWatched | float | 0–∞ | 距离最后一次有玩家注视的时间 (秒) |
| T_remaining | float | 0–gracePeriod | 宽限剩余时间 |
| transitionToHunting | bool | true/false | 是否切换到 Hunting 状态 |

**输出范围**：当宽限期耗尽且无玩家注视时，transitionToHunting = true。

**设计意图**：防止玩家正常转头扫视时注视者频繁抖动。0.15 秒足够短，不会被玩家感知为"延迟"，但足以过滤掉快速扫视的中间状态。

**Worked Example**：
- gracePeriod = 0.15s
- 玩家注视注视者 → Frozen 状态
- 玩家转头移开视线 → T_sinceLastWatched 开始计时
- 0.05 秒后：T_remaining = 0.15 - 0.05 = 0.10 > 0 → 保持 Frozen
- 0.10 秒后：T_remaining = 0.15 - 0.10 = 0.05 > 0 → 保持 Frozen
- 0.15 秒后：T_remaining = 0 → transitionToHunting = true → 切换到 Hunting
- 如果 0.10 秒时另一个玩家开始注视 → T_sinceLastWatched 重置为 0

### 6. 蹲伏 FOV 缩减

```
FOV_effective = FOV_base × CrouchFOVMultiplier
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| FOV_effective | float | 20°–90° | 蹲伏时的有效 FOV (度) |
| FOV_base | float | 40°–90° | 基础 FOV (度)，默认 60° |
| CrouchFOVMultiplier | float | 0.4–1.0 | 蹲伏 FOV 倍率，默认 0.67 |

**输出范围**：FOV_effective 在 [20°, 90°] 之间。

**设计理由**：蹲伏时视野变窄，玩家更难同时注视注视者和其他威胁。与实体系统 #4 中的蹲伏 FOV 设计一致。

**Worked Example**：
- FOV_base = 60°，CrouchFOVMultiplier = 0.67
- FOV_effective = 60° × 0.67 = 40.2°
- halfFOV 从 30° 变为 20.1°
- cos(20.1°) ≈ 0.940（vs 站立 cos(30°) ≈ 0.866）
- 视野锥更窄，玩家需要更精确地对准注视者

## 边界情况

| # | 场景 | 触发条件 | 处理策略 |
|---|------|---------|---------|
| 1 | **所有玩家同时注视注视者** | 4 名玩家都在看同一个注视者 | 注视者保持 Frozen。如果持续 Frozen 超过 frozenTimeout（默认 60 秒），注视者强制消散并在新位置重新生成。与实体系统 #4 的 frozenTimeout 机制一致 |
| 2 | **所有玩家都不在注视（但注视者在视野内）** | 玩家转身背对注视者 | 注视者等待 gracePeriod（0.15 秒）后切换到 Hunting。如果注视者距离玩家很近（< 5m），切换后立即开始移动，可能很快追上玩家 |
| 3 | **注视者在玩家视野边缘** | dot 值接近 cos(halfFOV) 阈值 | 由于浮点精度和帧间微小移动，注视者可能在视野边缘反复进出。解决方案：不使用滞后（hysteresis），而是依赖 Frozen 宽限期（0.15s）平滑抖动。如果注视者在边缘反复，宽限期会防止状态频繁切换 |
| 4 | **射线被薄墙/栅栏部分遮挡** | 注视者身体大部分可见但中心被遮挡 | 当前实现：射线指向注视者中心，如果中心被遮挡则判定为不注视。这意味着薄墙/栅栏可能挡住判定。可接受——玩家需要看到注视者的"主体"才算注视。如果需要更宽松的判定，可使用多射线（中心 + 4 角），但 MVP 不实现 |
| 5 | **网络延迟导致相机同步延迟** | Host 收到的相机朝向有 0-100ms 延迟 | 注视判定使用同步的相机数据（10 次/秒）。100ms 延迟意味着玩家转头后，Host 最多 100ms 后才检测到注视。在这段时间内，注视者可能多移动一小段距离。设计上可接受——这是"反应时间"的自然模拟。客户端本地判定用于即时反馈 |
| 6 | **玩家死亡/断线时正在注视** | 注视中的玩家突然不可用 | 注视者在下一帧重新计算注视状态。如果只剩一个玩家且该玩家死亡，注视者立即切换到 Hunting。无特殊处理——自然的状态重计算 |
| 7 | **多个注视者，玩家只能看一个** | 2 个注视者在不同方向 | 玩家只能同时注视一个方向。未被注视的注视者正常移动。这是核心多人博弈——队友之间需要分配注意力 |
| 8 | **玩家在注视时进入崩溃状态** | 理智降为 0，进入崩溃 | 崩溃玩家不参与注视判定（与实体系统 #4 一致）。如果该玩家是唯一注视注视者的人，注视者在 gracePeriod 后切换到 Hunting。崩溃玩家无法"看住"注视者 |
| 9 | **注视者在楼梯/斜坡上** | 注视者与玩家不在同一水平面 | 射线检测使用 3D 空间，楼梯/斜坡不影响判定。视野锥也是 3D 的（Dot 积包含 Y 分量）。玩家需要上下看才能注视不同高度的注视者 |
| 10 | **玩家从门缝/缝隙看到注视者** | 极窄的视线通道 | 如果缝隙足够窄，射线可能被门框遮挡。如果缝隙足够宽能让射线通过，注视成立。这是物理正确的——你需要真正"看到"它才算注视 |
| 11 | **注视者在玻璃/透明物体后面** | 玩家能看到注视者但射线被玻璃阻挡 | 玻璃是否在 obstructionLayerMask 中取决于关卡设计。如果玻璃在遮挡层中，即使视觉上可见也不算注视。建议：可穿透的玻璃不放在遮挡层中，不透明的门/墙才在遮挡层中 |
| 12 | **Host 迁移时注视判定中断** | Host 断线，新 Host 接管 | 新 Host 接管后重新开始注视判定。在接管瞬间（< 1 秒），注视者状态可能短暂不一致。实体系统 #4 已处理此情况（回到 Dormant 重新激活） |

## 依赖关系

### 上游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 实体系统 #4 | 注视者实体的位置、碰撞体、状态 | `EntityBase.Position`, `EntityBase.EntityId`, `EntityBase.CurrentState`, `WatcherEntity.Collider` |
| 玩家控制器 #9 | 玩家相机位置和朝向、蹲伏状态 | `PlayerController.CameraTransform`, `PlayerController.IsCrouching`, `PlayerController.SanityState` |
| 多人网络 #17 | Host/Client 判定、相机数据同步 | `PhotonNetwork.IsMasterClient`, 相机数据通过 `IPunObservable` 同步 |

### 下游依赖（本系统被依赖）

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 实体系统 #4 | 注视判定结果，驱动 Frozen/Hunting 状态切换 | `IGazeDetection.IsBeingWatched()`, `IGazeDetection.GetWatchingPlayers()` |
| 恐怖导演 #21 | 注视紧张状态，调整恐怖曲线 | `GazeEvents.PlayerGazing`, `GazeEvents.PlayerUnwatched` |

### 接口契约

```csharp
/// <summary>
/// 注视者视线检测系统对外暴露的接口。
/// 由 WatcherGazeDetector 实现，注入到依赖系统中。
/// </summary>
public interface IGazeDetection
{
    /// <summary>
    /// 查询指定注视者是否被任意玩家注视。
    /// </summary>
    /// <param name="entityId">注视者实体 ID</param>
    /// <returns>true = 至少一个玩家正在注视</returns>
    bool IsBeingWatched(int entityId);

    /// <summary>
    /// 查询指定注视者被哪些玩家注视。
    /// </summary>
    /// <param name="entityId">注视者实体 ID</param>
    /// <returns>正在注视的玩家 ID 列表</returns>
    List<int> GetWatchingPlayers(int entityId);

    /// <summary>
    /// 查询指定玩家是否正在注视指定注视者。
    /// </summary>
    /// <param name="playerId">玩家 ID</param>
    /// <param name="entityId">注视者实体 ID</param>
    /// <returns>true = 该玩家正在注视该注视者</returns>
    bool IsPlayerWatchingEntity(int playerId, int entityId);
}
```

### 事件系统

```csharp
public static class GazeEvents
{
    // 玩家开始注视注视者
    public const string PlayerGazing = "gaze.player_gazing";

    // 玩家停止注视注视者
    public const string PlayerUnwatched = "gaze.player_unwatched";

    // 注视者被冻结（首次有玩家注视）
    public const string WatcherFrozen = "gaze.watcher_frozen";

    // 注视者解冻（所有玩家停止注视 + 宽限期结束）
    public const string WatcherUnfrozen = "gaze.watcher_unfrozen";
}
```

**事件数据**：

```csharp
public struct GazeEventData
{
    public int playerId;          // 相关玩家 ID
    public int entityId;          // 相关注视者实体 ID
    public Vector3 playerPos;     // 玩家位置
    public Vector3 entityPos;     // 注视者位置
    public float distance;        // 玩家与注视者的距离
    public bool isCrouching;      // 玩家是否蹲伏
}
```

### 注视检测配置（ScriptableObject）

```csharp
[CreateAssetMenu(fileName = "GazeConfig", menuName = "LastMetro/Gaze Config")]
public class GazeConfig : ScriptableObject
{
    [Header("视野锥")]
    [Range(30f, 120f)]
    public float gazeFOVStanding = 60f;     // 站立 FOV (度)
    [Range(20f, 90f)]
    public float gazeFOVCrouching = 40f;    // 蹲伏 FOV (度)

    [Header("距离")]
    [Range(10f, 100f)]
    public float gazeMaxDistance = 30f;      // 最大注视距离 (米)

    [Header("遮挡")]
    public LayerMask obstructionMask;        // 遮挡物层

    [Header("宽限期")]
    [Range(0.05f, 0.5f)]
    public float gazeGracePeriod = 0.15f;    // Frozen 宽限期 (秒)

    [Header("其他")]
    [Range(0.5f, 2.0f)]
    public float watcherCenterOffset = 1.0f; // 注视者碰撞体中心偏移 (米)
}
```

## 调节旋钮

| 旋钮 | 类型 | 默认值 | 范围 | 影响 |
|------|------|--------|------|------|
| `gazeFOVStanding` | float | 60° | 30–120 | 站立时的视野锥角度。太大→太容易注视，玩家无压力；太小→太难注视，玩家挫败感强 |
| `gazeFOVCrouching` | float | 40° | 20–90 | 蹲伏时的视野锥角度。太大→蹲伏无代价；太小→蹲伏后几乎无法注视 |
| `gazeMaxDistance` | float | 30 m | 10–100 | 最大注视距离。太远→玩家在安全距离就能锁住注视者；太近→注视者靠近才被发现，过于突然 |
| `gazeGracePeriod` | float | 0.15 s | 0.05–0.5 | Frozen 宽限期。太短→玩家正常转头时注视者抖动；太长→玩家移开视线后注视者"卡住"太久 |
| `watcherCenterOffset` | float | 1.0 m | 0.5–2.0 | 射线目标点的垂直偏移（注视者底部算起）。太低→射线被地面遮挡；太高→射线飞过注视者头顶 |
| `obstructionMask` | LayerMask | 环境层 | — | 射线遮挡层。包含哪些物体能阻断注视。漏掉遮挡物→穿墙注视；多加遮挡物→正常视线被阻断 |
| `frozenTimeout` | float | 60 s | 30–180 | 持续冻结超时时间（来自实体系统 #4）。太短→注视者频繁消散重生成；太长→玩家可能永久卡住注视者 |
| `gazeFeedbackIntensity` | float | 1.0 | 0–2.0 | 被注视时的视觉反馈强度（屏幕边缘效果）。太低→玩家不确定是否在注视；太高→干扰视野 |

**旋钮间的联动关系**：
- `gazeFOVStanding` 与 `gazeFOVCrouching` 的比值决定了蹲伏的代价。如果两者差距太小，蹲伏时注视注视者没有难度变化
- `gazeMaxDistance` 与站点走廊长度相关。如果走廊平均长 20m，maxDistance 设 30m 意味着玩家在走廊入口就能锁住远处的注视者
- `gazeGracePeriod` 与网络同步频率相关。同步频率 10 次/秒（100ms 间隔），gracePeriod 应 ≥ 100ms 才能覆盖同步延迟

## 视觉/音频

### 视觉效果

| 效果 | 触发条件 | 实现方式 | 说明 |
|------|---------|---------|------|
| 注视者冻结反馈 | 注视者进入 Frozen 状态 | 注视者身体微微发光/脉动（暗色） | 暗示"它被你的目光束缚住了"，与实体系统 #4 一致 |
| 屏幕边缘暗影 | 本地玩家正在注视注视者 | URP Vignette 效果，边缘微弱变暗 | 暗示"你正在被注视"——注视是双向的 |
| 视线指示（调试） | 开发模式 | 从相机到注视者的半透明射线 | 仅开发模式可见，用于调试判定范围 |
| 注视者头部微转 | 注视者在 Hunting 状态，朝向目标 | 注视者头部 IK 转向最近的非崩溃玩家 | 在 Frozen 状态下头部锁定朝向最后一个注视它的玩家方向 |

**屏幕边缘暗影设计**：
- 当本地玩家正在注视注视者时，屏幕边缘出现微弱暗影（Vignette 强度 0.1-0.3）
- 暗影强度随注视者距离线性增长——注视者越近，暗影越明显
- 设计意图：制造"注视是有代价的"的感觉，鼓励玩家适时移开视线
- 暗影不应遮挡视野中心，仅影响边缘

```
VignetteIntensity = VignetteBase × (1 - distance / gazeMaxDistance) × feedbackIntensity
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| VignetteIntensity | float | 0–0.5 | Vignette 效果强度 |
| VignetteBase | float | 0.1–0.3 | 基础 Vignette 强度，默认 0.2 |
| distance | float | 0–gazeMaxDistance | 玩家与注视者的距离 |
| gazeMaxDistance | float | 10–100 | 最大注视距离 |
| feedbackIntensity | float | 0–2.0 | 反馈强度旋钮 |

**Worked Example**：
- VignetteBase = 0.2，distance = 10m，gazeMaxDistance = 30m，feedbackIntensity = 1.0
- VignetteIntensity = 0.2 × (1 - 10/30) × 1.0 = 0.2 × 0.67 = 0.134
- 屏幕边缘出现微弱暗影

### 音频效果

| 事件 | FMOD 事件 | 触发条件 | 传播距离 | 说明 |
|------|----------|---------|---------|------|
| 注视建立 | `Gaze/Watch_Start` | 本地玩家首次注视注视者 | — | 仅本地播放，低频心跳声开始 |
| 注视持续 | `Gaze/Watch_Loop` | 本地玩家持续注视注视者 | — | 仅本地播放，持续的低频嗡鸣，随距离变化音调 |
| 注视解除 | `Gaze/Watch_End` | 本地玩家停止注视注视者 | — | 仅本地播放，嗡鸣停止 + 短暂耳鸣 |
| 冻结音效 | `Entity/Watcher/Freeze` | 注视者进入 Frozen 状态 | 10m | 来自实体系统 #4，金属声停止 |
| 解冻音效 | `Entity/Watcher/Unfreeze` | 注视者离开 Frozen 状态 | 10m | 来自实体系统 #4，嗡鸣恢复 |

**音频设计原则**：
- 注视相关的音效仅本地播放（只有正在注视的玩家能听到），不影响其他玩家
- 注视持续音效使用 FMOD 参数控制音调——注视者越近，音调越低沉
- 不使用 3D 空间音频（这些是"头部内的声音"，不是环境声音）

## UI 需求

**注视者视线检测系统不应有任何 HUD 元素。**

| UI 元素 | 状态 | 理由 |
|---------|------|------|
| 注视状态指示器 | 不做 | "被注视"应由玩家自己感知，而非 UI 告知 |
| 注视者位置标记 | 不做 | 恐怖感来自"你不知道它在哪" |
| 注视计时器 | 不做 | 玩家不应知道注视者何时解冻 |
| 视野锥可视化 | 不做 | 破坏沉浸感，玩家应通过操作感知视野范围 |

**设计决策**：注视状态通过视觉/音频反馈传递——屏幕边缘暗影（视觉）+ 低频心跳/嗡鸣（音频）。无任何 HUD 元素。与实体系统 #4 的"实体不应有任何 UI 元素"原则一致。

## 验收标准

| # | 标准 | 验证方法 |
|---|------|---------|
| AC-1 | 玩家相机正对注视者（在 FOV 内、无遮挡、距离内）时，注视者进入 Frozen 状态 | 手动测试：玩家面对注视者，验证注视者停止移动 |
| AC-2 | 玩家移开视线后，注视者在 gracePeriod（0.15s）后恢复移动 | 手动测试：玩家转头 90°，等待 0.2 秒，验证注视者恢复移动 |
| AC-3 | 注视者在墙壁/柱子后面时，玩家无法通过注视冻结它 | 手动测试：玩家面对墙壁（墙后有注视者），验证注视者继续移动 |
| AC-4 | 蹲伏时视野锥缩小（40° vs 60°），需要更精确对准 | 手动测试：蹲伏状态，注视者在视野边缘（站立时可注视），验证蹲伏时可能无法注视 |
| AC-5 | 多人游戏中，任意一个玩家注视注视者即冻结 | 多人测试：Player 1 注视注视者，Player 2 背对，验证注视者 Frozen |
| AC-6 | 所有玩家停止注视后，注视者在 gracePeriod 后切换到 Hunting | 多人测试：所有玩家同时转头，验证 0.15 秒后注视者恢复移动 |
| AC-7 | 在 4 玩家 × 2 注视者场景下，注视检测总耗时 < 0.5ms（Profiler 测量） | 性能测试：2 注视者 + 4 玩家场景，使用 Profiler 验证注视检测模块耗时 < 0.5ms |
| AC-8 | 客户端本地注视判定用于即时视觉反馈（屏幕边缘暗影） | 手动测试：玩家注视注视者，验证屏幕边缘出现暗影效果 |



## 开放问题

| # | 问题 | 选项 | 当前倾向 |
|---|------|------|---------|
| Q1 | 注视判定是否应该使用多射线（中心 + 4 角）而非单射线？ | A) 单射线，简单高效；B) 多射线（5 条），更宽容的遮挡判定 | A — 单射线在大多数场景足够。注视者是大型人形实体，中心射线被完全遮挡的场景较少。如果测试中发现太多"明明看到了但没冻住"的情况，再考虑升级到多射线 |
| Q2 | 是否需要"注视建立"的短暂延迟（如 0.1 秒）？ | A) 即时响应；B) 有建立延迟 | A — 即时响应更符合"你一看它它就停"的直觉。延迟会让玩家感觉"我明明在看它怎么还在动"。gracePeriod 已经处理了反向（解除）的抖动问题 |
| Q3 | 注视者在 Frozen 超时消散后，新生成的注视者是否应该避免出现在原注视者附近？ | A) 是，避免重复区域；B) 否，随机生成 | A — 与实体系统 #4 的生成点选择逻辑一致，排除距离原位置 < 15m 的生成点 |
| Q4 | 是否应该在注视者附近显示"它在看你"的环境暗示（而非 UI）？ | A) 有环境暗示（如灯闪烁、温度下降效果）；B) 无暗示，纯靠观察 | A — 微弱的环境暗示增强恐怖感，但不应太明显。建议 Phase 3 实现，MVP 仅靠注视者本身的视觉和音效 |
| Q5 | 注视判定的 camera 数据同步频率是否需要从 10 次/秒提升到 20 次/秒？ | A) 保持 10 次/秒；B) 提升到 20 次/秒 | A — 10 次/秒的延迟（100ms）在游戏中几乎不可感知。提升到 20 次/秒会增加网络带宽（翻倍），收益不明显。如果测试中发现明显延迟感再调整 |
| Q6 | 注视者是否应该对"被多人同时注视"有不同反应（如更强烈的冻结效果）？ | A) 无区别，OR 逻辑；B) 多人注视时有特殊效果（如更快消散） | A — MVP 保持简单。Phase 3 可考虑"多人注视加速 frozenTimeout"的机制 |

---

### 脚注
- 咨询了 technical-director：`Physics.Raycast` 单射线在 4×2 检测对的场景下开销 < 0.1ms，不需要 `RaycastCommand` 批量优化。如果注视者数量增加到 4+，再考虑使用 Job System + RaycastCommand。
- 咨询了 gameplay-programmer：注视判定结果建议缓存一帧（`Dictionary<int, bool>`），避免同一帧内被多个系统重复查询时重复计算。缓存在每帧开始时更新。
- 与实体系统 #4 对齐：`IGazeDetection` 接口已在实体系统文档中定义，本系统实现该接口。Frozen/Hunting 状态转换逻辑由实体系统消费，本系统仅提供判定结果。
