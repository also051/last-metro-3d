# 实体系统 (Entity System) — 系统 #4

> **状态**: 已设计
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 悬疑探索（异常威胁）、都市怪谈（地铁怪物）
> **层**: Layer 2 — Feature（上游：站点生成 #13、异常切换 #2、多人网络 #17）

## 概述

**实体系统**是末班地铁的威胁引擎。它管理地铁站中出现的三种异常生物——注视者（Watcher）、模仿者（Mimic）、追猎者（Hunter）——的行为逻辑、状态同步和生命周期。实体是玩家在异常站点中面对的直接危险，是恐怖体验的物理化身。

**玩家感知**：玩家不会看到血条、等级或伤害数字。他们只会感觉到——"那个东西刚才不在那里。""它动了吗？""它在看着我。"实体系统的恐怖感来自**AI 行为的不可预测性**：你不知道它什么时候会动，不知道它在追谁，不知道它是否已经发现了你。系统的目标是让玩家对每一个阴影产生**恐惧**——你不敢转角，不敢回头，不敢不看它。

**设计哲学**：实体是**环境的一部分**而非"怪物战斗"。玩家与实体的互动不是战斗，而是**逃避和观察**。注视者教玩家"不要看它"，模仿者教玩家"不要信任任何人"，追猎者教玩家"不要发出声音"。每种实体都是一种规则——与规则怪谈系统的设计理念一致。MVP 阶段仅实现注视者，它是教学关的核心威胁，也是最能体现"被注视"这一核心恐惧的实体。

**玩家幻想**：你是一个普通的地铁乘客，被困在不应该存在的站点里。黑暗中有什么东西在移动。你用手电筒照过去——它停了。你移开视线——它又动了。你必须看着它才能活，但你不能一直看着它，因为你身后还有别的东西。

## 玩家体验

**情感锚点**：转角遇到注视者的那一刻。你正在探索一个空旷的站台，手电筒照向前方。转角时，光束扫过一个不应该存在的人形轮廓——它站在走廊尽头，面朝你，一动不动。你本能地停下脚步，盯着它。它没有动。你试着往旁边挪了一步——它的头似乎微微转向了你。你不敢再动。队友在对讲机里问"怎么了？"你不回答，因为你不敢把视线从它身上移开。这就是实体系统的核心体验：**凝视即生存**。

**遭遇节奏**：
- **预兆期**：异常切换后，玩家开始探索。远处传来不明声响，走廊尽头有模糊的轮廓。玩家不确定那是实体还是环境装饰——恐惧来自未知
- **发现期**：玩家确认实体的存在。注视者首次出现在视野中，玩家本能地盯着它。"它不动了？"——玩家开始理解规则
- **对峙期**：玩家与注视者处于僵持状态。玩家需要前进但不敢移开视线。队友分散后，每个人面对不同的注视者——社交紧张升级
- **逃离期**：玩家找到方法绕过注视者（蹲伏、背对后退、利用队友掩护）。或者——犯错，注视者开始移动，恐慌逃跑
- **后果期**：成功逃离后的短暂安全感，但你知道它还在那里

**情绪弧线**：
```
安全 → 不安 → 发现 → 僵持 → 紧张决策 → 逃离/死亡
              ↑                    ↑
        "它是什么？"          "我该不该看它？"
```

**涌现玩法**：
- 多个注视者迫使玩家分散注意力——"你看着这个，我看着那个"
- 队友之间的信息不对称——"你那边有几个？""我不知道，我不敢转头"
- 注视者与规则怪谈联动——某些规则可能要求你不看某个方向，但那里有注视者
- 蹲伏状态降低被注视者发现的概率——但蹲伏时视野受限，你看不到其他威胁

## 详细设计

### 1. 核心规则

**设计目标**：构建一个 Host 权威的实体 AI 系统，管理三种异常生物的行为逻辑。MVP 阶段仅实现注视者（Watcher），系统架构预留模仿者（Mimic）和追猎者（Hunter）的扩展接口。

**核心原则**：

| 原则 | 说明 |
|------|------|
| **Host 权威 AI** | 所有实体 AI 逻辑仅在 Host 运行，Client 只接收同步数据 |
| **事件驱动激活** | 实体在异常切换完成后激活，正常状态下不出现 |
| **NavMesh 寻路** | 所有实体移动使用 Unity NavMesh，避免自定义寻路 bug |
| **不攻击崩溃玩家** | 实体不攻击处于崩溃（Sanity Breakdown）状态的玩家 |
| **数据驱动配置** | 实体参数全部来自 ScriptableObject，不同站点可配置不同实体组合 |
| **组合优先** | 实体行为通过组合组件实现，而非继承层级 |

### 2. 实体类型总览

| 实体 | 英文 | 核心机制 | 实现阶段 | 威胁等级 |
|------|------|---------|---------|---------|
| 注视者 | Watcher | 玩家看它时静止，不看时移动靠近 | MVP | 中 |
| 模仿者 | Mimic | 伪装成队友外观，混入队伍 | Phase 3 | 高（心理） |
| 追猎者 | Hunter | 被噪音吸引，主动追踪玩家 | Phase 3 | 极高 |

**MVP 范围**：仅实现注视者。模仿者和追猎者在本文档中仅做概述，详细设计留待 Phase 3 补充。

**模仿者/追猎者最低参数**：
- 模仿者识破条件：连续注视 > 3 秒 或 使用特定物品
- 追猎者噪音阈值：NoiseLevel > 0.7

### 3. 注视者（Watcher）— 详细设计

#### 3.1 核心机制

注视者是一种人形异常实体，具有以下核心行为规则：

| 规则 | 说明 |
|------|------|
| **被注视时静止** | 当任意玩家的相机朝向注视者时，注视者停止一切行动 |
| **不被注视时移动** | 当没有任何玩家注视它时，注视者向最近的玩家移动 |
| **不攻击崩溃玩家** | 处于崩溃状态（Sanity Breakdown）的玩家被注视者忽略 |
| **异常状态激活** | 注视者仅在站点进入异常状态后出现 |

**"注视"的定义**：玩家相机前方的一个锥形区域（FOV）与注视者碰撞体有交集，且两者之间无遮挡物（射线检测）。具体判定由注视者视线检测系统 #5 执行，本系统只消费其结果。

#### 3.2 生命周期

```
                  ┌──────────────┐
                  │   Dormant    │  ← 未激活（站点未加载或正常状态）
                  └──────┬───────┘
                         │ OnAnomalySwitchComplete
                         ▼
                  ┌──────────────┐
                  │   Spawning   │  ← 生成中（寻找生成点、实例化）
                  └──────┬───────┘
                         │ OnSpawnComplete
                         ▼
                  ┌──────────────┐
           ┌─────│    Idle      │  ← 待机（刚生成，短暂静止观察）
           │     └──────┬───────┘
           │            │ IdleDuration 过期
           │            ▼
           │     ┌──────────────┐
           │     │   Hunting    │  ← 猎杀（主动追踪玩家）
           │     └──────┬───────┘
           │            │ 被任意玩家注视
           │            ▼
           │     ┌──────────────┐
           │     │   Frozen     │  ← 冻结（被注视，静止不动）
           │     └──────┬───────┘
           │            │ 无人注视
           │            │
           └────────────┘  （回到 Hunting）

           任意状态 ──攻击──→ ┌──────────────┐
                              │   Attacking  │  ← 攻击（接触玩家）
                              └──────┬───────┘
                                     │ 攻击完成
                                     ▼
                              ┌──────────────┐
                              │   Despawn    │  ← 消散（攻击后消失）
                              └──────────────┘
```

**状态枚举**：

```csharp
public enum EntityState
{
    Dormant,    // 未激活 — 站点正常或未加载
    Spawning,   // 生成中 — 寻找生成点、播放生成动画
    Idle,       // 待机 — 刚生成的短暂静止期
    Hunting,    // 猎杀 — 主动追踪目标玩家
    Frozen,     // 冻结 — 被玩家注视，静止不动
    Attacking,  // 攻击 — 接触玩家，播放攻击动画
    Despawn     // 消散 — 攻击后或超时后消失
}
```

#### 3.3 生成机制

**触发条件**：站点进入异常状态（`AnomalyEvents.SwitchComplete`）后，由实体管理器决定是否生成注视者。

**生成点选择**：
1. 从站点的 `EntitySpawnPoint` 列表中筛选可用生成点
2. 排除距离所有玩家 < 10 米的生成点（不在玩家视野内生成）
3. 排除玩家当前可见区域内的生成点
4. 从剩余生成点中随机选择一个

**生成点配置**（来自站点数据）：

```csharp
[Serializable]
public class EntitySpawnPoint
{
    public Transform point;              // 生成位置
    public EntityType[] allowedTypes;    // 允许在此生成的实体类型
    public float minPlayerDistance;      // 最小玩家距离（默认 10m）
    public bool requiresLineOfSight;     // 是否需要视线检测（默认 false）
}
```

**生成延迟**：异常切换后不立即生成注视者，有一个随机延迟：

```
T_spawnDelay = Random.Range(spawnDelayMin, spawnDelayMax)
```

默认范围 5-15 秒。设计理由：让玩家有时间适应异常状态，注视者的突然出现制造"适应期之后的第二波恐惧"。

#### 3.4 目标选择

注视者在 Hunting 状态下选择追击目标：

**目标选择策略**：选择距离最近的、非崩溃状态的玩家。

```csharp
PlayerController SelectTarget(List<PlayerController> players)
{
    PlayerController closest = null;
    float closestDist = float.MaxValue;

    foreach (var player in players)
    {
        // 跳过崩溃状态玩家
        if (player.SanityState == SanityState.Breakdown)
            continue;

        float dist = Vector3.Distance(transform.position, player.transform.position);
        if (dist < closestDist)
        {
            closestDist = dist;
            closest = player;
        }
    }
    return closest; // 可能为 null（所有玩家都在崩溃状态）
}
```

**目标切换规则**：
- 目标每 2 秒重新评估（不每帧切换，防止抖动）
- 如果当前目标进入崩溃状态，立即切换目标
- 如果所有玩家都在崩溃状态，注视者进入 Idle 状态（原地待机）

#### 3.5 移动行为

注视者使用 Unity NavMeshAgent 进行寻路移动。

**移动速度**：

```
V_watcher = baseSpeed × anomalyIntensityMultiplier
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| V_watcher | float | 0–4.0 | 注视者实际移动速度 (m/s) |
| baseSpeed | float | 2.0–3.5 | 基础移动速度 (m/s)，默认 2.5 |
| anomalyIntensityMultiplier | float | 1.0–1.5 | 异常强度倍率，随异常强度线性增长 |

**速度设计理由**：
- 注视者基础速度 2.5 m/s，低于玩家行走速度 3.5 m/s
- 玩家行走可以甩开注视者，但不能松懈（注视者不会停止追踪）
- 玩家冲刺（5.5 m/s）可以轻松逃脱，但冲刺产生高噪音（可能吸引追猎者，Phase 3）
- 异常强度满时（1.5 倍）速度为 3.75 m/s，略快于行走——此时玩家必须冲刺

**移动规则**：
- Frozen 状态下 NavMeshAgent 速度设为 0，但不清除目标（解冻后继续追踪）
- 注视者不跳跃、不蹲伏、不使用电梯/扶梯
- 注视者碰撞体不与玩家碰撞体物理交互（使用 NavMesh Obstacle avoidance）

#### 3.6 攻击机制

**攻击条件**：注视者与玩家距离 < attackRange（默认 1.5 米），且注视者处于 Hunting 状态。

**攻击流程**：
1. 检测到玩家进入攻击范围
2. 注视者进入 Attacking 状态
3. 播放攻击动画（0.5 秒）
4. 动画完成后，目标玩家立即死亡（Instant Kill）
5. 注视者进入 Despawn 状态，播放消散动画（1.0 秒）
6. 消散完成后，实体从场景中移除

**为什么是即死？**
- 注视者的威胁来自"被凝视的恐惧"，而非"战斗"
- 玩家有充足的预防手段（注视、蹲伏、绕路）
- 即死惩罚强化"不能犯错"的紧张感
- 与 Lethal Company 等参考游戏的设计一致

**攻击判定公式**：

```
isAttacking = (distanceToTarget ≤ attackRange) && (currentState == Hunting) && (!target.IsBreakdown)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| distanceToTarget | float | 0–∞ | 注视者与目标玩家的欧氏距离 (米) |
| attackRange | float | 0.5–3.0 | 攻击触发距离 (米)，默认 1.5 |
| currentState | EntityState | 枚举 | 当前实体状态 |
| target.IsBreakdown | bool | true/false | 目标是否处于崩溃状态 |

> **注**：攻击判定基于欧氏距离，但注视者必须在 NavMesh 可达路径上才能触发攻击（防止穿墙攻击）。额外检查：`NavMeshAgent.pathStatus != PathStatus.PathInvalid`

**攻击后的处理**：
- 被攻击的玩家进入死亡状态（由玩家状态系统处理）
- 注视者消散后，实体管理器在 spawnCooldown（默认 30-60 秒）后尝试生成新的注视者
- 同一站点同时最多存在 maxWatcherCount（默认 2）个注视者

#### 3.7 注视判定接口

注视判定由注视者视线检测系统 #5 执行。本系统通过接口查询注视状态：

```csharp
public interface IGazeDetection
{
    // 查询指定实体是否被任意玩家注视
    bool IsBeingWatched(int entityId);

    // 查询指定实体被哪些玩家注视
    List<int> GetWatchingPlayers(int entityId);

    // 查询指定玩家是否正在注视指定实体
    bool IsPlayerWatchingEntity(int playerId, int entityId);
}
```

**注视判定规则**（由系统 #5 实现，此处列出供参考）：
- 玩家相机前方锥形区域（FOV，默认 60 度）
- 最大检测距离（默认 30 米）
- 射线检测遮挡（墙壁、柱子等遮挡物阻断注视）
- 蹲伏状态缩小玩家 FOV（默认 40 度）——蹲伏时更难注视注视者

### 4. 模仿者（Mimic）— 概述

> Phase 3 实现。此处仅记录核心概念，详细设计待 Phase 3 补充。

**核心机制**：模仿者伪装成一名队友的外观（名字、模型、动作），混入玩家队伍中。

**关键行为**：
- 模仿者选择一名随机玩家作为"模板"，复制其外观
- 模仿者跟随队伍移动，行为模仿正常玩家
- 被识破后（通过特定交互或规则判断），模仿者暴露并攻击
- 模仿者不复制语音——语音接近聊天中，模仿者是沉默的

**设计意图**：模仿者制造"社交紧张"——你不知道身边的队友是不是真的。

### 5. 追猎者（Hunter）— 概述

> Phase 3 实现。此处仅记录核心概念，详细设计待 Phase 3 补充。

**核心机制**：追猎者被噪音吸引，主动追踪发出噪音的玩家。

**关键行为**：
- 追猎者监听玩家噪音等级（来自玩家控制器的 NoiseLevel，0-1）
- 噪音超过阈值时，追猎者锁定噪音源并高速追击
- 追猎者速度介于玩家行走和冲刺之间（约 4.5 m/s）
- 追猎者不被"注视"机制影响——你看它也没用，必须跑

**设计意图**：追猎者制造"资源管理紧张"——你必须控制噪音，否则会被追杀。

### 6. 实体管理器（Entity Manager）

实体管理器是实体系统的核心控制器，管理所有实体的生命周期。

**职责**：
- 监听异常切换事件，决定何时生成实体
- 管理实体生成点和生成规则
- 跟踪所有活跃实体的状态
- 处理实体的同步（Host → Client）

**接口定义**：

```csharp
public class EntityManager : MonoBehaviour
{
    // === 查询接口 ===
    public List<EntityBase> GetActiveEntities();                    // 获取所有活跃实体
    public List<EntityBase> GetEntitiesInRange(Vector3 pos, float range); // 范围内实体
    public int GetActiveEntityCount(EntityType type);               // 指定类型活跃数量

    // === 控制接口 ===
    public void SpawnEntity(EntityType type, Vector3 position);     // 生成实体
    public void DespawnEntity(int entityId);                        // 移除实体
    public void DespawnAll();                                       // 移除所有实体

    // === 配置 ===
    public EntityConfig config;                                     // 实体配置 SO

    // === 事件 ===
    public event Action<EntityBase> OnEntitySpawned;               // 实体生成事件
    public event Action<EntityBase> OnEntityDespawned;             // 实体移除事件
    public event Action<PlayerController, EntityBase> OnPlayerKilled; // 玩家被击杀事件
}
```

### 7. 实体基类（EntityBase）

所有实体继承自 EntityBase，提供通用接口：

```csharp
public abstract class EntityBase : MonoBehaviour
{
    // === 核心属性 ===
    public int EntityId { get; }                    // 唯一标识
    public EntityType Type { get; }                 // 实体类型
    public EntityState CurrentState { get; }        // 当前状态
    public Vector3 Position { get; }                // 当前位置
    public float DistanceToTarget { get; }          // 与目标的距离

    // === 目标 ===
    public PlayerController CurrentTarget { get; }  // 当前追踪目标

    // === 控制方法 ===
    public abstract void Activate();                // 激活实体（从 Dormant 切换）
    public abstract void Deactivate();              // 停用实体（回到 Dormant）

    // === 事件 ===
    public event Action<EntityState, EntityState> OnStateChanged; // 状态变化事件
}
```

### 8. 多人同步

**权威模型**：Host 权威。

```
Host 客户端                              其他客户端
    │                                        │
    ├─ 运行实体 AI（状态机、寻路）           │
    ├─ 计算实体位置                          │
    ├─ 发送同步数据（每秒 10 次）           ├─ 接收同步数据
    ├─ 发送状态变化 RPC                     ├─ 插值显示实体位置
    │                                        ├─ 播放对应状态动画
```

**同步数据**：

| 数据 | 同步方式 | 频率 | 说明 |
|------|---------|------|------|
| Position | `IPunObservable` | 每秒 10 次 | 位置插值同步 |
| Rotation (Y) | `IPunObservable` | 每秒 10 次 | 朝向同步 |
| EntityState | RPC | 状态变化时 | 枚举同步（触发动画） |
| TargetPlayerId | RPC | 目标变化时 | 当前追踪目标 |

**不同步数据**：
- AI 决策逻辑（仅 Host 运行）
- NavMesh 路径（Client 只需要目标位置）
- 注视判定结果（由系统 #5 在各客户端本地计算）

**断线重连**：
- 新连接的客户端收到所有活跃实体的完整快照
- 快照包含：位置、朝向、状态、当前目标

**网络带宽估算**：
- 每个实体每秒 10 次同步，每次约 28 字节（位置 12 + 旋转 4 + 状态 4 + 目标 4 + 头部 4）
- 2 个注视者 = 560 字节/秒
- 状态变化 RPC 极少（每次约 20 字节）
- 总计 < 1 KB/秒，可忽略

## 公式

### 1. 注视者移动速度

```
V_effective = V_base × (1 + intensityFactor × AnomalyIntensity)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| V_effective | float | 0–4.0 | 注视者实际移动速度 (m/s) |
| V_base | float | 2.0–3.5 | 基础移动速度 (m/s)，默认 2.5 |
| intensityFactor | float | 0–0.5 | 异常强度影响系数，默认 0.5 |
| AnomalyIntensity | float | 0–1 | 当前异常强度（来自异常切换系统） |

**输出范围**：V_effective 被 clamp 在 [0, V_base × 1.5] 之间。当 AnomalyIntensity = 0 时，V_effective = V_base = 2.5 m/s；当 AnomalyIntensity = 1 时，V_effective = 2.5 × 1.5 = 3.75 m/s。

**Worked Example**：
- V_base = 2.5，intensityFactor = 0.5，AnomalyIntensity = 0.6
- V_effective = 2.5 × (1 + 0.5 × 0.6) = 2.5 × 1.3 = 3.25 m/s
- 此时玩家行走（3.5 m/s）仍略快于注视者，但差距缩小

### 2. 注视者目标选择距离

```
D_target = ‖P_watcher - P_player‖
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| D_target | float | 0–∞ | 注视者与候选玩家的欧氏距离 (米) |
| P_watcher | Vector3 | 世界空间 | 注视者当前位置 |
| P_player | Vector3 | 世界空间 | 候选玩家位置 |

**选择规则**：遍历所有非崩溃状态玩家，选择 D_target 最小的玩家作为目标。每 2 秒重新评估。

**Worked Example**：
- 注视者在 (10, 0, 5)，3 名玩家分别在 (12, 0, 8)、(20, 0, 3)、(5, 0, 2)
- D1 = ‖(12,0,8) - (10,0,5)‖ = √(4+0+9) = √13 ≈ 3.6m
- D2 = ‖(20,0,3) - (10,0,5)‖ = √(100+0+4) = √104 ≈ 10.2m
- D3 = ‖(5,0,2) - (10,0,5)‖ = √(25+0+9) = √34 ≈ 5.8m
- 选择玩家 1（距离 3.6m 最近）

### 3. 注视者攻击判定

```
isAttacking = (D_target ≤ R_attack) ∧ (S == Hunting) ∧ (¬T.IsBreakdown)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| D_target | float | 0–∞ | 注视者与目标玩家的距离 (米) |
| R_attack | float | 0.5–3.0 | 攻击触发距离 (米)，默认 1.5 |
| S | EntityState | 枚举 | 注视者当前状态 |
| T.IsBreakdown | bool | true/false | 目标玩家是否处于崩溃状态 |
| isAttacking | bool | true/false | 是否触发攻击 |

**输出范围**：布尔值。攻击判定每帧检测。

**Worked Example**：
- D_target = 1.2m，S = Hunting，T.IsBreakdown = false
- isAttacking = (1.2 ≤ 1.5) ∧ (Hunting == Hunting) ∧ (¬false) = true ∧ true ∧ true = true
- 触发攻击

### 4. 生成延迟

```
T_spawn = Random.Range(spawnDelayMin, spawnDelayMax)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| T_spawn | float | 5–30 | 生成延迟时间 (秒) |
| spawnDelayMin | float | 3–15 | 最短延迟 (秒)，默认 5 |
| spawnDelayMax | float | 10–60 | 最长延迟 (秒)，默认 15 |

**输出范围**：T_spawn 在 [spawnDelayMin, spawnDelayMax] 之间均匀分布。

**Worked Example**：
- spawnDelayMin = 5，spawnDelayMax = 15
- Random 结果 = 8.3
- 异常切换后 8.3 秒，注视者开始生成

### 5. 注视者重新生成冷却

```
T_respawn = Random.Range(respawnCooldownMin, respawnCooldownMax)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| T_respawn | float | 20–120 | 重新生成冷却时间 (秒) |
| respawnCooldownMin | float | 15–60 | 最短冷却 (秒)，默认 30 |
| respawnCooldownMax | float | 30–120 | 最长冷却 (秒)，默认 60 |

**输出范围**：T_respawn 在 [respawnCooldownMin, respawnCooldownMax] 之间均匀分布。

**Worked Example**：
- 注视者攻击玩家后消散
- respawnCooldownMin = 30，respawnCooldownMax = 60
- Random 结果 = 45
- 45 秒后，新的注视者在新的生成点出现

### 6. 蹲伏状态 FOV 缩减

```
FOV_effective = FOV_base × CrouchFOVMultiplier
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| FOV_effective | float | 20–90 | 蹲伏时的有效 FOV (度) |
| FOV_base | float | 40–90 | 基础 FOV (度)，默认 60 |
| CrouchFOVMultiplier | float | 0.5–1.0 | 蹲伏 FOV 倍率，默认 0.67 |

**输出范围**：FOV_effective 在 [20, 90] 度之间。

**设计理由**：蹲伏时视野变窄，玩家更难同时注视注视者和其他威胁。这创造了蹲伏的风险/收益决策——蹲伏更安全（更难被发现），但视野受限（更难注视注视者）。

**Worked Example**：
- FOV_base = 60，CrouchFOVMultiplier = 0.67
- FOV_effective = 60 × 0.67 = 40.2 度
- 蹲伏时玩家只有 40 度视野，需要更精确地瞄准注视者才能保持注视

### 7. NavMesh 路径更新频率

```
T_pathUpdate = 1.0 / PathUpdateFrequency
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| T_pathUpdate | float | 0.1–2.0 | 路径更新间隔 (秒) |
| PathUpdateFrequency | float | 0.5–10 | 每秒更新次数，默认 2 |

**设计理由**：注视者不需要每帧更新路径（目标玩家移动速度有限）。每秒 2 次（0.5 秒间隔）足够平滑追踪，同时节省性能。Frozen 状态下停止路径更新。

## 边界情况

| # | 场景 | 处理方式 |
|---|------|---------|
| 1 | 所有玩家同时注视注视者 | 注视者保持 Frozen 状态。如果持续 Frozen 超过 frozenTimeout（默认 60 秒），注视者强制消散并在新位置重新生成。防止永久卡住 |
| 2 | 所有玩家都在崩溃状态 | 注视者进入 Idle 状态（原地待机），不追踪任何人。崩溃玩家恢复后，注视者重新选择目标 |
| 3 | 注视者生成在玩家视野内 | 生成点选择排除玩家可见区域。如果所有生成点都不可用（极端情况），使用最远的生成点并播放消散/出现特效遮挡 |
| 4 | 注视者被困在 NavMesh 外 | NavMeshAgent 路径计算失败时，注视者传送回最近的 NavMesh 点。如果找不到有效点，强制消散并重新生成 |
| 5 | Host 迁移（Host 断线） | 新 Host 接管实体 AI。所有实体状态快照从旧 Host 同步。如果状态不一致，实体回到 Dormant 并在下一个生成窗口重新激活 |
| 6 | 玩家在注视者攻击动画期间死亡（其他原因） | 攻击动画继续播放。动画完成后注视者消散。不重复触发死亡事件 |
| 7 | 注视者与注视者路径重叠 | 多个注视者独立运行，不互相避让。视觉上可能重叠，但逻辑上各自追踪各自的目标。通过 maxWatcherCount 限制数量避免混乱 |
| 8 | 玩家蹲伏在注视者正下方（桌下） | 注视者的 NavMesh 无法到达桌下。注视者围绕桌子巡逻，等待玩家出来。如果玩家始终不出来，注视者在 patrolTimeout（默认 30 秒）后消散 |
| 9 | 异常切换后立即进入列车（离开站点） | 注视者生成流程被取消（站点卸载）。所有活跃实体在站点卸载时强制消散 |
| 10 | 网络延迟导致 Client 看到的注视者位置与 Host 不一致 | Client 使用插值平滑同步。注视者的"被注视"判定在各客户端本地计算（基于本地实体位置），允许微小差异。如果差异 > 2 米，强制传送同步 |
| 11 | 注视者目标玩家断线 | 目标玩家断线后，注视者在下一次目标评估时切换到最近的存活玩家 |
| 12 | 注视者在 Frozen 状态被推离 NavMesh（物理交互） | Frozen 状态下 NavMeshAgent 设为 stopped 但不禁用。如果被推离 NavMesh，下一帧自动修正位置到最近的 NavMesh 点 |
| 13 | 站点配置中没有实体生成点 | 使用默认生成规则：在站点入口反方向 20 米处生成。记录警告日志 |
| 14 | 注视者攻击时玩家正好在交互状态 | 交互状态不免疫攻击。玩家在交互中被注视者接触仍会死亡。交互期间应保持对周围威胁的警觉 |

## 依赖关系

### 上游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 站点生成 #13 | NavMesh 数据、实体生成点列表 | `StationData.entitySpawnPoints`, NavMesh API |
| 异常切换 #2 | 异常状态激活事件、异常强度值 | `AnomalyEvents.SwitchComplete`, `GetAnomalyIntensity()` |
| 多人网络 #17 | Host/Client 判定、RPC 通道、状态同步 | `PhotonNetwork.IsMasterClient`, `PhotonView.RPC()` |
| 游戏状态管理 #22 | 游戏状态查询（仅在 Playing 状态运行 AI） | `GameManager.CurrentState` |
| 玩家状态 #12 | 玩家崩溃状态查询 | `PlayerController.SanityState` |
| 理智系统 #6 | 幻觉事件驱动——幻觉实体生成 | `HallucinationEvents.Start`, `HallucinationEvents.End` |

### 下游依赖（本系统被依赖）

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 注视者视线检测 #5 | 实体位置和朝向，用于注视判定 | `EntityBase.Position`, `EntityBase.Forward` |
| 实体视觉 #32 | 实体状态和动画触发 | `EntityBase.CurrentState`, `OnStateChanged` 事件 |
| 恐怖导演 #21 | 实体活跃状态，用于恐怖曲线调整 | `EntityManager.GetActiveEntityCount()` |
| 理智系统 #6 | 实体附近理智衰减加速（Phase 3） | `EntityManager.GetEntitiesInRange()` |

### 接口契约

```csharp
// 实体系统对外暴露的接口
public interface IEntitySystem
{
    // 查询接口
    List<EntityBase> GetActiveEntities();
    List<EntityBase> GetEntitiesInRange(Vector3 position, float range);
    int GetActiveEntityCount(EntityType type);
    bool IsEntityNearPlayer(int playerId, float range);
    float GetClosestEntityNormalizedDistance(int playerId); // 返回最近实体到玩家的归一化距离（0=重合，1=最大检测范围外），供恐怖导演使用

    // 控制接口（供外部系统调用）
    void ForceDespawnAll();                        // 强制移除所有实体（站点卸载时）
    void SetEntityActive(int entityId, bool active); // 启用/禁用指定实体

    // 事件
    event Action<EntityBase> OnEntitySpawned;
    event Action<EntityBase> OnEntityDespawned;
    event Action<PlayerController, EntityBase> OnPlayerKilled;
}

// 实体配置（ScriptableObject）
[CreateAssetMenu(fileName = "EntityConfig", menuName = "LastMetro/Entity Config")]
public class EntityConfig : ScriptableObject
{
    [Header("注视者")]
    public float watcherBaseSpeed = 2.5f;
    public float watcherAttackRange = 1.5f;
    public float watcherSpawnDelayMin = 5f;
    public float watcherSpawnDelayMax = 15f;
    public float watcherRespawnCooldownMin = 30f;
    public float watcherRespawnCooldownMax = 60f;
    public int maxWatcherCount = 2;
    public float watcherIdleDuration = 3f;
    public float watcherFrozenTimeout = 60f;
    public float intensityFactor = 0.5f;

    [Header("模仿者 (Phase 3)")]
    // 待补充

    [Header("追猎者 (Phase 3)")]
    // 待补充
}
```

### 事件系统

实体系统通过 EventBus 发布以下事件：

```csharp
public static class EntityEvents
{
    // 实体生成 — 通知视觉系统播放生成特效
    public const string Spawned = "entity.spawned";

    // 实体消散 — 通知视觉系统播放消散特效
    public const string Despawned = "entity.despawned";

    // 实体状态变化 — 通知动画系统切换动画
    public const string StateChanged = "entity.state_changed";

    // 玩家被击杀 — 通知玩家状态系统、恐怖导演
    public const string PlayerKilled = "entity.player_killed";

    // 实体接近玩家 — 通知恐怖导演调整紧张度
    public const string NearPlayer = "entity.near_player";

    // 玩家被实体捕获（追猎者/模仿者触发） — 通知单局流程处理捕获逻辑
    public const string PlayerCaptured = "Entity.PlayerCaptured";
}
```

**事件数据**：

```csharp
public struct EntityEventData
{
    public int entityId;
    public EntityType entityType;
    public EntityState previousState;
    public EntityState newState;
    public Vector3 position;
    public int targetPlayerId;          // -1 表示无目标
}
```

## 调节旋钮

### 注视者参数

| 旋钮 | 类型 | 默认值 | 范围 | 影响 |
|------|------|--------|------|------|
| `watcherBaseSpeed` | float | 2.5 m/s | 1.5–4.0 | 基础移动速度。太慢→玩家无压力；太快→玩家无法逃脱 |
| `watcherAttackRange` | float | 1.5 m | 0.5–3.0 | 攻击触发距离。太近→容易躲避；太远→感觉不公平 |
| `watcherSpawnDelayMin` | float | 5 s | 2–15 | 最短生成延迟。太短→玩家没时间适应异常；太长→等待无聊 |
| `watcherSpawnDelayMax` | float | 15 s | 10–45 | 最长生成延迟。与 min 的差值决定随机范围 |
| `watcherRespawnCooldownMin` | float | 30 s | 15–90 | 最短重生冷却。太短→连续压力过大；太长→威胁感消失 |
| `watcherRespawnCooldownMax` | float | 60 s | 30–180 | 最长重生冷却 |
| `maxWatcherCount` | int | 2 | 1–4 | 同一站点最大注视者数量。太多→混乱；太少→缺乏紧张感 |
| `watcherIdleDuration` | float | 3 s | 1–10 | 生成后的待机时间。让玩家有机会发现注视者 |
| `watcherFrozenTimeout` | float | 60 s | 30–180 | 持续冻结超时时间。防止永久卡住 |
| `intensityFactor` | float | 0.5 | 0–1.0 | 异常强度对速度的影响系数。0=速度不受异常强度影响 |
| `pathUpdateFrequency` | float | 2/s | 0.5–10 | 路径更新频率。太低→移动不平滑；太高→浪费性能 |
| `targetReevalInterval` | float | 2 s | 0.5–5 | 目标重新评估间隔。太短→目标切换抖动；太长→反应迟钝 |

### 注视检测参数（供系统 #5 参考）

| 旋钮 | 类型 | 默认值 | 范围 | 影响 |
|------|------|--------|------|------|
| `gazeFOV` | float | 60° | 30–120 | 注视判定的 FOV 角度。太大→太容易注视；太小→太难注视 |
| `gazeMaxDistance` | float | 30 m | 10–100 | 注视判定的最大距离 |
| `crouchFOVMultiplier` | float | 0.67 | 0.4–1.0 | 蹲伏时 FOV 缩放倍率 |
| `gazeRaycastLayerMask` | LayerMask | 环境层 | — | 射线检测的遮挡层 |

## 视觉/音频

### 视觉效果

#### 注视者外观

| 属性 | 设计方向 | 说明 |
|------|---------|------|
| 整体轮廓 | 人形，但比例不自然 | 身体略高于正常人（约 2m），四肢略长，强化"不自然"感 |
| 面部 | 无五官或模糊 | 面部区域是一片模糊的阴影/噪点，强化"你在看它但看不清"的不安感 |
| 姿态 | 静止时微微前倾 | 像是随时要冲过来的姿态，即使 Frozen 状态也让玩家不安 |
| 颜色 | 暗色，与环境融合 | 深灰/黑色，在昏暗的地铁站中不容易被发现——鼓励玩家仔细观察 |
| 光照反应 | 不受手电筒影响 | 手电筒照射不会改变注视者外观，强化"它不受你控制"的感觉 |

#### 动画状态

| 状态 | 动画 | 说明 |
|------|------|------|
| Idle | 微微摇晃 + 缓慢呼吸 | 站立但不是完全静止，暗示"它是活的" |
| Hunting | 机械式行走 | 步伐僵硬、不自然，不像正常人走路。速度可变但动画节奏固定 |
| Frozen | 突然停止 + 微微颤抖 | 被注视的瞬间停止所有动作，但身体微微颤抖，暗示"它想动但不能动" |
| Attacking | 快速前扑 | 从 Frozen/Hunting 突然前扑到玩家面前，0.3 秒完成 |
| Despawn | 身体扭曲消散 | 像电视信号中断一样扭曲、闪烁、消失 |

#### 特效

| 特效 | 触发条件 | 实现方式 | 说明 |
|------|---------|---------|------|
| 生成特效 | Spawning 状态 | 空气扭曲 + 暗色粒子 | 从无到有的出现过程，不是瞬间出现 |
| 消散特效 | Despawn 状态 | 身体碎裂 + 暗色粒子飞散 | 攻击后或超时后的消失效果 |
| 注视反馈 | Frozen 状态 | 注视者身体微微发光/脉动 | 暗示"它被你的目光束缚住了" |
| 接近警告 | 距离玩家 < 5m | 屏幕边缘微弱暗影 | 不用 UI，用视觉效果暗示威胁接近 |

### 音频效果

#### 注视者音效

| 事件 | FMOD 事件 | 触发条件 | 传播距离 | 说明 |
|------|----------|---------|---------|------|
| 生成音效 | `Entity/Watcher/Spawn` | Spawning 状态开始 | 20m | 低频嗡鸣 + 金属摩擦声 |
| 猎杀脚步声 | `Entity/Watcher/Footstep` | Hunting 状态，按步伐节拍 | 12m | 沉重、缓慢的脚步声，节奏固定 |
| 冻结音效 | `Entity/Watcher/Freeze` | 进入 Frozen 状态 | 10m | 突然安静 + 低频嗡鸣停止 |
| 解冻音效 | `Entity/Watcher/Unfreeze` | 离开 Frozen 状态 | 10m | 嗡鸣恢复 + 金属声 |
| 攻击音效 | `Entity/Watcher/Attack` | Attacking 状态 | 25m | 尖锐的金属刮擦 + 冲击声 |
| 消散音效 | `Entity/Watcher/Despawn` | Despawn 状态 | 15m | 扭曲的电子噪音 + 静电 |
| 环境音 | `Entity/Watcher/AmbientLoop` | 实体活跃时持续播放 | — | 低频嗡鸣，暗示"有东西在这里" |

#### 音频设计原则

| 原则 | 说明 |
|------|------|
| **距离衰减** | 所有音效使用 FMOD 3D 空间音频，随距离自然衰减 |
| **方向性** | 脚步声具有方向性，玩家可以判断注视者在哪个方向 |
| **状态可辨** | 不同状态的音效差异明显——玩家通过声音判断注视者是否在移动 |
| **不掩盖对话** | 注视者音效频率范围避开人声（300Hz-3kHz），不干扰语音聊天 |
| **恐怖导演联动** | 音效音量/距离参数可被恐怖导演系统动态调整 |

## UI 需求

**实体不应有任何 UI 元素。**

| UI 元素 | 状态 | 理由 |
|---------|------|------|
| 实体血条 | 不做 | 实体不可被攻击，血条无意义 |
| 实体名称标签 | 不做 | 破坏恐怖氛围，玩家应通过观察判断实体类型 |
| 实体位置指示器 | 不做 | 恐怖感来自"你不知道它在哪" |
| 注视状态提示 | 不做 | "被注视"应由玩家自己感知，而非 UI 告知 |
| 实体小地图标记 | 不做 | 同上，信息应来自观察而非 UI |

**设计决策**：实体系统的所有信息都通过视觉/音频反馈传递给玩家，不依赖任何 HUD 元素。这与游戏的整体设计哲学一致——恐怖来自不确定性，UI 会消除不确定性。

## 验收标准

| # | 标准 | 验证方法 |
|---|------|---------|
| AC-1 | 异常切换完成后，注视者在配置的延迟范围内生成 | 自动化测试：触发异常切换，等待 maxSpawnDelay，验证注视者已生成 |
| AC-2 | 注视者在被任意玩家注视时停止移动（Frozen 状态） | 手动测试：让一个玩家注视注视者，验证其停止移动；移开视线后验证其恢复移动 |
| AC-3 | 注视者仅追踪非崩溃状态的玩家 | 自动化测试：所有玩家进入崩溃状态，验证注视者进入 Idle；一个玩家恢复后验证注视者开始追踪 |
| AC-4 | 注视者在攻击范围内接触非崩溃玩家时，玩家立即死亡 | 手动测试：让注视者接近玩家至 1.5m 内，验证玩家死亡 |
| AC-5 | 注视者位置对所有客户端同步（延迟 < 200ms） | 多人测试：Host 观察注视者移动，验证 Client 在 200ms 内看到一致位置 |
| AC-6 | 注视者攻击后消散，在冷却时间后重新生成 | 自动化测试：注视者攻击后验证消散，等待 respawnCooldown，验证新注视者生成 |
| AC-7 | 同一站点同时存在的注视者数量不超过 maxWatcherCount | 自动化测试：配置 maxWatcherCount=2，验证不会生成第 3 个注视者 |
| AC-8 | 注视者不攻击崩溃状态的玩家 | 手动测试：玩家进入崩溃状态，注视者接近但不攻击 |
| AC-9 | 站点卸载时所有实体消散 | 自动化测试：卸载站点，验证无残留实体 |
| AC-10 | Host 迁移后实体 AI 正常运行 | 多人测试：Host 断线，新 Host 接管，验证注视者行为正常 |

## 开放问题

| # | 问题 | 选项 | 当前倾向 |
|---|------|------|---------|
| Q1 | 注视者是否应该有"巡逻"行为（无目标时在区域内随机移动）？ | A) 有巡逻，增加不可预测性；B) 无巡逻，静止等待 | A — 巡逻增加恐怖感，但需要限制巡逻范围防止实体游走到不合理的区域 |
| Q2 | 注视者被长时间冻结后是否应该有"挣脱"机制（速度临时提升）？ | A) 有挣脱，防止玩家永久控制；B) 无挣脱，冻结就是冻结 | A — frozenTimeout 后消散重生成已有此效果，但可考虑冻结 30 秒后速度临时 +50% |
| Q3 | 多个注视者是否应该避免生成在同一区域？ | A) 是，强制分散；B) 否，允许聚集 | A — 分散制造更多威胁点，但需要生成点间距约束 |
| Q4 | 注视者的攻击动画期间是否应该有"最后机会"机制（如队友可以打断）？ | A) 无最后机会，即死；B) 队友可在 0.5 秒内打断 | A — 保持即死的简洁性。队友救援体现在"帮你看住其他注视者"而非"攻击动画打断" |
| Q5 | 注视者是否应该对光源（手电筒）有反应？ | A) 无反应；B) 被手电筒照射时移动速度降低 | A — MVP 保持简单。Phase 3 可考虑手电筒作为对抗手段 |
| Q6 | 注视者的外观是否应该随异常强度变化？ | A) 不变；B) 异常强度越高，外观越扭曲/恐怖 | B — 渐进变化强化"情况在恶化"的感觉，但需要额外美术资源 |

---

### 脚注
- 咨询了 technical-director：NavMeshAgent 的 `isStopped` 属性用于 Frozen 状态，比禁用组件更可靠（保留内部状态）。路径更新使用 `NavMeshAgent.SetDestination()` 而非每帧计算。
- 咨询了 audio-director：注视者的环境嗡鸣声建议使用 FMOD Event Instance 持久化，通过参数控制音量/音调，避免频繁创建/销毁 Event 造成 GC 压力。
- 咨询了 gameplay-programmer：实体状态机建议使用状态模式（State Pattern）而非 switch-case，每个状态封装自己的 Enter/Update/Exit 逻辑，便于扩展模仿者和追猎者。
