# 规则怪谈系统 (Rule Horror) — 系统 #3

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 都市怪谈（核心差异化）、悬疑探索（规则解读）、社交紧张（信息不对称）
> **层**: Layer 2 — Feature（上游：异常切换 #2、站点生成 #13、站点数据 #14）

## 概述

**规则怪谈系统**是末班地铁最核心的差异化玩法。每个站点的墙壁上贴着规则告示——"如听到广播报站但车门未开，请远离车门""不要在23:00后进入卫生间""如果你看到另一个自己，不要与它对视"。这些规则中，有些是真规则（违反会遭受惩罚），有些是假规则（违反无后果，甚至是正确行为）。更恐怖的是，当站点进入异常状态后，规则的含义可能改变——一条在正常状态下保护你的规则，在异常状态下可能变成陷阱。

**玩家幻想**：你是深夜被困在地铁站的普通人。墙上贴着告示，像是前人留下的生存指南。你不知道哪些规则是真的，哪些是假的。你不知道异常什么时候会来。你只知道——如果你判断错了，代价可能是理智，甚至是生命。你必须阅读、推理、验证、遵守。规则是你唯一的武器，也可能是最危险的陷阱。

**设计哲学**：规则文本是恐怖体验的核心载体。每一条规则都暗示着一种威胁——规则不会告诉你"怪物在哪里"，但会告诉你"不要做什么"。玩家通过规则反推威胁的存在，这种"阅读恐怖"比直接的视觉恐怖更深层。系统的目标是让玩家对每一条规则都产生**敬畏**——不是因为 UI 提示"这条规则是真的"，而是因为上次违反它时，灯灭了。

## 玩家体验

**情感锚点**：阅读规则的那一刻。你站在告示牌前，灯光昏暗，规则文字泛黄。你读到"如果听到身后有脚步声，不要回头"。你刚想转身看看队友在哪——突然想起这条规则。你僵住了。身后真的有脚步声吗？还是你的幻觉？你决定不回头。但另一条规则说"永远不要背对走廊超过5秒"。你该怎么办？

**探索节奏**：

- **到达期**：进入站点，寻找告示牌，快速阅读规则——建立初始"规则库"
- **碎片期**：探索站点各处，收集规则碎片——碎片可能揭示某条规则的真假
- **验证期**：通过环境线索和实际行动验证规则——"这条规则说不要进卫生间，但钥匙卡在里面"
- **异常期**：站点切换到异常状态，规则含义可能改变——"刚才那条规则还有效吗？"
- **决策期**：基于不完整信息做出判断——遵守或违反某条规则
- **后果期**：承受判断的后果——理智下降、实体出现，或者安全通过

**情绪弧线**：

```
好奇 → 谨慎 → 焦虑 → 纠结 → 恐惧 → 释然（或崩溃）
  ↑                              ↑
阅读规则                    违反规则的后果
```

**涌现玩法**：

- 同一站点不同局的规则变体不同 → 玩家不能背板，必须每次重新阅读和判断
- 队友可能看到不同版本的规则碎片 → 通过语音交流拼凑真相，但队友可能记错或误导
- 矛盾规则：两条规则直接冲突 → 玩家必须判断哪条是真的，哪条是陷阱
- 异常状态下规则含义改变 → 玩家必须重新评估所有已知规则
- 假规则可能是故意的陷阱 → 违反假规则无后果，但遵守假规则可能浪费时间或错过资源

## 详细设计

### 1. 核心规则

**设计目标**：构建一个基于已有 `StationRuleSet` 数据结构的规则验证和惩罚系统。系统负责：规则状态管理（正常/异常含义）、玩家行为验证（是否违反规则）、矛盾检测（规则间冲突）、惩罚执行（理智下降、事件触发）。系统不负责规则文本的显示（由规则阅读UI #29 和告示牌UI #30 负责）。

**核心原则**：

| 原则 | 说明 |
|------|------|
| **数据驱动** | 所有规则内容、真假、条件、惩罚来自 ScriptableObject，系统只负责逻辑 |
| **事件驱动** | 系统通过 EventBus 发布规则事件，下游系统自行响应 |
| **不透明** | 系统永远不告诉玩家"这条规则是真的/假的"，玩家必须自行判断 |
| **多人独立** | 每个玩家独立验证规则遵守情况，信息不同步（鼓励语音交流） |
| **状态感知** | 规则验证逻辑根据当前站点状态（正常/异常）选择不同的解释 |

### 2. 规则生命周期

```
站点加载
    │
    ▼
┌──────────────────┐
│ RuleSystem.Init  │  ← 从 StationRuleSet 随机选择一个 RuleVariant
│ 选择规则变体      │  ← 注册异常切换事件监听
└──────┬───────────┘
       │
       ▼
┌──────────────────┐
│ 规则展示期       │  ← 告示牌显示 fullRuleText
│ (正常状态)       │  ← 碎片开始散落在站点各处
│                  │  ← 规则验证以"正常含义"运行
└──────┬───────────┘
       │ AnomalyEvents.SwitchComplete
       ▼
┌──────────────────┐
│ 规则变异期       │  ← 规则含义可能改变
│ (异常状态)       │  ← 告示牌文字可能扭曲/变化
│                  │  ← 规则验证以"异常含义"运行
└──────┬───────────┘
       │ 玩家离开站点 / 游戏结束
       ▼
┌──────────────────┐
│ RuleSystem.Clean │  ← 清除所有规则状态
└──────────────────┘
```

### 3. 规则状态模型

每条规则在运行时有一个状态，追踪玩家对它的认知和验证情况：

```csharp
public class RuleState
{
    public string ruleId;                       // 规则 ID（来自 RuleEntry.ruleId）
    public RuleEntry entry;                     // 规则数据引用

    // 玩家认知状态
    public bool isDiscovered;                   // 玩家是否已阅读此规则
    public bool isFragmentCollected;            // 是否已收集到相关碎片

    // 验证状态
    public RuleVerificationStatus verification; // 验证状态（见下表）
    public int violationCount;                  // 违反次数（累计）
    public float lastViolationTime;             // 上次违反时间

    // 异常状态影响
    public bool meaningChanged;                 // 异常状态下含义是否改变
    public RuleMeaningChangeType changeType;    // 含义变化类型
}

public enum RuleVerificationStatus
{
    Unverified,     // 未验证 — 玩家尚未确认此规则真假
    PartiallyVerified, // 部分验证 — 通过碎片或环境线索有初步判断
    ConfirmedTrue,  // 确认真 — 通过遵守后无事/违反后受罚确认
    ConfirmedFalse  // 确认假 — 通过违反后无事确认
}

public enum RuleMeaningChangeType
{
    None,           // 无变化 — 异常状态下规则含义不变
    Inverted,       // 反转 — "不要做X"变成"必须做X"
    Extended,       // 扩展 — 增加新条件（如"仅在广播响起时生效"）
    Intensified,    // 强化 — 违反后果加重
    Nullified       // 失效 — 异常状态下此规则不再生效
}
```

### 4. 规则含义变化机制

当站点切换到异常状态时，部分规则的含义可能改变。变化类型由 `RuleEntry` 中的配置决定。

**含义变化配置扩展**（在 RuleEntry 中新增字段）：

```csharp
// RuleEntry 扩展字段
public RuleMeaningChange meaningChange;  // 异常状态下的含义变化配置

[System.Serializable]
public class RuleMeaningChange
{
    public RuleMeaningChangeType changeType;    // 变化类型
    public string abnormalRuleText;             // 异常状态下的替代文本（可选）
    public RuleEffect abnormalViolation;        // 异常状态下的违反效果（可选，覆盖原效果）
    public AnomalyType requiredAnomaly;         // 需要哪种异常类型才触发变化（可选）
}
```

**含义变化矩阵**：

| 变化类型 | 正常含义 | 异常含义 | 示例 |
|----------|---------|---------|------|
| None | 规则始终有效 | 规则始终有效 | "不要触碰墙壁" — 两种状态下都有效 |
| Inverted | "不要做X" | "必须做X" | "不要看镜子" → "必须看镜子" |
| Extended | "不要做X" | "不要在Y条件下做X" | "不要回头" → "不要在广播响起时回头" |
| Intensified | 违反后果=Warning | 违反后果=Critical | "不要跑" — 正常时小罚，异常时致命 |
| Nullified | 规则有效 | 规则失效 | "出口在左侧" — 异常时出口消失，规则无意义 |

**设计意图**：含义变化制造了最深层的不确定性。玩家在正常状态下记住了所有规则，但异常来临时，他们必须重新评估——"这条规则还有效吗？它的含义变了吗？"这种认知重负是规则怪谈的核心恐怖感来源。

### 5. 矛盾规则检测

矛盾规则是规则怪谈系统中最有趣的设计工具——两条规则直接冲突，玩家必须判断哪条是真的。

**矛盾定义**：

```csharp
[System.Serializable]
public class RuleContradiction
{
    public string ruleIdA;                      // 规则 A 的 ID
    public string ruleIdB;                      // 规则 B 的 ID
    public ContradictionType type;              // 矛盾类型
    public string resolutionHint;               // 解谜提示（通过碎片或环境线索揭示）
}

public enum ContradictionType
{
    DirectOpposite,     // 直接对立 — "不要看镜子" vs "必须看镜子"
    ConditionalConflict,// 条件冲突 — "不要在23:00后进卫生间" vs "必须在23:00前进卫生间"
    ScopeOverlap        // 范围重叠 — "只在站台活动" vs "不要在站台停留超过3分钟"
}
```

**矛盾检测逻辑**：

系统在初始化时预计算所有规则对之间的矛盾关系。矛盾关系在 `StationRuleSet` 中由设计师显式配置（不做自动检测——自动检测自然语言矛盾不可靠）。

**矛盾解决**：当两条矛盾规则都被发现时，玩家面临判断：
- 如果一条是真规则、一条是假规则 → 违反真规则受罚，违反假规则无事
- 如果两条都是真规则 → 这是"不可能情况"——意味着玩家理解有误，或规则含义已因异常状态改变
- 系统不提供任何提示，玩家必须通过验证（试错或碎片）解决矛盾

### 6. 违反判定机制

**判定流程**：

```
玩家执行动作
    │
    ▼
RuleSystem.CheckViolation(playerId, action)
    │
    ├── 遍历当前激活的规则
    │   ├── 规则未被发现 → 跳过（玩家还没读过这条规则，不判定违反）
    │   ├── 规则条件不匹配 → 跳过
    │   └── 规则条件匹配 → 标记违反
    │
    ├── 判断规则真假
    │   ├── isTrueRule = true → 执行惩罚
    │   └── isTrueRule = false → 无后果（假规则）
    │
    └── 发布事件
        ├── RuleEvents.ViolationOccurred（真规则违反）
        └── RuleEvents.FalseRuleViolated（假规则违反 — 用于统计/UI）
```

**关键设计决策：未发现的规则不判定违反**。

如果玩家从未阅读过某条规则（未靠近告示牌或未收集到相关碎片），系统不会因为玩家"无意中"违反了它而施加惩罚。理由：
- 惩罚的前提是"玩家做出了错误判断"，而非"玩家不知道规则存在"
- 这保证了规则怪谈是"阅读-判断-决策"的游戏，而非"随机死亡"的游戏
- 但一旦玩家阅读了规则，即使忘记了内容，系统仍然判定违反（"你读过了，你应该记住"）

**违反判定条件匹配**：

```csharp
// 玩家动作数据结构
public struct PlayerAction
{
    public ActionType type;             // 动作类型
    public string targetId;             // 目标对象 ID（区域、物件等）
    public Vector3 position;            // 动作发生位置
    public float timestamp;             // 动作时间戳
}

public enum ActionType
{
    EnterZone,      // 进入某个区域（如卫生间、站台）
    LeaveZone,      // 离开某个区域
    LookAt,         // 注视某个目标（持续 > 1 秒）
    UseItem,        // 使用物品
    WaitFor,        // 在某处停留超过阈值时间
    MoveDuring      // 在特定条件下移动（如广播响起时移动）
}

// 规则条件匹配逻辑
public bool DoesActionViolateRule(PlayerAction action, RuleEntry rule, AnomalyState state)
{
    // 1. 确定当前状态下的规则含义
    var effectiveRule = GetEffectiveRule(rule, state);

    // 2. 检查触发条件 — 动作类型必须匹配规则的 triggerType
    if (!IsConditionMet(effectiveRule.condition, action))
        return false;

    // 3. 检查是否在规则的适用范围内
    if (!IsInScope(effectiveRule, action))
        return false;

    return true;
}

// 触发条件匹配 — 根据 triggerType 判断动作是否触发规则
private bool IsConditionMet(RuleCondition condition, PlayerAction action)
{
    switch (condition.triggerType)
    {
        case TriggerType.Proximity:
            // 动作类型为 EnterZone/LeaveZone，且目标在触发距离内
            return (action.type == ActionType.EnterZone || action.type == ActionType.LeaveZone)
                && Distance(action.position, condition.triggerTarget) <= condition.triggerThreshold;

        case TriggerType.TimeBased:
            // 动作类型为 WaitFor，且停留时间超过阈值
            return action.type == ActionType.WaitFor
                && action.timestamp >= condition.triggerThreshold;

        case TriggerType.StateBased:
            // 当前状态值（如理智）满足阈值条件
            return GetPlayerStateValue(action.targetId, condition.stateKey) <= condition.triggerThreshold;

        case TriggerType.Environmental:
            // 关联的异常类型当前激活
            return IsAnomalyActive(condition.linkedAnomaly);

        default:
            return false;
    }
}

// 适用范围检查 — 动作目标是否在规则的管辖范围内
private bool IsInScope(RuleEntry rule, PlayerAction action)
{
    // 如果规则指定了适用区域，动作必须发生在该区域内
    if (rule.applicableZones != null && rule.applicableZones.Length > 0)
    {
        return rule.applicableZones.Contains(action.targetId);
    }
    // 无区域限制 = 全站适用
    return true;
}

// 获取当前状态下的有效规则含义
private RuleEntry GetEffectiveRule(RuleEntry rule, AnomalyState state)
{
    if (state == AnomalyState.Abnormal && rule.meaningChange != null)
    {
        // 异常状态下，应用含义变化
        return ApplyMeaningChange(rule, rule.meaningChange);
    }
    return rule;
}
```

### 7. 违反惩罚系统

惩罚由 `RuleEffect` 定义，系统负责执行：

```csharp
public void ExecuteViolation(RuleEntry rule, string playerId)
{
    var effect = GetCurrentEffect(rule, playerId);

    // 1. 理智惩罚
    if (effect.sanityPenalty > 0)
    {
        SanitySystem.Instance.ReduceSanity(playerId, effect.sanityPenalty);
    }

    // 2. 后果事件
    if (!string.IsNullOrEmpty(effect.consequenceEvent))
    {
        // 延迟触发
        if (effect.delaySeconds > 0)
        {
            StartCoroutine(DelayedConsequence(effect.consequenceEvent, effect.delaySeconds));
        }
        else
        {
            EventBus.Publish(effect.consequenceEvent, new RuleConsequenceData
            {
                ruleId = rule.ruleId,
                playerId = playerId,
                severity = effect.severity
            });
        }
    }

    // 3. 记录违反
    RecordViolation(rule.ruleId, playerId);
}
```

**惩罚严重度参考**（由设计师在 `RuleEffect.severity` 中配置）：

| 严重度 | 理智惩罚 | 后果事件示例 | 适用场景 |
|--------|---------|-------------|---------|
| Warning | 5-10 | 屏幕边缘暗化、低语声 | 首次违反、轻微规则 |
| Danger | 15-25 | 幻觉出现、灯光闪烁 | 重要规则、重复违反 |
| Critical | 30-50 | 实体出现、出口关闭 | 核心规则、致命陷阱 |
| Fatal | 100 | 直接死亡 | 极少数"绝对不要做"的规则 |

**渐进惩罚**：系统追踪每条规则的违反次数。重复违反同一规则时，惩罚严重度自动提升一级：

```
effectiveSeverity = min(rule.effect.severity + violationCount - 1, Fatal)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| rule.effect.severity | enum | Warning–Fatal | 规则配置的基础严重度 |
| violationCount | int | 1–∞ | 该规则的累计违反次数 |
| effectiveSeverity | enum | Warning–Fatal | 实际执行的严重度（clamp 到 Fatal） |

**输出范围**：Warning 到 Fatal 的枚举值，向上 clamp。

**Worked Example**：
- 规则"不要看镜子"，S_base = Warning (0)
- 第1次违反（V=1）：S_effect = min(0 + 1 - 1, 3) = min(0, 3) = 0 → Warning → 理智 -5
- 第2次违反（V=2）：S_effect = min(0 + 2 - 1, 3) = min(1, 3) = 1 → Danger → 理智 -15 + 幻觉
- 第3次违反（V=3）：S_effect = min(0 + 3 - 1, 3) = min(2, 3) = 2 → Critical → 理智 -30 + 实体出现

**公式说明**：V 从 1 开始计数，V-1 保证第 1 次违反不加罚（使用基础严重度）。渐进惩罚从第 2 次违反开始生效。

### 8. 多人规则同步

**设计决策：规则认知状态本地化，违反事件全局广播**。

| 数据类型 | 同步方式 | 理由 |
|----------|---------|------|
| 规则发现状态（isDiscovered） | 本地 | 每个玩家独立发现规则，信息不对称制造社交紧张 |
| 规则验证状态（verification） | 本地 | 每个玩家独立验证，鼓励语音交流 |
| 违反事件 | RPC 广播 | 所有玩家需要知道谁违反了规则（可能影响团队） |
| 矛盾规则解决 | 本地 | 每个玩家独立判断 |

**多人场景示例**：
- 玩家A读到了规则"不要进卫生间"，但没告诉队友
- 玩家B不知道这条规则，走进了卫生间，触发违反
- 系统广播违反事件："某人违反了规则"
- 玩家A意识到B不知道这条规则，通过语音告诉B
- 但A也可能记错了规则内容，或A读到的是假规则——信息的可靠性取决于玩家自己

### 9. 规则碎片系统

规则碎片是散落在站点各处的可读物品（与可读物品系统 #15 联动），收集后揭示部分规则信息。

**碎片类型**：

```csharp
public enum FragmentType
{
    RuleReveal,         // 揭示一条未发现的规则
    TruthIndicator,     // 暗示某条规则的真假（不直接说"这是真的"）
    ContradictionHint,  // 暴露矛盾规则的存在
    AnomalyWarning      // 暗示某条规则在异常状态下会变化
}
```

**碎片内容示例**：

| 碎片类型 | 碎片文本示例 | 揭示的信息 |
|----------|-------------|-----------|
| RuleReveal | "第4条：永远不要在广播响起时看向隧道" | 揭示第4条规则的存在 |
| TruthIndicator | "有人在第2条规则旁画了个叉" | 暗示第2条可能是假规则 |
| ContradictionHint | "我试过遵守第1条和第3条，但它们不可能同时满足" | 暴露第1条和第3条矛盾 |
| AnomalyWarning | "灯灭之后，规则就变了" | 暗示异常状态下规则含义改变 |

**碎片与异常检测联动**：碎片的存在本身可能是一个差异物件——在异常状态下，碎片内容可能改变（文字扭曲、新增内容、消失）。这与异常检测系统 #1 的差异检测机制联动。

## 公式

### 1. 违反惩罚计算

**渐进惩罚公式**：

```
S_effect = min(S_base + V - 1, S_fatal)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| S_base | int | 0–3 | 规则配置的基础严重度（Warning=0, Danger=1, Critical=2, Fatal=3） |
| V | int | 1–∞ | 该规则的累计违反次数 |
| S_fatal | int | 3 | 致死严重度上限（Fatal） |
| S_effect | int | 0–3 | 实际执行的严重度 |

**输出范围**：[0, 3] 的整数，向上 clamp 到 Fatal。

**理智惩罚映射**：

```
P_sanity = Lookup(S_effect) × M_difficulty
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| S_effect | int | 0–3 | 实际严重度 |
| Lookup(S_effect) | int | 5–100 | 严重度到理智惩罚的映射表 |
| M_difficulty | float | 0.5–2.0 | 难度系数（由 DifficultyManager 提供） |
| P_sanity | float | 2.5–200 | 实际理智惩罚值 |

**严重度映射表**：

| S_effect | Lookup(S_effect) | 理由 |
|----------|-----------------|------|
| Warning (0) | 5 | 轻微警告，玩家感到不安 |
| Danger (1) | 20 | 明显惩罚，玩家开始紧张 |
| Critical (2) | 40 | 严重惩罚，玩家面临危机 |
| Fatal (3) | 100 | 致死惩罚，直接死亡 |

**输出范围**：理智惩罚值，最终由理智系统 #6 的 clamp 逻辑限制在 [0, maxSanity] 范围内。

**Worked Example**：
- 规则"不要看镜子"，S_base = Warning (0)
- 玩家第2次违反（V=2）
- S_effect = min(0 + 2 - 1, 3) = min(1, 3) = 1 → Danger
- Lookup(1) = 20，M_difficulty = 1.0（普通难度）
- P_sanity = 20 × 1.0 = 20 → 玩家理智下降 20 点

### 2. 规则条件匹配

规则条件匹配基于 `RuleCondition` 的触发类型：

**Proximity 条件**：

```
IsTriggered = Distance(player, triggerTarget) ≤ triggerThreshold
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| Distance(player, triggerTarget) | float | 0–∞ | 玩家到触发目标的距离（米） |
| triggerThreshold | float | 0.5–20 | 触发距离阈值（米） |
| IsTriggered | bool | true/false | 是否在触发范围内 |

**TimeBased 条件**：

```
IsTriggered = timeInStation ≥ triggerThreshold
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| timeInStation | float | 0–∞ | 玩家在当前站点的停留时间（秒） |
| triggerThreshold | float | 30–600 | 时间阈值（秒） |
| IsTriggered | bool | true/false | 是否满足时间条件 |

**StateBased 条件**：

```
IsTriggered = currentState ≤ triggerThreshold
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| currentState | float | 0–100 | 当前状态值（如理智值） |
| triggerThreshold | float | 0–100 | 阈值（如"理智低于30"） |
| IsTriggered | bool | true/false | 是否满足状态条件 |

**Environmental 条件**：

```
IsTriggered = IsAnomalyActive(linkedAnomaly)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| linkedAnomaly | AnomalyType | 枚举值 | 关联的异常类型 |
| IsAnomalyActive() | bool | true/false | 该异常类型是否当前激活 |
| IsTriggered | bool | true/false | 是否满足环境条件 |

### 3. 矛盾规则概率分布

矛盾规则在规则变体中的出现概率：

```
P_contradiction = min(C_base × (1 + D_factor), C_max)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| C_base | float | 0.2–0.5 | 基础矛盾概率 |
| D_factor | float | 0–1 | 难度系数（Tutorial=0, Boss=1） |
| C_max | float | 0.8 | 最大矛盾概率 |
| P_contradiction | float | 0.2–0.8 | 实际矛盾概率 |

**输出范围**：[C_base, C_max] 区间内的概率值。

**Worked Example**：
- C_base = 0.3, D_factor = 0.5（Medium 难度）, C_max = 0.8
- P_contradiction = min(0.3 × 1.5, 0.8) = min(0.45, 0.8) = 0.45
- 45% 的规则变体中会包含至少一对矛盾规则

### 4. 碎片揭示概率

碎片揭示的信息明确度：

```
Clarity = C_base + (F_count / F_total) × C_range
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| C_base | float | 0.2–0.4 | 基础信息明确度（第一个碎片给的信息很模糊） |
| F_count | int | 0–F_total | 已收集的相关碎片数量 |
| F_total | int | 1–5 | 该规则相关的碎片总数 |
| C_range | float | 0.4–0.6 | 明确度增长范围 |
| Clarity | float | 0.2–1.0 | 信息明确度（1.0 = 完全确定） |

**输出范围**：[C_base, C_base + C_range] 区间，clamp 到 [0, 1]。

**Worked Example**：
- C_base = 0.3, C_range = 0.5, F_total = 3
- 收集 0 个碎片：Clarity = 0.3（很模糊）
- 收集 1 个碎片：Clarity = 0.3 + (1/3) × 0.5 = 0.47
- 收集 2 个碎片：Clarity = 0.3 + (2/3) × 0.5 = 0.63
- 收集 3 个碎片：Clarity = 0.3 + (3/3) × 0.5 = 0.80（接近确定）

## 边界情况

| # | 边界情况 | 触发条件 | 处理策略 |
|---|---------|---------|---------|
| 1 | **规则变体中所有规则都是真规则** | 设计师配置错误，trueRuleCount = rules.Length | 系统启动时校验，记录警告。允许运行——只是没有假规则，降低不确定性但不破坏游戏 |
| 2 | **规则变体中所有规则都是假规则** | 设计师配置错误，falseRuleCount = rules.Length | 系统启动时校验，记录警告。允许运行——玩家发现所有规则都是假的也是一种体验 |
| 3 | **玩家从未阅读任何规则** | 玩家跳过告示牌直接探索 | 系统不判定任何违反（未发现的规则不触发惩罚）。但玩家也无法获得规则提供的保护信息 |
| 4 | **规则碎片引用了不存在的规则变体** | 碎片的 ruleVariantId 与当前变体不匹配 | 碎片仍然生成，但内容显示为"模糊不清的文字"（通用降级），记录警告 |
| 5 | **异常状态下规则含义变化，但玩家正在验证该规则** | 切换发生在验证过程中 | 切换瞬间中断验证，规则状态重置为 Unverified，玩家必须重新验证 |
| 6 | **两条矛盾规则同时被违反** | 玩家执行了一个同时违反两条矛盾规则的动作 | 两条规则各自独立判定违反，各自执行惩罚。矛盾规则不是"二选一免罚"——它们是"两个陷阱" |
| 7 | **规则条件的触发目标不存在** | Proximity 条件的 triggerTarget 在当前站点中找不到 | 条件永远不触发，规则永远不被违反。记录警告，不阻断游戏 |
| 8 | **同一玩家同时触发多条规则的违反** | 一个动作同时违反多条规则 | 每条规则独立判定、独立惩罚。惩罚叠加——一个动作可能同时违反多条规则 |
| 9 | **规则碎片在异常状态下内容改变** | 碎片是差异物件，异常切换后内容变化 | 与异常检测系统 #1 联动：已收集的碎片内容不变（玩家记忆中的是旧版本），未收集的碎片显示新版本 |
| 10 | **玩家在规则惩罚延迟期间离开站点** | 规则惩罚有 delaySeconds，玩家在此期间进入列车 | 惩罚在离开站点时立即执行（不丢失），或取消（取决于设计师选择，由配置决定） |
| 11 | **Host 断线时规则状态未同步** | Host 在验证过程中断线 | 规则认知状态是本地的，不受 Host 迁移影响。违反事件已广播的不重发，未广播的由新 Host 继续 |
| 12 | **规则文本为空或缺失** | RuleEntry.ruleText 为空字符串 | 系统跳过该规则，不生成告示牌条目，记录警告 |

## 依赖关系

### 上游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 异常切换 #2 | 当前站点状态（正常/异常）、切换事件 | `IAnomalySwitching.GetCurrentState()`, `AnomalyEvents.SwitchComplete` |
| 站点生成 #13 | 规则物件（告示牌、碎片）的位置和生成 | 站点生成系统负责放置规则相关物件，规则系统负责逻辑 |
| 站点数据 #14 | StationRuleSet、RuleVariant、RuleEntry 配置 | `StationData.ruleSet` |

### 下游依赖（本系统被依赖）

| 系统 | 依赖内容 | 事件/接口 |
|------|---------|----------|
| 理智系统 #6 | 规则违反时的理智惩罚 | `SanitySystem.ReduceSanity(playerId, amount)` |
| 实体系统 #4 | Critical/Fatal 违反触发实体出现 | `RuleEvents.ViolationOccurred` + consequenceEvent |
| 异常检测 #1 | 规则碎片作为差异物件 | 碎片内容在异常状态下可能变化 |
| 可读物品 #15 | 规则碎片的可读物品数据 | `RuleFragment.readableItem` |
| 恐怖导演 #21 | 规则违反事件用于恐怖节奏调整 | `RuleEvents.ViolationOccurred` |
| 规则阅读UI #29 | 规则文本、发现状态、验证状态 | `IRuleSystem.GetRuleDisplayData()` |
| 告示牌UI #30 | 告示牌上显示的规则文本 | `IRuleSystem.GetVariantText()` |
| 玩家HUD #26 | 规则违反警告、碎片收集进度 | `RuleEvents.ViolationOccurred`, `RuleEvents.FragmentCollected` |

### 接口契约

```csharp
public interface IRuleSystem
{
    // 初始化规则系统（站点加载时调用）
    void Initialize(StationRuleSet ruleSet);

    // 查询当前激活的规则变体
    RuleVariant GetCurrentVariant();

    // 查询规则发现状态（本地玩家）
    bool IsRuleDiscovered(string ruleId);

    // 查询规则验证状态（本地玩家）
    RuleVerificationStatus GetVerificationStatus(string ruleId);

    // 查询规则在当前状态下的有效含义
    RuleEntry GetEffectiveRule(string ruleId);

    // 获取规则显示数据（供 UI 使用）
    RuleDisplayData GetRuleDisplayData(string ruleId);

    // 手动标记规则为已发现（碎片收集时调用）
    void DiscoverRule(string ruleId);

    // 执行规则违反判定
    void CheckViolation(string playerId, PlayerAction action);

    // 查询矛盾规则列表
    RuleContradiction[] GetContradictions();

    // 查询碎片收集进度
    int GetFragmentCount(string ruleId);
    int GetTotalFragmentCount(string ruleId);
}
```

**事件定义**：

```csharp
public static class RuleEvents
{
    // 规则被发现（玩家阅读告示牌或收集碎片）
    public const string RuleDiscovered = "rule.discovered";

    // 规则违反（真规则）
    public const string ViolationOccurred = "rule.violation";

    // 假规则违反（用于统计/UI，无惩罚）
    public const string FalseRuleViolated = "rule.false_violation";

    // 规则含义变化（异常状态触发）
    public const string MeaningChanged = "rule.meaning_changed";

    // 矛盾规则被发现
    public const string ContradictionFound = "rule.contradiction_found";

    // 碎片收集
    public const string FragmentCollected = "rule.fragment_collected";

    // 规则验证完成（确认真假）
    public const string VerificationComplete = "rule.verification_complete";
}
```

## 调节旋钮

| 旋钮 | 类型 | 默认值 | 范围 | 影响 |
|------|------|--------|------|------|
| `minTrueRuleRatio` | float | 0.4 | 0.2–0.8 | 真规则在总规则中的最低比例。太低→玩家觉得所有规则都是假的，失去信任感 |
| `maxRuleCount` | int | 6 | 3–10 | 单个规则变体中的最大规则数量。太多→信息过载，太少→不确定性不足 |
| `violationSanityMultiplier` | float | 1.0 | 0.5–3.0 | 违反惩罚理智倍率。全局调节惩罚力度 |
| `progressivePenaltyEnabled` | bool | true | — | 是否启用渐进惩罚。false = 每次违反惩罚固定 |
| `undiscoveredRuleSafe` | bool | true | — | 未发现的规则是否安全。false = 即使未发现也会触发惩罚（硬核模式） |
| `fragmentClarityBase` | float | 0.3 | 0.1–0.5 | 碎片信息基础明确度。太低→碎片没用，太高→碎片太直接 |
| `contradictionBaseProbability` | float | 0.3 | 0–0.5 | 矛盾规则基础概率。太高→每站都有矛盾，降低特殊感 |
| `meaningChangeRatio` | float | 0.3 | 0–0.6 | 异常状态下含义改变的规则比例。太高→玩家无法记忆规则 |
| `violationDelayDefault` | float | 0 | 0–5 | 违反惩罚默认延迟（秒）。>0 给玩家短暂的"意识到错误"窗口 |
| `ruleDiscoveryRadius` | float | 2.0 | 1–5 | 阅读告示牌的触发距离（米）。太近→玩家必须贴墙，太远→容易误触 |
| `fragmentCollectionRadius` | float | 1.5 | 0.5–3 | 收集碎片的触发距离（米） |
| `meaningChangeNotifyDelay` | float | 2.0 | 0–10 | 含义变化通知延迟（秒）。0 = 立即通知（降低恐怖感），>0 = 延迟通知（玩家不知道什么时候变了） |

## 视觉/音频需求

### 规则告示牌视觉

| 状态 | 视觉效果 | 说明 |
|------|---------|------|
| 正常状态 | 泛黄纸张、黑色印刷文字 | 普通告示牌，给人"前人留下的生存指南"的感觉 |
| 异常状态（文字变化） | 文字微微扭曲、部分文字变红或模糊 | 暗示规则含义已变，但不直接告诉玩家哪里变了 |
| 异常状态（文字消失） | 部分规则文字逐渐褪色/消失 | 暗示该规则可能已失效 |
| 违反惩罚触发 | 屏幕边缘暗化、轻微色差 | 与异常检测的反馈风格一致，微妙而非直接 |

### 规则碎片视觉

| 状态 | 视觉效果 | 说明 |
|------|---------|------|
| 未收集 | 碎片物件在环境中微微发光（可选） | 引导玩家发现，但光效应微妙 |
| 已收集 | 碎片物件消失，内容加入玩家笔记 | 收集反馈 |
| 异常状态下（未收集） | 碎片文字扭曲或碎片消失 | 差异物件，与异常检测联动 |

### 音频效果

| 事件 | 音效 | 说明 |
|------|------|------|
| 阅读规则 | 纸张翻动声 + 低沉的嗡鸣 | 阅读本身就有不安感 |
| 规则违反 | 刺耳的金属摩擦声 + 心跳加速 | 惩罚反馈 |
| 含义变化 | 远处的低频隆隆声 | 暗示环境在变化，但不直接关联到规则 |
| 矛盾规则发现 | 两个不和谐的音调叠加 | 听觉上暗示"冲突" |
| 碎片收集 | 清脆的纸张声 + 短暂的旋律 | 正向反馈，鼓励收集 |

## UI 需求

### 规则阅读 UI（系统 #29 实现，本系统提供数据）

| UI 元素 | 数据来源 | 说明 |
|---------|---------|------|
| 规则全文 | `RuleVariant.fullRuleText` | 告示牌上显示的完整规则文本 |
| 单条规则 | `RuleEntry.ruleText` | 分条显示，支持高亮已发现的规则 |
| 规则序号 | `RuleEntry.ruleNumber` | 规则编号（1, 2, 3...） |
| 含义变化指示 | `RuleMeaningChange.abnormalRuleText` | 异常状态下的替代文本（如果配置了） |

### 玩家笔记 UI

| UI 元素 | 数据来源 | 说明 |
|---------|---------|------|
| 已发现规则列表 | `RuleState.isDiscovered` | 玩家可以随时查看已发现的规则 |
| 碎片收集进度 | `GetFragmentCount()` / `GetTotalFragmentCount()` | "已收集 X/Y 碎片" |
| 规则验证状态 | `RuleState.verification` | 可选显示——用图标表示"未验证/疑似真/疑似假" |

**设计约束**：验证状态的显示应极度克制。建议不显示"已确认真/假"，而是用模糊的图标（如问号、感叹号）暗示不确定性。玩家不应从 UI 获得确定性——确定性来自他们自己的判断。

## 验收标准

| # | 标准 | 验证方法 |
|---|------|---------|
| AC-1 | 站点加载后，规则系统从 StationRuleSet 中随机选择一个变体并初始化 | 自动化测试：加载站点，调用 GetCurrentVariant()，验证返回非 null 且属于 ruleSet.variants |
| AC-2 | 玩家在告示牌触发范围内，规则被标记为已发现 | 手动测试：走近告示牌，验证 IsRuleDiscovered() 返回 true |
| AC-3 | 违反真规则时，理智值按公式下降 | 自动化测试：模拟违反 Warning 级真规则，验证理智下降 = 5 × difficultyMultiplier |
| AC-4 | 违反假规则时，理智值不变 | 自动化测试：模拟违反假规则，验证理智值不变 |
| AC-5 | 未发现的规则不会触发违反判定 | 自动化测试：未阅读规则的情况下执行违规动作，验证无惩罚 |
| AC-6 | 异常切换后，配置了含义变化的规则正确切换含义 | 自动化测试：触发异常切换，调用 GetEffectiveRule()，验证含义已变 |
| AC-7 | 矛盾规则对在初始化时被正确识别 | 自动化测试：加载包含矛盾规则的变体，调用 GetContradictions()，验证返回正确对数 |
| AC-8 | 渐进惩罚：同一规则第2次违反比第1次惩罚更重 | 自动化测试：模拟两次违反同一规则，验证第2次 severity 更高 |
| AC-9 | 碎片收集后，相关规则被标记为已发现 | 手动测试：收集碎片，验证对应规则的 isDiscovered = true |
| AC-10 | 多人游戏中，不同玩家的规则发现状态独立 | 多人测试：玩家A阅读规则，验证玩家B的 IsRuleDiscovered() 仍为 false |

## 开放问题

| # | 问题 | 影响 | 建议 |
|---|------|------|------|
| 1 | **规则文本是否支持富文本标记？** | 影响规则阅读 UI 的实现 | 建议 MVP 支持基础富文本（`<b>`, `<color>`），让关键规则可以高亮。异常状态下变色文字用于暗示含义变化 |
| 2 | **玩家是否可以"分享"已发现的规则？** | 影响多人信息不对称设计 | 建议不做游戏机制上的分享（如"标记规则为队友可见"），只通过语音自然交流。保持信息不对称 |
| 3 | **规则碎片是否应该有固定位置还是随机位置？** | 影响复玩性和探索设计 | 建议碎片位置在 LayoutConfig 中固定，但碎片内容与规则变体绑定。不同变体的碎片放在同一位置但内容不同 |
| 4 | **违反惩罚延迟期间是否给玩家视觉/音频预警？** | 影响"意识到错误"的体验 | 建议延迟期间播放低沉的心跳声和屏幕边缘暗化，让玩家知道自己犯了错但还不知道后果 |
| 5 | **是否需要"规则笔记"自动记录功能？** | 影响玩家记忆负担 | 建议 MVP 提供自动笔记（已发现的规则自动记录），降低记忆负担但不降低判断难度 |
| 6 | **规则违反是否应该影响其他玩家？** | 影响团队协作设计 | 建议 Warning/Danger 只影响违反者，Critical/Fatal 影响全队（如实体出现、出口关闭）。制造"你的错误伤害了所有人"的压力 |
| 7 | **假规则是否应该有"遵守惩罚"？** | 影响假规则的设计空间 | 建议支持可选的"遵守假规则惩罚"——如假规则说"不要进卫生间"，但钥匙卡在里面。遵守假规则 = 浪费时间 + 错过资源，这是隐性惩罚。假规则的"遵守惩罚"为隐性设计：遵守假规则不会触发直接惩罚，但会浪费时间、错过资源、或让玩家做出不必要的规避行为。设计师可通过 consequenceEvent 配置可选的遵守惩罚 |
| 8 | **规则系统是否需要"教学关"特殊处理？** | 影响新手体验 | 建议 Tutorial 难度的站点只有真规则（无假规则、无矛盾），且违反惩罚降低 50%。让玩家学习"规则怪谈"的机制 |

---

### 脚注

- 咨询了 game-designer：规则文本是恐怖体验的核心载体，系统设计应保证规则文本的"阅读感"不被 UI 破坏。建议告示牌 UI 模拟真实纸张质感，而非数字界面风格。
- 咨询了 technical-director：规则验证逻辑应在本地运行（不依赖网络同步），只有违反事件需要 RPC 广播。这降低了网络复杂度，与异常检测系统的设计一致。
- 咨询了 audio-director：规则违反的音效应与理智系统的"恐慌音效"分层，避免同时播放时音效混乱。建议使用 FMOD 的优先级系统管理规则音效。
- 咨询了 ui-programmer：规则阅读 UI 建议使用独立的 Canvas（非 HUD 叠加），在近距离交互时全屏显示。支持 TextMeshPro 的富文本标签。
