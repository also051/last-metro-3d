# 异常切换/场景状态系统 (Anomaly Switching) — 系统 #2

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 悬疑探索（异常感知）、都市怪谈（规则怪谈联动）
> **层**: Layer 1 — Core（上游：站点数据 #14）

## 概述

**异常切换系统**是末班地铁恐怖体验的"开关"。它控制每个站点在"正常状态"和"异常状态"之间的转换——灯光变色、广播倒放、出口消失、乘客静止。玩家进入一个看似正常的地铁站，在探索过程中，环境悄然变为异常版本。玩家必须识别变化、理解规则、生存下来。

**玩家感知**：玩家不会看到任何"异常已激活"的提示。他们只会感觉到——"刚才那个告示牌上的字是不是变了？""广播怎么在倒放？""出口……还在吗？"异常切换的恐怖感来自**不确定性**：你不确定变化是什么时候发生的，不确定你是否看错了，不确定下一次变化会是什么。系统的目标是让玩家对环境产生**偏执**——每走一步都在检查周围是否"正常"。

**设计哲学**：异常切换是**全站原子切换**——一个站点在任意时刻只有一种状态（正常或异常），切换对所有玩家同步生效。切换是**不可逆的**——一旦进入异常状态，该站点不会恢复。这保证了清晰的设计边界和多人同步的简单性。

## 玩家体验

**情感锚点**：切换的那一刻。你正在和队友讨论规则，突然灯光闪了一下，广播声音变得沙哑——你停下来说"等等……你们听到了吗？"队友沉默了两秒，然后有人说"出口……出口不见了。"这就是异常切换的核心体验：**集体意识到恐怖已经开始**。

**探索节奏**：
- **到达期（0-60秒）**：站点正常，玩家快速阅读规则、观察环境、建立"正常基线"
- **潜伏期（60-180秒）**：正常状态持续，玩家开始放松，分散探索——这正是恐怖需要的
- **切换时刻**：环境突变，玩家集体警觉，开始验证自己记忆中的"正常"是否还成立
- **适应期（切换后）**：玩家重新评估规则、寻找出口、面对异常状态下的新威胁
- **逃离期**：找到正确出口并离开，或在异常中迷失

**情绪弧线**：
```
安全 → 放松 → 警觉 → 恐慌 → 冷静分析 → 紧张逃离
       ↑                              ↑
    潜伏期太舒适                异常状态下的理性决策
```

**涌现玩法**：
- 切换后玩家记忆中的"正常"成为关键信息——"刚才出口在左边，现在右边那个是假的吗？"
- 队友之间的信息差异（谁看到了什么变化）制造社交紧张
- 规则在异常状态下含义改变——"不要看镜子"在正常站是建议，在异常站是生存法则
- 假异常机制让玩家不确定变化是否"真的"——"灯光闪了一下就恢复了，算异常吗？"

## 详细设计

### 1. 核心规则

**设计目标**：构建一个全站状态切换系统，管理每个站点的正常/异常双态。切换由时间触发，对所有玩家同步，不可逆。系统通过 EventBus 通知下游系统，下游系统自行响应状态变化。

**核心原则**：

| 原则 | 说明 |
|------|------|
| **全站原子切换** | 一个站点在同一时刻只有一种状态，不存在"部分异常" |
| **时间触发** | 切换由计时器触发，不依赖玩家行为，保证可预测的恐惧节奏 |
| **不可逆** | 异常→正常 的路径不存在，玩家必须在异常状态下生存 |
| **多人同步** | 切换由主机（Host）决定，通过 Photon RPC 同步到所有客户端 |
| **事件驱动** | 系统只发布状态变化事件，不负责下游系统的具体响应逻辑 |
| **数据驱动** | 切换参数全部来自 StationAnomalyConfig，不同站点有不同节奏 |

### 2. 状态机

```
                  ┌──────────────┐
                  │   Dormant    │  ← 未激活（站点尚未加载）
                  └──────┬───────┘
                         │ OnStationLoaded
                         ▼
                  ┌──────────────┐
           ┌─────│    Normal    │  ← 正常状态（默认）
           │     └──────┬───────┘
           │            │ OnAnomalyTimerExpired
           │            ▼
           │     ┌──────────────┐
           │     │  Switching   │  ← 切换中（过渡动画，1-3秒）
           │     └──────┬───────┘
           │            │ OnSwitchComplete
           │            ▼
           │     ┌──────────────┐
           │     │   Abnormal   │  ← 异常状态（永久）
           │     └──────────────┘
           │
           │ OnStationUnloaded
           ▼
    ┌──────────────┐
    │    Dormant    │
    └──────────────┘
```

**状态枚举**：

```csharp
public enum AnomalyState
{
    Dormant,    // 未激活 — 站点未加载或已离开
    Normal,     // 正常 — 灯光正常、广播正常、出口可见
    Switching,  // 切换中 — 过渡动画播放（1-3秒）
    Abnormal    // 异常 — 灯光异常、广播异常、出口可能消失
}
```

### 3. 切换机制

#### 3.1 触发条件

切换由**计时器**触发。每个站点的 `StationAnomalyConfig` 定义了触发时间窗口：

```csharp
// 来自 StationAnomalyConfig
public float anomalyTriggerMinTime;  // 最短触发时间（秒）
public float anomalyTriggerMaxTime;  // 最长触发时间（秒）
```

**触发流程**：
1. 站点加载完成 → 进入 Normal 状态 → 启动计时器
2. 计时器目标值 = `Random.Range(minTime, maxTime)`（局开始时预计算，不中途变化）
3. 计时器到期 → 发布 `AnomalySwitchBegin` 事件 → 进入 Switching 状态
4. 过渡动画完成 → 发布 `AnomalySwitchComplete` 事件 → 进入 Abnormal 状态

**为什么不让玩家行为触发？**
- 时间触发保证所有玩家有相同的"潜伏期"，可以设计精确的恐怖节奏
- 玩家行为触发会导致"最优策略是不探索"——反游戏目标
- 时间触发让玩家知道"迟早会变"，制造持续的低度焦虑

#### 3.2 切换范围

**全站切换**——当异常触发时，整个站点同时切换到异常状态。不支持局部切换。

理由：
- 局部切换的多人同步复杂度极高（每个区域独立状态）
- 全站切换的恐怖感更强——"整个世界突然变了"
- 与规则怪谈系统的设计一致——规则是针对整个站点的

#### 3.3 切换过渡

切换不是瞬间完成的，有一个 1-3 秒的过渡期：

| 阶段 | 时长 | 效果 |
|------|------|------|
| 预兆 | 0-0.5秒 | 灯光闪烁 1-2 次，广播杂音 |
| 主过渡 | 0.5-2秒 | 灯光渐变到异常颜色，广播开始失真 |
| 锁定 | 2-3秒 | 所有异常效果到位，出口状态确定 |

过渡期间玩家可以移动和操作，但无法交互（防止在过渡期间完成关键操作）。

#### 3.4 假异常机制

某些站点配置了"假异常"——看起来像异常但实际是安全的。

```csharp
// 来自 StationAnomalyConfig
public bool hasFalseAnomaly;           // 是否有假异常
public float falseAnomalyProbability;  // 假异常概率 (0-1)
```

**假异常行为**：
- 假异常在正常状态下触发（不进入 Switching/Abnormal 状态）
- 表现为短暂的环境变化（灯光闪烁、广播杂音），持续 2-5 秒后自动恢复
- 假异常不改变出口状态、不激活规则怪谈的异常规则
- 玩家无法从视觉/听觉上区分真假异常——必须通过验证（检查出口、检查规则）来确认

**设计目的**：假异常制造不确定性。当灯光闪烁时，玩家不知道是真的要切换了还是虚惊一场。这种不确定性比真正的异常更恐怖。

### 4. 事件系统

系统通过 EventBus 发布以下事件，下游系统自行订阅响应：

```csharp
// 事件定义
public static class AnomalyEvents
{
    // 切换预兆 — 灯光闪烁、广播杂音（下游系统可以播放音效）
    public const string PreSwitch = "anomaly.pre_switch";

    // 切换开始 — 过渡动画开始（后处理系统开始渐变）
    public const string SwitchBegin = "anomaly.switch_begin";

    // 切换完成 — 异常状态正式生效（所有系统切换到异常行为）
    public const string SwitchComplete = "anomaly.switch_complete";

    // 假异常触发 — 短暂环境变化（不进入异常状态）
    public const string FalseAnomaly = "anomaly.false_anomaly";

    // 假异常结束 — 环境恢复正常
    public const string FalseAnomalyEnd = "anomaly.false_anomaly_end";

    // 站点状态查询 — 供系统主动查询当前状态
    public const string StateQuery = "anomaly.state_query";
}
```

**事件数据**：

```csharp
public struct AnomalySwitchData
{
    public string stationId;           // 站点 ID
    public AnomalyState previousState; // 切换前状态
    public AnomalyState newState;      // 切换后状态
    public float transitionDuration;   // 过渡时长（秒）
    public AnomalyType[] activeAnomalies; // 激活的异常类型列表
}
```

**下游系统响应示例**：

| 下游系统 | 订阅事件 | 响应行为 |
|----------|---------|---------|
| 后处理系统 | SwitchBegin | 灯光颜色渐变、雾气密度增加、色差效果 |
| 音频管理 | SwitchBegin, SwitchComplete | 播放过渡音效、切换环境音轨 |
| 规则怪谈 | SwitchComplete | 激活异常规则、禁用正常规则 |
| 实体系统 | SwitchComplete | 激活实体 AI、改变实体行为模式 |
| 异常检测 | SwitchComplete | 更新可检测的异常列表 |
| 恐怖导演 | PreSwitch, SwitchComplete | 调整恐怖紧张度曲线 |
| 站点生成 | SwitchComplete | 切换场景物件状态（出口可见性等） |
| 告示牌UI | SwitchComplete | 更新告示牌显示内容 |

### 5. 多人同步

**权威模型**：主机（Host）权威。

```
Host 客户端                          其他客户端
    │                                    │
    ├─ 计时器到期                        │
    ├─ 进入 Switching 状态              │
    ├─ 发送 RPC: AnomalySwitchBegin     │
    ├─ 播放过渡动画                     ├─ 收到 RPC
    ├─ 进入 Abnormal 状态              ├─ 进入 Switching 状态
    ├─ 发送 RPC: AnomalySwitchComplete  ├─ 播放过渡动画
    │                                    ├─ 进入 Abnormal 状态
```

**同步要点**：
- 计时器只在 Host 运行，Client 不运行本地计时器
- RPC 携带 `AnomalySwitchData`，包含站点 ID、新状态、激活的异常类型
- 过渡动画在所有客户端同时开始（RPC 触发），允许微小的视觉差异（灯光闪烁的随机种子不同）
- 断线重连的玩家收到当前站点状态的完整快照

**网络带宽**：极低。切换事件每个站点每局最多触发 1 次，RPC 数据量约 50 字节。

### 6. 数据流

```
StationAnomalyConfig (SO)
        │
        ▼
AnomalySwitchingSystem (MonoBehaviour)
  ├─ 读取配置
  ├─ 管理计时器
  ├─ 执行状态转换
  └─ 发布事件
        │
        ▼
EventBus
        │
        ├─→ 后处理系统 (灯光/雾气/色差)
        ├─→ 音频管理 (音效/环境音)
        ├─→ 规则怪谈 (规则激活/禁用)
        ├─→ 实体系统 (AI 激活)
        ├─→ 异常检测 (异常列表更新)
        ├─→ 站点生成 (场景物件切换)
        └─→ 恐怖导演 (紧张度调整)
```

## 公式

### 1. 异常触发时间

```
T_trigger = Random.Range(anomalyTriggerMinTime, anomalyTriggerMaxTime)
```

- 在局开始时预计算，不在运行时重新随机
- 同一站点的不同局有不同的触发时间，防止玩家记忆精确时间

### 2. 假异常判定

```
isFalseAnomaly = hasFalseAnomaly && (Random.Range(0f, 1f) < falseAnomalyProbability)
```

- 假异常在 Normal 状态下独立于真异常触发
- 假异常触发时间保证在真异常之前：`T_false = Random.Range(anomalyTriggerMinTime × 0.3, T_trigger × 0.8)`，其中 T_trigger 是预计算的真异常触发时间。这保证假异常在真异常的 80% 时间窗口之前出现
- 如果预计算的 T_false 超过 T_trigger（极端随机情况），假异常被跳过
- 每局最多触发 1 次假异常

### 3. 过渡时长

```
T_transition = Random.Range(1.0f, 3.0f)
```

- 过渡时长随机，防止玩家精确预判切换完成时间
- 可通过调节旋钮 `transitionDurationMin` / `transitionDurationMax` 调整

### 4. 异常强度（供下游系统参考）

```
anomalyIntensity = (timeSinceSwitch / anomalyDurationScale).Clamp(0, 1)
```

- 切换后异常效果逐渐增强，而非瞬间全强度
- `anomalyDurationScale` 默认 30 秒——切换后 30 秒达到最大异常强度
- 下游系统（如后处理、音频）可以使用此值做渐变效果

## 边界情况

| # | 场景 | 处理方式 |
|---|------|---------|
| 1 | 切换发生时玩家正在交互 | 中断交互，播放中断动画，玩家回到 Walking 状态 |
| 2 | 切换发生时玩家在菜单/暂停 | 切换照常进行（计时器不暂停），玩家回到游戏时看到异常状态 |
| 3 | 所有玩家同时断线 | Host 重连后恢复计时器状态，切换时间不重置 |
| 4 | Host 迁移（Host 断线） | 新 Host 接管计时器，如果正在 Switching 中则重新发送 RPC |
| 5 | 站点加载失败 | 系统保持 Dormant 状态，不触发切换，GameManager 处理加载失败逻辑 |
| 6 | 玩家在切换过渡期间退出站台（进入列车） | 切换中止，列车场景正常加载，下一站在新站点重新开始 |
| 7 | 假异常触发时玩家正在验证规则 | 假异常不激活异常规则，玩家验证结果基于正常状态 |
| 8 | 快速连续进入/离开站点（加载抖动） | 加载去抖：站点加载后 2 秒内不启动计时器 |
| 9 | 玩家在切换瞬间拾取物品 | 物品拾取在切换前完成则成功，切换中则取消拾取 |
| 10 | 站点配置缺少 StationAnomalyConfig | 使用默认配置（120-180 秒触发，无假异常），记录警告日志 |
| 11 | 网络延迟导致 RPC 丢失 | RPC 使用 Reliable 模式，Photon 保证至少一次送达 |
| 12 | 玩家故意在门口卡住不进入站点 | 计时器在玩家进入站点后才启动（OnStationLoaded 事件触发） |

## 依赖关系

### 上游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 站点数据 #14 | StationAnomalyConfig 配置（触发时间、假异常、正常/异常状态参数） | `StationData.anomalyConfig` |
| 游戏状态管理 #22 | 游戏状态查询（仅在 Playing 状态下运行计时器） | `GameManager.CurrentState` |

### 下游依赖（本系统被依赖）

| 系统 | 依赖内容 | 事件/接口 |
|------|---------|----------|
| 异常检测 #1 | 查询当前状态和激活的异常类型 | `AnomalyEvents.SwitchComplete`, `GetCurrentState()` |
| 规则怪谈 #3 | 异常状态激活异常规则 | `AnomalyEvents.SwitchComplete` |
| 实体系统 #4 | 异常状态激活实体 AI | `AnomalyEvents.SwitchComplete` |
| 理智系统 #6 | 异常状态加速理智下降 | `AnomalyEvents.SwitchComplete`, `GetAnomalyIntensity()` |
| 谜题系统 #8 | 异常状态改变谜题条件 | `AnomalyEvents.SwitchComplete` |
| 站点生成 #13 | 切换场景物件（出口、灯光） | `AnomalyEvents.SwitchBegin`, `SwitchComplete` |
| 可读物品 #15 | 切换物品内容（文字变化） | `AnomalyEvents.SwitchComplete` |
| 环境音效叙事 #16 | 切换音频内容 | `AnomalyEvents.SwitchBegin` |
| 恐怖导演 #21 | 调整恐怖曲线 | `AnomalyEvents.PreSwitch`, `SwitchComplete` |
| 告示牌UI #30 | 更新显示内容 | `AnomalyEvents.SwitchComplete` |
| 后处理系统 #31 | 视觉效果切换 | `AnomalyEvents.SwitchBegin` |

### 接口契约

```csharp
public interface IAnomalySwitching
{
    // 查询当前站点异常状态（按站点 ID 查询）
    AnomalyState GetCurrentState(string stationId);

    // 查询当前站点异常状态（无参重载，返回当前已加载站点的状态）
    // 供恐怖导演、理智系统等在单站点上下文中直接调用
    AnomalyState GetCurrentState();

    // 查询当前异常强度 (0-1)
    float GetAnomalyIntensity(string stationId);

    // 查询当前激活的异常类型
    AnomalyType[] GetActiveAnomalies(string stationId);

    // 查询距离切换发生的时间（供 UI 显示）
    float GetTimeSinceSwitch(string stationId);

    // 注册切换回调（替代 EventBus 的强类型方式）
    void RegisterSwitchListener(string stationId, System.Action<AnomalySwitchData> callback);
}
```

## 调节旋钮

| 旋钮 | 类型 | 范围 | 默认值 | 影响 |
|------|------|------|--------|------|
| `anomalyTriggerMinTime` | float | 60-300 | 90 | 最短触发时间。太短→玩家没时间阅读规则；太长→紧张感消散 |
| `anomalyTriggerMaxTime` | float | 120-600 | 180 | 最长触发时间。与 minTime 的差值决定随机范围 |
| `transitionDurationMin` | float | 0.5-2.0 | 1.0 | 最短过渡时长。太短→玩家注意不到变化 |
| `transitionDurationMax` | float | 1.5-5.0 | 3.0 | 最长过渡时长。太长→等待无聊 |
| `anomalyIntensityRampTime` | float | 10-60 | 30 | 异常强度从 0 到 1 的时间（秒） |
| `falseAnomalyProbability` | float | 0-1 | 0.3 | 假异常概率。太高→玩家不再警觉；太低→浪费设计 |
| `falseAnomalyDuration` | float | 2-8 | 4 | 假异常持续时间（秒） |
| `preSwitchFlashCount` | int | 1-5 | 2 | 预兆灯光闪烁次数 |
| `preSwitchFlashInterval` | float | 0.1-0.5 | 0.25 | 预兆闪烁间隔（秒） |
| `timerPauseOnPause` | bool | true/false | false | 暂停时是否暂停计时器。false = 恐怖不会因为暂停而停止 |
| `allowReentry` | bool | true/false | false | 离开站点再进入时是否重置状态。false = 异常状态保持 |
| `switchInterruptsInteraction` | bool | true/false | true | 切换时是否中断玩家交互 |

## 视觉/音频

### 视觉效果（切换期间）

| 效果 | 正常→异常 | 控制参数 |
|------|----------|---------|
| 灯光颜色 | 白色/暖色 → 青绿色/冷色 | `lightColorTint`, 渐变时长 |
| 灯光强度 | 1.0 → 0.4-0.7 | `lightIntensityMultiplier` |
| 灯光闪烁 | 不闪烁 → 低频闪烁 | `flickerFrequency`, `flickerAmplitude` |
| 雾气 | 无 → 中等密度 | `fogDensity` |
| 空间扭曲 | 无 → 轻微 | `spatialDistortion`（走廊微弯、天花板微低） |
| 色差后处理 | 无 → 轻微色差 | URP Color Adjust |
| 暗角 | 无 → 中等暗角 | URP Vignette |

### 音频效果

| 阶段 | 音效 | FMOD 事件 |
|------|------|----------|
| 预兆 | 灯泡嗡鸣声变调 | `anomaly/pre_switch_buzz` |
| 过渡开始 | 低频隆隆声 + 金属摩擦 | `anomaly/switch_begin` |
| 过渡中 | 广播杂音渐强 | `anomaly/broadcast_distortion` |
| 切换完成 | 沉闷的"咚"声 + 回音 | `anomaly/switch_complete` |
| 异常持续 | 环境音轨切换（正常→异常版本） | 由音频管理系统处理 |
| 假异常 | 短暂杂音后恢复 | `anomaly/false_anomaly` |

## UI 需求

| UI 元素 | 说明 |
|---------|------|
| 无显式切换提示 | **设计决策**：不显示"异常已激活"等文字提示。恐怖感来自玩家自己发现变化 |
| 广播文字叠加 | 如果广播内容在 UI 上显示文字（字幕），切换后文字显示为乱码/倒放 |
| 告示牌内容更新 | 告示牌 UI 在切换后更新显示内容（规则变化、文字扭曲） |
| 地图标记变化 | 如果有小地图，出口标记在切换后消失或移动 |

**不做的 UI**：
- 不做切换进度条
- 不做异常强度指示器
- 不做"距离切换还有 X 秒"倒计时

这些信息应该由玩家通过观察环境来推断，而非 UI 告知。

## 验收标准

| # | 标准 | 验证方法 |
|---|------|---------|
| AC-1 | 站点加载后，计时器在配置的时间范围内触发切换 | 自动化测试：加载站点，等待 maxTime，验证状态为 Abnormal |
| AC-2 | 切换对所有连接的客户端同步生效（延迟 < 100ms） | 多人测试：Host 切换，验证 Client 在 100ms 内收到状态变化 |
| AC-3 | 假异常在配置的概率范围内触发，且不进入 Abnormal 状态 | 统计测试：运行 1000 次，验证假异常频率在 `probability ± 5%` |
| AC-4 | 切换过渡期间玩家交互被中断 | 手动测试：在交互过程中触发切换，验证交互取消 |
| AC-5 | 下游系统正确响应切换事件 | 集成测试：订阅事件的 mock 系统在切换后收到正确数据 |
| AC-6 | 切换后异常强度从 0 渐变到 1 | 自动化测试：切换后每秒采样强度值，验证单调递增 |
| AC-7 | 断线重连的玩家收到正确的站点状态 | 多人测试：Client 断线重连，验证站点状态与 Host 一致 |
| AC-8 | 游戏暂停时计时器行为符合配置（默认不暂停） | 手动测试：暂停游戏，等待，恢复后验证计时器仍在运行 |

## 开放问题

| # | 问题 | 选项 | 当前倾向 |
|---|------|------|---------|
| Q1 | 切换后是否可以"修复"异常？（如找到开关恢复灯光） | A) 不可修复，异常是永久的；B) 部分可修复（灯光可恢复，出口不可） | A — 简化设计，强化"不可逆"的恐怖感 |
| Q2 | 多站点时，异常状态是否跨站传播？ | A) 每站独立；B) 后续站点的异常触发时间更短（累积效应） | B — 与难度递增一致，但需要难度管理系统配合 |
| Q3 | 切换时是否暂停游戏时间（冻结玩家）？ | A) 不暂停，玩家可自由移动；B) 短暂冻结（0.5秒）强调切换 | A — 恐怖感来自"世界在变而你在其中" |
| Q4 | 是否支持"玩家触发"的异常切换作为可选模式？ | A) 仅时间触发；B) 支持混合模式（时间+行为） | A — MVP 保持简单，Phase 2 可扩展 |
| Q5 | 假异常的视觉/听觉效果是否与真异常完全相同？ | A) 完全相同（玩家无法区分）；B) 有微妙差异（细心玩家可发现） | A — 不确定性是核心恐怖感来源 |
| Q6 | 切换过渡期间是否允许玩家使用物品？ | A) 允许（只锁定交互）；B) 不允许（冻结所有输入） | A — 最小限制原则 |

---

### 脚注
- 咨询了 art-director：切换视觉效果建议使用 URP Volume Profile Blend 实现平滑过渡，避免硬切。灯光变化是最强的异常信号，应优先于其他效果。
- 咨询了 audio-director：过渡音效建议使用 FMOD 的参数化事件（Snapshot），通过一个 `anomalyIntensity` 参数控制所有音频变化的混合权重。
- 咨询了 technical-director：多人同步使用 Photon RPC Reliable 模式即可，切换频率极低（每站 1 次）不构成带宽压力。计时器只在 Host 运行避免同步漂移。
- 咨询了 gameplay-programmer：假异常机制应独立于真异常系统运行，避免状态污染。建议使用单独的 Coroutine 管理假异常生命周期。
