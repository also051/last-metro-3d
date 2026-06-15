# 站点数据系统 (Station Data) — 系统 #14

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 所有支柱的数据基础
> **层**: Foundation（无上游依赖）

## 概述

**站点数据系统**是末班地铁的信息骨架。它定义了每一个站点"是什么"——站名、规则、异常参数、物品生成点、谜题配置——以 ScriptableObject 的形式存在于 Unity 编辑器中。所有站点相关系统（站点生成、异常切换、规则怪谈、谜题）都从这里读取配置，而非硬编码。

**玩家感知**：玩家永远不会直接看到"站点数据"。但他们会感受到它的存在——当他们走进"回声巷"站，看到墙壁上写着诡异的规则，发现广播开始倒放，在便利店找到一把钥匙卡，然后意识到出口消失了——所有这些体验的"参数"都来自站点数据。它是看不见的编剧，决定了每个站点的恐怖剧本。

**设计哲学**：站点数据是只读配置，运行时不应被修改。异常切换系统会在正常/异常版本之间"切换"，但站点数据本身不变。这保证了数据一致性——任何时候查询站点参数，结果都是可预测的。

## 玩家体验

**情感锚点**：规则文本本身。当玩家第一次在站台墙壁上读到"如听到广播报站但车门未开，请远离车门"时，那种不安感——这条规则暗示了什么？它在保护我，还是在引诱我？站点数据中的规则文本是恐怖体验的核心载体，每一条规则都是一颗定时炸弹。

**探索节奏**：
- **到达**：列车停靠，车门打开，站名映入眼帘——这个名字本身就暗示了站点的主题和危险
- **观察**：寻找墙壁上的规则告示，快速阅读并记忆——规则是生存指南
- **验证**：在探索中验证规则的真假——有些规则保护你，有些规则是陷阱
- **发现**：找到物品生成点、谜题装置、隐藏区域——数据定义了这些"惊喜"的位置和内容
- **离开**：带着对站点的理解返回列车——下一站在哪里？规则会变吗？

**涌现玩法**：
- 同一站点在不同局中规则文本不同（规则变体池）→ 玩家不能背板，必须每次重新阅读
- 同一站点的物品生成点随机化 → 每局探索路线不同
- 规则之间的矛盾 → 玩家必须判断哪条是真规则，哪条是假规则
- 站点主题与规则的呼应 → "镜湖"站的规则围绕水面和倒影，强化主题沉浸感

## 详细设计

### 1. 核心规则

**设计目标**：构建一套基于 ScriptableObject 的站点数据配置架构，支持 MVP 手动搭建站点和 Phase 3 程序化生成。采用分层数据结构——站点模板定义"是什么"，规则配置定义"怎么玩"，生成点定义"在哪里"。

**核心原则**：

| 原则 | 说明 |
|------|------|
| **只读配置** | ScriptableObject 在运行时不可修改，异常切换通过状态机选择版本而非修改数据 |
| **分层解耦** | 站点数据不引用具体 Prefab 路径，而是通过标签/ID 引用，由站点生成系统解析 |
| **数据驱动** | 所有站点差异通过数据定义，不通过代码分支——新增站点只需创建新 SO，不改代码 |
| **变体支持** | 每个站点支持多个规则变体和物品配置变体，增加复玩性 |
| **向后兼容** | 新增字段必须有默认值，确保旧数据资产不会因架构更新而报错 |

### 2. 数据结构

#### 2.1 StationData（站点模板 — 顶层容器）

每个站点对应一个 `StationData` ScriptableObject 实例。它是站点的"身份证"，包含所有描述性信息和子配置引用。

```csharp
[CreateAssetMenu(fileName = "Station_New", menuName = "LastMetro/Station Data")]
public class StationData : ScriptableObject
{
    [Header("基本信息")]
    public string stationId;              // 唯一标识符，如 "echo_lane"
    public string stationName;            // 显示名称，如 "回声巷"
    [TextArea(3, 6)]
    public string stationDescription;     // 站点描述（用于加载画面、菜单）
    public StationTheme theme;            // 主题枚举
    public StationDifficulty difficulty;  // 难度等级

    [Header("规则配置")]
    public StationRuleSet ruleSet;        // 引用：规则集合

    [Header("异常配置")]
    public StationAnomalyConfig anomalyConfig;  // 引用：异常参数

    [Header("生成配置")]
    public StationLayoutConfig layoutConfig;    // 引用：布局/生成点

    [Header("音频配置")]
    public StationAudioProfile audioProfile;    // 引用：音频参数

    [Header("视觉配置")]
    public StationVisualProfile visualProfile;  // 引用：视觉参数
}
```

**字段详细说明**：

| 字段 | 类型 | 范围 | 必填 | 说明 |
|------|------|------|------|------|
| stationId | string | 正则 `[a-z_]+` | 是 | 唯一标识符，用于存档、日志、网络同步。创建后不可更改 |
| stationName | string | 1-10 字符 | 是 | 中文显示名称，用于 UI 和规则文本 |
| stationDescription | string | 10-200 字符 | 否 | 加载画面和菜单中显示的站点简介 |
| theme | enum | StationTheme 枚举值 | 是 | 决定美术资产池和环境音效池 |
| difficulty | enum | StationDifficulty 枚举值 | 是 | 影响规则数量、异常强度、实体出没概率 |
| ruleSet | StationRuleSet | 引用 | 是 | 该站点的规则集合 SO |
| anomalyConfig | StationAnomalyConfig | 引用 | 是 | 该站点的异常参数 SO |
| layoutConfig | StationLayoutConfig | 引用 | 是 | 该站点的布局和物品生成点 SO |
| audioProfile | StationAudioProfile | 引用 | 否 | 音频参数，为空时使用默认配置 |
| visualProfile | StationVisualProfile | 引用 | 否 | 视觉参数，为空时使用默认配置 |

#### 2.2 枚举定义

```csharp
public enum StationTheme
{
    EchoAlley,      // 回声巷 — 老旧居民区站台，声音解谜
    MirrorLake,     // 镜湖 — 地下水体旁站台，镜像/倒影
    NamelessPlaza,  // 无名广场 — 大型换乘站，多层迷宫
    TerminalStation,// 末路站 — 终点站/废弃站台，密室逃脱
    MemoryStation,  // 记忆站 — 看似普通的站台，记忆测试
    PlatformZero    // 站台0 — 最终Boss站，全机制综合
}

public enum StationDifficulty
{
    Tutorial,   // 第1站 — 教学，最低异常，无实体
    Easy,       // 第2站 — 简单，轻度异常，注视者
    Medium,     // 第3站 — 中等，中度异常，注视者+模仿者
    Hard,       // 第4站 — 困难，高度异常，全实体
    Boss        // 第5站 — Boss，全机制综合
}

public enum AnomalyType
{
    Broadcast,      // 广播异常 — 倒放/无人声/错误报站
    Lighting,       // 灯光异常 — 闪烁/熄灭/颜色变化
    Signage,        // 指示牌异常 — 文字变化/方向错误/消失
    Exit,           // 出口异常 — 出口消失/位置变化/假出口
    Reflection,     // 反射异常 — 水面/镜面倒影不对
    Crowd,          // 人群异常 — 乘客静止/重复动作/消失
    Spatial,        // 空间异常 — 走廊变长/房间重复/布局变化
    Temporal        // 时间异常 — 时钟倒走/重复瞬间/时间跳跃
}
```

#### 2.3 StationRuleSet（规则集合）

规则集合是站点的"生存指南"。每个站点有多个规则变体，游戏开始时随机选择一个。

```csharp
[CreateAssetMenu(fileName = "RuleSet_New", menuName = "LastMetro/Station Rule Set")]
public class StationRuleSet : ScriptableObject
{
    public string ruleSetId;                    // 唯一标识符
    public StationData parentStation;           // 所属站点（反向引用）

    [Header("规则变体")]
    public RuleVariant[] variants;              // 规则变体池（游戏开始时随机选一个）

    [Header("规则碎片")]
    public RuleFragment[] fragments;            // 分散在站点各处的规则碎片
}

[System.Serializable]
public class RuleVariant
{
    public string variantId;                    // 变体唯一 ID
    public string variantName;                  // 变体名称（调试用）

    [TextArea(5, 12)]
    public string fullRuleText;                 // 完整规则文本（墙壁告示牌显示）

    public RuleEntry[] rules;                   // 结构化规则条目
    public int trueRuleCount;                   // 真规则数量（用于平衡检查）
    public int falseRuleCount;                  // 假规则数量
}

[System.Serializable]
public class RuleEntry
{
    public string ruleId;                       // 规则唯一 ID
    public int ruleNumber;                      // 规则序号（1, 2, 3...）

    [TextArea(2, 4)]
    public string ruleText;                     // 单条规则文本

    public bool isTrueRule;                     // 是否为真规则
    public RuleCondition condition;             // 触发条件
    public RuleEffect onViolation;              // 违反时的效果
    public AnomalyType linkedAnomaly;           // 关联的异常类型（如果有）
}

[System.Serializable]
public class RuleCondition
{
    public RuleTriggerType triggerType;         // 触发类型
    public float triggerThreshold;              // 触发阈值
    public string triggerContext;               // 触发上下文描述（人类可读描述字符串，不用于代码解析，仅供设计师参考和调试日志）
}

[System.Serializable]
public class RuleEffect
{
    public RuleViolationSeverity severity;      // 严重程度
    public int sanityPenalty;                   // 理智惩罚值
    public string consequenceEvent;             // 触发的后果事件 ID
    public float delaySeconds;                  // 延迟触发时间（秒）
}

public enum RuleTriggerType
{
    Proximity,          // 靠近某区域
    TimeBased,          // 时间条件（在站点停留超过X秒）
    ActionBased,        // 执行某动作（捡起物品、打开门）
    StateBased,         // 状态条件（理智低于X、人数少于Y）
    Environmental,      // 环境条件（广播响起、灯光变化）
    Contradiction       // 矛盾规则——与其他规则冲突
}

public enum RuleViolationSeverity
{
    Warning,        // 警告 — 理智小幅下降，无实体
    Danger,         // 危险 — 理智大幅下降，可能触发幻觉
    Critical,       // 严重 — 触发恐怖事件/实体出现
    Fatal           // 致死 — 直接死亡或不可逆状态
}

[System.Serializable]
public class RuleFragment
{
    public string fragmentId;                   // 碎片唯一 ID
    public int fragmentIndex;                   // 碎片序号（用于拼凑完整规则）
    public string ruleVariantId;                // 所属规则变体 ID

    [TextArea(2, 4)]
    public string fragmentText;                 // 碎片文本内容

    public Vector3 spawnPosition;               // 生成位置（相对于站点原点）
    public ReadableItemData readableItem;       // 关联的可读物品数据
}
```

#### 2.4 StationAnomalyConfig（异常配置）

定义站点的异常行为参数。每个站点有正常和异常两种状态的配置。

```csharp
[CreateAssetMenu(fileName = "AnomalyConfig_New", menuName = "LastMetro/Station Anomaly Config")]
public class StationAnomalyConfig : ScriptableObject
{
    public string configId;                     // 唯一标识符

    [Header("异常类型")]
    public AnomalyType[] availableAnomalies;    // 该站点可能出现的异常类型

    [Header("正常状态参数")]
    public StationStateConfig normalState;      // 正常状态配置

    [Header("异常状态参数")]
    public StationStateConfig abnormalState;    // 异常状态配置

    [Header("切换参数")]
    public float anomalyTriggerMinTime;         // 异常触发最短时间（秒）
    public float anomalyTriggerMaxTime;         // 异常触发最长时间（秒）
    public bool hasFalseAnomaly;                // 是否有假异常（看起来不对但安全）
    public float falseAnomalyProbability;       // 假异常概率 (0-1)
}

[System.Serializable]
public class StationStateConfig
{
    [Header("灯光")]
    public float lightIntensityMultiplier;      // 灯光强度倍率 (0-2)
    public Color lightColorTint;                // 灯光颜色偏移
    public float flickerFrequency;              // 闪烁频率 (Hz)，0 = 不闪烁
    public float flickerAmplitude;              // 闪烁幅度 (0-1)

    [Header("广播")]
    public bool broadcastEnabled;               // 是否有广播
    public string broadcastContentId;           // 广播内容 ID
    public float broadcastVolume;               // 广播音量 (0-1)
    public bool broadcastReversed;              // 是否倒放
    public float broadcastDistortion;           // 失真程度 (0-1)

    [Header("环境")]
    public float ambientTemperature;            // 环境温度感知（影响视觉效果）
    public float fogDensity;                    // 雾气密度 (0-1)
    public float spatialDistortion;             // 空间扭曲程度 (0-1)

    [Header("人群")]
    public int crowdDensity;                    // 乘客密度 (0-20)
    public float crowdMovementSpeed;            // 乘客移动速度 (0-1)
    public bool crowdFrozen;                    // 乘客是否静止

    [Header("出口")]
    public bool exitVisible;                    // 出口是否可见
    public int exitCount;                       // 出口数量 (0-4)
    public float exitReliability;               // 出口可靠性 (0-1)，1 = 真出口
}
```

#### 2.5 StationLayoutConfig（布局配置）

定义站点的模块化布局和物品生成点。

```csharp
[CreateAssetMenu(fileName = "LayoutConfig_New", menuName = "LastMetro/Station Layout Config")]
public class StationLayoutConfig : ScriptableObject
{
    public string layoutId;                     // 唯一标识符

    [Header("模块配置")]
    public StationModule[] modules;             // 站点模块列表

    [Header("物品生成点")]
    public ItemSpawnPoint[] itemSpawnPoints;    // 物品生成位置

    [Header("谜题配置")]
    public PuzzlePlacement[] puzzlePlacements;  // 谜题放置位置

    [Header("NPC 配置")]
    public NPCPlacement[] npcPlacements;        // NPC 放置位置

    [Header("连接配置")]
    public StationConnection[] connections;     // 与其他站点的连接关系
}

[System.Serializable]
public class StationModule
{
    public string moduleId;                     // 模块唯一 ID
    public string moduleTag;                    // 模块标签（如 "waiting_area", "convenience_store"）
    public Vector3 position;                    // 相对于站点原点的位置
    public Vector3 rotation;                    // 旋转角度
    public ModuleType moduleType;               // 模块类型
    public bool isRequired;                     // 是否为必选模块
    public int maxCount;                        // 最大实例数（程序化生成时）
}

public enum ModuleType
{
    Platform,           // 站台主体
    WaitingArea,        // 候车区
    TicketOffice,       // 售票处
    Gate,               // 闸机口
    ConvenienceStore,   // 便利店
    Restroom,           // 卫生间
    VentilationDuct,    // 通风管道
    EquipmentRoom,      // 设备房
    StaffPassage,       // 员工通道
    TunnelEntrance,     // 隧道入口
    PillarGroup         // 柱子群
}

[System.Serializable]
public class ItemSpawnPoint
{
    public string spawnId;                      // 生成点唯一 ID
    public string spawnTag;                     // 生成点标签（用于调试）
    public Vector3 position;                    // 生成位置
    public ItemSpawnPool itemPool;              // 可能生成的物品池
    public float spawnProbability;              // 生成概率 (0-1)
    public int maxSpawnCount;                   // 最大生成数量
    public bool requiresKey;                    // 是否需要钥匙卡才能到达
    public string requiredKeyId;                // 所需钥匙卡 ID
}

[System.Serializable]
public class ItemSpawnPool
{
    public ItemSpawnEntry[] entries;            // 物品池条目
}

[System.Serializable]
public class ItemSpawnEntry
{
    public string itemTag;                      // 物品标签（如 "battery", "sanity_pill"）
    public float weight;                        // 权重（用于加权随机选择）
    public int minCount;                        // 最少生成数量
    public int maxCount;                        // 最多生成数量
}

[System.Serializable]
public class PuzzlePlacement
{
    public string puzzleId;                     // 谜题唯一 ID
    public string puzzleType;                   // 谜题类型标签
    public Vector3 position;                    // 放置位置
    public PuzzleDifficulty difficulty;         // 难度等级
    public string rewardItemTag;                // 完成奖励物品标签
    public string requiredKeyId;                // 所需钥匙卡 ID（可选）
}

public enum PuzzleDifficulty
{
    Trivial,    // 简单 — 教学用
    Easy,       // 容易
    Medium,     // 中等
    Hard,       // 困难
    Extreme     // 极难
}

[System.Serializable]
public class NPCPlacement
{
    public string npcId;                        // NPC 唯一 ID
    public string npcType;                      // NPC 类型标签
    public Vector3 position;                    // 放置位置
    public bool isAnomalyAware;                 // 是否在异常状态下行为不同
    public string normalDialogueId;             // 正常状态对话 ID
    public string abnormalDialogueId;           // 异常状态对话 ID
}

[System.Serializable]
public class StationConnection
{
    public string connectionId;                 // 连接唯一 ID
    public string targetStationId;              // 目标站点 ID
    public ConnectionType connectionType;       // 连接类型
    public float travelTime;                    // 行程时间（秒）
    public bool isLocked;                       // 是否需要解锁
    public string unlockCondition;              // 解锁条件描述
}

public enum ConnectionType
{
    Subway,         // 地铁列车（正常连接）— MVP 使用
    Tunnel,         // 隧道步行（危险连接）— MVP 使用
    HiddenPassage,  // 隐藏通道（秘密连接）— Phase 3 程序化生成预留，MVP 仅使用 Subway 和 Tunnel
    EmergencyExit   // 紧急出口（逃生连接）— Phase 3 程序化生成预留，MVP 仅使用 Subway 和 Tunnel
}
```

#### 2.6 StationAudioProfile（音频配置）

```csharp
[CreateAssetMenu(fileName = "AudioProfile_New", menuName = "LastMetro/Station Audio Profile")]
public class StationAudioProfile : ScriptableObject
{
    public string profileId;                    // 唯一标识符

    [Header("环境音")]
    public string normalAmbienceEvent;          // 正常环境音 FMOD 事件路径
    public string abnormalAmbienceEvent;        // 异常环境音 FMOD 事件路径
    public float ambienceVolume;                // 环境音量 (0-1)

    [Header("背景音乐")]
    public string explorationMusicEvent;        // 探索阶段 BGM 事件路径
    public string tensionMusicEvent;            // 紧张阶段 BGM 事件路径
    public float musicVolume;                   // 音乐音量 (0-1)

    [Header("特殊音效")]
    public StationSoundEvent[] specialSounds;   // 站点特殊音效列表
}

[System.Serializable]
public class StationSoundEvent
{
    public string eventId;                      // 音效唯一 ID
    public string fmodEventPath;                // FMOD 事件路径
    public SoundTriggerType triggerType;        // 触发类型
    public float triggerDelay;                  // 触发延迟（秒）
    public Vector3 worldPosition;               // 世界空间位置（3D 音效）
    public bool isLooping;                      // 是否循环
}

public enum SoundTriggerType
{
    OnEnter,            // 进入站点时
    OnAnomaly,          // 异常触发时
    OnRuleViolation,    // 违反规则时
    OnProximity,        // 靠近特定位置时
    OnTimer,            // 定时触发
    OnPuzzleSolve,      // 解开谜题时
    OnItemPickup        // 拾取物品时
}
```

#### 2.7 StationVisualProfile（视觉配置）

```csharp
[CreateAssetMenu(fileName = "VisualProfile_New", menuName = "LastMetro/Station Visual Profile")]
public class StationVisualProfile : ScriptableObject
{
    public string profileId;                    // 唯一标识符

    [Header("后处理")]
    public float bloomIntensity;                // Bloom 强度 (0-2)
    public float vignetteIntensity;             // 暗角强度 (0-1)
    public float filmGrainIntensity;            // 胶片颗粒 (0-1)
    public float saturation;                    // 饱和度 (0-2)，1 = 正常
    public float contrast;                      // 对比度 (0-2)，1 = 正常
    public Color colorTint;                     // 颜色滤镜

    [Header("雾气")]
    public Color fogColor;                      // 雾气颜色
    public float fogDensity;                    // 雾气密度 (0-1)
    public float fogStartDistance;              // 雾气起始距离（米）
    public float fogEndDistance;                // 雾气结束距离（米）

    [Header("异常视觉效果")]
    public float chromaticAberration;           // 色差强度 (0-1)
    public float screenShake;                   // 屏幕震动强度 (0-1)
    public float glitchFrequency;               // 故障效果频率 (Hz)
}
```

### 3. 数据资产目录结构

```
Assets/_Project/Data/StationData/
├── Templates/
│   ├── Station_EchoAlley.asset
│   ├── Station_MirrorLake.asset
│   ├── Station_NamelessPlaza.asset
│   ├── Station_TerminalStation.asset
│   ├── Station_MemoryStation.asset
│   └── Station_PlatformZero.asset
├── RuleSets/
│   ├── RuleSet_EchoAlley_V1.asset
│   ├── RuleSet_EchoAlley_V2.asset
│   ├── RuleSet_MirrorLake_V1.asset
│   └── ...
├── AnomalyConfigs/
│   ├── AnomalyConfig_EchoAlley.asset
│   ├── AnomalyConfig_MirrorLake.asset
│   └── ...
├── Layouts/
│   ├── Layout_EchoAlley_V1.asset
│   ├── Layout_EchoAlley_V2.asset
│   └── ...
├── AudioProfiles/
│   ├── AudioProfile_EchoAlley.asset
│   └── ...
└── VisualProfiles/
    ├── VisualProfile_EchoAlley.asset
    └── ...
```

### 4. 运行时访问模式

```csharp
public class StationDataManager : MonoBehaviour
{
    public static StationDataManager Instance { get; private set; }

    [Header("站点数据注册表")]
    public StationData[] allStations;           // 所有站点数据（Inspector 赋值或 Addressables 加载）

    private Dictionary<string, StationData> _stationLookup;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildLookup();
    }

    /// <summary>
    /// 构建站点查找表。启动时检查所有子 SO 引用完整性，缺失时记录警告并使用默认值。
    /// </summary>
    private void BuildLookup()
    {
        _stationLookup = new Dictionary<string, StationData>();
        foreach (var station in allStations)
        {
            // 引用完整性检查
            if (station.ruleSet == null)
                Debug.LogWarning($"Station {station.stationId}: ruleSet is null, using defaults");
            if (station.anomalyConfig == null)
                Debug.LogWarning($"Station {station.stationId}: anomalyConfig is null, using defaults");
            if (station.layoutConfig == null)
                Debug.LogWarning($"Station {station.stationId}: layoutConfig is null, using defaults");

            if (_stationLookup.ContainsKey(station.stationId))
            {
                Debug.LogError($"Duplicate stationId: {station.stationId}");
                continue;
            }
            _stationLookup[station.stationId] = station;
        }
    }

    /// <summary>
    /// 根据 ID 获取站点数据。ID 不存在时返回 null 并记录警告。
    /// </summary>
    public StationData GetStation(string stationId)
    {
        if (_stationLookup.TryGetValue(stationId, out var data))
            return data;
        Debug.LogWarning($"Station not found: {stationId}");
        return null;
    }

    /// <summary>
    /// 获取所有站点数据（只读）。
    /// </summary>
    public IReadOnlyList<StationData> GetAllStations() => allStations;

    /// <summary>
    /// 根据难度筛选站点。
    /// </summary>
    public StationData[] GetStationsByDifficulty(StationDifficulty difficulty)
    {
        return allStations.Where(s => s.difficulty == difficulty).ToArray();
    }

    /// <summary>
    /// 根据主题筛选站点。
    /// </summary>
    public StationData[] GetStationsByTheme(StationTheme theme)
    {
        return allStations.Where(s => s.theme == theme).ToArray();
    }

    /// <summary>
    /// 从规则变体池中随机选择一个变体。
    /// </summary>
    public RuleVariant SelectRandomRuleVariant(StationRuleSet ruleSet)
    {
        if (ruleSet.variants == null || ruleSet.variants.Length == 0)
        {
            Debug.LogError($"No rule variants in ruleSet: {ruleSet.ruleSetId}");
            return null;
        }
        return ruleSet.variants[Random.Range(0, ruleSet.variants.Length)];
    }

    /// <summary>
    /// 从物品生成池中加权随机选择物品。
    /// </summary>
    public ItemSpawnEntry SelectRandomItem(ItemSpawnPool pool)
    {
        if (pool.entries == null || pool.entries.Length == 0) return null;

        float totalWeight = pool.entries.Sum(e => e.weight);
        float random = Random.Range(0f, totalWeight);
        float cumulative = 0f;

        foreach (var entry in pool.entries)
        {
            cumulative += entry.weight;
            if (random <= cumulative)
                return entry;
        }

        return pool.entries[pool.entries.Length - 1]; // 浮点精度兜底
    }
}
```

### 5. 与其他系统的交互

**数据流向**：

```
StationData (ScriptableObject)
    │
    ├──→ StationGenerator (系统 #13) — 读取 layoutConfig 生成站点布局
    │       ├── 读取 modules[] 放置模块
    │       ├── 读取 itemSpawnPoints[] 放置物品
    │       ├── 读取 puzzlePlacements[] 放置谜题
    │       └── 读取 npcPlacements[] 放置 NPC
    │
    ├──→ AnomalySwitch (系统 #2) — 读取 anomalyConfig 切换状态
    │       ├── 读取 normalState / abnormalState 应用环境参数
    │       ├── 读取 availableAnomalies 决定异常类型
    │       └── 读取 anomalyTriggerMinTime/MaxTime 控制切换时机
    │
    ├──→ RuleSystem (系统 #3) — 读取 ruleSet 管理规则
    │       ├── 读取 variants[] 随机选择规则变体
    │       ├── 读取 rules[] 验证玩家行为
    │       └── 读取 fragments[] 放置规则碎片
    │
    ├──→ AnomalyDetection (系统 #1) — 查询正常/异常状态参数用于对比
    │
    ├──→ TerrorDirector (系统 #21) — 读取 audioProfile 控制恐怖音效
    │
    └──→ PostProcessing (系统 #31) — 读取 visualProfile 应用视觉效果
```

**接口契约**：

| 接口 | 提供方 | 消费方 | 数据类型 | 说明 |
|------|--------|--------|---------|------|
| `StationDataManager.GetStation(id)` | StationDataManager | 所有站点系统 | `StationData` | 根据 ID 获取站点数据 |
| `StationData.ruleSet` | StationData | RuleSystem | `StationRuleSet` | 规则集合引用 |
| `StationData.anomalyConfig` | StationData | AnomalySwitch | `StationAnomalyConfig` | 异常配置引用 |
| `StationData.layoutConfig` | StationData | StationGenerator | `StationLayoutConfig` | 布局配置引用 |
| `StationData.audioProfile` | StationData | TerrorDirector, AudioMgr | `StationAudioProfile` | 音频配置引用 |
| `StationData.visualProfile` | StationData | PostProcessing | `StationVisualProfile` | 视觉配置引用 |
| `StationRuleSet.variants[]` | StationRuleSet | RuleSystem | `RuleVariant[]` | 规则变体池 |
| `StationAnomalyConfig.normalState` | AnomalyConfig | AnomalySwitch | `StationStateConfig` | 正常状态参数 |
| `StationAnomalyConfig.abnormalState` | AnomalyConfig | AnomalySwitch | `StationStateConfig` | 异常状态参数 |
| `StationLayoutConfig.itemSpawnPoints[]` | LayoutConfig | StationGenerator | `ItemSpawnPoint[]` | 物品生成点列表 |

**典型交互序列 — 单局开始加载站点**：

```
RunManager (决定下一站点)
    │
    ├── StationDataManager.GetStation("echo_lane") → StationData
    │
    ├── StationGenerator.LoadStation(stationData.layoutConfig)
    │       ├── 放置模块 Prefab
    │       ├── 遍历 itemSpawnPoints，对每个点调用 SelectRandomItem()
    │       │       └── spawnProbability 检查 → 放置物品
    │       ├── 放置谜题装置
    │       └── 放置 NPC
    │
    ├── RuleSystem.Initialize(stationData.ruleSet)
    │       └── SelectRandomRuleVariant() → 获得本次使用的规则变体
    │
    ├── AnomalySwitch.Initialize(stationData.anomalyConfig)
    │       └── 设置正常状态参数（灯光、广播、人群）
    │
    ├── TerrorDirector.ApplyAudioProfile(stationData.audioProfile)
    │
    └── PostProcessing.ApplyVisualProfile(stationData.visualProfile)
```

## 公式

### 1. 物品生成概率

每个物品生成点独立判定是否生成物品。

**生成判定公式**：

```
ShouldSpawn = Random.Range(0, 1) ≤ spawnProbability
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| spawnProbability | float | 0–1 | 该生成点的生成概率 |
| Random.Range(0, 1) | float | 0–1 | Unity 均匀随机数 |

**输出范围**：布尔值（true/false），无 clamp。

**Worked Example**：
- 生成点 A 的 spawnProbability = 0.7
- 随机数 = 0.45
- 0.45 ≤ 0.7 → true → 生成物品

### 2. 物品类型加权随机选择

当一个生成点可以生成多种物品时，使用加权随机选择。

**选择公式**：

```
P(item_i) = weight_i / Σ(weight_j)  for all j in pool
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| weight_i | float | > 0 | 第 i 种物品的权重 |
| Σ(weight_j) | float | > 0 | 池中所有物品权重之和 |
| P(item_i) | float | 0–1 | 第 i 种物品被选中的概率 |

**输出范围**：选中的物品索引，0 到 pool.entries.Length - 1。

**Worked Example**：
- 池中有 3 种物品：电池(weight=5), 药丸(weight=3), 钥匙卡(weight=1)
- 总权重 = 5 + 3 + 1 = 9
- 电池概率 = 5/9 ≈ 55.6%
- 药丸概率 = 3/9 ≈ 33.3%
- 钥匙卡概率 = 1/9 ≈ 11.1%
- 随机数 = 0.6 → 0.6 × 9 = 5.4 → 累积：电池(5) + 药丸(3) = 8 > 5.4 → 选中药丸

### 3. 异常触发时间

异常不会在进入站点后立即触发，而是有一个随机延迟。

**触发时间公式**：

```
T_anomaly = Random.Range(T_min, T_max)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| T_min | float | 30–120 | 异常触发最短时间（秒） |
| T_max | float | T_min–300 | 异常触发最长时间（秒） |
| T_anomaly | float | T_min–T_max | 实际触发时间（秒） |

**输出范围**：[T_min, T_max] 区间内的均匀随机值。

**Worked Example**：
- T_min = 60s, T_max = 180s
- 随机结果 = 127s
- 玩家进入站点后 127 秒，异常触发

### 4. 假异常概率

当站点配置了假异常时，异常触发时有一定概率触发假异常而非真异常。

**判定公式**：

```
IsFalseAnomaly = hasFalseAnomaly AND (Random.Range(0, 1) ≤ falseAnomalyProbability)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| hasFalseAnomaly | bool | true/false | 该站点是否支持假异常 |
| falseAnomalyProbability | float | 0–1 | 假异常概率 |
| IsFalseAnomaly | bool | true/false | 本次是否为假异常 |

**输出范围**：布尔值。当 hasFalseAnomaly = false 时，结果始终为 false。

**Worked Example**：
- hasFalseAnomaly = true, falseAnomalyProbability = 0.3
- 随机数 = 0.22
- 0.22 ≤ 0.3 → true → 本次为假异常（看起来不对但实际安全）

### 5. 规则变体选择

每次进入站点时从变体池中均匀随机选择一个规则变体。

**选择公式**：

```
SelectedIndex = Random.Range(0, variants.Length)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| variants.Length | int | 1–10 | 规则变体数量 |
| SelectedIndex | int | 0–(Length-1) | 选中的变体索引 |

**输出范围**：[0, variants.Length - 1] 的整数。

**Worked Example**：
- 回声巷站有 3 个规则变体：日常版、深夜版、末日版
- Random.Range(0, 3) = 1 → 选择"深夜版"规则变体

## 边界情况

| # | 边界情况 | 触发条件 | 处理策略 |
|---|---------|---------|---------|
| 1 | **站点 ID 重复** | 两个 StationData SO 的 stationId 相同 | StationDataManager.BuildLookup() 时检测并报错 `LogError`，跳过重复项，使用先注册的 |
| 2 | **规则变体池为空** | StationRuleSet.variants 数组长度为 0 | SelectRandomRuleVariant() 返回 null 并报错；RuleSystem 收到 null 时使用硬编码默认规则（"本站无特殊规则"）并记录警告 |
| 3 | **物品生成池为空** | ItemSpawnPool.entries 数组长度为 0 | SelectRandomItem() 返回 null；StationGenerator 跳过该生成点，不放置物品 |
| 4 | **所有物品权重为 0** | 池中所有物品 weight = 0 | SelectRandomItem() 返回池中最后一个条目（兜底），记录警告日志 |
| 5 | **生成概率为 0 的生成点** | spawnProbability = 0 | ShouldSpawn 判定始终为 false，该生成点永远不生成物品。合法配置——用于"仅在特定条件下生成"的预留点 |
| 6 | **异常触发时间区间非法** | T_min > T_max | 在 Inspector 中通过 ValidateInput 或 OnValidate 检查，自动交换或报错。运行时 clamp：T_max = max(T_min, T_max) |
| 7 | **规则碎片数量与变体不匹配** | fragments 引用了不存在的 ruleVariantId | RuleSystem 初始化时检查引用完整性，孤立碎片记录警告但不阻断启动 |
| 8 | **音频/视觉配置为空** | audioProfile 或 visualProfile 为 null | 使用全局默认配置（DefaultAudioProfile / DefaultVisualProfile），不报错，仅记录 Info 级日志 |
| 9 | **连接目标站点不存在** | StationConnection.targetStationId 在 StationDataManager 中找不到 | 连接被标记为"断开"，UI 显示为灰色，记录警告。不阻断站点加载 |
| 10 | **MVP 手动搭建站点缺少字段** | 早期创建的 SO 缺少新增字段 | 所有新增字段必须有默认值（C# 字段默认值或 [DefaultValue] 特性），确保向后兼容 |
| 11 | **同一生成点多次访问** | 多次调用 SelectRandomItem() 对同一生成点 | 每次调用独立随机——允许同一局内多次访问同一生成点获得不同物品（符合 Roguelike 设计） |
| 12 | **规则文本过长** | fullRuleText 超过 UI 显示区域 | 规则阅读 UI（系统 #29）负责分页/滚动显示，站点数据不限制文本长度，但建议不超过 500 字符 |

## 依赖关系

**上游依赖**：无（Foundation 层，无硬依赖）

软依赖：
- 游戏概念文档定义了站点类型、规则范例、异常类型——作为数据设计的参考
- Unity ScriptableObject 框架——引擎级依赖

**下游被依赖**：

| 系统 | 依赖类型 | 数据接口 | 说明 |
|------|---------|---------|------|
| 站点生成 (13) | 硬依赖 | `StationData.layoutConfig` | 读取模块、生成点、谜题、NPC 配置 |
| 异常切换 (2) | 硬依赖 | `StationData.anomalyConfig` | 读取正常/异常状态参数和切换时机 |
| 规则怪谈 (3) | 硬依赖 | `StationData.ruleSet` | 读取规则变体和规则碎片 |
| 异常检测 (1) | 软依赖 | `StationData.anomalyConfig` | 查询正常/异常参数用于差异对比 |
| 恐怖导演 (21) | 软依赖 | `StationData.audioProfile` | 读取音频参数控制恐怖音效 |
| 后处理系统 (31) | 软依赖 | `StationData.visualProfile` | 读取视觉参数应用后处理效果 |
| 可读物品 (15) | 软依赖 | `RuleFragment.readableItem` | 规则碎片关联的可读物品数据 |
| 环境音效叙事 (16) | 软依赖 | `StationAudioProfile.specialSounds` | 特殊音效事件配置 |

**接口契约总结**：

- `StationDataManager.Instance` — 单例，全局访问点
- `GetStation(string stationId)` — 返回 `StationData` 或 null
- `GetAllStations()` — 返回只读列表
- `GetStationsByDifficulty(StationDifficulty)` — 按难度筛选
- `GetStationsByTheme(StationTheme)` — 按主题筛选
- `SelectRandomRuleVariant(StationRuleSet)` — 随机选择规则变体
- `SelectRandomItem(ItemSpawnPool)` — 加权随机选择物品

## 调节旋钮

| 旋钮 | 类型 | 默认值 | 范围 | 说明 |
|------|------|--------|------|------|
| anomalyTriggerMinTime | float | 60s | 30–180s | 异常触发最短时间。太短会让玩家来不及探索，太长会让玩家忘记异常的存在 |
| anomalyTriggerMaxTime | float | 180s | 60–600s | 异常触发最长时间。与 minTime 的差值决定随机性范围 |
| falseAnomalyProbability | float | 0.2 | 0–1 | 假异常概率。0 = 所有异常都是真的；0.5 = 一半是假的（增加不确定性但也可能降低信任感） |
| defaultItemSpawnProbability | float | 0.6 | 0–1 | 默认物品生成概率（当生成点未指定时使用） |
| ruleVariantCount | int | 3 | 1–10 | 每个站点推荐的规则变体数量。太少容易背板，太多增加内容制作量 |
| fragmentCount | int | 3 | 1–8 | 每个站点的规则碎片数量。碎片越多，探索深度越大，但制作成本也越高 |
| minTrueRuleRatio | float | 0.4 | 0.2–0.8 | 真规则在总规则中的最低比例。太低会让玩家觉得所有规则都是假的，失去信任感 |
| maxRuleCount | int | 6 | 3–10 | 单个规则变体中的最大规则数量。太多规则会让玩家信息过载 |
| moduleCountMin | int | 4 | 2–8 | 单站点最少模块数。确保站点有足够的探索空间 |
| moduleCountMax | int | 8 | 4–15 | 单站点最多模块数。限制站点大小，防止探索时间过长 |
| puzzleCountPerStation | int | 2 | 0–5 | 每个站点的谜题数量。0 = 纯探索无谜题 |
| npcCountPerStation | int | 1 | 0–3 | 每个站点的 NPC 数量。0 = 无人站点 |

## 视觉/音频需求

**与 art-director 相关的决策**：

| 配置项 | 说明 | 决策建议 |
|--------|------|---------|
| StationTheme 与美术资产池的映射 | 每个主题对应一套独立的美术模块 | 建议每个主题有独立的材质色调和光照预设，由 VisualProfile 控制 |
| 灯光异常的视觉表现 | 灯光闪烁/熄灭如何实现 | 通过 Light 组件的 intensity 和 color 动态调整，由 AnomalyConfig 的 flicker 参数控制 |
| 雾气效果 | 不同站点的雾气密度和颜色 | 通过 Unity 的 RenderSettings 或 URP Volume 控制，由 VisualProfile 参数驱动 |
| 空间扭曲效果 | "空间异常"类型如何视觉表现 | 建议通过后处理（Chromatic Aberration + 屏幕扭曲 Shader）实现，由 VisualProfile 的 chromaticAberration 和 screenShake 控制 |
| 乘客模型 | crowdDensity > 0 时的乘客表现 | 需要一套乘客模型/动画资产，由 StationGenerator 根据 AnomalyConfig.crowdDensity 放置 |

**与 audio-director 相关的决策**：

| 配置项 | 说明 | 决策建议 |
|--------|------|---------|
| 环境音 FMOD 事件命名规范 | 每个站点的环境音事件路径 | 建议规范：`Ambience/Station/{theme}_{state}`，如 `Ambience/Station/EchoAlley_Normal` |
| 广播异常的音频实现 | 倒放/失真/无人声如何实现 | 通过 FMOD 的 DSP 效果链（Pitch Shift + Distortion + EQ）实现实时处理，而非预制音频文件 |
| 站点特殊音效的触发机制 | 特殊音效何时播放 | 由 StationSoundEvent.triggerType 决定，各系统在对应时机调用 FMOD 播放 |
| 异常状态的音效过渡 | 从正常到异常的音效如何过渡 | 建议使用 FMOD 的参数化过渡（Parameter-based transition），而非硬切换，制造渐变不安感 |
| 规则碎片的音频伴随 | 发现规则碎片时的音效 | 建议统一使用一个"发现线索"音效，由可读物品系统触发，不由站点数据定义 |

## UI 需求

**与 ui-programmer 相关的需求**：

| UI 元素 | 数据来源 | 说明 |
|---------|---------|------|
| 站名显示 | `StationData.stationName` | 到达站点时显示站名（屏幕上方，大字，持续 3 秒后淡出） |
| 规则告示牌 | `RuleVariant.fullRuleText` | 玩家靠近告示牌时显示规则阅读 UI（系统 #29 负责具体实现） |
| 规则碎片收集进度 | `RuleFragment.fragmentIndex` / 总碎片数 | HUD 上显示 "已收集 X/Y 碎片" |
| 站点加载画面 | `StationData.stationDescription` | 加载画面中显示站点简介文本 |
| 站点选择界面（如适用） | `StationData.stationName` + `difficulty` | 如果有站点选择功能，需要显示站名和难度 |

**注意**：具体 UI 设计由规则阅读 UI（系统 #29）和告示牌 UI（系统 #30）负责，本系统仅提供数据接口。

## 验收标准

**GIVEN** 游戏中注册了 6 个 StationData SO **WHEN** StationDataManager 初始化完成 **THEN** `GetAllStations()` 返回 6 个站点，`GetStation("echo_lane")` 返回回声巷站数据

**GIVEN** 两个 StationData 的 stationId 相同 **WHEN** StationDataManager.BuildLookup() 执行 **THEN** 第二个被跳过，输出 `LogError` 包含重复的 ID

**GIVEN** 回声巷站有 3 个规则变体 **WHEN** 调用 `SelectRandomRuleVariant()` **THEN** 返回其中一个变体，多次调用结果符合均匀分布（统计测试 1000 次，每个变体被选中 300-370 次）

**GIVEN** 物品生成池有电池(weight=5)、药丸(weight=3)、钥匙卡(weight=1) **WHEN** 调用 `SelectRandomItem()` 1000 次 **THEN** 电池被选中约 556 次，药丸约 333 次，钥匙卡约 111 次（允许 ±5% 偏差）

**GIVEN** StationAnomalyConfig 的 T_min=60, T_max=180 **WHEN** 计算异常触发时间 **THEN** 结果始终在 [60, 180] 区间内

**GIVEN** 站点配置了 hasFalseAnomaly=true, falseAnomalyProbability=0.3 **WHEN** 异常触发 1000 次 **THEN** 约 300 次为假异常（允许 ±5% 偏差）

**GIVEN** StationData 的 audioProfile 为 null **WHEN** TerrorDirector 请求音频配置 **THEN** 返回全局默认 AudioProfile，不报错

**GIVEN** StationLayoutConfig 中一个 ItemSpawnPoint 的 spawnProbability=0 **WHEN** StationGenerator 处理该生成点 **THEN** 不生成任何物品，不报错

**GIVEN** StationRuleSet 的 variants 数组为空 **WHEN** 调用 `SelectRandomRuleVariant()` **THEN** 返回 null，输出 `LogError`

**GIVEN** StationConnection 的 targetStationId 不存在 **WHEN** StationGenerator 加载连接 **THEN** 连接被标记为"断开"，输出 `LogWarning`

**GIVEN** 新增一个 StationData SO 字段（如 `ambientTemperature`） **WHEN** 加载旧的 SO 资产 **THEN** 新字段使用默认值，不报错，不丢失旧数据

## 开放问题

| # | 问题 | 影响 | 建议 |
|---|------|------|------|
| 1 | **规则文本是否支持富文本（加粗、颜色）？** | 影响规则阅读 UI 的实现复杂度 | 建议 MVP 支持基础富文本（Unity 的 `<b>`, `<color>` 标签），让关键规则可以高亮。Phase 3 考虑更复杂的排版 |
| 2 | **物品生成是否应该与难度联动？** | 高难度站点物品更少？更多？ | **已决定**：MVP 阶段 DifficultyManager 不影响物品生成概率，物品生成完全由 StationLayoutConfig 中的 `spawnProbability` 控制。Phase 3 引入难度修正系数（如 `finalProbability = spawnProbability × difficultyModifier`） |
| 3 | **站点数据是否应该支持 Addressables 异步加载？** | 影响加载性能和内存管理 | 建议 MVP 使用 Inspector 直接引用（同步加载）。Phase 3 如果站点数量超过 10 个，再迁移到 Addressables |
| 4 | **规则碎片是否应该有固定位置还是随机位置？** | 影响复玩性和探索设计 | 建议碎片位置在 LayoutConfig 中固定，但碎片内容与规则变体绑定（不同变体的碎片放在同一位置但内容不同） |
| 5 | **NPC 在异常状态下的行为差异应该有多大？** | 影响 NPC 系统的复杂度 | 建议 MVP 的 NPC 仅有对话差异（normalDialogueId vs abnormalDialogueId），不做行为变化。Phase 3 可以增加 NPC 动画和路径变化 |
| 6 | **是否需要"站点元数据"（解锁条件、完成奖励）？** | 影响进度系统设计 | 建议 Phase 3 在 StationData 中添加 `unlockCondition` 和 `completionReward` 字段。MVP 所有站点默认解锁 |
| 7 | **多个 LayoutConfig 变体之间应该共享多少模块？** | 影响内容制作量和复玩性 | 建议 60-80% 模块共享，20-40% 模块为变体独有。共享模块保证站点可辨识，独有模块保证每局不同 |

---

### 脚注

- 咨询了 art-director：站点主题与美术资产池的映射关系需要在美术预生产阶段确认，每个 StationTheme 应有独立的材质色调和光照预设方案。灯光异常的视觉表现建议通过 Unity Light 组件动态调整实现，而非预制动画。
- 咨询了 audio-director：FMOD 事件命名规范建议采用 `Ambience/Station/{theme}_{state}` 格式。广播异常建议通过 FMOD DSP 效果链实时处理，而非预制多种音频文件，以减少资产制作量并支持更灵活的参数调节。
- 咨询了 ui-programmer：规则告示牌 UI 需要支持富文本渲染和分页滚动，建议复用 Unity 内置的 TextMeshPro 组件。站名显示动画建议使用 DOTween 或自定义 Coroutine 实现淡入淡出效果。
