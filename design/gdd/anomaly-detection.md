# 异常检测系统 (Anomaly Detection) — 系统 #1

> **状态**: 已设计
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 悬疑探索（异常感知）、都市怪谈（规则怪谈联动）
> **层**: Layer 2 — Feature（上游：异常切换 #2、站点生成 #13）

## 1. 概述

**异常检测系统**是末班地铁"发现恐怖"的机制。它不提供扫描按钮，不显示"异常已激活"的提示——它只做一件事：**标记哪些物件在正常和异常状态之间存在差异，等待玩家自己发现**。玩家通过观察灯光是否变色、出口是否还在、指示牌文字是否改变、广播是否正常来判断站点状态。当玩家注视一个有差异的物件足够长时间，系统记录这次"发现"——但反馈是微妙的：屏幕边缘轻微暗化，一个模糊的低语声，而不是弹出一个"你发现了异常！"的提示。

**Player Fantasy**：你是一个普通的地铁乘客，走进一个看似正常的站台。但你的直觉告诉你有什么不对——灯光似乎暗了一点？那边的指示牌……上面的字是这样的吗？你盯着看了几秒，心跳加速——"不对，这真的不对。"你不是在扫描，你是在**用眼睛对抗恐惧**。

## 2. 玩家体验

**情感锚点**：确认的那一刻。你一直觉得灯光不太对，但不确定——也许是自己多疑了。然后你走近指示牌，盯着上面的文字看了三秒，屏幕边缘突然暗了一下，一个模糊的低语掠过耳边——"是真的，这里变了。"这就是异常检测的核心体验：**从怀疑到确认的紧张过程**。

**探索节奏**：
- **建立基线（0-60秒）**：进入站点，快速观察灯光、出口、指示牌、广播——记住"正常"是什么样的
- **潜伏焦虑（60-180秒）**：正常状态持续，但玩家已经开始反复检查周围——"刚才那个灯是不是闪了一下？"
- **怀疑期（切换后）**：环境变了，玩家开始逐个验证自己的记忆——"出口还在吗？""指示牌上的字对不对？"
- **确认期**：玩家通过注视发现了第一个差异——系统给出微妙反馈，玩家确认"这里真的变了"
- **全面警觉**：一旦确认了一个异常，玩家会疯狂检查所有物件——每一个注视都是一次赌博

**情绪弧线**：
```
平静 → 警觉 → 怀疑 → 紧张验证 → 确认恐惧 → 疯狂检查
                ↑                    ↑
          "是不是我多疑了？"     "这真的变了！"
```

**涌现玩法**：
- 玩家A发现出口消失了，但玩家B还没看到——"你确定吗？出口明明还在啊！"——社交紧张
- 玩家不确定自己记忆中的"正常"是否正确——"指示牌一直是这样写的吗？"
- 规则要求"检查广播异常"——玩家必须主动去验证广播是否正常，而不是等系统提示
- 高显著度差异（出口消失）容易发现，低显著度差异（文字微调）需要仔细观察——制造层次感
- 假异常让玩家不确定自己的发现是否可靠——"灯光闪了一下就恢复了，算异常吗？"

## 3. 详细设计

### 3.1 核心规则

**设计目标**：构建一个基于视线检测的被动异常发现系统。系统标记场景中哪些物件在正常/异常状态之间存在差异，当玩家注视这些差异物件足够长时间后，记录"检测"事件。检测反馈是微妙的感官信号，而非明确的UI提示。

**核心原则**：

| 原则 | 说明 |
|------|------|
| **被动检测** | 玩家不主动触发扫描，系统在玩家观察时被动响应 |
| **视线驱动** | 检测由玩家摄像机的视线方向决定，非距离或区域触发 |
| **渐进确认** | 检测需要持续注视一段时间，不是瞬间触发——制造"等待确认"的紧张感 |
| **微妙反馈** | 检测反馈是模糊的感官信号，不明确告知"你发现了异常" |
| **差异驱动** | 系统不判断"异常是否存在"，只判断"当前状态与正常状态是否不同" |
| **数据驱动** | 差异物件列表和显著度来自上游配置，系统不做设计决策 |

### 3.2 差异标记

#### 3.2.1 差异类型

系统支持五种差异类型，每种类型对应不同的场景物件和检测方式：

| 差异类型 | 枚举值 | 检测物件 | 典型表现 |
|----------|--------|---------|---------|
| 灯光变化 | `DifferenceType.Lighting` | 灯具、光源区域 | 灯光变色、闪烁、熄灭 |
| 文字变化 | `DifferenceType.Text` | 指示牌、告示牌、屏幕 | 文字内容改变、方向错误、乱码 |
| 出口变化 | `DifferenceType.Exit` | 出口、通道 | 出口消失、位置变化、出现假出口 |
| 声音变化 | `DifferenceType.Sound` | 广播、环境音源 | 广播倒放、失真、无人声 |
| 空间变化 | `DifferenceType.Spatial` | 走廊、房间结构 | 走廊变长、天花板变低、布局改变 |

```csharp
public enum DifferenceType
{
    Lighting,   // 灯光变化
    Text,       // 文字变化
    Exit,       // 出口变化
    Sound,      // 声音变化
    Spatial     // 空间变化
}
```

#### 3.2.2 可检测差异物件

每个差异物件（`DetectableDifference`）代表场景中一个可以被玩家发现的差异点：

```csharp
[System.Serializable]
public class DetectableDifference
{
    public string differenceId;           // 唯一标识符
    public DifferenceType type;           // 差异类型
    public GameObject targetObject;       // 关联的场景物件
    public Transform detectionAnchor;     // 检测锚点（射线检测的目标位置）

    [Range(0f, 1f)]
    public float significance;            // 显著度 (0-1)，影响检测难度和反馈强度

    public string description;            // 差异描述（供规则系统引用）
    public AnomalyType linkedAnomaly;     // 关联的异常类型

    // 运行时状态
    [System.NonSerialized] public bool isDetected;         // 是否已被任意玩家检测
    [System.NonSerialized] public Dictionary<int, bool> playerDetected; // 每个玩家的检测状态
}
```

#### 3.2.3 差异列表构建

差异列表在站点异常切换完成后由系统自动构建。流程如下：

```
AnomalySwitchComplete 事件触发
    │
    ▼
AnomalyDetectionSystem.BuildDifferenceList()
    │
    ├─ 从异常切换系统获取当前激活的异常类型列表
    ├─ 从站点生成系统的 SceneObjectRegistry 获取场景物件
    ├─ 对每个场景物件，比较正常状态与当前状态的差异
    ├─ 为每个检测到的差异创建 DetectableDifference 实例
    └─ 注册到差异列表，开始视线检测
```

**差异映射规则**（由 `StationAnomalyConfig` 驱动）：

| 激活的异常类型 | 自动生成的差异 |
|---------------|---------------|
| `AnomalyType.Lighting` | 所有灯光物件的灯光差异（significance 0.3-0.7） |
| `AnomalyType.Signage` | 所有指示牌/告示牌的文字差异（significance 0.4-0.8） |
| `AnomalyType.Exit` | 出口可见性/位置差异（significance 0.8-1.0） |
| `AnomalyType.Broadcast` | 广播音源的声音差异（significance 0.5-0.9） |
| `AnomalyType.Spatial` | 结构物件的空间差异（significance 0.6-1.0） |
| `AnomalyType.Crowd` | NPC/乘客的行为差异（significance 0.3-0.6） |
| `AnomalyType.Reflection` | 镜面/水面的反射差异（significance 0.5-0.8） |
| `AnomalyType.Temporal` | 时钟/时间显示的差异（significance 0.4-0.7） |

### 3.3 视线检测机制

#### 3.3.1 检测流程

```
每帧更新（仅对本地玩家）
    │
    ├─ 1. 从玩家摄像机发射射线（ScreenCenterRay）
    ├─ 2. 检测射线命中的物件是否为可检测差异物件
    │      └─ 使用 LayerMask 过滤，仅检测 "DetectableDifference" 层
    ├─ 3. 如果命中差异物件：
    │      ├─ 检查是否在检测范围内（distance ≤ maxDetectionDistance）
    │      ├─ 检查是否在视角锥内（angle ≤ maxDetectionAngle）
    │      └─ 开始/继续累计注视时间
    ├─ 4. 如果未命中或超出范围/视角：
    │      └─ 重置该物件的注视计时器（使用衰减而非立即归零）
    └─ 5. 如果注视时间 ≥ 检测阈值：
           └─ 触发检测事件，记录到玩家的已检测列表
```

#### 3.3.2 检测距离与视角

```csharp
// 检测参数
public float maxDetectionDistance = 15f;    // 最大检测距离（米）
public float maxDetectionAngle = 30f;      // 最大视角锥半角（度）
public float gazeDecayRate = 0.5f;         // 注视衰减速率（秒^-1，未注视时每秒减少的注视时间）
```

**设计理由**：
- 15米检测距离覆盖一个标准站台的大部分区域，玩家不需要走到物件面前
- 30度视角锥模拟人类的注意力焦点——必须"正眼看"才能发现
- 注视衰减而非立即归零：玩家短暂移开视线不会完全重置进度，鼓励"反复确认"
- **与注视者视线距离（30m）的区别**：异常检测需要近距离仔细观察细节（灯光色差、文字变化），15m 是合理的"仔细看"范围；而注视者视线（watcher-gaze.md）的 30m 远距离用于锁定判定——注视者需要在更远距离就开始追踪玩家视线方向，两者的距离差异反映了"观察细节"与"远距离锁定"的不同设计需求

### 3.4 检测阈值与显著度

检测所需注视时间由差异的**显著度**决定：显著度越高，越容易发现。

#### 3.4.1 检测时间公式

```
T_detect = T_base × (1 - significance × significanceWeight)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| T_detect | float | 秒 | 实际检测所需注视时间 |
| T_base | float | 2.0-5.0 | 基础检测时间（秒），默认 3.0 |
| significance | float | 0-1 | 差异显著度 |
| significanceWeight | float | 0-1 | 显著度权重，默认 0.7 |

**输出范围**：T_detect ∈ [T_base × (1 - significanceWeight), T_base]，即 [0.9, 3.0]（使用默认参数时）。

**Worked Example**：
- T_base = 3.0, significanceWeight = 0.7
- 出口消失（significance = 1.0）：T_detect = 3.0 × (1 - 1.0 × 0.7) = 3.0 × 0.3 = 0.9秒——几乎立即发现
- 指示牌文字微调（significance = 0.3）：T_detect = 3.0 × (1 - 0.3 × 0.7) = 3.0 × 0.79 = 2.37秒——需要仔细看
- 灯光颜色微变（significance = 0.5）：T_detect = 3.0 × (1 - 0.5 × 0.7) = 3.0 × 0.65 = 1.95秒——中等难度

#### 3.4.2 注视进度公式

每帧更新玩家对当前注视物件的进度：

```
gazeProgress += deltaTime / T_detect    // 注视时增加
gazeProgress -= deltaTime × gazeDecayRate  // 移开时衰减
gazeProgress = Clamp(gazeProgress, 0, 1)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| gazeProgress | float | 0-1 | 注视进度，1 = 检测完成 |
| deltaTime | float | 帧间隔 | Unity Time.deltaTime |
| T_detect | float | 秒 | 检测所需注视时间 |
| gazeDecayRate | float | 秒^-1 | 衰减速率，默认 0.5 |

**输出范围**：[0, 1]，clamped。当 gazeProgress ≥ 1.0 时触发检测。

**Worked Example**：
- T_detect = 2.0秒，gazeDecayRate = 0.5
- 玩家注视 1.0秒：gazeProgress = 1.0 / 2.0 = 0.5
- 玩家移开视线 0.5秒：gazeProgress = 0.5 - 0.5 × 0.5 = 0.25
- 玩家再次注视 1.5秒：gazeProgress = 0.25 + 1.5 / 2.0 = 1.0 → 检测完成

### 3.5 检测事件

检测完成后，系统发布事件供下游系统响应：

```csharp
public static class DetectionEvents
{
    // 玩家检测到一个差异
    public const string DifferenceDetected = "detection.difference_detected";

    // 玩家的注视进度变化（供 UI 更新）
    public const string GazeProgressChanged = "detection.gaze_progress_changed";

    // 玩家进入差异物件的可检测范围（供系统提示）
    public const string DifferenceInRange = "detection.difference_in_range";

    // 玩家离开差异物件的可检测范围
    public const string DifferenceOutOfRange = "detection.difference_out_of_range";
}
```

**事件数据**：

```csharp
public struct DetectionEventData
{
    public int playerId;                  // 检测的玩家 ID
    public string differenceId;           // 差异物件 ID
    public DifferenceType differenceType; // 差异类型
    public float significance;            // 显著度
    public float gazeTime;                // 实际注视时间（秒）
    public AnomalyType linkedAnomaly;     // 关联的异常类型
}
```

### 3.6 规则系统联动

异常检测与规则怪谈系统的联动是本系统的核心下游集成点。

**联动场景**：某些规则要求玩家"检查"特定类型的异常。例如：
- "如发现灯光闪烁，请立即远离该区域"——玩家需要检测到灯光异常才能确认规则的触发条件
- "确认出口指示牌是否正确后再前进"——玩家需要检测到指示牌文字异常

**接口**：

```csharp
public interface IAnomalyDetection
{
    // 查询某个玩家是否检测到了指定类型的异常
    bool HasPlayerDetected(int playerId, DifferenceType type);

    // 查询某个玩家是否检测到了指定的差异物件
    bool HasPlayerDetectedDifference(int playerId, string differenceId);

    // 获取某个玩家已检测到的所有差异
    IReadOnlyList<DetectionEventData> GetPlayerDetections(int playerId);

    // 获取当前站点所有可检测差异（供 UI/调试）
    IReadOnlyList<DetectableDifference> GetAllDifferences();

    // 获取某个差异的当前注视进度（供 UI）
    float GetGazeProgress(int playerId, string differenceId);
}
```

### 3.7 多人同步

**设计决策**：检测状态**不同步**。

理由：
- 每个玩家独立观察环境，检测是个人行为
- "你看到了吗？""没有啊"——这种信息不对称是社交紧张的核心来源
- 不同步大幅降低网络复杂度

**本地化存储**：每个客户端只维护本地玩家的检测状态。玩家A检测到出口消失，玩家B不知道——直到玩家A说出来。

**例外**：规则系统需要查询"任意玩家是否检测到X"时，通过语音/文字交流推断，系统不做跨客户端查询。

### 3.8 假异常与检测

假异常（由异常切换系统的 `hasFalseAnomaly` 机制触发）也生成差异物件，但有特殊行为：

- 假异常的差异物件**可以被检测**——玩家注视后会获得反馈
- 但假异常的检测**不记录到规则系统的"已确认异常"列表**
- 假异常检测反馈与真异常**完全相同**——玩家无法从反馈中区分真假
- 假异常结束后，对应的差异物件自动从列表中移除

**设计目的**：假异常检测增加不确定性。玩家发现了"异常"，但不确定是真的还是假的——必须通过其他方式（检查出口、验证规则）来确认。

## 4. 公式

### 4.1 检测时间

**命名表达式**：

```
T_detect = T_base × (1 - S × W_s)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| T_detect | float | 0.9-3.0秒 | 实际检测所需注视时间 |
| T_base | float | 2.0-5.0秒 | 基础检测时间，默认 3.0 |
| S | float | 0-1 | 差异显著度 |
| W_s | float | 0-1 | 显著度权重，默认 0.7 |

**输出范围**：[T_base × (1 - W_s), T_base]，clamped。当 S=0 时为最大难度，S=1 时为最小难度。

**Worked Example**：
- T_base = 3.0, W_s = 0.7
- 出口消失 (S=1.0): T_detect = 3.0 × (1 - 0.7) = 0.9秒
- 指示牌微调 (S=0.3): T_detect = 3.0 × (1 - 0.21) = 2.37秒
- 灯光微变 (S=0.5): T_detect = 3.0 × (1 - 0.35) = 1.95秒

### 4.2 注视进度

**命名表达式**：

```
P(t+1) = Clamp(P(t) + Δt/T_detect - Δt × D, 0, 1)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| P(t) | float | 0-1 | 当前注视进度 |
| P(t+1) | float | 0-1 | 下一帧注视进度 |
| Δt | float | 帧间隔 | Time.deltaTime |
| T_detect | float | 秒 | 检测所需注视时间 |
| D | float | 秒^-1 | 衰减速率，默认 0.5 |

**输出范围**：[0, 1]，clamped。P ≥ 1.0 时触发检测。

**Worked Example**：
- P=0, T_detect=2.0, D=0.5, Δt=0.016 (60fps)
- 第1帧：P = 0 + 0.016/2.0 = 0.008
- 持续注视1秒后：P ≈ 0.5
- 移开视线0.5秒：P = 0.5 - 0.5×0.5 = 0.25
- 再注视1.5秒：P = 0.25 + 1.5/2.0 = 1.0 → 检测完成

### 4.3 反馈强度

**命名表达式**：

```
F = F_base + (S × F_significance) × gazeProgress
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| F | float | 0-1 | 当前反馈强度（用于控制视觉/音频效果） |
| F_base | float | 0-0.2 | 基础反馈强度（进入检测范围时的微弱提示），默认 0.1 |
| S | float | 0-1 | 差异显著度 |
| F_significance | float | 0-1 | 显著度对反馈的影响权重，默认 0.8 |
| gazeProgress | float | 0-1 | 当前注视进度 |

**输出范围**：[F_base, F_base + F_significance]，即 [0.1, 0.9]（使用默认参数时）。

**Worked Example**：
- F_base=0.1, F_significance=0.8, S=1.0 (出口消失)
- 注视进度 0%: F = 0.1 + 1.0×0.8×0 = 0.1（几乎无感）
- 注视进度 50%: F = 0.1 + 0.8×0.5 = 0.5（明显不安）
- 注视进度 100%: F = 0.1 + 0.8×1.0 = 0.9（强烈确认感）

- F_base=0.1, S=0.3 (指示牌微调)
- 注视进度 100%: F = 0.1 + 0.3×0.8×1.0 = 0.34（微弱确认）

### 4.4 射线检测范围

**命名表达式**：

```
InDetectionRange = (distance ≤ D_max) AND (angle ≤ A_max)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| distance | float | 米 | 玩家到差异物件检测锚点的距离 |
| D_max | float | 5-30米 | 最大检测距离，默认 15米 |
| angle | float | 度 | 玩家视线与物件方向的夹角 |
| A_max | float | 10-60度 | 最大检测视角半角，默认 30度 |
| InDetectionRange | bool | true/false | 是否在检测范围内 |

**输出范围**：布尔值。

**Worked Example**：
- D_max=15m, A_max=30°
- 玩家距出口 10m，视线夹角 20°：InDetectionRange = true（10≤15 且 20≤30）
- 玩家距出口 20m，视线夹角 10°：InDetectionRange = false（20>15）
- 玩家距出口 8m，视线夹角 45°：InDetectionRange = false（45>30）

## 5. 边界情况

| # | 场景 | 处理方式 |
|---|------|---------|
| 1 | 玩家注视物件时被实体追击，被迫移开视线 | 注视进度按 gazeDecayRate 衰减，不立即归零。玩家可以回来继续——但恐惧会打断专注 |
| 2 | 多个差异物件重叠在同一位置（如出口消失+指示牌变化） | 射线检测命中最近的物件，优先检测高显著度差异。玩家需要分别注视每个差异 |
| 3 | 玩家通过第三人称视角（如监控摄像头）看到差异 | 仅第一人称摄像机射线有效。第三人称视角不触发检测——你必须"亲眼看到" |
| 4 | 差异物件在检测过程中被销毁（如出口完全消失） | 检测中断，注视进度归零，记录警告日志。物件消失本身是一种信息 |
| 5 | 玩家在极近距离（<1米）注视差异物件 | 检测正常进行。极近距离的物件占据更多视野，玩家更容易注意到细节——但也会错过周围的其他异常 |
| 6 | 网络延迟导致假异常在客户端显示时间不一致 | 假异常的视觉效果由本地客户端控制（非网络同步），允许微小时间差异。差异列表在假异常结束后统一清理 |
| 7 | 玩家在异常切换过渡期间（1-3秒）开始注视物件 | 过渡期间差异列表尚未构建，注视不触发检测。过渡完成后差异列表可用 |
| 8 | 同一玩家对同一差异物件多次检测（移开再看回） | 已检测的差异物件不再累计注视时间，直接返回"已检测"状态。不重复触发检测事件 |
| 9 | 玩家通过截图/录屏分析差异（meta-gaming） | 允许。这是观察行为的延伸，系统不做限制。但微妙反馈仍然只有在游戏内注视时才会触发 |
| 10 | 差异物件的检测锚点（detectionAnchor）未配置 | 使用 targetObject.transform.position 作为默认锚点，记录 LogWarning |
| 11 | 所有差异物件的 significance = 0 | 所有差异使用最大检测时间 T_base，玩家需要更长时间才能发现。合法配置——用于极高难度 |
| 12 | 玩家在站点加载完成前（Dormant 状态）试图检测 | 差异列表为空，射线检测正常运行但不会命中任何差异物件 |

## 6. 依赖关系

### 6.1 上游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 异常切换 #2 | 当前异常状态、激活的异常类型列表 | `AnomalyEvents.SwitchComplete`, `IAnomalySwitching.GetActiveAnomalies()` |
| 站点生成 #13 | 场景物件注册表（出口、指示牌、灯光等） | `SceneObjectRegistry.GetAllExits()`, `GetAllSigns()`, 等 |
| 站点数据 #14 | 差异物件配置（显著度、检测锚点） | `StationAnomalyConfig.availableAnomalies` |
| 玩家控制器 #9 | 玩家摄像机位置和朝向 | `PlayerCamera.transform` |

### 6.2 下游依赖（本系统被依赖）

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 规则怪谈 #3 | 查询玩家是否检测到特定异常类型 | `IAnomalyDetection.HasPlayerDetected()` |
| 理智系统 #6 | 检测到异常时的理智影响 | `DetectionEvents.DifferenceDetected` |
| 恐怖导演 #21 | 检测进度用于恐怖节奏调整 | `DetectionEvents.GazeProgressChanged` |
| 玩家HUD #26 | 注视进度显示（可选） | `IAnomalyDetection.GetGazeProgress()` |

### 6.3 接口契约

```csharp
public interface IAnomalyDetection
{
    // 查询某个玩家是否检测到了指定类型的异常
    bool HasPlayerDetected(int playerId, DifferenceType type);

    // 查询某个玩家是否检测到了指定的差异物件
    bool HasPlayerDetectedDifference(int playerId, string differenceId);

    // 获取某个玩家已检测到的所有差异
    IReadOnlyList<DetectionEventData> GetPlayerDetections(int playerId);

    // 获取当前站点所有可检测差异
    IReadOnlyList<DetectableDifference> GetAllDifferences();

    // 获取某个差异的当前注视进度
    float GetGazeProgress(int playerId, string differenceId);

    // 获取某个差异的反馈强度
    float GetFeedbackIntensity(int playerId, string differenceId);
}
```

## 7. 调节旋钮

| 旋钮 | 类型 | 范围 | 默认值 | 影响 |
|------|------|------|--------|------|
| `T_base` | float | 2.0-5.0 | 3.0 | 基础检测时间。太短→检测太容易，失去紧张感；太长→玩家放弃观察 |
| `significanceWeight` | float | 0-1 | 0.7 | 显著度权重。越高→高显著度差异越容易发现，低显著度差异越难发现 |
| `gazeDecayRate` | float | 0.1-2.0 | 0.5 | 注视衰减速率。太快→玩家必须持续注视，太慢→短暂移开不影响检测 |
| `maxDetectionDistance` | float | 5-30 | 15 | 最大检测距离。太近→玩家必须走到物件面前；太远→可以"隔空发现" |
| `maxDetectionAngle` | float | 10-60 | 30 | 最大视角锥半角。太窄→必须精确瞄准；太宽→周边视觉也能检测 |
| `feedbackBaseIntensity` | float | 0-0.3 | 0.1 | 基础反馈强度（进入检测范围时）。0 = 完全无提示；太高→变成"扫描提示" |
| `feedbackSignificanceWeight` | float | 0-1 | 0.8 | 显著度对反馈强度的影响。越高→高显著度差异的反馈越强 |
| `enableGazeProgressUI` | bool | true/false | false | 是否在 HUD 上显示注视进度条。false = 纯感官反馈，无 UI |
| `enableDetectionLog` | bool | true/false | true | 是否在检测时记录日志（供调试和回放） |
| `raycastInterval` | float | 0-0.1 | 0 | 射线检测间隔（秒）。0 = 每帧检测；>0 = 降频以节省性能 |
| `maxDifferencesPerStation` | int | 5-30 | 15 | 每个站点最大差异物件数量。限制性能开销和信息过载 |

## 8. 视觉/音频

### 8.1 视觉反馈

| 反馈阶段 | 效果 | 强度控制 | 实现方式 |
|----------|------|---------|---------|
| 进入检测范围 | 屏幕边缘极微弱的暗化 | feedbackBaseIntensity | URP Vignette 强度微调 (0.05-0.15) |
| 注视中（进度 0-50%） | 边缘暗化逐渐增强 | feedbackIntensity × 0.5 | Vignette 强度渐增 + 极轻微的色差 |
| 注视中（进度 50-100%） | 边缘暗化 + 轻微画面抖动 | feedbackIntensity × 1.0 | Vignette + Chromatic Aberration + 轻微 Screen Shake |
| 检测完成（瞬间） | 短暂的"确认"闪烁 | 固定强度 0.3 | Vignette 闪一下（0.2秒脉冲）+ 画面轻微扭曲 |
| 检测完成后 | 无持续效果 | 0 | 效果消退，恢复正常 |

**设计约束**：
- 所有效果必须**微妙**——不应比异常切换系统本身的视觉效果更强
- 效果应感觉像"你的感知在变化"，而非"系统在提示你"
- 不同显著度的差异应有不同的视觉反馈强度——高显著度更明显

### 8.2 音频反馈

| 反馈阶段 | 音效 | FMOD 事件建议 | 触发条件 |
|----------|------|--------------|---------|
| 进入检测范围 | 极微弱的低频嗡鸣 | `detection/proximity_hum` | 距离差异物件 < maxDetectionDistance |
| 注视中（进度 0-50%） | 嗡鸣渐强 + 偶尔的低语 | `detection/gaze_tension` | gazeProgress > 0 |
| 注视中（进度 50-100%） | 嗡鸣 + 明显的低语 | `detection/gaze_confirm` | gazeProgress > 0.5 |
| 检测完成 | 短促的"确认"声（像心跳加速） | `detection/confirmed` | gazeProgress ≥ 1.0 |
| 假异常检测完成 | 与真异常相同的音效 | 同上 | 假异常的差异物件被检测 |

**音效设计原则**：
- 使用 FMOD 参数化事件，通过 `gazeProgress` 参数（0-1）控制音效混合权重
- 低语声应该是模糊的、不可辨识的——不是"这里有异常"的语音，而是无法理解的呢喃
- 3D 空间化：音效从差异物件的方向传来，引导玩家注意力
- 音量由显著度控制：高显著度差异的音效更响

### 8.3 异常类型与视觉差异对照

| 异常类型 | 正常状态视觉 | 异常状态视觉 | 检测锚点 |
|----------|------------|------------|---------|
| Lighting | 白色/暖色灯光 | 青绿色/冷色灯光、闪烁、熄灭 | 灯具位置 |
| Text | 正常文字 | 扭曲文字、乱码、方向错误 | 指示牌中心 |
| Exit | 出口可见 | 出口消失、假出口出现 | 出口门框 |
| Sound | 正常广播 | 倒放、失真、无人声 | 广播喇叭位置 |
| Spatial | 正常空间比例 | 走廊变长、天花板变低 | 空间变化的中心点 |

## 9. UI 需求

### 9.1 设计决策：最小化 UI

异常检测系统的 UI 设计哲学是**最小化**——恐怖感来自玩家自己发现变化，而非 UI 告知。

**做**：
- 注视进度：可选的极简进度指示（默认关闭），仅在 HUD 边缘显示一个微弱的弧形进度条
- 检测日志：玩家已检测的差异类型在日志/笔记中记录（如果游戏有笔记系统）

**不做**：
- 不做"异常已发现"弹窗
- 不做差异物件高亮/描边
- 不做检测范围可视化
- 不做"你正在注视一个异常物件"的提示
- 不做差异类型标签

### 9.2 可选 HUD 元素

如果玩家启用了注视进度 UI（`enableGazeProgressUI = true`）：

| UI 元素 | 位置 | 样式 | 说明 |
|---------|------|------|------|
| 注视进度环 | 屏幕中央偏下 | 半透明弧形，灰色→红色渐变 | 仅在注视差异物件时显示，从0到180度弧形填充 |
| 检测确认闪烁 | 屏幕边缘 | 红色脉冲一圈，0.3秒消失 | 检测完成时的瞬时反馈 |

**默认关闭**：MVP 默认不显示任何检测相关 UI，纯感官反馈。玩家可以在设置中开启注视进度环。

### 9.3 设置选项

| 设置项 | 默认值 | 说明 |
|--------|--------|------|
| 注视进度 UI | 关闭 | 开启后显示微弱的进度环 |
| 检测反馈强度 | 1.0 | 0.5-2.0，调整视觉/音频反馈的整体强度 |
| 检测日志 | 开启 | 记录已检测的差异类型 |

## 10. 验收标准

| # | 标准 | 验证方法 |
|---|------|---------|
| AC-1 | **GIVEN** 站点进入异常状态，出口消失（significance=1.0）**WHEN** 玩家注视出口位置 1 秒 **THEN** 检测事件触发，gazeProgress 达到 1.0 | 自动化测试：模拟玩家摄像机对准差异物件，验证检测时间 |
| AC-2 | **GIVEN** 指示牌文字变化（significance=0.3）**WHEN** 玩家注视 2.37 秒 **THEN** 检测事件触发 | 自动化测试：验证低显著度差异的检测时间符合公式 |
| AC-3 | **GIVEN** 玩家注视差异物件 1 秒后移开视线 **WHEN** 等待 1 秒后再注视 **THEN** gazeProgress 从 0.5 衰减到 0.0（而非归零后重新累计） | 自动化测试：验证衰减机制 |
| AC-4 | **GIVEN** 差异物件在 15 米外 **WHEN** 玩家对准该物件 **THEN** 检测不触发（超出 maxDetectionDistance） | 自动化测试：验证距离限制 |
| AC-5 | **GIVEN** 差异物件在玩家侧面 40 度 **WHEN** 玩家对准前方 **THEN** 检测不触发（超出 maxDetectionAngle） | 自动化测试：验证视角锥限制 |
| AC-6 | **GIVEN** 玩家A检测到出口消失 **WHEN** 查询玩家B的检测状态 **THEN** Player B 的 HasPlayerDetected() 返回 false，且 Player B 无异常检测相关 UI 提示 | 多人测试：验证检测状态不同步 |
| AC-7 | **GIVEN** 假异常触发并生成差异物件 **WHEN** 玩家检测该差异 **THEN** 检测反馈与真异常相同，但不记录到规则系统的确认列表 | 手动测试：验证假异常检测行为 |
| AC-8 | **GIVEN** 玩家进入差异物件检测范围 **WHEN** 未注视该物件 **THEN** 获得极微弱的反馈（feedbackBaseIntensity） | 手动测试：验证进入范围的微弱提示 |
| AC-9 | **GIVEN** 检测完成 **WHEN** 玩家再次注视同一差异物件 **THEN** 不重复触发检测事件 | 自动化测试：验证去重机制 |
| AC-10 | **GIVEN** 异常切换过渡期间（Switching 状态）**WHEN** 玩家注视物件 **THEN** 不触发检测（差异列表未构建） | 手动测试：验证过渡期间的行为 |

## 11. 开放问题

| # | 问题 | 选项 | 当前倾向 |
|---|------|------|---------|
| Q1 | 检测反馈是否应该因玩家理智值而变化？ | A) 低理智时反馈更强（幻觉增强）；B) 不受影响 | A — 与理智系统联动，低理智时更容易"感知"到异常，但可能是幻觉 |
| Q2 | 是否应该有"集体检测"机制？（当任意玩家检测到某差异时，其他玩家也收到提示） | A) 完全独立检测；B) 检测后语音/文字提示队友；C) 系统自动通知 | B — 鼓励语音交流而非系统通知，保持社交紧张 |
| Q3 | 差异物件是否应该有视觉微动（如轻微闪烁）来引导注意力？ | A) 无微动，纯静态观察；B) 极微弱的视觉微动；C) 根据显著度决定 | B — 极微弱的微动（如指示牌轻微晃动）引导注意力，但不应太明显 |
| Q4 | 检测到的差异是否应该在小地图/笔记中标记？ | A) 不标记；B) 在笔记中标记；C) 在小地图标记 | B — 如果游戏有笔记系统，检测到的差异记录在笔记中，增加信息管理深度 |
| Q5 | 空间变化类型（Spatial）如何进行视线检测？ | A) 检测空间中心点；B) 检测变化的边界（如弯曲的走廊）；C) 不做视线检测，改为进入区域自动感知 | A — 检测空间变化的中心点，使用较大的检测角度（45度）补偿空间变化的模糊性。空间变化视线检测使用空间中心点作为射线目标 |
| Q6 | 是否支持"对比检测"——玩家需要同时记住正常状态并发现差异？ | A) 系统自动对比，不需要玩家记忆；B) 需要玩家记忆正常状态 | A — 简化玩家认知负担，系统负责对比，玩家负责发现 |

---

### 脚注

- 咨询了 technical-director：视线射线检测建议使用 `Physics.Raycast` + LayerMask 过滤，每帧或降频检测（raycastInterval）。性能优化：对超过 maxDetectionDistance 的差异物件跳过射线检测。注视进度使用 `Dictionary<int, Dictionary<string, float>>` 存储（玩家ID → 差异ID → 进度）。
- 咨询了 audio-director：检测音效建议使用 FMOD 参数化事件，通过 `gazeProgress` 参数（0-1）控制音效混合权重。低语声使用 3D 空间化，从差异物件方向传来。音量由显著度参数控制。
- 咨询了 art-director：视觉反馈建议使用 URP Volume Profile 的 Vignette 和 Chromatic Aberration 实现，通过代码动态调整强度。检测完成的"确认闪烁"建议使用自定义 Shader 实现屏幕边缘的红色脉冲效果。
- 咨询了 game-designer：检测机制必须与规则怪谈系统紧密联动——规则中"检查X异常"的条件应通过 `HasPlayerDetected(playerId, DifferenceType.X)` 查询。假异常的检测行为必须与真异常不可区分，这是不确定性设计的核心。

> **注**：脚注中的顾问建议已纳入设计决策。
