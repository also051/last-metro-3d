# 难度管理系统 (Difficulty Manager) — GDD

> **系统编号**: #24
> **层级**: Layer 2（依赖游戏状态管理 #22）
> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **Phase**: Phase 3

---

## 1. 概述

**难度管理系统**是单局游戏难度曲线的中央控制器。它为每个站点定义并发布难度配置——实体数量与速度、规则数量与复杂度、资源生成率、异常触发频率、倒计时系数——供下游系统查询。难度以站点索引（1-5）为基础锚点，沿固定曲线递增；同时运行时根据玩家表现（通关速度、死亡率、理智损耗率）施加有界动态调整，使难度既能保持设计意图的恐惧弧线，又能适应不同水平的玩家群体。

## 2. 玩家体验

**情感目标**：玩家感受到的难度递增不是"数字变大"，而是"世界越来越不对劲"。

**第 1 站（Tutorial）**：规则只有 3-4 条，实体只有 1 只注视者且行动缓慢。玩家感到安全、好奇，学习基本操作。难度"隐形"——玩家甚至不觉得有难度系统存在。

**第 2 站（Easy）**：规则增加到 4-5 条，注视者增加到 1-2 只，引入倒计时。玩家开始感到"有什么变了"，但仍在舒适区内。偶尔的紧张时刻（倒计时提醒、注视者靠近）制造小 spike。

**第 3 站（Medium）**：模仿者出现，矛盾规则引入。玩家第一次体验到"我不确定该相信什么"。信任开始瓦解——队友还是队友吗？难度从物理威胁扩展到认知威胁。

**第 4 站（Hard）**：追猎者加入，规则复杂度达到 6-7 条，倒计时紧凑。玩家感到"压力来自四面八方"——要跑、要想、要读、要合作。资源开始紧张。

**第 5 站（Boss）**：三种实体同时出现，规则最复杂，倒计时最紧迫。玩家体验"极限生存"——每一步决策都可能致命。这是情感弧线的顶点。

**动态调整的隐形性**：玩家不应感知到 DDA 的存在。调整幅度小（+/- 15%），且以"这个站好像比上一个难/简单一点"的自然方式呈现，而非"游戏在帮我/罚我"。

## 3. 详细设计

### 3.1 DifficultyConfig 数据结构

每个站点的难度配置由 DifficultyManager 统一管理，下游系统通过 `GetConfig(stationIndex)` 查询。

```csharp
[CreateAssetMenu(fileName = "DifficultyConfig", menuName = "LastMetro/DifficultyConfig")]
public class DifficultyConfig : ScriptableObject
{
    [Header("站点标识")]
    public int StationIndex;                // 0-4
    public string StationName;              // 显示名称
    public DifficultyTier Tier;             // Tutorial / Easy / Medium / Hard / Boss

    [Header("实体配置")]
    public int MaxEntityCount;              // 同时存在的最大实体数
    public float EntitySpeedMultiplier;     // 实体移动速度倍率（1.0 = 基准）
    public float EntityDetectionRange;      // 实体检测范围倍率
    public EntitySpawnConfig[] EntitySpawns;// 各类型实体的生成配置

    [Header("规则配置")]
    public int RuleCount;                   // 规则数量
    public int MaxContradictingRules;       // 最大矛盾规则数
    public RuleComplexity RuleComplexity;   // Simple / Moderate / Complex

    [Header("资源配置")]
    public float ResourceSpawnMultiplier;   // 资源生成率倍率（1.0 = 基准）
    public float BatteryDrainMultiplier;    // 电池消耗倍率
    public int MinKeycards;                 // 最少钥匙卡数量

    [Header("异常配置")]
    public float AnomalyFrequency;          // 异常触发频率（次/分钟）
    public float AnomalySeverity;           // 异常严重度（0-1）

    [Header("时间配置")]
    public float CountdownMultiplier;       // 倒计时系数（0 = 无倒计时）
    public float ExplorationTimeBudget;     // 探索阶段目标时长（秒）

    [Header("理智配置")]
    public float SanityDrainMultiplier;     // 理智消耗倍率

    [Header("玩家状态配置")]
    public float DamageMultiplier;          // 伤害倍率（1.0 = 基准，范围 0.5-1.5）
    public float DownedTimeMultiplier;      // 倒地时间倍率（1.0 = 基准，范围 0.5-2.0）
}

public enum DifficultyTier { Tutorial, Easy, Medium, Hard, Boss }
public enum RuleComplexity { Simple, Moderate, Complex }

[System.Serializable]
public class EntitySpawnConfig
{
    public EntityType Type;                 // Watcher / Mimic / Hunter
    public int MinCount;                    // 最少生成数
    public int MaxCount;                    // 最多生成数
    public float SpawnWeight;               // 生成权重（用于随机选择）
}
```

### 3.2 五站难度配置基准值

| 参数 | Tutorial (1) | Easy (2) | Medium (3) | Hard (4) | Boss (5) |
|------|-------------|----------|------------|----------|----------|
| MaxEntityCount | 1 | 2 | 3 | 4 | 5 |
| EntitySpeedMultiplier | 0.7 | 0.85 | 1.0 | 1.15 | 1.3 |
| EntityDetectionRange | 0.8 | 0.9 | 1.0 | 1.1 | 1.2 |
| 注视者数量 | 1 | 1-2 | 1-2 | 1-2 | 2 |
| 模仿者数量 | 0 | 0 | 1 | 1 | 1 |
| 追猎者数量 | 0 | 0 | 0 | 1 | 1-2 |
| RuleCount | 3 | 4 | 5 | 6 | 7 |
| MaxContradictingRules | 0 | 0 | 1 | 1 | 2 |
| RuleComplexity | Simple | Simple | Moderate | Complex | Complex |
| ResourceSpawnMultiplier | 1.5 | 1.2 | 1.0 | 0.8 | 0.7 |
| BatteryDrainMultiplier | 0.6 | 0.8 | 1.0 | 1.2 | 1.4 |
| AnomalyFrequency | 0.5 | 1.0 | 1.5 | 2.0 | 2.5 |
| AnomalySeverity | 0.2 | 0.4 | 0.6 | 0.8 | 1.0 |
| CountdownMultiplier | 0.0 | 1.2 | 1.0 | 0.8 | 0.7 |
| SanityDrainMultiplier | 0.5 | 0.7 | 1.0 | 1.3 | 1.5 |
| DamageMultiplier | 0.7 | 0.85 | 1.0 | 1.15 | 1.3 |
| DownedTimeMultiplier | 1.5 | 1.2 | 1.0 | 0.8 | 0.6 |

### 3.3 DifficultyManager 核心逻辑

```csharp
public class DifficultyManager : MonoBehaviour
{
    // 配置数据
    [SerializeField] private DifficultyConfig[] stationConfigs; // 5 个 ScriptableObject

    // 动态调整参数
    [SerializeField] private bool ddaEnabled = true;
    [SerializeField] private float ddaMaxAdjustment = 0.15f; // +/- 15%
    [SerializeField] private float ddaSmoothingFactor = 0.3f; // 调整平滑系数

    // 运行时状态
    private int currentStationIndex;
    private float ddaModifier = 0f; // 当前 DDA 修正值 [-ddaMaxAdjustment, +ddaMaxAdjustment]
    private PerformanceMetrics metrics;

    // 核心查询接口
    public DifficultyConfig GetCurrentConfig() => ApplyDDA(stationConfigs[currentStationIndex]);
    public DifficultyConfig GetConfig(int stationIndex) => ApplyDDA(stationConfigs[stationIndex]);

    // 流程接口（由 RunManager 调用）
    public void InitializeRun() { /* 重置状态 */ }
    public void AdvanceToNextStation() { /* 推进站点，触发 DDA 重算 */ }
    public void ReportStationResult(StationResult result) { /* 接收站点结果用于 DDA */ }

    // DDA 核心
    private DifficultyConfig ApplyDDA(DifficultyConfig baseConfig) { /* 应用动态修正 */ }
    private void RecalculateDDA(StationResult result) { /* 根据表现重算 DDA */ }
}
```

### 3.4 动态难度调整 (DDA)

**设计原则**：
- DDA 是"隐形的调音师"，玩家不应感知到它的存在
- 调整范围有硬边界（+/- 15%），不会颠覆设计意图的难度弧线
- 调整是渐进的（平滑系数 0.3），不会在一站之间剧烈变化
- DDA 仅影响数值参数，不影响机制解锁（如第 3 站一定出现模仿者）

**DDA 触发时机**：每站结束（StationCompleted 事件），RunManager 将 StationResult 传递给 DifficultyManager。

**DDA 输入指标**：

| 指标 | 来源 | 权重 | 说明 |
|------|------|------|------|
| 通关时间比 | StationResult.TimeSpent / ExplorationTimeBudget | 0.3 | < 0.7 表示太简单，> 1.3 表示太难 |
| 死亡/捕获数 | StationResult 中的玩家死亡次数 | 0.3 | 死亡多 = 太难 |
| 规则违反数 | StationResult.RulesViolated | 0.2 | 违反多 = 玩家困惑 |
| 理智损耗率 | 平均理智变化量 / 时间 | 0.2 | 损耗快 = 环境压力大 |

**DDA 修正计算**（详见第 4 节公式）：将四个指标加权合成一个 `performanceScore`，映射到 `[-ddaMaxAdjustment, +ddaMaxAdjustment]` 范围，再与上一站的 DDA 修正值做指数平滑。

### 3.5 DDA 对各参数的影响方式

DDA 修正值 `ddaModifier` 以乘法方式作用于基准配置：

| 参数 | 修正方式 | 说明 |
|------|---------|------|
| MaxEntityCount | 基准值 + round(ddaModifier * 2) | 最多增减 1 只实体 |
| EntitySpeedMultiplier | 基准值 * (1 + ddaModifier) | 速度微调 |
| ResourceSpawnMultiplier | 基准值 * (1 - ddaModifier) | 表现好 → 资源少；表现差 → 资源多 |
| SanityDrainMultiplier | 基准值 * (1 + ddaModifier) | 表现好 → 理智消耗快；表现差 → 消耗慢 |
| CountdownMultiplier | 基准值 * (1 - ddaModifier) | 表现好 → 倒计时紧；表现差 → 倒计时松 |

**不受 DDA 影响的参数**（设计锚点，不可动摇）：
- RuleCount — 规则数量由叙事和机制设计决定
- MaxContradictingRules — 矛盾规则是认知威胁的核心设计
- RuleComplexity — 复杂度等级与站点进度绑定
- 实体类型解锁 — 模仿者一定在第 3 站出现，追猎者一定在第 4 站出现

### 3.6 Phase 3 vs Phase 4

| 功能 | Phase 3 | Phase 4 |
|------|---------|---------|
| 5 站固定配置 | 实现 | 保持 |
| DifficultyConfig ScriptableObject | 实现 | 保持 |
| 基础 DDA（通关时间 + 死亡数） | 实现 | 扩展为完整 4 指标 |
| DDA 开关 | 实现 | 保持 |
| 自定义难度（玩家手动调整） | 不实现 | 考虑加入 |
| 难度预设（简单/普通/困难） | 不实现 | 考虑加入 |

## 4. 公式

### 4.1 DDA 表现分数

**目标**：将玩家在一站中的表现量化为单一分数，用于计算难度修正。

```
performanceScore = w_time × timeRatio + w_death × deathRatio + w_rule × ruleRatio + w_sanity × sanityRatio
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| performanceScore | float | 0.0 - 1.0 | 综合表现分数（0 = 表现极差，1 = 表现极好） |
| w_time | float | 0.3 | 通关时间比权重 |
| w_death | float | 0.3 | 死亡/捕获数权重 |
| w_rule | float | 0.2 | 规则违反数权重 |
| w_sanity | float | 0.2 | 理智损耗率权重 |
| timeRatio | float | 0.0 - 1.0 | 时间表现比（见 4.2） |
| deathRatio | float | 0.0 - 1.0 | 死亡表现比（见 4.3） |
| ruleRatio | float | 0.0 - 1.0 | 规则表现比（见 4.4） |
| sanityRatio | float | 0.0 - 1.0 | 理智表现比（见 4.5） |

**输出范围**：0.0 到 1.0，由各 ratio 的范围保证。当任一指标数据缺失时（如教学站无倒计时），该指标权重分配给其余指标。

**工作示例**（第 3 站，3 人游戏）：
- timeRatio = 0.6（用时偏长）
- deathRatio = 0.8（1 人死亡）
- ruleRatio = 0.7（违反 2 条规则）
- sanityRatio = 0.5（理智损耗偏快）
- performanceScore = 0.3×0.6 + 0.3×0.8 + 0.2×0.7 + 0.2×0.5 = 0.18 + 0.24 + 0.14 + 0.10 = **0.66**

### 4.2 时间表现比

```
timeRatio = clamp(1.0 - (actualTime / expectedTime - 0.7) / 0.6, 0.0, 1.0)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| timeRatio | float | 0.0 - 1.0 | 时间表现（1 = 快，0 = 慢） |
| actualTime | float | 0+ s | 实际探索用时 |
| expectedTime | float | 300-1200 s | 预期探索时长（由 DifficultyConfig.ExplorationTimeBudget 提供） |

**映射逻辑**：
- actualTime / expectedTime = 0.7 → timeRatio = 1.0（提前完成，表现好）
- actualTime / expectedTime = 1.0 → timeRatio = 0.5（准时完成，表现中等）
- actualTime / expectedTime = 1.3 → timeRatio = 0.0（超时严重，表现差）

**工作示例**（预期 600s，实际 720s）：
- timeRatio = clamp(1.0 - (720/600 - 0.7) / 0.6, 0, 1) = clamp(1.0 - 0.5/0.6, 0, 1) = clamp(0.167, 0, 1) = **0.17**

### 4.3 死亡表现比

```
deathRatio = clamp(1.0 - deaths / maxDeaths, 0.0, 1.0)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| deathRatio | float | 0.0 - 1.0 | 死亡表现（1 = 无死亡，0 = 全灭） |
| deaths | int | 0-4 | 本站中死亡或被捕获的玩家数 |
| maxDeaths | int | 4 | 最大可能死亡数（等于玩家数） |

**输出范围**：0.0 到 1.0。

**工作示例**（4 人游戏，1 人死亡）：
- deathRatio = clamp(1.0 - 1/4, 0, 1) = **0.75**

### 4.4 规则表现比

```
ruleRatio = clamp(1.0 - violations / maxViolations, 0.0, 1.0)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| ruleRatio | float | 0.0 - 1.0 | 规则表现（1 = 无违反，0 = 大量违反） |
| violations | int | 0+ | 本站中触发的规则违反次数 |
| maxViolations | int | 5-15 | 预期最大违反次数（由 RuleCount × 2 决定） |

**输出范围**：0.0 到 1.0。

**工作示例**（5 条规则，违反 3 次，maxViolations = 10）：
- ruleRatio = clamp(1.0 - 3/10, 0, 1) = **0.7**

### 4.5 理智表现比

```
sanityRatio = clamp(1.0 - avgSanityLoss / sanityLossThreshold, 0.0, 1.0)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| sanityRatio | float | 0.0 - 1.0 | 理智表现（1 = 损耗少，0 = 损耗严重） |
| avgSanityLoss | float | 0-100 | 全队平均理智损耗量 |
| sanityLossThreshold | float | 40-60 | 预期理智损耗阈值（调节旋钮） |

**输出范围**：0.0 到 1.0。

**工作示例**（平均损耗 35，阈值 50）：
- sanityRatio = clamp(1.0 - 35/50, 0, 1) = **0.3**

### 4.6 DDA 修正值

**目标**：将表现分数转换为难度修正值，并与历史值平滑。

```
rawModifier = ddaMaxAdjustment × (0.5 - performanceScore)
ddaModifier_new = ddaModifier_prev × (1 - ddaSmoothingFactor) + rawModifier × ddaSmoothingFactor
ddaModifier = clamp(ddaModifier_new, -ddaMaxAdjustment, +ddaMaxAdjustment)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| rawModifier | float | -0.075 to +0.075 | 本站计算出的原始修正值（单次最大 ±7.5%） |
| ddaModifier_prev | float | -0.15 to +0.15 | 上一站的 DDA 修正值 |
| ddaModifier_new | float | unbounded | 平滑后的新修正值（未裁剪） |
| ddaModifier | float | -0.15 to +0.15 | 最终 DDA 修正值 |
| ddaMaxAdjustment | float | 0.15 | 最大调整幅度（调节旋钮） |
| ddaSmoothingFactor | float | 0.3 | 平滑系数（调节旋钮） |
| performanceScore | float | 0.0 - 1.0 | 综合表现分数 |

**映射逻辑**：
- performanceScore = 1.0（表现极好）→ rawModifier = -0.075（难度下调 7.5%）
- performanceScore = 0.5（表现中等）→ rawModifier = 0.0（不调整）
- performanceScore = 0.0（表现极差）→ rawModifier = +0.075（难度上调 7.5%）
- 经过平滑和裁剪，最终范围为 [-0.15, +0.15]

**输出范围**：rawModifier 范围 [-0.075, +0.075]（单次），ddaModifier 范围 [-0.15, +0.15]（累积后，经平滑处理）。正值表示难度上调（玩家表现差），负值表示难度下调（玩家表现好）。

**工作示例**（上站 ddaModifier_prev = 0.0，performanceScore = 0.66）：
- rawModifier = 0.15 × (0.5 - 0.66) = 0.15 × (-0.16) = -0.024
- ddaModifier_new = 0.0 × 0.7 + (-0.024) × 0.3 = -0.0072
- ddaModifier = clamp(-0.0072, -0.15, 0.15) = **-0.0072**（难度微降 0.72%）

### 4.7 应用 DDA 的参数计算

**目标**：将 DDA 修正值应用到基准配置上，生成最终生效的参数。

```
param_final = param_base × (1 + ddaModifier × paramDirection)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| param_final | float | varies | 最终生效的参数值 |
| param_base | float | varies | 基准配置值（来自 ScriptableObject） |
| ddaModifier | float | -0.15 to +0.15 | DDA 修正值 |
| paramDirection | float | +1 or -1 | 参数方向（+1 = 难度越高值越大，-1 = 难度越高值越小） |

**参数方向表**：

| 参数 | paramDirection | 说明 |
|------|---------------|------|
| EntitySpeedMultiplier | +1 | 难度高 → 实体更快 |
| SanityDrainMultiplier | +1 | 难度高 → 理智消耗更快 |
| ResourceSpawnMultiplier | -1 | 难度高 → 资源更少 |
| CountdownMultiplier | -1 | 难度高 → 倒计时更紧 |
| BatteryDrainMultiplier | +1 | 难度高 → 电池消耗更快 |

**整数参数处理**（如 MaxEntityCount）：

> 整数参数（如 MaxEntityCount）在当前 DDA 幅度下几乎不受影响。建议使用浮点中间值计算后取整，或增大整数参数的 DDA 系数。

```
entityCount_final = param_base + round(ddaModifier × 2)
```

**工作示例**（基准实体数 = 3，ddaModifier = -0.05）：
- entityCount_final = 3 + round(-0.05 × 2) = 3 + round(-0.1) = 3 + 0 = **3**（不变）
- 若 ddaModifier = -0.12 → 3 + round(-0.24) = 3 + 0 = 3
- 若 ddaModifier = +0.15 → 3 + round(0.30) = 3 + 0 = 3
- 结论：整数参数在 DDA 幅度内几乎不变，仅在极端情况下 +/- 1

## 5. 边界情况

| # | 边界情况 | 触发条件 | 处理策略 |
|---|---------|---------|---------|
| 1 | **教学站被跳过** | Host 选择跳过教学站 | DDA 修正值从 0 开始（无历史数据），直接使用第 2 站基准配置 |
| 2 | **单人游戏** | 仅 1 名玩家 | MaxEntityCount 减半（向下取整）；死亡表现比 maxDeaths = 1；DDA 照常运行 |
| 3 | **玩家全灭后重开** | 失败后立即重新开始 | DDA 修正值重置为 0；不继承上一局的调整状态 |
| 4 | **第 1 站表现极差** | 教学站就大量死亡/违反规则 | DDA 上调幅度有限（+15% 上限），不会让第 2 站变得不可能；同时考虑触发"提示系统"（显示操作建议） |
| 5 | **玩家故意拖时间** | 玩家在站点内不动或慢速探索 | timeRatio 会降至 0，DDA 上调难度；但倒计时机制本身会限制拖时间行为 |
| 6 | **DDA 导致的参数越界** | DDA 修正后参数超出合理范围 | 所有参数有独立的 clamp 范围：EntitySpeedMultiplier ∈ [0.5, 2.0]，ResourceSpawnMultiplier ∈ [0.3, 2.0] 等 |
| 7 | **多人游戏中表现差异大** | 部分玩家表现好，部分表现差 | DDA 使用全队平均值；不针对个体调整（统一难度） |
| 8 | **DDA 被关闭** | ddaEnabled = false | 所有站点使用基准配置，ddaModifier 始终为 0；用于测试和速通模式 |
| 9 | **站点生成与难度配置不同步** | 难度配置已更新但站点未重新生成 | 难度配置在 StationIntro 阶段锁定，Exploring 阶段内不变更；站点生成使用锁定时的配置 |
| 10 | **连续多站表现极端** | 连续 3 站 performanceScore < 0.2 | DDA 修正值已累积到上限（+15%）；考虑触发"怜悯机制"：第 4 站自动下调到 +10%（开放问题） |

## 6. 依赖关系

### 上游依赖

| 系统 | 依赖类型 | 接口契约 |
|------|---------|---------|
| 游戏状态管理 (22) | 硬依赖 | 查询 `GameManager.CurrentState` 确认处于 Playing 状态；在 GameOver 时重置 DDA 状态 |

### 下游被依赖

| 系统 | 依赖类型 | 数据接口 |
|------|---------|---------|
| 单局流程 (23) | 硬依赖 | 调用 `DifficultyManager.GetConfig(stationIndex)` 获取每站配置；调用 `AdvanceToNextStation()` 推进站点；调用 `ReportStationResult()` 反馈表现数据 |
| 站点生成 (13) | 硬依赖 | 查询 `DifficultyManager.GetCurrentConfig()` 获取实体配置、规则数量、资源生成率 |
| 实体系统 (4) | 软依赖 | 查询 `DifficultyManager.GetCurrentConfig()` 获取实体速度、检测范围倍率 |
| 理智系统 (6) | 软依赖 | 查询 `DifficultyManager.GetCurrentConfig().SanityDrainMultiplier` 调整理智消耗 |
| 资源系统 (7) | 软依赖 | 查询 `DifficultyManager.GetCurrentConfig().ResourceSpawnMultiplier` 调整资源生成 |
| 恐怖导演 (21) | 软依赖 | 查询当前难度等级调整恐怖节奏强度 |
| 玩家HUD (26) | 软依赖 | 查询 `DifficultyManager.GetCurrentConfig().Tier` 显示当前难度指示 |
| 玩家状态 (12) | 软依赖 | 查询 `DifficultyManager.GetCurrentConfig().DamageMultiplier` 和 `.DownedTimeMultiplier` 调整伤害和倒地时间 |

### 事件接口汇总

**DifficultyManager 发布**：

| 事件 | 携带数据 | 订阅者 |
|------|---------|--------|
| `Difficulty.ConfigChanged` | stationIndex, DifficultyConfig | 站点生成, 实体系统, 资源系统, 恐怖导演 |
| `Difficulty.DDAUpdated` | ddaModifier, performanceScore | 调试面板（仅开发模式） |

**DifficultyManager 订阅**：

| 事件 | 来源 | 行为 |
|------|------|------|
| `Run.StationCompleted` | 单局流程 (23) | 接收 StationResult，重算 DDA |
| `Run.StationEntered` | 单局流程 (23) | 更新 currentStationIndex，发布 ConfigChanged |
| `Game.StateChanged` | 游戏状态管理 (22) | 在 GameOver 时重置 DDA 状态 |

## 7. 调节旋钮

| 旋钮 | 类型 | 默认值 | 范围 | 说明 |
|------|------|--------|------|------|
| `ddaEnabled` | bool | true | true/false | 是否启用动态难度调整 |
| `ddaMaxAdjustment` | float | 0.15 | 0.0-0.3 | DDA 最大调整幅度（15% = ±15%） |
| `ddaSmoothingFactor` | float | 0.3 | 0.1-0.8 | DDA 平滑系数（越大越快响应） |
| `sanityLossThreshold` | float | 50 | 30-80 | 理智损耗预期阈值（用于计算 sanityRatio） |
| `entitySpeedClampMin` | float | 0.5 | 0.3-0.8 | 实体速度下限倍率 |
| `entitySpeedClampMax` | float | 2.0 | 1.5-3.0 | 实体速度上限倍率 |
| `resourceSpawnClampMin` | float | 0.3 | 0.1-0.5 | 资源生成率下限 |
| `resourceSpawnClampMax` | float | 2.0 | 1.5-3.0 | 资源生成率上限 |
| `stationConfigs` | DifficultyConfig[] | 5 个默认配置 | — | 各站点的基准难度配置（ScriptableObject） |
| `mercyThreshold` | int | 3 | 2-5 | 连续表现极差的站点数，触发怜悯机制（Phase 4） |

## 8. 视觉/音频需求

本系统不直接产生视觉或音频输出。难度变化通过下游系统间接体现：

- **实体速度/数量变化** → 由实体系统表现（更快的动画、更多的怪物出现）
- **资源减少** → 由资源系统表现（更少的拾取物）
- **理智消耗加快** → 由后处理系统表现（更快的视觉畸变）
- **倒计时变紧** → 由 HUD 系统表现（更短的倒计时数字）

## 9. UI 需求

### 难度指示（HUD）

| 元素 | 位置 | 内容 | 显示时机 |
|------|------|------|---------|
| 站点难度标签 | 站序指示器旁 | "Easy" / "Medium" / "Hard" 图标或文字 | StationIntro + Exploring |
| 实体类型提示 | StationIntro 广播 | "本站可能出现：注视者、模仿者" | StationIntro（3 秒） |

### 调试面板（仅开发模式）

| 元素 | 内容 |
|------|------|
| 当前 DifficultyConfig 全部字段 | 实时显示生效的参数值 |
| DDA 修正值 | 当前 ddaModifier + 趋势图 |
| 上一站 performanceScore | 四项指标的分解值 |
| DDA 开关 | 可在运行时切换 DDA 启用/禁用 |

### 结算画面集成

在单局结算画面的每站摘要中，显示该站的难度等级和 DDA 调整幅度（仅显示"难度微调：+5%"这样的简略信息，不暴露具体参数）。

## 10. 验收标准

**GIVEN** 4 人游戏 **WHEN** 进入第 1 站（Tutorial） **THEN** DifficultyManager 返回 Tutorial 配置：MaxEntityCount=1，EntitySpeedMultiplier=0.7，RuleCount=3，CountdownMultiplier=0.0

**GIVEN** 第 2 站开始 **WHEN** 查询 DifficultyConfig **THEN** 配置正确更新为 Easy 基准值，且发布 Difficulty.ConfigChanged 事件

**GIVEN** 第 3 站结束后 **WHEN** StationResult 传递给 DifficultyManager **THEN** DDA 修正值根据 performanceScore 正确计算，且在 [-0.15, +0.15] 范围内

**GIVEN** 玩家在前 3 站表现极好（performanceScore > 0.8） **WHEN** 进入第 4 站 **THEN** 实体速度和理智消耗比基准值低（ddaModifier 为负值），资源生成比基准值高

**GIVEN** 玩家在前 3 站表现极差（performanceScore < 0.3） **WHEN** 进入第 4 站 **THEN** 实体速度和理智消耗比基准值高（ddaModifier 为正值），但不超过基准值的 15%

**GIVEN** ddaEnabled = false **WHEN** 任意站点结束 **THEN** ddaModifier 始终为 0，所有参数使用基准值

**GIVEN** 单人游戏 **WHEN** 查询 MaxEntityCount **THEN** 返回基准值的一半（向下取整）

**GIVEN** 教学站被跳过 **WHEN** 进入第 2 站 **THEN** DDA 修正值从 0 开始，使用 Easy 基准配置

**GIVEN** 参数经 DDA 修正后 **WHEN** 超出独立 clamp 范围 **THEN** 参数被裁剪到安全范围（如 EntitySpeedMultiplier ∈ [0.5, 2.0]）

**GIVEN** 5 站全部完成 **WHEN** 查看 DDA 趋势 **THEN** 修正值变化平滑，无突变（相邻站点修正值差不超过 0.08）

## 11. 开放问题

| # | 问题 | 影响 | 建议 |
|---|------|------|------|
| 1 | **DDA 是否应该暴露给玩家？** | 暴露增加透明度但破坏隐形感；隐藏保持沉浸但可能被数据挖掘 | Phase 3 隐藏；Phase 4 考虑在设置中显示"难度已根据表现微调"的模糊提示 |
| 2 | **是否需要"怜悯机制"？** | 连续多站表现极差时自动下调更多，防止玩家流失 | 建议 Phase 3 不实现（观察数据）；Phase 4 根据测试数据决定阈值和下调幅度 |
| 3 | **DDA 是否应该考虑玩家数量变化？** | 站间有玩家断线/加入时，DDA 的基准是否需要调整 | 建议在 AdvanceToNextStation() 时重新计算 maxDeaths 等与玩家数相关的参数 |
| 4 | **自定义难度预设是否必要？** | "简单/普通/困难"预设可以让玩家主动选择体验 | Phase 4 考虑：简单模式 = DDA 上限降至 10%，困难模式 = DDA 关闭且基准值上浮 20% |
| 5 | **DDA 数据是否应该用于存档/统计？** | 记录每局的 DDA 曲线有助于分析和调优 | 建议在 RunCompleted/RunFailed 时保存 ddaModifier 历史到存档系统 |
| 6 | **实体类型解锁是否应该受 DDA 影响？** | 当前设计中实体类型与站点绑定，不受 DDA 影响 | 保持不变——实体类型是机制设计，不是数值调优 |
| 7 | **教学站的 DDA 是否有意义？** | Tutorial 站数据可能不足以支撑有效的 DDA 计算 | Tutorial 站不参与 DDA 计算（performanceScore 不纳入），从第 2 站开始生效 |
| 8 | **是否需要"难度锁定"机制？** | 防止玩家反复重开来操控 DDA | 建议每局独立计算，不继承上一局的 DDA 状态（已在 5.3 中处理） |

---

*下一步：更新 systems-index.md 和 active.md*
