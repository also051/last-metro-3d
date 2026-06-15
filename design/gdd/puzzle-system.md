# 谜题系统 (Puzzle System) — 系统 #8

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 悬疑探索（环境线索推理）、都市怪谈（站点主题关联）
> **层**: Layer 2 — Feature（上游：交互系统 #11、站点生成 #13、异常切换 #2）

## 概述

**谜题系统**管理站点中的谜题装置——密码锁、电路谜题、符号匹配。它们是前进的障碍：你必须找到线索、推理答案、操作装置，才能打开通往下一区域的门。异常状态下，谜题的线索和答案可能发生变化——你刚才读到的密码可能已经不是正确答案了。

**玩家感知**：你在一个紧锁的设备房门前停下，旁边墙上贴着一张泛黄的告示，上面写着"值班密码：本日日期"。你环顾四周，找到一个日历——3月15日。你输入 0315，门开了。但如果你在异常状态下，日历上的日期可能变了，而你输入的 0315 触发了警报。谜题考验的是观察力和推理能力，而异常状态考验的是你是否信任自己的记忆。

## 玩家体验

**情感锚点**：找到密码的那一刻——你在一个混乱的站台里搜索线索，终于在一张便签上发现了关键数字。输入密码，门"咔嗒"一声打开。这种小小的胜利感在恐怖环境中格外珍贵。

**操作节奏**：
- **发现**：看到谜题装置，意识到需要线索
- **搜索**：在环境中寻找线索（文字、符号、数字）
- **推理**：将线索与谜题关联（密码是什么？符号怎么排列？）
- **操作**：在装置上输入答案
- **验证**：答案正确→门打开；答案错误→惩罚（噪音、理智下降）

**涌现玩法**：
- 异常状态下密码变化 → 玩家必须回去重新查看线索 → 增加暴露时间
- 队友找到了线索但你不知道 → 语音交流变得关键
- 错误惩罚制造紧张 → 不能随便乱试 → 必须确认后再输入

## 详细设计

### 1. 核心规则

| 原则 | 说明 |
|------|------|
| **线索在环境中** | 所有谜题答案的线索都在站点环境中可找到，不需要外部知识 |
| **异常改变答案** | 异常状态下，答案和线索同时变化，新线索可被重新发现 |
| **错误有代价** | 输入错误答案触发惩罚（噪音、理智下降），防止暴力破解 |
| **进度门控** | 谜题解锁通往下一区域的门，不是可选奖励 |
| **单人可解** | 所有谜题单人可解，多人协作是加速而非必需 |

### 2. 谜题类型

#### 2.1 密码锁（Password Lock）

**玩法**：在环境中找到数字线索，输入正确密码开门。

**线索来源**：日历/时钟、告示牌/便签、广播内容、涂鸦/标记。

```csharp
[System.Serializable]
public class PasswordPuzzleConfig
{
    public string puzzleId;
    public string correctPassword;          // 正确密码（4 位数字）
    public string clueSourceId;             // 线索来源物件 ID
    public string abnormalPassword;         // 异常状态密码
    public string abnormalClueSourceId;     // 异常状态线索来源
    public int maxAttempts;                 // 最大尝试次数（0=无限）
    public float penaltyPerWrongAttempt;    // 每次错误的理智惩罚
}
```

#### 2.2 电路谜题（Circuit Puzzle）

**玩法**：连接电线/旋转管道，完成一条从起点到终点的通路。点击节点旋转方向。

**详细规则**：
- 网格由 N×N 个节点组成，每个节点有 4 个连接方向（上/下/左/右）
- 每个节点有预设的管道形状（直管、弯管、T 形管、十字管），初始旋转角度随机
- 玩家点击节点一次，该节点顺时针旋转 90°
- **完成判定**：从起点到终点存在一条连通路径（所有中间节点的管道方向正确连接）
- **部分正确反馈**：已连通的路径段亮起绿光，未连通的保持灰色
- 异常状态下：部分节点的管道形状改变（abnormalOverrides 覆盖），玩家需要重新旋转

```csharp
[System.Serializable]
public class CircuitPuzzleConfig
{
    public string puzzleId;
    public int gridSize;                    // 网格大小（3x3, 4x4）
    public CircuitNode[] nodes;             // 节点配置
    public CircuitNode[] abnormalOverrides; // 异常状态覆盖
}

[System.Serializable]
public class CircuitNode
{
    public int x, y;                        // 网格坐标
    public PipeShape shape;                 // 管道形状
    public int initialRotation;             // 初始旋转角度（0/90/180/270）
    public bool isStartNode;                // 是否为起点
    public bool isEndNode;                  // 是否为终点
}

public enum PipeShape
{
    Straight,   // 直管 — 连接对向两端（如上下或左右）
    Bend,       // 弯管 — 连接相邻两端（如上右）
    Tee,        // T形管 — 连接三端
    Cross       // 十字管 — 连接四端
}
```

#### 2.3 符号匹配（Symbol Matching）

**玩法**：在环境中找到符号序列，在装置上按正确顺序排列。

**详细规则**：
- 符号面板显示 N 个空槽位（对应序列长度）和一个符号池（可选符号）
- 玩家从符号池中选择符号，点击槽位放置
- 已放置的符号可以点击移除（放回符号池）
- **完成判定**：所有槽位填满且序列与 correctSequence 完全匹配
- **部分正确反馈**：位置正确的符号显示绿色边框，位置错误但存在于序列中的符号显示黄色边框，不在序列中的符号显示红色边框
- 异常状态下：correctSequence 变为 abnormalSequence，环境中的线索物件内容同步变化

```csharp
[System.Serializable]
public class SymbolPuzzleConfig
{
    public string puzzleId;
    public string[] correctSequence;        // 正确符号序列
    public string[] symbolPool;             // 可用符号池（含干扰符号）
    public string clueSourceId;             // 线索来源物件 ID
    public string[] abnormalSequence;       // 异常状态序列
}
```

### 3. 谜题状态

```csharp
public enum PuzzleState
{
    Locked,         // 未解锁（前置条件未满足）
    Available,      // 可交互
    InProgress,     // 正在操作中
    Solved,         // 已解决
    AbnormalChanged // 异常状态已改变（需要重新解）
}
```

### 4. 错误惩罚

| 谜题类型 | 错误惩罚 | 说明 |
|----------|---------|------|
| 密码锁 | 理智 -5 + 警告音效 | 防止暴力破解 |
| 电路谜题 | 理智 -2 / 次错误旋转 | 较轻惩罚，鼓励尝试 |
| 符号匹配 | 理智 -5 + 噪音 0.5 | 错误触发警报声 |

密码锁默认 5 次最大尝试，超过后锁定 30 秒。

## 公式

### 1. 暴力破解防护

```
总暴力破解时间 = (密码组合数 / maxAttempts) × (操作时间 + 锁定时间)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| 密码组合数 | int | 1000–999999 | 可能的密码总数（4位数字=10000, 5位=100000, 6位=1000000） |
| maxAttempts | int | 3–10 | 最大尝试次数后锁定 |
| 操作时间 | float | 2–5 | 输入一次密码的时间（秒） |
| 锁定时间 | float | 10–60 | 超过尝试次数后的锁定时间（秒） |

**Worked Example**（4 位密码，5 次尝试，30 秒锁定）：
- 密码组合数 = 10000, maxAttempts = 5, 操作时间 = 3s, 锁定时间 = 30s
- 总暴力破解时间 = (10000 / 5) × (3 + 30) = 2000 × 33 = 66000 秒 ≈ 18.3 小时

**异常状态下线索物件行为**：异常切换后，系统在 `clueRespawnDelay`（默认 5 秒）内生成异常状态的线索物件。新线索物件与原物件在同一位置（或附近），内容指向 abnormalPassword/abnormalSequence。玩家必须回去重新查看线索才能获得新答案。

### 2. 难度缩放

```
PuzzleDifficulty = BaseDifficulty × DifficultyMultiplier[stationDifficulty]
```

| 站点难度 | 倍率 | 效果 |
|----------|------|------|
| Tutorial | 0.6 | 3 位密码、2x2 电路、3 符号 |
| Easy | 0.8 | 4 位密码、3x3 电路、4 符号 |
| Medium | 1.0 | 4 位密码、3x3 电路、5 符号 |
| Hard | 1.2 | 5 位密码、4x4 电路、6 符号 |
| Boss | 1.5 | 6 位密码、4x4 电路、8 符号 |

### 3. 连续错误惩罚递增

```
SanityLoss = BasePenalty × (1 + consecutiveErrors × 0.2)
```

第 1 次：5；第 3 次：7；第 5 次：9。

## 边界情况

| # | 场景 | 处理方式 |
|---|------|---------|
| 1 | 异常切换发生在操作谜题时 | 中断操作，关闭 UI，状态变为 AbnormalChanged |
| 2 | 多人同时操作同一谜题 | Host 锁定，第一个交互的玩家获得操作权 |
| 3 | 线索物件在异常切换后被销毁 | 系统保证 5 秒内生成异常状态线索物件 |
| 4 | 玩家解决了谜题但没有通过门 | 谜题解决状态持久化，门保持解锁 |
| 5 | 电路谜题节点配置无效（无解） | 编辑器加载时检查连通性 |
| 6 | 符号序列长度超过符号池 | 编辑器验证 |
| 7 | 密码锁锁定期间断线 | Host 继续计时，重连后查询剩余时间 |
| 8 | 玩家记忆中的密码与异常状态不匹配 | 设计意图——必须回去重新查看 |
| 9 | 谜题装置在异常状态下外观变化 | 装置材质/颜色在切换时更新 |
| 10 | 谜题 UI 在异常切换时未关闭 | AnomalyEvents.SwitchComplete 强制关闭所有 UI |

## 依赖关系

### 上游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 交互系统 #11 | 谜题交互 | `IInteractable`, `InteractionEvents` |
| 站点生成 #13 | 谜题装置位置 | `StationLayoutConfig.puzzlePlacements` |
| 异常切换 #2 | 异常状态查询 | `AnomalyEvents.SwitchComplete` |
| 站点数据 #14 | 谜题配置 | `PuzzlePlacement.puzzleConfig` |

### 下游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 理智系统 #6 | 错误惩罚 | `ISanitySystem.ApplySanityChange()` |
| 音频管理 #20 | 谜题音效 | `AudioManager.PlaySFX()` |
| 站点生成 #13 | 门解锁 | `PuzzleEvents.PuzzleSolved` |

### 接口契约

```csharp
public interface IPuzzleSystem
{
    PuzzleState GetPuzzleState(string puzzleId);
    bool TrySolve(string puzzleId, string attempt);
    void ResetPuzzle(string puzzleId);
}
```

## 调节旋钮

| 旋钮 | 类型 | 范围 | 默认值 | 影响 |
|------|------|------|--------|------|
| `maxPasswordAttempts` | int | 3-10 | 5 | 密码锁最大尝试次数 |
| `passwordLockDuration` | float | 10-60 | 30 | 超过尝试次数后的锁定时间 |
| `wrongAttemptSanityPenalty` | float | 0-15 | 5 | 每次错误的理智惩罚 |
| `consecutiveErrorMultiplier` | float | 0-0.5 | 0.2 | 连续错误的惩罚递增系数 |
| `circuitRotationPenalty` | float | 0-10 | 2 | 电路每次错误旋转的理智惩罚 |
| `symbolMismatchNoise` | float | 0-1 | 0.5 | 符号匹配错误的噪音等级 |
| `anomalyTransitionInterrupts` | bool | true/false | true | 异常切换是否中断谜题操作 |
| `clueRespawnDelay` | float | 0-10 | 5 | 异常切换后线索物件重新生成延迟 |

## 视觉/音频

| 谜题类型 | 正常状态 | 异常状态 |
|----------|---------|---------|
| 密码锁 | 标准金属拨盘锁 | 锈蚀、数字模糊 |
| 电路谜题 | 正常电线面板 | 电线外露、火花闪烁 |
| 符号匹配 | 干净的符号面板 | 符号扭曲、面板裂缝 |

| 事件 | 音效 |
|------|------|
| 正确输入 | 机械"咔嗒"声 |
| 错误输入 | 刺耳蜂鸣声 + 回音 |
| 谜题解决 | 门锁打开声 + 铁门嘎吱声 |
| 超过尝试次数 | 警报声（3秒）|

## UI 需求

| UI 元素 | 说明 |
|---------|------|
| 密码输入界面 | 数字拨盘，左右滚动，Enter 确认 |
| 电路谜题界面 | 网格面板，点击旋转，完成时高亮通路 |
| 符号匹配界面 | 符号槽位，点击放置 |
| 错误提示 | 屏幕边缘红色闪烁 |
| 锁定倒计时 | 模糊的倒计时指示 |
| 谜题状态标记 | 装置上方微小图标：未解决(红) / 已解决(绿) |

## 验收标准

| # | 标准 | 验证方法 |
|---|------|---------|
| AC-1 | 输入正确密码后门解锁 | 自动化测试 |
| AC-2 | 输入错误密码触发理智惩罚 | 自动化测试 |
| AC-3 | 超过最大尝试次数后锁定 | 自动化测试 |
| AC-4 | 异常切换后谜题答案变化 | 集成测试 |
| AC-5 | 多人同时操作只有一人成功 | 多人测试 |
| AC-6 | 异常切换中断谜题操作 | 手动测试 |
| AC-7 | 线索物件异常切换后重新生成 | 集成测试 |
| AC-8 | 连续错误惩罚递增 | 自动化测试 |

## 开放问题

| # | 问题 | 选项 | 当前倾向 |
|---|------|------|---------|
| Q1 | 谜题操作是否暂停游戏时间？ | A) 不暂停；B) 暂停 | A |
| Q2 | 是否支持多人同时解同一谜题？ | A) 单人锁定；B) 多人协作 | A (MVP) |
| Q3 | 错误惩罚是否影响所有玩家？ | A) 仅操作者；B) 附近所有 | A |
| Q4 | 谜题难度是否随局数增加？ | A) 固定；B) 递增 | A |
| Q5 | 是否需要"跳过谜题"机制？ | A) 不支持；B) 特殊道具跳过 | A |

---

### 脚注
- 咨询了 gameplay-programmer：密码锁暴力破解防护通过 5 次/30 秒配置，理论破解需 16 小时。
- 咨询了 level-designer：谜题线索应分散在装置周围 30m 范围内。
- 咨询了 audio-director：谜题音效与站点主题一致。
