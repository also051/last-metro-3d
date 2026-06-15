# 可读物品系统 (Readable Items) — 系统 #15

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 悬疑探索（环境叙事）、都市怪谈（规则碎片）、社交紧张（信息不对称）
> **层**: Layer 2 — Feature（上游：交互系统 #11、站点生成 #13、异常切换 #2）

## 概述

**可读物品系统**是末班地铁环境叙事的核心载体。散落在地铁站各处的日记、便签、报纸、录音设备、规则碎片，构成了一个"沉默的证人网络"——它们记录了前人在此处的遭遇、发现的规则、以及最终的命运。玩家通过交互系统（#11）的 Read 类型与这些物品互动，打开独立的阅读 UI，沉浸在文字/音频内容中。而这份沉浸是有代价的：阅读期间你无法移动，无法逃跑，你只能专注于眼前的文字——而身后的声音不会因为你没在看就消失。

**玩家幻想**：你在昏暗的站台上发现一本翻开的日记。你按下 E，拿起它——纸张泛黄，字迹潦草，像是有人在极度恐惧中写下的。"第三站台的灯灭了之后，不要去看隧道。"你正读到关键处，走廊尽头传来金属拖拽声。你想回头，但你还在读。你必须选择：继续读完这条可能救命的信息，还是立刻放下日记逃跑？在末班地铁的世界里，**知识就是力量，但获取知识的过程就是最脆弱的时刻**。

**设计哲学**：
- **叙事即探索奖励** — 可读物品是探索行为的直接回报，每一篇日记都是对世界观的补充
- **阅读即风险** — 阅读时移动锁定，与交互系统的"仪式感"设计一致
- **信息不对称** — 每个玩家独立追踪阅读状态，队友读了什么你不知道，鼓励语音交流
- **异常感知** — 异常切换后，物品内容可能变化（文字扭曲、新增、消失），制造"刚才好像不是这样写的？"的偏执感
- **规则联动** — 规则碎片是可读物品的子类型，与规则怪谈系统（#3）深度耦合

## 玩家体验

**情感锚点**：你在一个废弃的值班室里翻找，抽屉里有一盘磁带。你按下 E，把磁带放进录音机——沙沙的电流声之后，一个颤抖的声音说："如果你听到广播在倒放……不要相信它说的任何话。"录音突然中断，只剩静电噪音。你关掉录音机，站起来——身后的走廊灯灭了。你不确定是刚才就灭了，还是你听录音的时候灭的。这就是可读物品制造的恐惧：**你在获取信息的那一刻，世界可能已经在改变**。

**探索节奏**：
- **发现期**：在环境中发现可读物品（日记本、便签、磁带），屏幕出现 "E · 阅读" 提示
- **决策期**：评估是否值得停下来阅读——周围安全吗？信息可能重要吗？
- **阅读期**：按 E，打开阅读 UI，沉浸在内容中——同时暴露在危险中
- **吸收期**：关闭阅读 UI，站起来，消化信息——"这条线索和之前的规则碎片有关吗？"
- **交流期**：通过语音告诉队友你发现了什么——但你可能记错，或者信息本身可能不完整

**情绪弧线**：
```
发现物品 → 好奇 → 犹豫（安全吗？）→ 决定阅读 → 沉浸/紧张 → 关闭UI → "等等，刚才走廊的灯是不是灭了？"
                                                          ↑
                                                   阅读中的脆弱感
```

**涌现玩法**：
- 玩家学会"快速扫描"——只看关键段落就关闭，减少暴露时间
- 多人配合：一人阅读，其他人放哨——但放哨的人可能也想读
- 异常切换后玩家回去重新阅读同一物品——内容变了，制造偏执
- 规则碎片的阅读顺序影响推理——先读到"不要看镜子"还是先读到"镜子是安全的"，判断完全不同
- 录音设备成为社交紧张的触发器——播放录音时所有人都能听到内容，信息不对称被打破

## 详细设计

### 1. 核心规则

**设计目标**：构建一个可读物品的数据管理与内容呈现系统。系统负责：物品数据加载、正常/异常双版本内容切换、阅读状态追踪（per-player）、与交互系统的 Read 类型对接、与规则怪谈系统的碎片联动。系统不负责规则文本的逻辑判定（由规则怪谈系统 #3 负责）和 UI 渲染（由规则阅读 UI #29 负责）。

**核心原则**：

| 原则 | 说明 |
|------|------|
| **数据驱动** | 所有物品内容、类型、位置来自 ScriptableObject，系统只负责逻辑 |
| **per-player 阅读状态** | 每个玩家独立追踪已读物品，不同步——制造信息不对称 |
| **异常双版本** | 每个可读物品支持正常/异常两份内容，由异常切换系统驱动切换 |
| **事件驱动** | 系统通过 EventBus 发布阅读事件，下游系统自行响应 |
| **统一交互入口** | 所有可读物品通过交互系统的 `InteractionType.Read` 触发，交互时长为即时（打开 UI，玩家手动关闭） |

### 2. 物品类型

可读物品按内容载体分为五种类型：

| 类型 | 枚举值 | 载体形式 | 内容特点 | 交互行为 |
|------|--------|---------|---------|---------|
| 日记 | `Diary` | 纸质笔记本 | 多页，个人叙事，情感丰富 | 打开阅读 UI，支持翻页 |
| 便签 | `Note` | 单张纸条 | 短小精悍，通常是提示或警告 | 打开阅读 UI，单页 |
| 报纸 | `Newspaper` | 报纸/传单 | 客观报道，背景世界观补充 | 打开阅读 UI，单页 |
| 录音设备 | `Recording` | 磁带/录音笔 | 音频内容，播放时周围玩家都能听到 | 打开阅读 UI + 播放 FMOD 音频 |
| 规则碎片 | `RuleFragment` | 碎纸/涂鸦 | 与规则怪谈系统联动，揭示规则信息 | 打开阅读 UI，触发规则系统事件 |

```csharp
public enum ReadableItemType
{
    Diary,          // 日记 — 多页叙事
    Note,           // 便签 — 短小提示
    Newspaper,      // 报纸 — 世界观背景
    Recording,      // 录音 — 音频内容
    RuleFragment    // 规则碎片 — 规则怪谈联动
}
```

**设计说明**：
- 日记是最丰富的叙事载体，通常包含多页内容，揭示站点的背景故事
- 便签是最常见的类型，一句话或几句话，提供即时线索
- 报纸提供"官方视角"的世界观信息，与日记/便签的"个人视角"形成对比
- 录音设备是唯一的音频载体，播放时打破信息不对称（周围人都能听到）
- 规则碎片是规则怪谈系统的数据来源，详见规则怪谈 GDD 第 9 节

### 3. 数据结构

#### 3.1 可读物品配置（ScriptableObject）

```csharp
[CreateAssetMenu(fileName = "ReadableItem", menuName = "LastMetro/ReadableItem")]
public class ReadableItemData : ScriptableObject
{
    [Header("基础信息")]
    public string itemId;                   // 物品唯一 ID
    public string displayName;              // 显示名称（如"泛黄的日记本"）
    public ReadableItemType itemType;       // 物品类型
    public Sprite icon;                     // 背包/笔记图标

    [Header("内容")]
    [TextArea(5, 20)]
    public string normalContent;            // 正常状态下的文本内容
    [TextArea(5, 20)]
    public string abnormalContent;          // 异常状态下的文本内容（null = 不变化）
    public string authorName;               // 作者署名（可选）
    public string dateText;                 // 日期文本（可选，如"2024.03.15"）

    [Header("录音设备专用")]
    public FMODUnity.EventReference normalAudioEvent;   // 正常录音 FMOD 事件
    public FMODUnity.EventReference abnormalAudioEvent; // 异常录音 FMOD 事件
    public float audioDuration;             // 录音时长（秒）

    [Header("规则碎片专用")]
    public string linkedRuleId;             // 关联的规则 ID（来自 RuleEntry.ruleId）
    public FragmentType fragmentType;       // 碎片类型（复用规则怪谈系统的枚举）
    public int fragmentIndex;               // 碎片序号（同一规则的第几个碎片）

    [Header("异常变化")]
    public bool hasAbnormalVersion;         // 是否有异常版本
    public ReadableContentChangeType changeType;  // 内容变化类型

    [Header("关联")]
    public string stationId;                // 所属站点 ID
    public string locationTag;              // 位置标签（用于站点生成放置）
}
```

#### 3.2 内容变化类型

```csharp
public enum ReadableContentChangeType
{
    None,           // 无变化 — 异常状态下内容不变
    TextChanged,    // 文字替换 — 正常内容被异常内容完全替换
    TextDistorted,  // 文字扭曲 — 部分文字变为乱码/符号/红色
    TextAppended,   // 内容追加 — 异常版本在正常内容末尾追加新段落
    TextMissing,    // 内容缺失 — 部分文字消失（褪色/被涂黑）
    Disappeared     // 物品消失 — 整个物品在异常状态下不可见/不可交互
}
```

**变化类型矩阵**：

| 变化类型 | 正常状态 | 异常状态 | 恐怖效果 | 示例 |
|----------|---------|---------|---------|------|
| None | 完整内容 | 完整内容（不变） | 安全感（少数组物品不变，让玩家不确定哪些会变） | 站点规章制度 |
| TextChanged | 完整内容 | 完全不同的内容 | 强烈偏执——"我记错了？还是变了？" | 日记内容被替换为另一篇 |
| TextDistorted | 完整内容 | 部分乱码/红色文字 | 视觉恐怖——文字在"腐烂" | 关键词被替换为符号 |
| TextAppended | 完整内容 | 末尾多出新段落 | 发现感——"这段之前没有！" | 日记末尾多出一段绝望的文字 |
| TextMissing | 完整内容 | 部分文字消失 | 信息丧失——"规则的后半段不见了！" | 便签上关键信息被涂黑 |
| Disappeared | 可见/可交互 | 物品消失 | 存在性恐怖——"东西呢？" | 磁带从录音机中消失 |

### 4. 阅读状态模型

每个玩家独立追踪阅读状态，不与其他玩家同步：

```csharp
public class ReadableItemState
{
    public string itemId;                   // 物品 ID
    public bool hasBeenRead;                // 是否已阅读
    public float firstReadTime;             // 首次阅读时间（游戏内时间戳）
    public int readCount;                   // 阅读次数
    public bool hasNoticedChange;           // 是否注意到异常变化（玩家再次阅读时发现内容不同）
    public string lastReadContent;          // 上次阅读的内容摘要（用于变化发现判定）
}
```

**per-player 状态存储**：
- 阅读状态存储在本地客户端，不通过网络同步
- 断线重连时，阅读状态从本地恢复（不丢失）
- 切换站点时，阅读状态保留（玩家可以回忆之前读过的内容）

**设计意图**：信息不对称是社交紧张的核心来源。玩家 A 读了一篇日记知道出口在左侧，但玩家 B 不知道——A 必须通过语音告诉 B。但 A 可能记错，或者日记内容在异常状态下已经改变——A 告诉 B 的信息可能已经是错误的。

### 5. 异常联动机制

当异常切换系统（#2）发布 `AnomalyEvents.SwitchComplete` 事件时，可读物品系统响应：

**切换流程**：
```
AnomalyEvents.SwitchComplete 收到
        │
        ▼
遍历当前站点所有 ReadableItem 实例
        │
        ├─ hasAbnormalVersion = false → 跳过（该物品无异常版本）
        │
        ├─ changeType = Disappeared → 物品从场景中移除/隐藏
        │
        └─ changeType = 其他 → 物品保留，内容切换为 abnormalContent
            │
            ├─ 已读物品：标记 hasNoticedChange = false（等待玩家再次阅读时发现变化）
            └─ 未读物品：正常展示异常版本（玩家不知道这是"变了的"）
```

**关键设计决策**：
- **已读物品不会自动通知玩家内容已变**。玩家必须主动回去重新阅读才能发现变化。这制造了"我不确定刚才读的还是不是现在的"的偏执感。
- **未读物品直接展示异常版本**。从未读过该物品的玩家不会知道它"变了"——他们看到的就是当前版本。
- **录音设备的异常版本**：音频内容切换（正常录音 → 异常录音），或录音机播放异常声音（倒放、杂音、另一个声音）。

### 6. 规则碎片联动

规则碎片是可读物品的子类型，与规则怪谈系统（#3）深度耦合。

**数据流**：
```
ReadableItemData (RuleFragment 类型)
    │
    ├─ linkedRuleId → 关联到 RuleEntry.ruleId
    ├─ fragmentType → 复用规则怪谈系统的 FragmentType 枚举
    └─ fragmentIndex → 同一规则的第几个碎片
        │
        ▼
玩家阅读规则碎片 → 阅读完成
        │
        ▼
发布 ReadableEvents.RuleFragmentRead 事件
        │
        ▼
规则怪谈系统接收事件
    ├─ 调用 RuleSystem.DiscoverRule(linkedRuleId) — 标记规则为已发现
    ├─ 更新碎片收集进度
    └─ 发布 RuleEvents.FragmentCollected 事件
```

**碎片类型与阅读效果**：

| 碎片类型 | 阅读效果 | 联动行为 |
|----------|---------|---------|
| RuleReveal | 揭示一条未发现的规则 | 调用 `DiscoverRule()`，规则变为"已发现"状态 |
| TruthIndicator | 暗示某条规则的真假 | 仅更新玩家笔记，不直接改变规则验证状态 |
| ContradictionHint | 暴露矛盾规则的存在 | 触发矛盾发现事件，UI 提示"两条规则可能冲突" |
| AnomalyWarning | 暗示规则在异常状态下会变化 | 仅更新玩家笔记，不直接影响规则系统 |

### 7. 事件系统

```csharp
public static class ReadableEvents
{
    // 玩家开始阅读可读物品
    public const string ReadStarted = "readable.read_started";

    // 玩家完成阅读（关闭 UI）
    public const string ReadCompleted = "readable.read_completed";

    // 玩家注意到内容异常变化（再次阅读时发现不同）
    public const string ChangeDiscovered = "readable.change_discovered";

    // 规则碎片被阅读
    public const string RuleFragmentRead = "readable.rule_fragment_read";

    // 物品因异常切换而消失
    public const string ItemDisappeared = "readable.item_disappeared";

    // 物品内容因异常切换而变化
    public const string ContentChanged = "readable.content_changed";
}
```

**事件数据**：

```csharp
public struct ReadableEventData
{
    public string itemId;                   // 物品 ID
    public ReadableItemType itemType;       // 物品类型
    public string playerId;                 // 阅读玩家 ID
    public bool isFirstRead;                // 是否首次阅读
    public bool isAbnormalVersion;          // 当前阅读的是否是异常版本
    public string linkedRuleId;             // 关联规则 ID（仅 RuleFragment 类型）
    public ReadableContentChangeType changeType; // 内容变化类型（仅 ChangeDiscovered 事件）
}
```

### 8. 与交互系统的对接

可读物品实现 `IInteractable` 接口，注册为 `InteractionType.Read` 类型：

```csharp
public class ReadableItem : MonoBehaviour, IInteractable
{
    public ReadableItemData data;

    // IInteractable 实现
    public string InteractionPrompt => $"E · 阅读 {data.displayName}";
    public string InteractionVerb => "阅读";
    public InteractionType Type => InteractionType.Read;
    public float InteractionDuration => 0f; // 即时，打开 UI 后玩家手动关闭
    public int PriorityOverride => -1;      // 使用默认权重

    public bool CanInteract(PlayerController player)
    {
        // 检查物品是否因异常状态消失
        if (data.hasAbnormalVersion &&
            data.changeType == ReadableContentChangeType.Disappeared &&
            AnomalySwitchingSystem.Instance.GetCurrentState() == AnomalyState.Abnormal)
            return false;
        return true;
    }

    public void OnInteractStart(PlayerController player)
    {
        // 打开阅读 UI
        ReadableUI.Instance.Show(data, IsAbnormalVersion());
        // 发布事件
        EventBus.Publish(ReadableEvents.ReadStarted, new ReadableEventData
        {
            itemId = data.itemId,
            itemType = data.itemType,
            playerId = player.PlayerId,
            isFirstRead = !GetState(player.PlayerId).hasBeenRead,
            isAbnormalVersion = IsAbnormalVersion()
        });
        // 录音设备：播放音频
        if (data.itemType == ReadableItemType.Recording)
        {
            PlayRecording(player);
        }
    }

    public void OnInteractComplete(PlayerController player)
    {
        // 标记为已读
        MarkAsRead(player.PlayerId);
        // 发布完成事件
        EventBus.Publish(ReadableEvents.ReadCompleted, new ReadableEventData { /* ... */ });
    }

    public void OnInteractCancel(PlayerController player)
    {
        // 关闭阅读 UI
        ReadableUI.Instance.Hide();
        // 录音设备：停止播放
        if (data.itemType == ReadableItemType.Recording)
        {
            StopRecording();
        }
    }
}
```

### 9. 多人同步

**同步策略**：

| 数据 | 同步方式 | 理由 |
|------|---------|------|
| 物品存在/消失 | Host 权威同步 | 物品消失对所有玩家生效（Disappeared 类型） |
| 物品内容版本 | 本地判断 | 每个客户端根据当前 AnomalyState 自行选择 normal/abnormal 内容 |
| 阅读状态 | 本地 | 每个玩家独立追踪，不同步 |
| 录音播放 | RPC 广播 | 录音播放时周围所有玩家都应听到（打破信息不对称） |

**录音设备的特殊处理**：
- 录音播放使用 FMOD 的 3D 音效，以录音设备位置为音源
- 所有在传播距离内的玩家都能听到录音内容
- 这是有意的设计——录音设备打破了纸质物品的信息不对称，制造"被迫共享信息"的社交紧张

### 10. 站点生成集成

可读物品的位置由站点生成系统（#13）决定：

```csharp
// 站点生成配置中的可读物品放置
[System.Serializable]
public class ReadableItemPlacement
{
    public ReadableItemData itemData;       // 物品数据引用
    public Vector3 position;                // 放置位置
    public Quaternion rotation;             // 放置旋转
    public string locationTag;              // 位置标签（如"值班室桌面"、"站台长椅"）
    public bool isRandomPlacement;          // 是否随机放置（true = 在候选位置中随机选一个）
    public Vector3[] candidatePositions;    // 候选位置列表（仅随机放置时使用）
}
```

**放置规则**：
- 规则碎片的放置位置与规则怪谈系统的 `StationRuleSet` 配置一致
- 日记/便签/报纸的放置位置由站点模板的叙事设计师配置
- 录音设备通常放在"有意义"的位置（值班室、广播室、站长办公室）

## 公式

可读物品系统没有复杂的数值公式。以下是状态判定相关的逻辑表达式。

### 1. 物品可见性判定

```
isVisible = baseVisible AND NOT (isAbnormal AND changeType == Disappeared)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| isVisible | bool | true/false | 物品当前是否可见且可交互 |
| baseVisible | bool | true/false | 物品的基础可见性（由站点生成决定） |
| isAbnormal | bool | true/false | 当前站点是否处于异常状态 |
| changeType | enum | ReadableContentChangeType | 内容变化类型 |

**输出范围**：布尔值。

**Worked Example**：
- 一本日记，changeType = Disappeared，站点切换到异常状态
- isVisible = true AND NOT (true AND Disappeared == Disappeared) = true AND NOT true = false
- 物品从场景中隐藏，玩家无法交互

### 2. 内容版本选择

```
content = isAbnormal AND hasAbnormalVersion ? abnormalContent : normalContent
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| content | string | — | 当前应显示的文本内容 |
| isAbnormal | bool | true/false | 当前站点是否处于异常状态 |
| hasAbnormalVersion | bool | true/false | 该物品是否配置了异常版本 |
| abnormalContent | string | — | 异常版本文本 |
| normalContent | string | — | 正常版本文本 |

**输出范围**：字符串，无数值范围。

**Worked Example**：
- 一篇日记，normalContent = "出口在左侧走廊尽头"，abnormalContent = "出口在右侧走廊尽头"
- 正常状态：显示"出口在左侧走廊尽头"
- 异常状态：显示"出口在右侧走廊尽头"（误导玩家）

### 3. 变化发现判定

```
hasNoticedChange = wasReadBefore AND (currentContent != previouslyReadContent)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| hasNoticedChange | bool | true/false | 玩家是否注意到内容变化 |
| wasReadBefore | bool | true/false | 玩家此前是否已阅读过该物品 |
| currentContent | string | — | 当前内容版本 |
| previouslyReadContent | string | — | 玩家上次阅读时的版本 |

**输出范围**：布尔值。仅在玩家再次阅读已读物品时判定。

**Worked Example**：
- 玩家在正常状态下读了一篇日记（记住内容）
- 站点切换到异常状态，日记内容改变
- 玩家回去重新阅读 → hasNoticedChange = true → 发布 `ChangeDiscovered` 事件
- 屏幕边缘轻微暗化 + 低频嗡鸣，提示"有什么不对"

## 边界情况

| # | 边界情况 | 触发条件 | 处理策略 |
|---|---------|---------|---------|
| 1 | **阅读中异常切换触发** | 玩家正在阅读 UI 中，异常切换系统触发状态变化 | 阅读 UI 保持打开，但不自动更新内容。玩家关闭 UI 后再次交互时看到新版本。理由：阅读中的沉浸不应被 UI 突变打断 |
| 2 | **阅读中物品消失** | 玩家正在阅读 Disappeared 类型物品，异常切换触发 | 立即关闭阅读 UI，播放物品消失动画（如纸张燃烧/褪色），发布 `ItemDisappeared` 事件。玩家回到 Idle 状态 |
| 3 | **多人同时阅读同一物品** | 两个玩家同时对同一物品按 E | 两人都可以阅读（阅读是只读操作，不修改物品状态）。与拾取不同，阅读不锁定物品。理由：多人同时阅读同一告示牌是合理的 |
| 4 | **录音设备播放中被攻击** | 玩家正在听录音，被实体攻击 | 交互取消，录音停止。录音作为 3D 音效已经播放到的部分不会回退——其他玩家听到的片段取决于攻击时机 |
| 5 | **规则碎片引用的规则不存在** | 碎片的 linkedRuleId 在当前规则变体中找不到 | 碎片仍然可阅读，文本正常显示。但不触发 `DiscoverRule()` 调用，记录警告日志。碎片作为纯叙事内容存在 |
| 6 | **物品内容为空** | ReadableItemData.normalContent 为空字符串 | 物品可交互，但阅读 UI 显示"[空白]"或"[内容无法辨认]"。记录警告日志。不阻断游戏 |
| 7 | **异常版本内容为空但 changeType 不是 Disappeared** | hasAbnormalVersion=true 但 abnormalContent 为空 | 降级为 TextMissing 类型处理——显示正常内容但部分文字被遮挡。记录警告日志 |
| 8 | **玩家在阅读中死亡** | 玩家理智归零或被实体击杀 | 阅读 UI 立即关闭，进入死亡流程。录音停止播放 |
| 9 | **快速连续开关阅读 UI** | 玩家疯狂连按 E 键 | 交互系统已有防抖机制（Interacting 状态下 E 键无效）。阅读 UI 关闭后有 0.2 秒的冷却期，防止闪烁 |
| 10 | **阅读 UI 打开时异常检测系统检测到差异** | 玩家正在阅读，同时差异检测触发 | 阅读 UI 优先级低于异常检测的 HUD 提示——差异提示在阅读 UI 下方叠加显示（如屏幕边缘闪烁） |
| 11 | **站点重新加载（玩家返回已访问站点）** | 玩家离开站点后再次进入 | 可读物品重新生成，但玩家的阅读状态保留（hasBeenRead 仍为 true）。如果站点异常状态未重置，物品显示异常版本 |
| 12 | **录音设备的 FMOD 事件未配置** | normalAudioEvent 或 abnormalAudioEvent 为空 | 降级为便签类型处理——显示文本转录内容（如果有的话），否则显示"[录音损坏]"。记录警告日志 |

## 依赖关系

### 上游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 交互系统 #11 | Read 类型交互触发、IInteractable 接口、移动锁定 | `IInteractable` 接口实现、`InteractionEvents.ReadStarted/Completed` |
| 站点生成 #13 | 可读物品的放置位置和生成 | `ReadableItemPlacement` 配置、`OnStationLoaded` 事件 |
| 异常切换 #2 | 当前站点状态（正常/异常）、切换事件 | `IAnomalySwitching.GetCurrentState()`、`AnomalyEvents.SwitchComplete` |

### 下游依赖（本系统被依赖）

| 系统 | 依赖内容 | 事件/接口 |
|------|---------|----------|
| 规则怪谈 #3 | 规则碎片阅读事件，触发规则发现 | `ReadableEvents.RuleFragmentRead` → `RuleSystem.DiscoverRule()` |
| 规则阅读 UI #29 | 可读物品内容数据，供 UI 渲染 | `ReadableItemData` 数据引用 |
| 异常检测 #1 | 可读物品作为差异物件（内容变化可被检测） | 物品内容变化触发差异提示 |
| 恐怖导演 #21 | 阅读事件用于恐怖节奏调整 | `ReadableEvents.ReadStarted/Completed` |
| 玩家笔记系统 | 已读物品内容记录 | `ReadableItemState.hasBeenRead`、物品内容数据 |

### 接口契约

```csharp
public interface IReadableItemSystem
{
    // 查询物品当前应显示的内容（根据站点状态选择正常/异常版本）
    string GetCurrentContent(string itemId);

    // 查询物品是否可见（异常状态下 Disappeared 类型不可见）
    bool IsItemVisible(string itemId);

    // 查询本地玩家是否已阅读该物品
    bool HasBeenRead(string itemId);

    // 查询本地玩家是否已注意到物品内容变化
    bool HasNoticedChange(string itemId);

    // 获取当前站点所有可读物品列表
    ReadableItemData[] GetAllItems(string stationId);

    // 获取当前站点所有规则碎片列表
    ReadableItemData[] GetRuleFragments(string stationId);

    // 手动标记物品为已读（供 UI 系统调用）
    void MarkAsRead(string itemId);

    // 注册阅读事件监听
    void RegisterListener(string eventType, System.Action<ReadableEventData> callback);
}
```

**与交互系统的接口契约**（实现 `IInteractable`）：

```csharp
// ReadableItem 必须实现的 IInteractable 方法
string InteractionPrompt { get; }      // "E · 阅读 [物品名]"
string InteractionVerb { get; }        // "阅读"
InteractionType Type { get; }          // InteractionType.Read
float InteractionDuration { get; }     // 0（即时，UI 手动关闭）
int PriorityOverride { get; }          // -1（使用默认权重 0.6）
bool CanInteract(PlayerController player);  // 检查物品是否可见
void OnInteractStart(PlayerController player);  // 打开阅读 UI
void OnInteractComplete(PlayerController player);  // 标记已读
void OnInteractCancel(PlayerController player);  // 关闭 UI
```

## 调节旋钮

| 旋钮 | 类型 | 默认值 | 范围 | 影响 |
|------|------|--------|------|------|
| `readableInteractionRange` | float | 2.5 m | 1.5–4.0 | 可读物品的交互检测距离。与交互系统默认值一致，可单独覆盖 |
| `recordingPropagationDistance` | float | 15 m | 8–30 | 录音设备音频传播距离（米）。录音传播距离（15m）独立于语音接近聊天的距离衰减模型，使用固定范围。太近→只有贴脸的人能听到；太远→录音打破信息不对称的范围太大 |
| `recordingPlayOnInteract` | bool | true | — | 录音是否在交互开始时自动播放。false = 需要额外按键播放 |
| `changeDetectionDelay` | float | 0.5 s | 0–2.0 | 内容变化发现的反馈延迟（秒）。0 = 立即反馈；>0 = 延迟反馈，制造"不确定是否看错了"的感觉 |
| `changeDetectionVisualIntensity` | float | 0.3 | 0–1.0 | 变化发现时的视觉反馈强度。太高→太明显，降低偏执感；太低→玩家注意不到 |
| `abnormalContentBlendTime` | float | 0 s | 0–1.0 | 异常内容切换的过渡时间（秒）。0 = 瞬间切换（下次打开 UI 看到新内容）；>0 = 文字渐变过渡 |
| `maxPagesPerDiary` | int | 5 | 1–10 | 日记类型的最大页数。太多→阅读时间过长，暴露风险太高 |
| `noteMaxCharacters` | int | 200 | 50–500 | 便签类型的最大字符数。控制阅读时间 |
| `ruleFragmentDiscoveryRadius` | float | 2.0 m | 1–4 | 规则碎片的发现提示距离（比普通可读物品稍远，引导玩家收集） |
| `readCooldownAfterClose` | float | 0.2 s | 0–1.0 | 关闭阅读 UI 后的再次交互冷却期（秒）。防止快速闪烁 |
| `itemGlowEnabled` | bool | false | — | 可读物品是否在环境中微微发光。true = 引导玩家发现；false = 纯探索发现 |
| `itemGlowIntensity` | float | 0.15 | 0.05–0.5 | 物品发光强度（仅 itemGlowEnabled=true 时生效）。应极度微妙 |

## 视觉/音频

### 物品外观（3D 世界中）

| 物品类型 | 正常状态外观 | 异常状态外观（如有变化） | 交互提示 |
|----------|-------------|----------------------|---------|
| 日记 | 泛黄笔记本，半翻开，有手写字迹 | 纸张变黑/发霉，字迹模糊 | "E · 阅读 [日记名]" |
| 便签 | 单张纸条，贴在墙上/放在桌面 | 纸张卷曲/边缘发黑 | "E · 阅读 [便签名]" |
| 报纸 | 折叠/摊开的报纸，泛黄 | 报纸破碎/文字扭曲 | "E · 阅读 [报纸名]" |
| 录音设备 | 小型磁带/录音笔，放在桌面/架子 | 设备锈蚀/按键失灵外观 | "E · 播放录音" |
| 规则碎片 | 碎纸片/涂鸦，微微发光（可选） | 碎片边缘发红/文字扭曲 | "E · 阅读碎片" |

**视觉设计原则**：
- 物品外观应与环境叙事一致——日记放在值班室桌面是合理的，放在铁轨上则暗示某种恐怖事件
- 异常状态下的外观变化应微妙，不使用明显的 UI 标记，让玩家自己发现"这个东西好像不太对"
- 规则碎片的发光效果应极度克制（`itemGlowIntensity` 默认 0.15），仅作为轻微引导

### 物品消失动画（Disappeared 类型）

| 阶段 | 时长 | 视觉效果 |
|------|------|---------|
| 预兆 | 0–0.3 秒 | 物品边缘微微模糊 |
| 消失 | 0.3–1.0 秒 | 物品逐渐透明/褪色/燃烧化为灰烬 |
| 完成 | 1.0 秒后 | 物品完全消失，场景中不留痕迹 |

### 音频效果

| 事件 | 音效 | FMOD 事件 | 传播距离 | 说明 |
|------|------|----------|---------|------|
| 交互提示出现 | 轻微纸张翻动声 | `SFX/Readable/Prompt` | 0（仅本地） | 极轻提示 |
| 阅读开始（纸质） | 纸张拿起/翻页声 | `SFX/Readable/Open_Paper` | 2m | 纸质物品通用 |
| 阅读开始（录音） | 磁带放入/按键声 | `SFX/Readable/Recording_Start` | 3m | 录音设备特有 |
| 录音播放中 | 录音内容音频 | `VO/Readable/Recording_[id]` | 15m（可调） | 所有范围内玩家可听到 |
| 录音播放结束 | 磁带停止/静电噪音 | `SFX/Readable/Recording_End` | 3m | 录音结束反馈 |
| 阅读 UI 关闭 | 合上书/放下纸声 | `SFX/Readable/Close` | 2m | 轻微 |
| 内容变化发现 | 低频嗡鸣 + 心跳声 | `SFX/Readable/Change_Detected` | 0（仅本地） | 心理恐怖反馈 |
| 物品消失 | 沙沙声/纸张燃烧声 | `SFX/Readable/Disappear` | 3m | Disappeared 类型 |

**录音设备的音频设计**：
- 录音内容使用 FMOD 的 3D 音效，以录音设备世界位置为音源
- 音量随距离衰减，超过 `recordingPropagationDistance` 后不可闻
- 录音内容支持正常/异常两个版本的 FMOD 事件
- 异常版本可以是：倒放、杂音中夹杂另一段录音、完全不同的内容

## UI 需求

### 阅读 UI（全屏覆盖）

阅读 UI 由可读物品系统触发，实际渲染由规则阅读 UI 系统（#29）负责。以下定义可读物品系统对 UI 的需求。

| UI 元素 | 位置 | 内容 | 说明 |
|---------|------|------|------|
| 物品背景 | 全屏半透明覆盖 | 暗色遮罩，降低环境可见度 | 模拟"低头阅读"的视野限制 |
| 内容区域 | 屏幕中央 60% | 物品文本内容 | 根据物品类型调整样式 |
| 物品标题 | 内容区域顶部 | 物品名称 + 作者署名 + 日期 | 如"2024.03.15 值班日志 — 张明" |
| 页码指示 | 内容区域底部 | "第 X / Y 页" | 仅日记类型显示 |
| 翻页提示 | 内容区域底部两侧 | "A ◄ / ► D" | 仅日记类型显示 |
| 录音进度条 | 内容区域下方 | 录音播放进度 | 仅录音设备类型显示 |
| 关闭提示 | 屏幕右下角 | "ESC 关闭" | 始终显示 |
| 异常视觉标记 | 内容文字 | 扭曲/变色/缺失的文字 | 仅异常版本且 changeType != None 时显示 |

### 阅读 UI 的物品类型样式差异

| 物品类型 | 背景纹理 | 字体风格 | 排版 |
|----------|---------|---------|------|
| 日记 | 泛黄纸张纹理 | 手写体（如"Ma Shan Zheng"） | 竖排或横排，模拟手写笔记 |
| 便签 | 便利贴/白纸纹理 | 手写体，较大字号 | 居中，短文本 |
| 报纸 | 报纸纹理 | 印刷体（如思源宋体） | 分栏排版，标题+正文 |
| 录音设备 | 录音机 UI 纹理 | 无文字区域（音频为主） | 波形显示 + 文字转录（如有） |
| 规则碎片 | 碎纸纹理 | 手写体/印刷体混合 | 不规则排版，模拟碎片拼贴 |

### 异常版本的视觉处理

| 变化类型 | UI 渲染方式 |
|----------|------------|
| TextChanged | 完全替换为异常文本，无特殊视觉标记（玩家必须对比记忆才能发现） |
| TextDistorted | 部分文字替换为 ████ 或乱码符号，关键信息被遮蔽 |
| TextAppended | 正常内容 + 追加段落（用不同颜色或下划线区分，但不明显） |
| TextMissing | 部分文字区域显示为涂黑/褪色空白 |
| Disappeared | 不打开 UI（物品已消失），交互提示不显示 |

**设计约束**：
- 异常版本的视觉处理不应太明显——玩家需要自己发现"内容变了"，而非 UI 告诉他们
- TextDistorted 的乱码应使用 Unicode 符号（如 █▓▒░），而非明显的红色高亮
- TextAppended 的追加段落不应有"新增"标记，只是普通的后续段落

## 验收标准

| # | 标准 | 验证方法 |
|---|------|---------|
| AC-1 | 玩家面对可读物品（2.5m 内），屏幕显示 "E · 阅读 [物品名]" 提示 | 手动测试：靠近每种类型的可读物品，验证提示出现、文本正确 |
| AC-2 | 玩家按 E 键，阅读 UI 正确打开，显示物品内容 | 手动测试：对每种物品类型按 E，验证 UI 打开、内容正确、样式匹配 |
| AC-3 | 阅读期间玩家无法移动（WASD 无效），按 ESC 关闭 UI 后恢复移动 | 手动测试：按 E 后尝试 WASD（验证锁定），按 ESC（验证解锁） |
| AC-4 | 异常切换后，配置了 TextChanged 的物品内容正确切换为异常版本 | 自动化测试：加载站点 → 阅读物品（记录内容）→ 触发异常切换 → 再次阅读（验证内容不同） |
| AC-5 | Disappeared 类型物品在异常切换后从场景中消失，交互提示不再显示 | 手动测试：标记 Disappeared 物品位置 → 触发异常切换 → 验证物品消失 |
| AC-6 | 玩家首次阅读规则碎片后，规则怪谈系统正确标记对应规则为已发现 | 集成测试：阅读 RuleReveal 碎片 → 调用 `RuleSystem.IsRuleDiscovered()` → 验证返回 true |
| AC-7 | 录音设备播放时，范围内的所有玩家都能听到音频内容 | 多人测试：玩家 A 播放录音，玩家 B 在 15m 范围内 → 验证 B 能听到。B 超出范围 → 验证 B 听不到 |
| AC-8 | 已读物品的阅读状态在切换站点后保留 | 手动测试：阅读物品 → 离开站点 → 返回 → 再次阅读 → 验证 `HasBeenRead()` 返回 true |
| AC-9 | 多人游戏中，不同玩家的阅读状态独立 | 多人测试：玩家 A 阅读物品，验证玩家 B 的 `HasBeenRead()` 仍为 false |
| AC-10 | 内容变化被发现时，发布 `ChangeDiscovered` 事件 | 自动化测试：正常状态阅读 → 异常切换 → 再次阅读 → 验证事件触发且 `changeType` 正确 |

## 开放问题

| # | 问题 | 选项 | 当前倾向 |
|---|------|------|---------|
| Q1 | 阅读 UI 是否允许队友看到内容？ | A) 仅交互者可见；B) 队友可以看到"正在阅读"状态但看不到内容；C) 队友可以看到内容 | A — 与交互系统的 Q2 答案一致，保持信息不对称。录音设备除外（音频所有人都能听到） |
| Q2 | 日记是否支持"收藏"功能（保存到笔记中随时查看）？ | A) 不支持，每次都需要回到物品位置重新阅读；B) 支持，已读内容自动记录到笔记 | B — 降低记忆负担，但不降低判断难度。笔记只记录正常版本，异常版本需要回去重新阅读 |
| Q3 | 可读物品的放置位置是否应该随规则变体变化？ | A) 位置固定，内容随变体变化；B) 位置和内容都随变体变化 | A — 位置固定降低实现复杂度，内容变化已经足够制造复玩性 |
| Q4 | 录音设备是否支持暂停/继续？ | A) 不支持，交互取消即停止；B) 支持暂停，下次交互从断点继续 | A — 简化设计。录音通常较短（30-60秒），不值得做暂停逻辑 |
| Q5 | 异常版本的 TextAppended 追加内容是否应该有视觉区分？ | A) 无区分（完全融入原文）；B) 轻微区分（字体微斜/颜色微暗）；C) 明显区分（不同颜色） | B — 轻微区分让细心玩家能发现"这段是新出现的"，但不明显到破坏沉浸感 |
| Q6 | 可读物品是否应该有"已被其他玩家阅读"的物理提示（如折角/翻动痕迹）？ | A) 无提示；B) 轻微提示（书页微卷）；C) 明确提示（荧光标记） | A — 保持信息不对称的纯粹性。物理提示会泄露队友的阅读行为 |

---

### 脚注

- 咨询了 game-designer：可读物品是环境叙事的核心载体，但不应成为"强制阅读"——玩家可以选择跳过所有可读物品直接通关，只是会失去大量背景信息和规则线索。这是"探索即奖励"的设计哲学。
- 咨询了 technical-director：`IInteractable` 接口实现与交互系统完全一致，不需要额外的网络同步代码。录音设备的 3D 音效使用 FMOD 的 `StudioEventEmitter` 组件，以世界位置为音源，天然支持距离衰减。
- 咨询了 ui-designer：阅读 UI 的纸张纹理应使用 URP 的 Unlit Shader，避免受场景灯光影响。异常版本的文字扭曲效果建议使用 TextMeshPro 的 `maxVisibleCharacters` 属性配合 Coroutine 实现逐字显示/消失。
- 咨询了 audio-director：录音设备的音频内容应预录为 FMOD 事件，支持正常/异常两个版本的参数切换。录音时长建议控制在 30-60 秒，避免玩家在交互中暴露过久。
