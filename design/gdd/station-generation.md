# 站点生成系统 (Station Generation) — 系统 #13

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 悬疑探索（场景构建）、都市怪谈（环境叙事载体）
> **层**: Layer 1 — Core（上游：站点数据 #14、异常切换 #2）

## 概述

**站点生成系统**是末班地铁的"舞台搭建师"。它读取站点数据配置，将模块、物品、谜题、NPC、出口等元素放置到游戏场景中，构建出玩家实际探索的地铁站。MVP 阶段每个站点是手工搭建的预制场景，站点生成系统负责加载场景并按配置生成动态物件；Phase 3 扩展为程序化模块拼接，从模块库中随机组装站点布局。系统还负责响应异常切换——当站点从正常变为异常时，场景中的物件随之改变：出口消失、灯光变色、NPC 行为变化。

**玩家感知**：玩家不会看到"站点正在生成"。他们只会感觉到——走进一个地铁站，看到候车区、便利店、售票处，墙上挂着告示牌，地上散落着物品，远处有一个谜题装置。当异常触发时，他们发现出口不见了，灯光变了颜色，刚才还在的 NPC 消失了。站点生成系统的存在感是**隐形的**——它让每个站点感觉像一个真实存在的地方，而不是"生成出来的关卡"。

**设计哲学**：站点生成是数据驱动的——所有生成内容来自 `StationLayoutConfig`，系统本身不做设计决策。这保证了可预测性（同一配置生成相同结果）和可扩展性（新增站点只需创建新配置，不改代码）。系统分为两个阶段：MVP 的"加载+实例化"和 Phase 3 的"模块拼接+随机化"，但接口保持一致——下游系统不需要知道站点是手动搭建还是程序生成的。

## 玩家体验

**情感锚点**：到达的那一刻。列车停靠，车门打开，站名映入眼帘——"回声巷"。你走出车厢，看到一个老旧的居民区站台，灯光昏黄，墙上的告示牌写着规则，远处便利店的灯还亮着。这个地方看起来很正常，但你已经知道——正常不会持续太久。站点生成的目标就是让玩家在到达的瞬间就感受到**这个站的气质**——通过布局、灯光、物件摆放，不需要任何文字说明。

**探索节奏**：
- **到达**：列车停靠 → 车门打开 → 站名显示 → 玩家观察整体布局，建立空间认知
- **扫描**：快速扫视周围——出口在哪？有什么物件？NPC 在哪？规则告示牌在哪？
- **深入**：进入候车区、便利店、设备房等子区域，寻找物品和线索
- **发现**：找到物品生成点、谜题装置、规则碎片——每次发现都是正反馈
- **验证**：检查出口状态、确认规则真伪——异常切换后这一步变成生存必需
- **逃离**：找到正确出口并离开，或在异常中迷失

**情绪弧线**：
```
好奇 → 警觉 → 放松探索 → 发现喜悦 → 异常触发 → 恐慌重寻 → 冷静逃离
  ↑                              ↑                ↑
 站名暗示主题               找到关键物品        出口消失了
```

**涌现玩法**：
- 同一站点的不同布局变体 → 每局探索路线不同，不能背板
- 物品生成点的随机化 → 每局资源分布不同，需要重新规划路线
- 异常切换后场景物件变化 → 出口消失迫使玩家寻找替代路线
- NPC 在异常状态下的行为变化 → 从"友善的指引者"变成"沉默的旁观者"
- 模块之间的视线和声音传播 → 玩家可以通过声音判断远处是否有危险

## 详细设计

### 1. 核心规则

**设计目标**：构建一个数据驱动的站点场景管理器，将 `StationLayoutConfig` 中的配置转化为实际的游戏场景物件。MVP 阶段采用"预建场景 + 动态物件实例化"模式，Phase 3 扩展为"模块库 + 程序化拼接"模式。系统负责模块管理、物件生成、异常状态响应、场景清理。

**核心原则**：

| 原则 | 说明 |
|------|------|
| **数据驱动** | 所有生成内容来自 `StationLayoutConfig`，系统不做设计决策 |
| **接口一致** | 下游系统通过统一接口查询场景物件，不关心站点是手动还是程序生成 |
| **异常感知** | 系统监听异常切换事件，在正常/异常状态间切换场景物件 |
| **生命周期明确** | 每个场景物件有明确的生成、激活、异常切换、销毁生命周期 |
| **Host 权威** | 物品生成的随机种子由 Host 决定，通过 RPC 同步到所有客户端 |
| **可回滚** | 站点卸载时所有动态生成的物件被清理，不留残余 |

### 2. 架构概览

```
StationLayoutConfig (SO)
        │
        ▼
StationGenerator (MonoBehaviour)
  ├─ LoadStation()        ← 加载站点
  ├─ SpawnModules()       ← 放置模块
  ├─ SpawnItems()         ← 放置物品
  ├─ SpawnPuzzles()       ← 放置谜题
  ├─ SpawnNPCs()          ← 放置 NPC
  ├─ SpawnExits()         ← 放置出口
  ├─ OnAnomalySwitch()    ← 响应异常切换
  └─ UnloadStation()      ← 卸载站点
        │
        ▼
  场景物件实例 (Runtime)
  ├─ StationModuleInstance    ← 模块实例
  ├─ ItemInstance             ← 物品实例
  ├─ PuzzleInstance           ← 谜题实例
  ├─ NPCInstance              ← NPC 实例
  └─ ExitInstance             ← 出口实例
```

### 3. 站点加载流程

#### 3.1 加载序列

当 RunManager 决定下一个站点后，调用 `StationGenerator.LoadStation()`：

```
RunManager 通知下一站点
    │
    ▼
StationGenerator.LoadStation(stationData)
    │
    ├─ 1. 卸载当前站点（如有）→ UnloadStation()
    ├─ 2. 加载站点场景（MVP：直接加载预制场景）
    │      └─ Phase 3：从模块库实例化模块并拼接
    ├─ 3. SpawnItems(layoutConfig.itemSpawnPoints)
    │      └─ 对每个生成点：概率判定 → 加权随机选择 → 实例化物品
    ├─ 4. SpawnPuzzles(layoutConfig.puzzlePlacements)
    │      └─ 对每个谜题：实例化谜题装置 + 初始化谜题数据
    ├─ 5. SpawnNPCs(layoutConfig.npcPlacements)
    │      └─ 对每个 NPC：实例化 NPC + 设置初始对话
    ├─ 6. SpawnExits(layoutConfig.connections)
    │      └─ 对每个连接：实例化出口 + 设置初始状态（正常→可见）
    ├─ 7. 注册异常切换监听
    │      └─ EventBus.Subscribe(AnomalyEvents.SwitchComplete, OnAnomalySwitch)
    └─ 8. 发布 StationLoaded 事件
           └─ 通知所有下游系统：站点已就绪
```

#### 3.2 MVP 加载模式

MVP 阶段，每个站点是一个预建的 Unity Scene。模块、静态物件（墙壁、柱子、地面）在场景中已经摆放好。站点生成系统只负责实例化**动态物件**：

| 物件类型 | 来源 | 是否动态 |
|----------|------|----------|
| 模块结构（墙壁、柱子、地面） | 预制场景 | 否（静态） |
| 物品生成点的物品 | `itemSpawnPoints[]` | 是（每局随机） |
| 谜题装置 | `puzzlePlacements[]` | 是（实例化） |
| NPC | `npcPlacements[]` | 是（实例化） |
| 出口 | `connections[]` | 是（状态可变） |
| 规则告示牌 | `ruleSet.fragments[]` | 是（内容可变） |
| 灯光 | 场景预设 + `anomalyConfig` | 否（参数可调） |

#### 3.3 Phase 3 加载模式

Phase 3 引入程序化模块拼接：

```
StationGenerator.LoadStation(stationData)
    │
    ├─ 1. 选择布局变体（从 layoutConfig 的变体池中随机选择）
    ├─ 2. 解析模块依赖图（哪些模块必须连接）
    ├─ 3. 从模块库实例化模块 Prefab
    ├─ 4. 按连接规则拼接模块（对齐门/通道/站台边缘）
    ├─ 5. 验证布局（无孤立模块、无不可达区域）
    ├─ 6. 生成 NavMesh（运行时烘焙或预烘焙组合）
    └─ 7-8. 同 MVP 流程（物品、谜题、NPC、出口、监听）
```

**模块拼接规则**：
- 站台模块（Platform）始终为起点，其他模块从站台向外延伸
- 每个模块有"连接点"（Connector），定义了与其他模块的对接位置和方向
- 拼接算法：从站台开始，按深度优先遍历连接点，从候选模块中随机选择匹配的模块
- 拼接约束：同一模块类型最多实例化 `maxCount` 次，必选模块（`isRequired=true`）必须放置

### 4. 场景物件管理

#### 4.1 物件注册表

所有动态生成的场景物件在运行时注册到一个查找表中，供下游系统查询：

```csharp
public class SceneObjectRegistry : MonoBehaviour
{
    // 按类型注册
    private Dictionary<string, ItemInstance> _items;
    private Dictionary<string, PuzzleInstance> _puzzles;
    private Dictionary<string, NPCInstance> _npcs;
    private Dictionary<string, ExitInstance> _exits;

    // 注册/注销
    public void RegisterItem(string spawnId, ItemInstance instance);
    public void UnregisterItem(string spawnId);

    // 查询
    public ItemInstance GetItem(string spawnId);
    public IReadOnlyList<ItemInstance> GetAllItems();
    public IReadOnlyList<ExitInstance> GetAllExits();
    public IReadOnlyList<PuzzleInstance> GetAllPuzzles();
    public IReadOnlyList<NPCInstance> GetAllNPCs();

    // 按状态查询
    public IReadOnlyList<ExitInstance> GetVisibleExits();   // 正常状态下可见的出口
    public IReadOnlyList<ExitInstance> GetActiveExits();    // 可交互的出口（排除已锁/已消失）
}
```

#### 4.2 物品实例

物品实例是运行时生成的可交互物品，由 `ItemSpawnPoint` 配置驱动：

```csharp
public class ItemInstance : MonoBehaviour
{
    public string SpawnId { get; private set; }         // 来自 ItemSpawnPoint.spawnId
    public string ItemTag { get; private set; }         // 来自 ItemSpawnEntry.itemTag
    public ItemSpawnPoint SourceConfig { get; private set; } // 原始配置引用

    // 状态
    public bool IsPickedUp { get; private set; }        // 是否已被拾取
    public bool IsActive { get; private set; }          // 是否在场景中（未拾取且未销毁）

    // 初始化（由 StationGenerator 调用）
    public void Initialize(string spawnId, string itemTag, ItemSpawnPoint config);

    // 拾取（由交互系统调用）
    public void OnPickedUp();
}
```

#### 4.3 出口实例

出口是站点生成系统中**最关键的动态物件**——它直接影响玩家能否离开站点：

```csharp
public class ExitInstance : MonoBehaviour
{
    public string ConnectionId { get; private set; }    // 来自 StationConnection.connectionId
    public string TargetStationId { get; private set; } // 目标站点 ID
    public ConnectionType Type { get; private set; }    // 连接类型

    // 状态
    public ExitState CurrentState { get; private set; }
    public bool IsVisible { get; private set; }         // 是否对玩家可见
    public bool IsLocked { get; private set; }          // 是否需要解锁
    public bool IsReliable { get; private set; }        // 是否为真出口（非假出口）

    // 状态切换（由 StationGenerator 在异常切换时调用）
    public void SetState(ExitState newState);
    public void SetVisible(bool visible);
    public void SetLocked(bool locked);
}

public enum ExitState
{
    Visible,        // 正常可见，可交互
    Hidden,         // 异常状态下消失
    Locked,         // 需要钥匙卡解锁
    Unreliable,     // 假出口（异常状态下出现，但不是真正的出口）
    Destroyed       // 已被销毁（不可恢复）
}
```

#### 4.4 NPC 实例

```csharp
public class NPCInstance : MonoBehaviour
{
    public string NpcId { get; private set; }
    public string NpcType { get; private set; }
    public bool IsAnomalyAware { get; private set; }    // 是否对异常状态有反应

    // 对话
    public string NormalDialogueId { get; private set; }
    public string AbnormalDialogueId { get; private set; }

    // 状态切换
    public void OnAnomalySwitch(bool isAbnormal);
}
```

#### 4.5 谜题实例

```csharp
public class PuzzleInstance : MonoBehaviour
{
    public string PuzzleId { get; private set; }
    public string PuzzleType { get; private set; }
    public PuzzleDifficulty Difficulty { get; private set; }
    public string RewardItemTag { get; private set; }

    // 状态
    public bool IsSolved { get; private set; }

    // 完成回调（由谜题系统调用）
    public void OnPuzzleSolved();
}
```

### 5. 异常状态响应

站点生成系统是异常切换的**关键下游**——当站点从正常变为异常时，场景物件必须同步变化。

#### 5.1 监听与响应

```csharp
// StationGenerator 中
private void OnEnable()
{
    EventBus.Subscribe(AnomalyEvents.SwitchComplete, HandleAnomalySwitch);
    EventBus.Subscribe(AnomalyEvents.FalseAnomaly, HandleFalseAnomaly);
}

private void HandleAnomalySwitch(AnomalySwitchData data)
{
    if (data.stationId != _currentStationId) return;

    // 1. 切换出口状态
    foreach (var exit in _sceneRegistry.GetAllExits())
    {
        ApplyExitAnomalyState(exit, data.activeAnomalies);
    }

    // 2. 切换 NPC 行为
    foreach (var npc in _sceneRegistry.GetAllNPCs())
    {
        if (npc.IsAnomalyAware)
            npc.OnAnomalySwitch(true);
    }

    // 3. 切换物品可见性（某些物品只在异常状态下出现）
    ApplyItemAnomalyVisibility(data.activeAnomalies);
}
```

#### 5.2 出口异常行为矩阵

不同异常类型对出口的影响：

| 异常类型 | 出口行为 | 说明 |
|----------|---------|------|
| Exit（出口异常） | 部分出口消失，出现假出口 | 核心生存压力——你必须找到真出口 |
| Spatial（空间异常） | 出口位置改变（从 A 处移到 B 处） | 空间记忆失效，重新探索 |
| Lighting（灯光异常） | 出口灯光变暗/熄灭，更难发现 | 增加寻找难度 |
| Signage（指示牌异常） | 出口指示牌文字变化/指向错误 | 误导玩家 |
| Broadcast（广播异常） | 广播报站错误，误导出口方向 | 间接影响 |
| Crowd（人群异常） | 乘客挡住出口 | 需要绕路或等待 |
| Reflection（反射异常） | 镜面/水面中出口倒影消失 | 视觉线索失效 |
| Temporal（时间异常） | 出口在特定时间窗口才可见 | 时间压力 |

**异常行为配置**（在 `StationAnomalyConfig.abnormalState` 中）：

```csharp
// 来自 StationStateConfig（已在站点数据系统中定义）
public bool exitVisible;        // 异常状态下出口是否可见
public int exitCount;           // 异常状态下出口数量
public float exitReliability;   // 出口可靠性（0-1），1 = 全是真出口
```

**出口切换逻辑**：

```
正常状态：exitCount = 3, exitVisible = true, exitReliability = 1.0
    → 3 个真出口，全部可见

异常状态：exitCount = 2, exitVisible = true, exitReliability = 0.5
    → 2 个出口，其中 1 个是真出口，1 个是假出口
    → 假出口看起来和真出口一样，但走进去会被传送到危险区域
```

#### 5.3 假异常响应

假异常不触发完整的场景物件切换，但会播放短暂的视觉/音频效果：

```csharp
private void HandleFalseAnomaly(AnomalySwitchData data)
{
    if (data.stationId != _currentStationId) return;

    // 假异常：出口短暂闪烁（可见→不可见→可见），持续 2-5 秒
    // 不改变出口的实际状态，只做视觉效果
    StartCoroutine(FalseAnomalyExitFlicker());
}

private IEnumerator FalseAnomalyExitFlicker()
{
    foreach (var exit in _sceneRegistry.GetAllExits())
    {
        exit.SetVisualFlicker(true);  // 开始闪烁效果
    }
    yield return new WaitForSeconds(Random.Range(2f, 5f));
    foreach (var exit in _sceneRegistry.GetAllExits())
    {
        exit.SetVisualFlicker(false); // 停止闪烁，恢复正常
    }
}
```

### 6. 多人同步

#### 6.1 权威模型

- **Host 权威**：物品生成的随机种子由 Host 决定，通过 RPC 同步到所有客户端
- **确定性生成**：使用 `PhotonNetwork.ServerTimestamp` 作为随机种子，保证所有客户端生成相同结果
- **出口状态同步**：出口的异常切换状态由 Host 通过 RPC 广播

#### 6.2 同步数据

| 数据 | 同步方式 | 时机 |
|------|---------|------|
| 物品生成结果 | 确定性随机（同种子→同结果） | 站点加载时 |
| 物品拾取 | Host RPC | 拾取时 |
| 出口状态 | Host RPC | 异常切换时 |
| NPC 对话状态 | 本地（不同步） | 各客户端独立 |
| 谜题完成 | Host RPC | 完成时 |

#### 6.3 断线重连

断线重连的玩家收到当前站点的完整快照：
- 所有物品的位置和拾取状态
- 所有出口的当前状态
- 所有谜题的完成状态
- 当前异常状态

### 7. 场景卸载

当玩家离开站点（进入列车）时，站点生成系统负责清理：

```csharp
public void UnloadStation()
{
    // 1. 注销异常切换监听
    EventBus.Unsubscribe(AnomalyEvents.SwitchComplete, HandleAnomalySwitch);
    EventBus.Unsubscribe(AnomalyEvents.FalseAnomaly, HandleFalseAnomaly);

    // 2. 销毁所有动态物件
    _sceneRegistry.ClearAll();

    // 3. 卸载场景（MVP：SceneManager.UnloadSceneAsync）
    //    Phase 3：销毁模块实例

    // 4. 发布 StationUnloaded 事件
    EventBus.Publish(StationEvents.Unloaded, new StationUnloadData
    {
        stationId = _currentStationId
    });

    _currentStationId = null;
}
```

## 公式

### 1. 物品生成判定

每个物品生成点独立判定是否生成物品。

**生成判定公式**：

```
ShouldSpawn = Random.Range(0, 1) ≤ spawnProbability
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| spawnProbability | float | 0–1 | 该生成点的生成概率，来自 `ItemSpawnPoint.spawnProbability` |
| Random.Range(0, 1) | float | 0–1 | Unity 均匀随机数 |

**输出范围**：布尔值（true/false），无 clamp。

**Worked Example**：
- 生成点 A 的 `spawnProbability` = 0.7
- 随机数 = 0.45
- 0.45 ≤ 0.7 → true → 生成物品

### 2. 物品类型加权随机选择

当生成点通过判定后，从物品池中加权随机选择物品类型。

**选择公式**：

```
P(item_i) = weight_i / Σ(weight_j)  for all j in pool
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| weight_i | float | > 0 | 第 i 种物品的权重 |
| Σ(weight_j) | float | > 0 | 池中所有物品权重之和 |
| P(item_i) | float | 0–1 | 第 i 种物品被选中的概率 |

**输出范围**：选中的物品索引，0 到 `pool.entries.Length - 1`。

**Worked Example**：
- 池中有 3 种物品：电池(weight=5), 药丸(weight=3), 钥匙卡(weight=1)
- 总权重 = 5 + 3 + 1 = 9
- 电池概率 = 5/9 ≈ 55.6%
- 药丸概率 = 3/9 ≈ 33.3%
- 钥匙卡概率 = 1/9 ≈ 11.1%

### 3. 物品生成数量

当生成点选中物品类型后，从 `[minCount, maxCount]` 范围内随机生成数量。

**数量公式**：

```
SpawnCount = Random.Range(minCount, maxCount + 1)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| minCount | int | 0–10 | 最少生成数量，来自 `ItemSpawnEntry.minCount` |
| maxCount | int | minCount–10 | 最多生成数量，来自 `ItemSpawnEntry.maxCount` |
| SpawnCount | int | minCount–maxCount | 实际生成数量 |

**输出范围**：[minCount, maxCount] 区间内的整数。

**Worked Example**：
- 电池：minCount=1, maxCount=3
- Random.Range(1, 4) = 2
- 该生成点生成 2 个电池

### 4. 难度缩放——物品生成概率修正

难度管理器可以修正物品生成概率，使高难度站点资源更稀缺。

**修正公式**：

> **注意**：钥匙卡和规则碎片不受难度倍率影响，始终按基础概率生成（`isGuaranteed = true` 标志）。

```
AdjustedProbability = spawnProbability × difficultyMultiplier  (if !isGuaranteed)
AdjustedProbability = spawnProbability                         (if isGuaranteed)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| spawnProbability | float | 0–1 | 原始生成概率 |
| difficultyMultiplier | float | 0.3–1.0 | 难度倍率 |
| AdjustedProbability | float | 0–1 | 修正后的生成概率 |

**输出范围**：[0, 1]，clamp 到 0–1。

**难度倍率参考**：

| 难度 | difficultyMultiplier | 说明 |
|------|---------------------|------|
| Tutorial | 1.0 | 教学关，资源充足 |
| Easy | 0.9 | 轻微减少 |
| Medium | 0.7 | 中等减少 |
| Hard | 0.5 | 大幅减少 |
| Boss | 0.3 | 极度稀缺 |

**Worked Example**：
- 原始 `spawnProbability` = 0.7，难度 = Hard（multiplier = 0.5）
- AdjustedProbability = 0.7 × 0.5 = 0.35
- 该生成点只有 35% 概率生成物品

### 5. 出口可靠性——异常状态下真假出口分配

异常状态下，出口的可靠性参数决定真出口数量。

**真出口数量公式**：

```
TrueExitCount = Mathf.RoundToInt(exitCount × exitReliability)  // 四舍五入，保证至少 1 个出口
FalseExitCount = exitCount - TrueExitCount
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| exitCount | int | 0–4 | 异常状态下的出口总数 |
| exitReliability | float | 0–1 | 出口可靠性，1 = 全是真出口 |
| TrueExitCount | int | 0–exitCount | 真出口数量 |
| FalseExitCount | int | 0–exitCount | 假出口数量 |

**输出范围**：真出口数量 [0, exitCount]，四舍五入取整。

**真出口分配**：从 `exitCount` 个出口中随机选择 `TrueExitCount` 个标记为真出口，其余为假出口。

**Worked Example**：
- exitCount = 3, exitReliability = 0.5
- TrueExitCount = Round(3 × 0.5) = Round(1.5) = 2
- FalseExitCount = 3 - 2 = 1
- 3 个出口中有 2 个是真的，1 个是假的
- 假出口随机分配到 3 个位置中的 1 个

## 边界情况

| # | 边界情况 | 触发条件 | 处理策略 |
|---|---------|---------|---------|
| 1 | **站点场景加载失败** | Unity Scene 加载超时或资源缺失 | 重试 1 次（间隔 2 秒），仍失败则回退到上一站点并发布 `StationLoadFailed` 事件，GameManager 处理回退逻辑 |
| 2 | **LayoutConfig 为 null** | StationData 缺少 layoutConfig 引用 | 使用空配置启动站点（无物品、无谜题、无 NPC），记录 `LogError`，不阻断加载 |
| 3 | **物品生成池为空** | `ItemSpawnPool.entries` 数组长度为 0 | 跳过该生成点，不放置物品，记录 `LogWarning` |
| 4 | **所有物品权重为 0** | 池中所有物品 `weight = 0` | 返回池中最后一个条目（兜底），记录 `LogWarning` |
| 5 | **物品 Prefab 缺失** | 物品标签对应的 Prefab 未在 PrefabRegistry 中注册 | 跳过该物品，放置一个占位符（红色方块 + 日志），记录 `LogError` |
| 6 | **出口数量为 0** | 异常状态下 `exitCount = 0` | 玩家无法通过正常出口离开，必须找到隐藏通道或触发特殊事件。这是合法配置——用于"被困"型站点 |
| 7 | **所有出口都是假出口** | `exitReliability = 0` | 所有出口看起来正常但走进去都是危险区域。玩家必须通过其他方式（隐藏通道、谜题解锁）离开 |
| 8 | **NPC Prefab 缺失** | NPC 类型标签对应的 Prefab 未注册 | 跳过该 NPC，记录 `LogError`，不阻断站点加载 |
| 9 | **谜题装置 Prefab 缺失** | 谜题类型标签对应的 Prefab 未注册 | 跳过该谜题，记录 `LogError`，不阻断站点加载 |
| 10 | **重复的生成点 ID** | 两个 `ItemSpawnPoint` 的 `spawnId` 相同 | 后注册的覆盖先注册的，记录 `LogWarning` |
| 11 | **物品生成在不可达位置** | 生成点位于模块边界外或墙壁内 | 物品生成后物理系统会将其推到可站立表面（Rigidbody + gravity），或由 NavMesh 验证可到达性 |
| 12 | **异常切换时玩家正在拾取物品** | 拾取动画播放中触发切换 | 拾取完成则成功，切换不中断拾取（物品已从场景移除）；拾取未完成则物品状态不变 |
| 13 | **快速连续加载/卸载站点** | 加载抖动（网络延迟导致重复调用） | 加载去抖：`LoadStation()` 内检查 `_isLoading` 标志位，拒绝重复调用 |
| 14 | **Phase 3 模块拼接失败** | 无法找到匹配的模块完成拼接 | 回退到预设的默认布局，记录 `LogError`，不阻断加载 |
| 15 | **多人同步——物品生成不一致** | 不同客户端随机种子不同 | 强制使用 `PhotonNetwork.ServerTimestamp` 作为种子，Host 在 RPC 中广播种子值 |

## 依赖关系

### 上游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 站点数据 #14 | `StationLayoutConfig` — 模块、生成点、谜题、NPC、连接配置 | `StationData.layoutConfig` |
| 站点数据 #14 | `StationData` — 站点元数据（ID、名称、难度） | `StationDataManager.GetStation(id)` |
| 异常切换 #2 | 异常状态查询和切换事件 | `AnomalyEvents.SwitchComplete`, `AnomalyEvents.FalseAnomaly` |
| 游戏状态管理 #22 | 游戏状态查询（仅在 Playing 状态下运行） | `GameManager.CurrentState` |

### 下游依赖（本系统被依赖）

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 异常检测 #1 | 查询场景物件状态用于差异对比 | `SceneObjectRegistry.GetVisibleExits()`, `GetAllItems()` |
| 规则怪谈 #3 | 查询规则告示牌位置和内容 | `SceneObjectRegistry.GetRuleSigns()` |
| 实体系统 #4 | 查询模块布局用于 AI 寻路、查询生成点用于实体巡逻 | `SceneObjectRegistry.GetModuleBounds()`, 站点 NavMesh |
| 资源系统 #7 | 查询物品实例用于拾取交互 | `SceneObjectRegistry.GetItem(spawnId)` |
| 谜题系统 #8 | 查询谜题实例用于交互和完成判定 | `SceneObjectRegistry.GetPuzzle(puzzleId)` |
| 可读物品 #15 | 查询规则碎片位置 | `SceneObjectRegistry.GetRuleFragments()` |
| 环境音效叙事 #16 | 查询场景物件位置用于 3D 音效定位 | `SceneObjectRegistry.GetItemPositions()` |
| 恐怖导演 #21 | 查询玩家位置和场景布局用于恐怖事件放置 | 站点模块边界、视线遮挡信息 |
| 单局流程 #23 | 查询出口状态用于判定玩家是否可以离开 | `SceneObjectRegistry.GetActiveExits()` |

### 接口契约

```csharp
public interface IStationGenerator
{
    // 加载站点（由 RunManager 调用）
    void LoadStation(StationData stationData);

    // 卸载当前站点
    void UnloadStation();

    // 查询当前站点 ID
    string CurrentStationId { get; }

    // 查询当前站点状态
    StationLoadState CurrentState { get; }

    // 获取场景物件注册表
    SceneObjectRegistry SceneRegistry { get; }
}

public enum StationLoadState
{
    Idle,           // 未加载
    Loading,        // 加载中
    Ready,          // 就绪（正常状态）
    Abnormal,       // 异常状态
    Unloading       // 卸载中
}
```

## 调节旋钮

| 旋钮 | 类型 | 范围 | 默认值 | 影响 |
|------|------|------|--------|------|
| `defaultSpawnProbability` | float | 0–1 | 0.6 | 当生成点未指定概率时的默认值。太低→资源稀缺，玩家挫败；太高→资源过剩，失去生存压力 |
| `difficultyMultiplier_Tutorial` | float | 0.5–1.0 | 1.0 | 教学关难度倍率。1.0 = 不修正，资源充足 |
| `difficultyMultiplier_Easy` | float | 0.5–1.0 | 0.9 | 简单难度倍率 |
| `difficultyMultiplier_Medium` | float | 0.3–1.0 | 0.7 | 中等难度倍率 |
| `difficultyMultiplier_Hard` | float | 0.2–0.8 | 0.5 | 困难难度倍率 |
| `difficultyMultiplier_Boss` | float | 0.1–0.5 | 0.3 | Boss 难度倍率 |
| `loadRetryCount` | int | 0–3 | 1 | 场景加载失败重试次数。0 = 不重试 |
| `loadRetryDelay` | float | 0.5–5.0 | 2.0 | 重试间隔（秒） |
| `exitFlickerDuration` | float | 1.0–5.0 | 3.0 | 假异常时出口闪烁持续时间（秒） |
| `exitFlickerInterval` | float | 0.1–0.5 | 0.2 | 出口闪烁间隔（秒） |
| `itemDespawnOnPickup` | bool | true/false | true | 物品被拾取后是否从场景中移除。false = 物品留在原地但标记为已拾取 |
| `navMeshBakeOnLoad` | bool | true/false | false | 加载后是否重新烘焙 NavMesh。MVP 使用预烘焙，Phase 3 程序化拼接时可能需要运行时烘焙 |

## 视觉/音频需求

### 视觉需求

| 元素 | 说明 | 实现建议 |
|------|------|---------|
| 站点加载过渡 | 从列车场景切换到站点场景的过渡效果 | 使用黑屏淡入淡出（1 秒），加载画面显示站名和描述 |
| 出口消失动画 | 异常切换时出口逐渐变透明/消失 | 使用 Shader 渐变透明度（0.5 秒），配合灯光闪烁 |
| 出口出现动画 | 假出口在异常状态下出现 | 从透明渐变到可见（0.3 秒），配合杂音 |
| 物品生成动画 | 物品出现在生成点时的微动画 | 物品从地面"浮出"（0.2 秒位移 + 缩放动画） |
| 假异常出口闪烁 | 假异常时出口快速闪烁 | Shader 控制透明度在 0.3–1.0 之间快速切换 |

### 音频需求

| 音效 | 触发时机 | FMOD 事件建议 |
|------|---------|--------------|
| 站点到达广播 | 列车到达时 | `station/arrival_broadcast` |
| 物品生成音效 | 物品出现在场景中时 | `item/spawn`（轻柔的"叮"声） |
| 出口消失音效 | 异常切换时出口消失 | `exit/disappear`（低沉的"嗡"声） |
| 出口锁定音效 | 出口被锁定时 | `exit/lock`（金属碰撞声） |
| 假异常闪烁音效 | 假异常时出口闪烁 | `exit/false_flicker`（电流杂音） |
| 站点卸载音效 | 离开站点时 | `station/departure`（列车关门声） |

## UI 需求

| UI 元素 | 数据来源 | 说明 |
|---------|---------|------|
| 站点加载画面 | `StationData.stationName` + `stationDescription` | 加载时显示站名和简介，黑屏背景 + 文字淡入 |
| 站名显示 | `StationData.stationName` | 到达站点后屏幕上方大字显示站名，3 秒后淡出 |
| 出口标记 | `ExitInstance` 状态 | 如果有小地图，出口位置用图标标记；异常切换后图标消失或变为问号 |
| 物品拾取提示 | `ItemInstance.ItemTag` | 靠近物品时显示交互提示（"按 E 拾取 [物品名]"） |
| 谜题交互提示 | `PuzzleInstance.PuzzleType` | 靠近谜题时显示交互提示（"按 E 交互"） |

**不做的 UI**：
- 不做"站点生成进度条"——加载用黑屏过渡
- 不做"物品生成概率提示"——玩家不应知道概率
- 不做"出口真假标记"——真假必须通过探索判断

## 验收标准

| # | 标准 | 验证方法 |
|---|------|---------|
| AC-1 | **GIVEN** 有效的 `StationLayoutConfig` **WHEN** 调用 `LoadStation()` **THEN** 所有配置的物品、谜题、NPC、出口在 3 秒内生成完毕，发布 `StationLoaded` 事件 | 自动化测试：加载站点，验证物件数量与配置一致 |
| AC-2 | **GIVEN** 物品生成点的 `spawnProbability=0.7` **WHEN** 生成 1000 次 **THEN** 约 700 次生成物品（允许 ±5% 偏差） | 统计测试：批量生成，验证频率 |
| AC-3 | **GIVEN** 异常切换触发 **WHEN** 出口异常类型激活 **THEN** 出口状态在 0.5 秒内更新，所有客户端同步 | 多人测试：Host 触发切换，验证 Client 出口状态一致 |
| AC-4 | **GIVEN** 异常状态下 `exitCount=3, exitReliability=0.5` **WHEN** 出口分配完成 **THEN** 恰好有 1-2 个真出口（Round(3×0.5)=2 或边界情况 1） | 自动化测试：验证真出口数量 |
| AC-5 | **GIVEN** 物品已被玩家拾取 **WHEN** 其他客户端查询该物品 **THEN** 物品状态为"已拾取"，不在场景中显示 | 多人测试：Host 拾取，验证 Client 物品消失 |
| AC-6 | **GIVEN** 站点加载失败 **WHEN** 重试 1 次后仍失败 **THEN** 回退到上一站点，发布 `StationLoadFailed` 事件 | 异常测试：模拟加载失败，验证回退逻辑 |
| AC-7 | **GIVEN** 假异常触发 **WHEN** 出口闪烁结束 **THEN** 出口状态恢复正常（与假异常前一致） | 手动测试：触发假异常，验证出口状态不变 |
| AC-8 | **GIVEN** 玩家离开站点 **WHEN** `UnloadStation()` 完成 **THEN** 所有动态物件被销毁，场景内存释放 | 内存测试：加载/卸载 10 次，验证无内存泄漏 |
| AC-9 | **GIVEN** 不同客户端加载同一站点 **WHEN** 物品生成完成 **THEN** 所有客户端的物品位置和类型一致 | 多人测试：Host 和 Client 对比物品列表 |
| AC-10 | **GIVEN** LayoutConfig 为 null **WHEN** 加载站点 **THEN** 站点正常加载（无动态物件），不报错 | 异常测试：传入 null 配置，验证不崩溃 |

## 开放问题

| # | 问题 | 影响 | 建议 |
|---|------|------|------|
| 1 | **MVP 是否需要支持多个站点的连续加载？** | 影响场景加载架构（单场景 vs 多场景） | 建议 MVP 使用 Unity 多场景叠加（列车场景 + 站点场景），站点切换时卸载旧场景加载新场景 |
| 2 | **物品生成是否应该与难度管理器联动？** | 影响 `difficultyMultiplier` 的实现方式 | 建议通过 `DifficultyManager` 提供倍率，站点生成系统读取。如果 DifficultyManager 未实现，使用默认值 1.0 |
| 3 | **Phase 3 模块拼接是否需要运行时 NavMesh 烘焙？** | 影响加载时间和 AI 寻路质量 | 建议 MVP 预烘焙 NavMesh。Phase 3 如果模块组合数可控（<50 种），预烘焙所有组合；否则使用运行时烘焙（Unity NavMeshBuilder） |
| 4 | **假出口应该有什么视觉区分？** | 影响玩家的判断难度 | 建议假出口在视觉上与真出口完全相同（不可区分），但走进去后有延迟反应（0.5 秒后才触发危险），给玩家一个"感觉不对"的时间窗口 |
| 5 | **出口消失后是否可以重新出现？** | 影响异常状态下的逃生设计 | 建议出口消失后不可重新出现（不可逆），但可以通过谜题解锁隐藏出口作为替代逃生路线 |
| 6 | **物品生成点是否应该支持"条件生成"（如需要钥匙卡才能到达的区域）？** | 影响探索深度和钥匙卡价值 | 建议支持。`ItemSpawnPoint.requiresKey` 字段已定义，站点生成系统检查玩家是否拥有对应钥匙卡，决定是否生成该区域的物品 |
| 7 | **NPC 在异常状态下应该有多大的行为变化？** | 影响 NPC 系统复杂度 | 建议 MVP 仅切换对话内容（`normalDialogueId` → `abnormalDialogueId`），Phase 3 增加 NPC 位置变化和动画差异 |
| 8 | **站点加载时是否应该显示加载提示（如"正在进入回声巷站"）？** | 影响玩家体验的流畅度 | 建议显示简洁的加载画面（站名 + 描述），不要显示进度条或技术信息。加载时间目标 < 3 秒 |

---

### 脚注

- 咨询了 technical-director：MVP 阶段使用 Unity 多场景（`SceneManager.LoadSceneAsync` + `LoadSceneMode.Additive`）管理站点场景，避免单场景过大导致内存问题。物品生成使用确定性随机（`System.Random` + 固定种子），保证多人同步一致性。
- 咨询了 level-designer：每个站点的手工布局应包含至少 4 个模块类型（站台、候车区、便利店、设备房），确保探索多样性。物品生成点应分布在不同模块中，避免资源集中。
- 咨询了 gameplay-programmer：假异常的出口闪烁效果建议使用 Shader Graph 实现透明度动画，而非代码控制 `Renderer.enabled`，以获得更平滑的视觉效果。
- 咨询了 audio-director：站点到达广播建议使用 FMOD 的事件触发机制，由站点生成系统在加载完成后调用。出口消失音效建议使用 3D 空间音频，让玩家能通过声音方向判断消失的出口位置。
