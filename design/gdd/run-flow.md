# 单局流程系统 (Run Flow) — GDD

> **系统编号**: #23
> **层级**: Layer 2（依赖游戏状态管理 #22、站点生成 #13、难度管理 #24）
> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **Phase**: Phase 3 基础（完整结算 Phase 4）

---

## 1. 概述

**单局流程系统**管理一局完整游戏的生命周期——从玩家在大厅点击"开始"到最终胜利或失败的全部过程。每局游戏由 5 个站点组成，难度逐站递增：教学站引入基本机制，中间三站逐步加入新实体和更复杂的规则，最终站是全机制综合考验。单局时长目标 50-80 分钟，由站点内的探索时长和可选的全局倒计时共同控制。RunManager 作为流程控制器，协调站点生成、难度管理、游戏状态管理三个上游系统，确保每局游戏有清晰的起点、节奏和终点。

## 2. 玩家体验

**情感锚点**：一局游戏是一趟不可逆的列车旅程——每到一站，车门打开，外面的世界比上一站更暗、更安静、更不对劲。你唯一能做的就是下车、活下来、回到车上。

**完整体验弧线**：

```
情绪:  平静 → 好奇 → 紧张 → 恐惧 → 绝望/释然
站点:  ████   ████   ████   ████   ████
       教学    简单    中等    困难    Boss
       ───────────────────────────────────→ 时间
       10-15min 每站                    50-80min
```

**开场序列**（游戏开始的前 60 秒）：玩家从大厅进入游戏后，画面渐黑，地铁车厢内景浮现。荧光灯嗡鸣、刹车声、车门关闭——不可逆的出发。广播播报："下一站：回声巷。"这是教学站，规则最简单，玩家学习基本操作：移动、交互、阅读规则、使用手电筒。

**中段体验**（第 2-4 站）：每站结束回到车厢时，玩家有短暂的安全窗口整理资源、讨论策略。但车厢内的环境也在微妙变化——灯光偶尔闪烁、广播偶尔失真。这种"安全空间逐渐不安全"的设计维持持续的不安感。

**高潮与终结**（第 5 站）：Boss 站是全机制综合考验——三种实体同时出现，规则最复杂，倒计时最紧迫。胜利条件是全员到达终点并登上列车。失败条件是全员理智崩溃或被实体捕获。无论胜败，一局结束后的结算画面展示统计数据，然后返回大厅准备下一局。

## 3. 详细设计

### 3.1 站点流程

**RunPhase 枚举**：

```csharp
public enum RunPhase
{
    PreRun,         // 大厅→游戏的过渡序列
    StationIntro,   // 列车到站，广播播报，车门打开
    Exploring,      // 站点内探索
    StationOutro,   // 广播提示返回，倒计时收尾
    Transition,     // 站间列车行驶（安全窗口）
    PostRun         // 结算画面
}
```

**5 站结构**：

| 站序 | 难度标签 | 时长目标 | 实体配置 | 规则复杂度 | 特殊机制 |
|------|---------|---------|---------|-----------|---------|
| 第 1 站 | Tutorial | 10-12 min | 仅注视者（1 只） | 简单（3-4 条规则） | 强制引导、无倒计时 |
| 第 2 站 | Easy | 10-13 min | 注视者（1-2 只） | 中等（4-5 条规则） | 引入倒计时（宽松） |
| 第 3 站 | Medium | 12-15 min | 注视者 + 模仿者 | 中等（5-6 条规则） | 引入矛盾规则 |
| 第 4 站 | Hard | 12-15 min | 注视者 + 模仿者 + 追猎者 | 复杂（6-7 条规则） | 紧凑倒计时 |
| 第 5 站 | Boss | 15-20 min | 三种实体同时 | 复杂（7-8 条规则） | 全机制综合 |

**站点生命周期**（状态机）：

```
StationIntro（15-20s）
    │  广播报站 → 车门打开动画 → 站台可见
    ▼
Exploring（主要阶段）
    │  玩家自由探索，解谜，收集资源
    │  实体 AI 按难度配置激活
    │  规则系统生效
    ▼
StationOutro（倒计时阶段）
    │  广播："列车即将到站" → 倒计时开始
    │  玩家必须在倒计时内返回车厢
    │  倒计时结束 → 未上车的玩家被判定为"滞留"
    ▼
Transition（30-60s）
    │  列车行驶，车厢内安全窗口
    │  玩家可整理资源、讨论策略
    │  难度管理器更新下一站参数
    ▼
（循环至下一站 or PostRun）
```

**Phase 3 基础实现 vs Phase 4 完整实现**：

| 功能 | Phase 3 | Phase 4 |
|------|---------|---------|
| 5 站固定流程 | 实现 | 保持 |
| 站间过渡 | 简单淡入淡出 | 完整车厢场景 + 环境变化 |
| 结算画面 | 基础统计 | 完整数据 + 成就解锁 |
| 倒计时 | 固定值 | 随难度动态调整 |
| 站点选择 | 固定顺序 | 可能支持分支路线（开放问题） |

### 3.2 胜利/失败判定

**胜利条件**：

```
所有存活玩家在第 5 站的 StationOutro 倒计时结束前
进入车厢区域（Collider 触发）
→ RunPhase.PostRun → GameManager.TransitionTo(Victory)
```

- 不要求全员存活——只要至少 1 名玩家在第 5 站终点上车即为胜利
- 死亡的玩家在结算画面中显示为"滞留"

**失败条件**（满足任一即触发）：

| 失败条件 | 触发逻辑 | 判定时机 |
|---------|---------|---------|
| 全队理智崩溃 | 所有玩家 Sanity ≤ 0 | 实时检测 |
| 全队被实体捕获 | 所有玩家处于 Captured 状态 | 实时检测 |
| 站点内全员滞留 | 倒计时结束时无玩家在车厢内 | StationOutro 结束时 |

**失败流程**：

```
失败条件触发
    → RunManager 发布 RunEvents.RunFailed
    → GameManager.TransitionTo(GameOver)
    → 播放失败动画/音效
    → 显示结算画面（失败版本）
```

**部分失败处理**：
- 如果部分玩家滞留但至少 1 人上车 → 游戏继续，滞留玩家变为旁观者
- 旁观者可以观看但不能交互，直到下一局开始
- 如果所有上车玩家后续全部崩溃/死亡 → 立即判定失败

### 3.3 进度追踪

**RunState 数据结构**：

```csharp
public class RunState
{
    public int CurrentStationIndex;      // 0-4
    public RunPhase CurrentPhase;
    public float StationTimer;           // 当前站已用时
    public float CountdownTimer;         // 倒计时剩余
    public float TotalRunTime;           // 总用时
    public int AlivePlayerCount;         // 存活玩家数
    public Dictionary<int, StationResult> StationResults; // 每站结果
    public bool IsCountdownActive;       // 倒计时是否启用
}

public class StationResult
{
    public int StationIndex;
    public float TimeSpent;
    public int PlayersEntered;           // 进入站点的玩家数
    public int PlayersExited;            // 离开站点（上车）的玩家数
    public int AnomaliesDetected;        // 检测到的异常数
    public int RulesViolated;            // 违反的规则数
    public int EntitiesEncountered;      // 遭遇的实体数
}
```

**RunEvents 事件定义**：

```csharp
public static class RunEvents
{
    public const string RunStarted          = "Run.Started";
    public const string StationEntered      = "Run.StationEntered";      // 携带 stationIndex
    public const string StationCompleted    = "Run.StationCompleted";    // 携带 stationIndex + StationResult
    public const string CountdownStarted    = "Run.CountdownStarted";   // 携带 duration
    public const string CountdownTick       = "Run.CountdownTick";      // 携带 remainingTime
    public const string CountdownEnded      = "Run.CountdownEnded";
    public const string PlayerStranded      = "Run.PlayerStranded";     // 携带 playerId
    public const string TransitionStarted   = "Run.TransitionStarted"; // 携带 fromStation, toStation
    public const string RunCompleted        = "Run.Completed";          // 胜利
    public const string RunFailed           = "Run.Failed";             // 携带 failReason
    public const string RunAborted          = "Run.Aborted";            // Host 强制退出
}
```

**站点进度指示**：

- HUD 显示当前站序（如 "3/5"）和站名
- 倒计时阶段显示倒计时数字 + 警告音效
- 站间过渡显示地铁线路图进度

## 4. 公式

### 4.1 单站时长预算

**目标**：控制单局总时长在 50-80 分钟范围内。

```
T_station = T_base + T_exploration × N_players_factor + T_countdown
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| T_station | float | 10-20 min | 单站总时长 |
| T_base | float | 3-5 min | 固定开销（到站动画、广播、规则阅读） |
| T_exploration | float | 7-12 min | 探索阶段基准时长 |
| N_players_factor | float | 0.8-1.2 | 玩家数量调整因子（1人=0.8, 2人=0.9, 3人=1.0, 4人=1.1）。仅支持整数玩家数（1-4），不支持小数。使用 `Mathf.RoundToInt(Mathf.Clamp(playerCount, 1, 4))` |
| T_countdown | float | 0-3 min | 倒计时时长（教学站为 0） |

**输出范围**：单站 10-20 分钟，5 站合计 50-80 分钟。

**工作示例**（第 3 站，3 人游戏）：
- T_base = 4 min
- T_exploration = 10 min
- N_players_factor = 1.0（3 人）
- T_countdown = 2 min
- T_station = 4 + 10 × 1.0 + 2 = **16 分钟**

### 4.2 倒计时时长

```
T_countdown(i) = T_countdown_base × D_countdown_mult(i)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| T_countdown(i) | float | 60-300 s | 第 i 站的倒计时时长 |
| T_countdown_base | float | 120-180 s | 基础倒计时时长（调节旋钮） |
| D_countdown_mult(i) | float | 0.0-1.5 | 第 i 站的难度系数（由难度管理系统 #24 提供） |

**难度系数参考值**：

| 站序 i | D_countdown_mult | 倒计时时长（基准 150s） |
|--------|-----------------|----------------------|
| 1 (Tutorial) | 0.0 | 无倒计时 |
| 2 (Easy) | 1.2 | 180s (3 min) |
| 3 (Medium) | 1.0 | 150s (2.5 min) |
| 4 (Hard) | 0.8 | 120s (2 min) |
| 5 (Boss) | 0.7 | 105s (1.75 min) |

**输出范围**：0（无倒计时）到 300s（5 分钟），由调节旋钮限制上限。

**工作示例**（第 4 站，基准 150s）：
- T_countdown(4) = 150 × 0.8 = **120 秒**

### 4.3 站间过渡时长

```
T_transition = T_transition_base + T_resource_check
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| T_transition | float | 30-90 s | 站间过渡总时长 |
| T_transition_base | float | 20-40 s | 基础过渡时长（列车行驶动画） |
| T_resource_check | float | 10-50 s | 资源整理窗口（玩家可在此期间操作） |

**输出范围**：30-90 秒，确保玩家有足够时间整理但不会拖沓。

**工作示例**：
- T_transition_base = 30 s
- T_resource_check = 20 s
- T_transition = 30 + 20 = **50 秒**

### 4.4 全局剩余时间（可选模式）

当启用全局倒计时时，额外施加一个跨站的总时间限制：

```
T_global_remaining = T_global_total - T_elapsed
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| T_global_remaining | float | 0-4800 s | 全局剩余时间 |
| T_global_total | float | 3600-4800 s | 全局总时间（60-80 分钟） |
| T_elapsed | float | 0+ | 已消耗时间（包含所有站点 + 过渡） |

**输出范围**：0 到 T_global_total。当 T_global_remaining ≤ 0 时，当前站点的倒计时立即触发（即使在 Tutorial 站）。

**工作示例**（全局总时间 72 分钟，已用 45 分钟）：
- T_global_remaining = 4320 - 2700 = **1620 秒（27 分钟）**

## 5. 边界情况

| # | 边界情况 | 触发条件 | 处理策略 |
|---|---------|---------|---------|
| 1 | **倒计时结束时玩家在站点边缘** | 玩家站在车厢门口但未进入触发区 | 倒计时最后 5 秒增加车门闪烁提示 + 音效警告；判定区域略微扩大（0.5m 容差） |
| 2 | **全员在倒计时前主动返回车厢** | 所有玩家提前完成探索并上车 | 跳过 StationOutro 剩余时间，直接进入 Transition；记录"提前完成"标记用于结算统计 |
| 3 | **Host 断线** | 房主在单局进行中断线 | 尝试 Host Migration（Photon 内置）；若迁移失败 → 所有客户端收到 RunAborted，返回主菜单 |
| 4 | **客户端断线后重连** | 非 Host 玩家断线后重新加入 | 若仍在同一站 → 重生在车厢内，保留背包和理智；若已进入下一站 → 重生在新站车厢内 |
| 5 | **全队在 Transition 期间崩溃** | 站间过渡时所有玩家理智归零 | 理智系统在 Transition 期间冻结更新（车厢为安全空间）；仅在 Exploring 阶段消耗理智 |
| 6 | **第 5 站胜利后有人未上车** | Boss 站胜利但有玩家滞留 | 滞留玩家显示"滞留"结局动画，但整局仍判定为胜利；结算画面分别展示 |
| 7 | **连续快速重开** | 玩家失败后立即点击重新开始 | RunManager 在 PostRun 结束后才允许新 Run；防止状态残留；至少等待 2 秒冷却 |
| 8 | **单人游戏的平衡** | 仅 1 名玩家进行游戏 | 时长因子 N_players_factor = 0.8 减少探索时长；实体数量减半；倒计时延长 20% |
| 9 | **暂停期间的倒计时** | 多人游戏中 Host 暂停 | 倒计时暂停（Time.timeScale = 0 时自然停止）；客户端显示"Host 已暂停"提示 |
| 10 | **站点生成失败** | 程序化生成返回无效布局 | 重试最多 3 次；若仍失败 → 使用该难度的备用固定模板；记录错误日志 |
| 11 | **玩家在站点内永久卡住** | 玩家被困在几何体中无法移动 | 检测 30 秒无位移 → 提示"使用卡住脱离"；执行后传送到最近的安全点 |
| 12 | **第 1 站教学被跳过** | Host 在设置中选择跳过教学 | 直接进入第 2 站；第 1 站的 StationResult 标记为 Skipped |

## 6. 依赖关系

### 上游依赖

| 系统 | 依赖类型 | 接口契约 |
|------|---------|---------|
| 游戏状态管理 (22) | 硬依赖 | 查询 `GameManager.CurrentState` 判断是否在 Playing 状态；调用 `GameManager.TransitionTo(GameOver/Victory)` 触发结束；订阅 `StateChanged` 响应暂停/恢复 |
| 站点生成 (13) | 硬依赖 | 调用 `StationGenerator.GenerateStation(stationIndex, difficulty)` 生成站点；接收生成完成回调；查询站点布局数据（车厢位置、出口位置） |
| 难度管理 (24) | 硬依赖 | 查询 `DifficultyManager.GetConfig(stationIndex)` 获取每站的实体配置、规则数量、倒计时系数；在站间过渡时调用 `DifficultyManager.AdvanceToNextStation()` |

### 下游被依赖

| 系统 | 依赖类型 | 数据接口 |
|------|---------|---------|
| 玩家HUD (26) | 软依赖 | 订阅 `RunEvents` 获取当前站序、倒计时、进度信息用于显示 |
| 恐怖导演 (21) | 软依赖 | 查询 `RunState.CurrentStationIndex` 和 `RunState.CurrentPhase` 调整恐怖节奏 |
| 实体系统 (4) | 软依赖 | 查询当前站的实体配置（由难度管理提供，RunManager 传递） |
| 存档系统 (25) | 软依赖 | RunManager 在 `RunCompleted`/`RunFailed` 时触发结算数据保存 |
| 音频管理 (20) | 软依赖 | 订阅 `RunEvents` 切换站点对应的环境音和 BGM |

### 事件接口汇总

**RunManager 发布**：

| 事件 | 携带数据 | 订阅者 |
|------|---------|--------|
| `Run.Started` | runSeed, playerCount | 恐怖导演, 存档系统 |
| `Run.StationEntered` | stationIndex, difficultyConfig | 实体系统, 恐怖导演, 音频管理 |
| `Run.StationCompleted` | stationIndex, StationResult | 存档系统, 难度管理 |
| `Run.CountdownStarted` | duration | 玩家HUD, 音频管理 |
| `Run.CountdownTick` | remainingTime | 玩家HUD |
| `Run.CountdownEnded` | — | 实体系统（清理） |
| `Run.TransitionStarted` | fromStation, toStation | 音频管理, 恐怖导演 |
| `Run.Completed` | RunState | 存档系统, 游戏状态管理 |
| `Run.Failed` | failReason | 存档系统, 游戏状态管理 |
| `Run.Aborted` | reason | 游戏状态管理 |

**RunManager 订阅**：

| 事件 | 来源 | 行为 |
|------|------|------|
| `Game.StateChanged` | 游戏状态管理 (22) | 暂停/恢复流程计时器 |
| `Player.SanityCollapsed` | 理智系统 (6) | 检查是否全员崩溃 |
| `Player.Captured` | 实体系统 (4) | 检查是否全员被捕获 |
| `Station.GenerationComplete` | 站点生成 (13) | 站点就绪，进入 Exploring |

## 7. 调节旋钮

| 旋钮 | 类型 | 默认值 | 范围 | 说明 |
|------|------|--------|------|------|
| `countdownEnabled` | bool | true | true/false | 是否启用站点倒计时（关闭后仅靠全局时间控制节奏） |
| `countdownBaseTime` | float | 150s | 60-300s | 倒计时基准时长 |
| `globalTimerEnabled` | bool | false | true/false | 是否启用全局倒计时（Phase 4 功能） |
| `globalTimerTotal` | float | 4320s (72min) | 3600-4800s | 全局倒计时总时长 |
| `transitionDuration` | float | 45s | 20-90s | 站间过渡时长 |
| `tutorialSkipAllowed` | bool | false | true/false | 是否允许跳过教学站 |
| `stationCount` | int | 5 | 3-7 | 单局站点数量（扩展用，当前固定 5） |
| `playerCountTimeFactor` | curve | 见 4.1 | 0.6-1.5 | 玩家数量对时长的影响曲线 |
| `countdownWarningTime` | float | 30s | 10-60s | 倒计时开始播放警告音效的提前量 |
| `strandedPlayerMode` | enum | Spectator | Spectator/Respawn/Disconnect | 滞留玩家的处理方式 |
| `autoProgressDelay` | float | 5s | 2-15s | 全员上车后自动进入下一站的等待时间 |
| `reconnectWindow` | float | 120s | 30-300s | 断线重连的有效窗口 |

## 8. 视觉/音频需求

### 站点过渡视觉效果

| 阶段 | 视觉效果 | 音频效果 |
|------|---------|---------|
| StationIntro | 画面从黑渐亮（1.5s），车门打开动画，站台灯光亮起 | 刹车声 → 车门气压声 → 广播报站 → 荧光灯嗡鸣 |
| Exploring | 正常游戏画面，后处理随理智变化 | 站点主题环境音（由恐怖导演控制） |
| StationOutro | 画面边缘红色脉冲（倒计时警告），车门区域灯光闪烁 | 广播"列车即将到站" → 倒计时滴答声（渐快）→ 最后 10 秒警报 |
| Transition | 车窗外漆黑隧道，车厢灯光微闪，画面轻微摇晃 | 列车行驶声（低频）→ 车厢内安静环境音 → 下一站预告广播 |
| PostRun | 胜利：画面渐亮暖色调 / 失败：画面扭曲噪点渐暗 | 胜利：到站广播 + 车门声 / 失败：沉默 2s + 低频嗡鸣 |

### 倒计时视觉指示

- **HUD 数字**：大字体显示剩余秒数，最后 30 秒变红
- **车门区域**：车门灯光闪烁频率随倒计时加快
- **屏幕边缘**：红色渐变脉冲（最后 30 秒开始）
- **手部动画**：玩家手部轻微颤抖（最后 15 秒）

### 站间过渡视觉

- 车窗外：纯黑隧道 + 偶尔闪过的灯光条纹
- 车厢内：灯光偶尔闪烁，广播播报下一站信息
- UI：地铁线路图显示当前位置，已通过站点标记为绿色

## 9. UI 需求

### HUD 元素（游戏内常驻）

| 元素 | 位置 | 内容 | 显示时机 |
|------|------|------|---------|
| 站序指示器 | 左上角 | "3/5 · 无名广场" | Exploring / StationOutro |
| 倒计时数字 | 屏幕上方中央 | "02:15" | StationOutro |
| 倒计时进度条 | 屏幕顶部 | 橙→红渐变条 | StationOutro |
| 队友状态 | 左侧竖排 | 名字 + 存活/滞留/崩溃图标 | 全程 |
| 阶段提示 | 屏幕中央（淡入淡出） | "下一站：回声巷" | StationIntro / Transition |

### 结算画面（PostRun）

**胜利结算**：

| 区域 | 内容 |
|------|------|
| 标题 | "逃离成功" + 大字体 |
| 统计 | 总时长、通过站点数、检测异常数、违反规则数、使用资源数 |
| 每站摘要 | 每站的用时、存活人数、评分（S/A/B/C） |
| 滞留玩家 | 显示滞留玩家名字 + "未能上车" |
| 按钮 | "再来一局" / "返回大厅" |

**失败结算**：

| 区域 | 内容 |
|------|------|
| 标题 | "全员滞留" / "理智崩溃" / "被捕获" |
| 统计 | 同胜利结算 |
| 失败原因 | 详细说明失败发生在哪一站、什么原因 |
| 按钮 | "重新挑战" / "返回大厅" |

### 过渡画面 UI

| 阶段 | UI 元素 |
|------|--------|
| StationIntro | 站名大字 + 站点规则预览（3 秒） |
| Transition | 地铁线路图 + 站点进度 + "整理资源" 提示 |
| PostRun 进入 | 淡入结算面板，背景为车厢内景 |

## 10. 验收标准

**GIVEN** 4 人游戏 **WHEN** 点击开始 **THEN** RunManager 正确初始化 RunState，发布 RunStarted 事件，进入第 1 站 StationIntro

**GIVEN** 第 1 站（Tutorial）**WHEN** 玩家完成探索 **THEN** 无倒计时，玩家可自由返回车厢，全员上车后自动进入 Transition

**GIVEN** 第 2 站（Easy）**WHEN** StationOutro 开始 **THEN** 倒计时正确启动，HUD 显示倒计时数字，倒计时结束时未上车玩家被判定为滞留

**GIVEN** 4 人游戏中 **WHEN** 1 名玩家在第 3 站滞留 **THEN** 该玩家变为旁观者，其余 3 人继续进入第 4 站

**GIVEN** 全队在第 4 站 **WHEN** 所有玩家理智归零 **THEN** RunManager 发布 RunFailed 事件，GameManager 转换到 GameOver 状态，显示失败结算画面

**GIVEN** 玩家到达第 5 站终点 **WHEN** 至少 1 名玩家上车 **THEN** RunManager 发布 RunCompleted 事件，GameManager 转换到 Victory 状态，显示胜利结算画面

**GIVEN** Host 断线 **WHEN** Photon Host Migration 成功 **THEN** 新 Host 接管 RunManager，流程继续不中断

**GIVEN** 单人游戏 **WHEN** 进入任意站点 **THEN** 时长因子为 0.8，实体数量减半，倒计时延长 20%

**GIVEN** 全员提前返回车厢 **WHEN** 倒计时仍在进行 **THEN** 跳过剩余倒计时，直接进入 Transition

**GIVEN** 站点生成失败 **WHEN** 连续 3 次重试均失败 **THEN** 使用备用固定模板，记录错误日志，游戏不崩溃

## 11. 开放问题

| # | 问题 | 影响 | 建议 |
|---|------|------|------|
| 1 | **站点顺序是否固定？** | 固定顺序便于叙事节奏控制，但随机顺序增加复玩性 | Phase 3 固定顺序，Phase 4 考虑"线路分支"模式（类似杀戮尖塔的路径选择） |
| 2 | **全局倒计时是否默认启用？** | 全局时间压力增加紧张感，但可能让新手感到挫败 | 默认关闭，作为高级选项；或仅在难度 ≥ Medium 时启用 |
| 3 | **站间过渡是否允许玩家互相交换物品？** | 允许交换促进合作策略，不允许增加资源管理压力 | 建议允许——车厢是安全空间，交换物品符合"整理准备"的情感 |
| 4 | **滞留玩家是否应该有机会被"救援"？** | 增加合作深度，但增加系统复杂度 | Phase 3 不实现（旁观者模式），Phase 4 可考虑"救援任务"机制 |
| 5 | **第 5 站是否应该有"逃离"分支结局？** | 多结局增加叙事深度和复玩性 | Phase 3 仅胜利/失败两种结局，Phase 4 可加入分支（如"全员存活"特殊结局） |
| 6 | **站点内是否允许保存/检查点？** | Roguelike 通常不允许，但 50-80 分钟一局可能太长 | 不允许中途保存（Roguelike 核心）；但可考虑"休息站"机制（每 2 站有一次长过渡） |
| 7 | **断线重连后是否恢复之前的理智值？** | 恢复对重连玩家公平，不恢复保持紧张感 | 建议恢复断线时的理智值——断线不是玩家的错 |
| 8 | **单局流程是否支持"续局"？** | 即失败后从第 3 站继续而非从头开始 | Roguelike 精神不支持续局；但可考虑"检查点模式"作为辅助功能（无障碍选项） |
