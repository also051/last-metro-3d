# 背包系统 (Inventory System) — 系统 #10

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 悬疑探索（资源决策）、社交紧张（物品争夺/共享）
> **层**: Layer 1 — Core（上游：玩家控制器 #9、交互系统 #11）

## 概述

**背包系统**管理玩家在末班地铁中携带的一切——电池、药丸、钥匙卡、规则碎片。它不是传统的"格子背包"，而是一条简短的物品栏：4 到 6 个槽位，每个槽位放一件物品，一目了然。在恐怖地铁站的黑暗中，你没有时间翻箱倒柜；你需要的是"我手里有什么"这个答案能在一秒内浮现。捡起一个电池，它出现在物品栏里；用掉它，它消失。把不需要的东西扔在地上——也许队友需要它，也许它会引来不该来的东西。

**玩家感知**：屏幕下方有一排小图标，代表你携带的物品。按数字键 1-6 高亮选中某个物品，按鼠标右键使用它。如果背包满了，你面对地上的电池只能摇头——"带不下了"。你必须做出选择：丢掉什么，留下什么。在末班地铁的世界里，背包空间本身就是一种稀缺资源。

**设计哲学**：
- **极简物品栏** — 有限槽位，不是无限背包，每个物品都是决策
- **快速访问** — 数字键直接选择，不打开菜单，不打断恐怖节奏
- **可见即所得** — 物品栏始终可见，不需要暂停查看
- **丢弃即共享** — 丢在地上的物品可以被队友拾取，支持合作也制造争夺

## 玩家体验

**情感锚点**：你的物品栏只剩最后一个空位，地上有一节电池和一颗药丸。电池能让手电筒多亮五分钟，药丸能在理智崩溃时救你一命。你只能拿一个。身后的走廊里传来金属拖拽声——你没有时间犹豫。你抓起电池，转身跑向队友。药丸留在地上，在黑暗中微微反光。你不知道之后会不会后悔这个选择。这就是背包系统制造的恐惧：**不是你没有东西，而是你必须放弃某些东西**。

**操作节奏**：
- **探索阶段**：物品栏保持安静，玩家专注环境观察
- **发现阶段**：看到物品，屏幕提示"E · 拾取 [物品名]"，评估是否需要
- **决策阶段**：背包已满？丢弃哪个？还是放弃这个物品？
- **拾取阶段**：按 E，物品进入物品栏，0.5 秒拾取动画
- **使用阶段**：按数字键选中，按鼠标右键使用——瞬间完成，不打断行动
- **丢弃阶段**：选中物品，按 G 丢弃，物品掉落在脚边

**冲突设计**：
- **空间 vs 需求**：6 个槽位永远不够，你必须优先携带什么
- **使用 vs 保留**：电池现在用还是留到更黑的区域？药丸现在吃还是等理智更低？
- **个人 vs 团队**：丢弃的物品队友可以捡——你是自私地丢掉不想要的，还是有策略地分配资源？
- **拾取 vs 安全**：看到好东西但背包满了，你要花时间丢弃再拾取吗？这段时间你很脆弱

**涌现玩法**：
- 玩家发展出"团队背包策略"——一人带电池，一人带药丸，一人带钥匙卡
- 玩家在安全区域整理背包——丢弃不需要的物品，为之后的探索腾出空间
- 玩家利用丢弃物品作为"路标"——在分岔路口丢一个物品标记去过的方向
- 玩家争夺稀有物品——两个玩家同时看到钥匙卡，谁先拿到？
- 玩家在危险区域快速拾取后立即逃跑——"捞一把就跑"策略
- 高级玩家会故意留空槽位，准备在关键时刻拾取任务物品

**情绪弧线**：
```
物品栏空旷 → 逐渐填满 → 开始出现取舍焦虑 → 关键物品出现但背包已满
    → 痛苦的丢弃决策 → 拾取的满足感 → 使用物品的即时反馈
                                              ↑
                                        "我该留着那个药丸的"
```

## 详细设计

### 1. 核心规则

#### 1.1 物品分类

所有可携带物品分为三大类，每类有不同的堆叠和使用规则。

| 类别 | 示例 | 堆叠规则 | 使用方式 | 可丢弃 | 设计理由 |
|------|------|---------|---------|--------|---------|
| **消耗品** (Consumable) | 电池、药丸 | 可堆叠（上限 3） | 选中后右键使用，即时效果 | 是 | 消耗品数量管理增加资源决策深度 |
| **关键道具** (KeyItem) | 钥匙卡、规则碎片 | 不可堆叠（1 格 = 1 件） | 特定场景自动触发或手动使用 | 视情况 | 关键道具不可堆叠防止玩家囤积 |
| **工具** (Tool) | 对讲机、手电筒 | 不可堆叠（1 格 = 1 件） | 选中后持续生效或右键激活 | 是 | 工具是持久装备，占据一个槽位是成本 |

**物品类型枚举**：

```csharp
public enum ItemType
{
    Consumable,     // 消耗品 — 使用后消失
    KeyItem,        // 关键道具 — 完成任务后可能消失
    Tool            // 工具 — 持续使用，可切换
}
```

**物品数据定义**：

```csharp
[CreateAssetMenu(fileName = "Item_New", menuName = "LastMetro/Item Data")]
public class ItemData : ScriptableObject
{
    public string itemId;               // 唯一标识符，如 "battery"
    public string itemName;             // 显示名称，如 "电池"
    [TextArea(1, 3)]
    public string itemDescription;      // 物品描述
    public ItemType itemType;           // 物品类别
    public Sprite itemIcon;             // 物品图标（HUD 显示）
    public GameObject itemPrefab;       // 地面物品 Prefab（丢弃时实例化）

    [Header("堆叠规则")]
    public bool isStackable;            // 是否可堆叠
    public int maxStackSize;            // 最大堆叠数量（不可堆叠时为 1）

    [Header("使用规则")]
    public bool isUsable;               // 是否可主动使用
    public float useDuration;           // 使用时长（秒），0 = 即时
    public string useEffectId;          // 使用效果 ID（供资源系统解析）

    [Header("丢弃规则")]
    public bool isDroppable;            // 是否可丢弃
    public float dropPickupDelay;       // 丢弃后多久可被拾取（秒），0 = 立即
}
```

#### 1.2 槽位管理

物品栏由固定数量的槽位组成，每个槽位独立管理。

**槽位数据结构**：

```csharp
[System.Serializable]
public class InventorySlot
{
    public ItemData currentItem;        // 当前物品数据（null = 空槽位）
    public int stackCount;              // 当前堆叠数量（不可堆叠时始终为 1 或 0）

    public bool IsEmpty => currentItem == null || stackCount <= 0;
    public bool IsFull => currentItem != null && currentItem.isStackable
                          && stackCount >= currentItem.maxStackSize;

    /// <summary>
    /// 该槽位是否可以接受指定物品
    /// </summary>
    public bool CanAccept(ItemData item)
    {
        if (IsEmpty) return true;                           // 空槽位接受任何物品
        if (currentItem.itemId != item.itemId) return false; // 不同物品不接受
        if (!item.isStackable) return false;                 // 不可堆叠的不接受
        return stackCount < item.maxStackSize;               // 未满的可堆叠接受
    }
}
```

**槽位数量**：

| 参数 | 默认值 | 范围 | 说明 |
|------|--------|------|------|
| 槽位总数 | 6 | 4–8 | 玩家可携带的物品种类上限 |

**设计理由**：6 个槽位在"足够用"和"需要取舍"之间取得平衡。4 个太紧张（一个钥匙卡就占掉 25%），8 个太宽松（几乎不需要决策）。6 个槽位意味着玩家可以同时携带：1 个手电筒 + 1 个对讲机 + 1 个钥匙卡 + 3 个消耗品——刚好够用，但一旦出现额外的关键道具，就必须做出取舍。

#### 1.3 拾取流程

物品拾取由交互系统（#11）的 PickUp 类型触发，背包系统负责接收物品。

**完整拾取流程**：

```
玩家面对地面物品（交互系统检测到 PickUp 类型）
        │
        ▼
显示交互提示 "E · 拾取 [物品名]"
        │
        ▼
玩家按 E 键
        │
        ▼
交互系统调用 IInteractable.CanInteract()
        │
        ├── 背包系统检查：有空槽位或可堆叠槽位？
        │       ├── 是 → CanInteract = true
        │       └── 否 → CanInteract = false，提示"背包已满"
        │
        ▼
交互系统调用 OnInteractStart()，播放拾取动画 (0.5s)
        │
        ▼
交互系统调用 OnInteractComplete()
        │
        ├── 背包系统执行 AddItem(itemData)
        │       ├── 遍历槽位，找可堆叠的同类物品 → stackCount++
        │       └── 无同类 → 找空槽位 → 填入新物品
        │
        ├── 交互系统销毁地面物品 GameObject
        │
        ├── 发布 InventoryEvents.ItemAdded 事件
        │
        ▼
拾取完成，物品栏 UI 更新
```

#### 1.4 使用流程

物品使用通过数字键选择 + 鼠标右键触发，不打开菜单。

**使用流程**：

```
玩家按数字键 1-6
        │
        ▼
对应槽位高亮为"选中状态"
        │
        ├── 槽位为空 → 无反应
        │
        ▼
玩家按鼠标右键
        │
        ├── 选中槽位为空 → 无反应
        ├── 物品不可使用 (isUsable = false) → 提示"该物品无法使用"
        ├── 使用条件不满足 → 提示具体原因（如"手电筒已满电"）
        │
        ▼
物品使用开始
        │
        ├── 即时使用 (useDuration = 0)：
        │       ├── 执行效果（资源系统处理）
        │       ├── 堆叠物品：stackCount--
        │       │       ├── stackCount = 0 → 清空槽位
        │       │       └── stackCount > 0 → 槽位保留
        │       └── 非堆叠物品：清空槽位
        │
        └── 持续使用 (useDuration > 0)：
                ├── 锁定移动（可选，取决于物品类型）
                ├── 播放使用动画
                ├── 使用完成后执行效果
                └── 清空或减少堆叠
        │
        ▼
发布 InventoryEvents.ItemUsed 事件
        │
        ▼
物品栏 UI 更新
```

**使用快捷键表**：

| 按键 | 动作 | 说明 |
|------|------|------|
| 数字键 1 | 选中槽位 1 | 高亮显示，再次按取消选中 |
| 数字键 2 | 选中槽位 2 | 同上 |
| 数字键 3 | 选中槽位 3 | 同上 |
| 数字键 4 | 选中槽位 4 | 同上 |
| 数字键 5 | 选中槽位 5 | 同上 |
| 数字键 6 | 选中槽位 6 | 同上 |
| 鼠标滚轮上 | 选中上一个非空槽位 | 循环切换 |
| 鼠标滚轮下 | 选中下一个非空槽位 | 循环切换 |
| 鼠标右键 | 使用选中物品 | 仅在选中可使用物品时有效 |
| G 键 | 丢弃选中物品 | 仅在选中可丢弃物品时有效 |
| 数字键（已选中） | 取消选中 | 再次按同一数字键取消高亮 |

#### 1.5 丢弃流程

丢弃物品会将其放回游戏世界，可被其他玩家拾取。

**丢弃流程**：

```
玩家选中一个物品（数字键或滚轮）
        │
        ▼
玩家按 G 键
        │
        ├── 选中槽位为空 → 无反应
        ├── 物品不可丢弃 (isDroppable = false) → 提示"该物品无法丢弃"
        │
        ▼
计算丢弃位置
        │
        ├── 位置 = 玩家前方 1.5 米，地面高度
        ├── 如果前方有障碍物 → 丢在玩家脚边 0.5 米
        │
        ▼
实例化物品 Prefab 到丢弃位置
        │
        ├── 应用 dropPickupDelay（如果有）
        │       └── 物品在延迟期间不可被拾取（半透明显示）
        │
        ▼
从物品栏移除物品（清空槽位）
        │
        ▼
发布 InventoryEvents.ItemDropped 事件
        │
        ▼
物品栏 UI 更新，物品出现在游戏世界中
```

#### 1.6 物品栏状态

物品栏始终对玩家可见，不需要打开菜单。

**物品栏状态**：

| 状态 | 触发条件 | UI 表现 |
|------|---------|---------|
| **空闲** | 无选中物品 | 所有槽位正常显示，无高亮 |
| **选中** | 按数字键或滚轮选中一个槽位 | 选中槽位边框高亮（白色发光） |
| **使用中** | 正在使用持续性物品 | 选中槽位显示使用进度环 |
| **满载** | 所有槽位已满 | 物品栏边框变为警告色（橙色），拾取提示变为"背包已满" |

### 2. 核心接口

#### 2.1 IInventorySystem 接口

```csharp
public interface IInventorySystem
{
    // === 查询 ===
    int SlotCount { get; }                              // 总槽位数
    int SelectedSlotIndex { get; }                      // 当前选中槽位索引（-1 = 无选中）
    InventorySlot GetSlot(int index);                   // 获取指定槽位
    InventorySlot[] GetAllSlots();                      // 获取所有槽位
    bool IsFull { get; }                                // 物品栏是否已满
    int GetItemCount(string itemId);                    // 获取指定物品的总数量

    // === 操作 ===
    bool AddItem(ItemData item, int count = 1);         // 添加物品，返回是否成功
    bool RemoveItem(string itemId, int count = 1);      // 移除指定数量物品，返回是否成功
    bool RemoveItemAt(int slotIndex, int count = 1);    // 移除指定槽位的物品
    bool DropItem(int slotIndex);                       // 丢弃指定槽位的物品
    bool UseItem(int slotIndex);                        // 使用指定槽位的物品
    void SelectSlot(int index);                         // 选中指定槽位
    void DeselectSlot();                                // 取消选中

    // === 查询物品 ===
    bool HasItem(string itemId);                        // 是否拥有指定物品
    bool HasItem(string itemId, int count);             // 是否拥有指定数量的物品
    bool CanAddItem(ItemData item);                     // 是否可以添加指定物品
    ItemData GetSelectedItem();                         // 获取当前选中的物品数据
}
```

#### 2.2 事件系统

```csharp
public static class InventoryEvents
{
    // 物品添加到物品栏
    public static event Action<ItemAddedData> ItemAdded;
    // 物品从物品栏移除
    public static event Action<ItemRemovedData> ItemRemoved;
    // 物品被使用
    public static event Action<ItemUsedData> ItemUsed;
    // 物品被丢弃
    public static event Action<ItemDroppedData> ItemDropped;
    // 物品栏槽位选中变化
    public static event Action<int> SlotSelectionChanged;
    // 物品栏已满（拾取失败时触发）
    public static event Action<ItemData> InventoryFull;
}

public struct ItemAddedData
{
    public ItemData item;
    public int count;
    public int slotIndex;
}

public struct ItemRemovedData
{
    public string itemId;
    public int count;
    public int slotIndex;
}

public struct ItemUsedData
{
    public ItemData item;
    public int slotIndex;
    public PlayerController user;
}

public struct ItemDroppedData
{
    public ItemData item;
    public int slotIndex;
    public Vector3 dropPosition;
}
```

### 3. 多人同步

背包系统在多人游戏中使用 **Host 权威 + 客户端本地操作** 模式。

**同步策略**：

| 操作 | 权威方 | 同步方式 | 说明 |
|------|--------|---------|------|
| 拾取物品 | Host | Host 销毁地面物品，广播 InventorySync | 防止重复拾取 |
| 使用物品 | 本地 | 客户端本地执行，广播 ItemUsed 事件 | 使用效果由资源系统处理 |
| 丢弃物品 | Host | 客户端请求 → Host 实例化物品 | Host 控制物品实例 |
| 查看队友物品栏 | — | 不支持 | 保持信息不对称，强化社交紧张 |

**设计说明**：玩家不能直接查看队友的物品栏，但可以通过以下方式了解队友有什么：
- 队友丢弃物品时可以看到物品内容
- 队友使用物品时播放视觉/音频效果（如使用药丸的吞咽声）
- 语音沟通——玩家可以口头告知自己的物品情况

## 公式

### 1. 物品堆叠容量检查

判断一个物品是否可以放入指定槽位。

```
canStack = slot.CanAccept(item)
```

**展开公式**：

```
canStack = slot.IsEmpty OR (slot.currentItem.id == item.id AND slot.stackCount < item.maxStackSize)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| slot.IsEmpty | bool | true/false | 槽位是否为空 |
| slot.currentItem.id | string | — | 槽位中当前物品的 ID |
| item.id | string | — | 待放入物品的 ID |
| slot.stackCount | int | 0–maxStackSize | 槽位当前堆叠数量 |
| item.maxStackSize | int | 1–3 | 物品最大堆叠数量 |
| canStack | bool | true/false | 是否可以放入该槽位 |

**输出范围**：布尔值。

**Worked Example**：
- 槽位 1：电池 × 2（maxStackSize = 3）
- 新电池：item.id = "battery", maxStackSize = 3
- 槽位 1 不为空，currentItem.id == item.id（都是 "battery"），stackCount(2) < maxStackSize(3)
- canStack = true → 电池放入槽位 1，变为 电池 × 3

- 槽位 2：钥匙卡 × 1（maxStackSize = 1）
- 新电池：item.id = "battery"
- currentItem.id("keycard") != item.id("battery")
- canStack = false → 跳过槽位 2

### 2. 物品栏剩余空间计算

计算物品栏还能容纳多少个指定物品。CanAccept 检查 itemId 匹配 + 堆叠未满。

```
remainingSpace = Σ max(0, slot_i.maxStackSize - slot_i.stackCount)  for all i where slot_i can accept item
                 + emptySlotCount × item.maxStackSize
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| remainingSpace | int | 0–∞ | 可容纳的该物品总数 |
| slot_i.maxStackSize | int | 1–3 | 第 i 个槽位的最大堆叠数 |
| slot_i.stackCount | int | 0–3 | 第 i 个槽位当前堆叠数 |
| emptySlotCount | int | 0–SlotCount | 空槽位数量 |

**输出范围**：0 到 SlotCount × maxStackSize。对于不可堆叠物品（maxStackSize=1），最大为 SlotCount。

**Worked Example**：
- 6 个槽位，当前状态：
  - 槽位 1：电池 × 3（满）
  - 槽位 2：电池 × 1（还有 2 个空间）
  - 槽位 3：药丸 × 2（不同类型，不计入电池空间）
  - 槽位 4：空
  - 槽位 5：空
  - 槽位 6：钥匙卡 × 1（不同类型，不计入电池空间）
- 可接受电池的槽位：槽位 2（同类未满，剩余 2 空间）、槽位 4（空，可放 3 个）、槽位 5（空，可放 3 个）
- 注意：槽位 3（药丸）和槽位 6（钥匙卡）不可接受电池（itemId 不匹配），不计入
- remainingSpace = (3-1) + 3 + 3 = 2 + 3 + 3 = 8 个电池（仅同类未满槽位 + 空槽位）

### 3. 丢弃位置计算

计算丢弃物品时的放置位置。

```
dropPos = playerPos + forward × D_drop
```

**如果有障碍物**：

```
dropPos = playerPos + forward × D_fallback
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| dropPos | Vector3 | 世界空间 | 物品丢弃位置 |
| playerPos | Vector3 | 世界空间 | 玩家当前位置 |
| forward | Vector3 | 单位向量 | 玩家前方方向（水平面） |
| D_drop | float | 1.5 | 默认丢弃距离（米） |
| D_fallback | float | 0.5 | 有障碍物时的回退距离（米） |

**地面校正**：丢弃位置的 Y 坐标通过向下射线检测校正到地面高度 + 物品高度偏移。

**输出范围**：丢弃位置在玩家前方 0.5–1.5 米的地面高度。

**Worked Example**：
- 玩家位置 (0, 0, 0)，朝向 (0, 0, 1)（正前方）
- 无障碍物：dropPos = (0, 0, 0) + (0, 0, 1) × 1.5 = (0, 0, 1.5)，Y 校正到地面高度
- 前方 1.0 米有墙：射线检测命中 → dropPos = (0, 0, 0) + (0, 0, 1) × 0.5 = (0, 0, 0.5)

### 4. 物品堆叠消耗

使用消耗品时减少堆叠数量。

```
newCount = slot.stackCount - consumeCount
```

**清空判定**：

```
if newCount <= 0:
    clearSlot(slot)
else:
    slot.stackCount = newCount
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| slot.stackCount | int | 1–maxStackSize | 使用前的堆叠数量 |
| consumeCount | int | 1 | 每次使用的消耗数量（通常为 1） |
| newCount | int | 0–maxStackSize | 使用后的堆叠数量 |

**输出范围**：newCount 为 0 时槽位被清空，大于 0 时槽位保留。

**Worked Example**：
- 槽位：电池 × 2
- 使用 1 个电池：newCount = 2 - 1 = 1 → 槽位变为 电池 × 1
- 再使用 1 个电池：newCount = 1 - 1 = 0 → 槽位清空

## 边界情况

| # | 边界情况 | 触发条件 | 处理策略 |
|---|---------|---------|---------|
| 1 | **拾取时物品栏已满** | 玩家按 E 拾取但所有槽位已满且无可堆叠同类物品 | `CanInteract` 返回 false，屏幕提示"背包已满"（红色文字，2 秒消失），不进入拾取动画 |
| 2 | **拾取时有可堆叠的同类但已满** | 槽位有同类物品但堆叠数已达 maxStackSize | 跳过该槽位，继续寻找空槽位。如果无空槽位，处理同边界情况 1 |
| 3 | **使用时物品已被移除** | 玩家选中物品后、按右键前，物品被外部系统移除（如被队友通过 RPC 交换） | 使用操作被取消，选中状态清除，无错误提示 |
| 4 | **丢弃位置被阻挡** | 玩家面向墙壁丢弃物品 | 使用回退距离（0.5m）丢在脚边。如果脚边也被阻挡（极端情况），丢在玩家当前位置 |
| 5 | **丢弃物品落入地面以下** | 丢弃位置的地面检测失败（斜面、缝隙） | 向下射线检测最大距离 5m，如果未命中地面，使用玩家脚下 Y 坐标。如果仍然失败，销毁物品并记录警告 |
| 6 | **快速连续拾取** | 玩家在 0.5 秒拾取动画期间对另一个物品按 E | 拾取动画期间 E 键由交互系统锁定（Interacting 状态），无法触发新的拾取 |
| 7 | **数字键选中空槽位** | 按数字键对应的槽位为空 | 选中仍然生效（高亮显示空槽位），但右键使用无反应。设计意图：允许玩家"预选"空槽位，方便在拾取时快速确认位置 |
| 8 | **所有槽位选中状态下的拾取** | 玩家选中一个槽位后拾取新物品 | 新物品优先放入可堆叠的同类槽位，如果没有则放入第一个空槽位。选中状态不变（除非选中的就是被填充的空槽位） |
| 9 | **多人同时拾取同一物品** | 两个玩家同时对地面物品按 E | Host 权威：Host 的拾取优先。客户端的拾取请求被 Host 拒绝，客户端看到"物品已被拾取"提示 |
| 10 | **丢弃的物品在物理模拟中移动** | 丢弃的物品被其他物理对象推动 | 丢弃的物品使用 Kinematic Rigidbody（不受物理力影响），仅通过脚本放置在指定位置。防止物品被推入墙壁或飞出地图 |
| 11 | **物品栏 UI 与交互提示冲突** | 物品栏 UI 和交互提示同时出现在屏幕下方 | 物品栏在屏幕最下方，交互提示在屏幕中央偏下。两者不重叠。如果未来需要重叠，交互提示优先级更高 |
| 12 | **使用物品时被攻击** | 玩家使用持续性物品（useDuration > 0）期间被实体攻击 | 由玩家状态系统调用 `ForceCancelUse()`，使用中断，物品不消耗（保留堆叠），进入受伤状态 |
| 13 | **关键道具自动拾取冲突** | 某些关键道具（如任务物品）需要自动拾取，但背包已满 | 弹出强制选择界面：选择丢弃一个物品为任务物品腾出空间，或拒绝拾取（可能无法继续任务） |

## 依赖关系

### 上游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 玩家控制器 #9 | 交互输入（E 键、数字键、鼠标右键、G 键）、移动锁定（使用物品时） | `PlayerController.IsInteracting`, `PlayerController.StartInteraction()`, `PlayerController.EndInteraction()` |
| 交互系统 #11 | 物品拾取事件、交互状态管理 | `InteractionEvents.PickUpComplete`, `IInteractable` 接口实现 |

### 下游依赖（本系统被依赖）

| 系统 | 依赖内容 | 事件/接口 |
|------|---------|----------|
| 资源系统 #7 | 物品使用后的消耗逻辑、效果执行 | `InventoryEvents.ItemUsed`, `IInventorySystem.GetItemCount()` |
| 玩家HUD #26 | 物品栏显示、选中状态、堆叠数量 | `IInventorySystem.GetAllSlots()`, `InventoryEvents.SlotSelectionChanged` |
| 手电筒系统 #34 | 电池消耗（从背包移除电池） | `IInventorySystem.RemoveItem("battery")`, `IInventorySystem.HasItem("battery")` |

### 接口契约

```csharp
// 背包系统向交互系统提供的接口（用于拾取检查）
public class InventoryPickUpChecker
{
    /// <summary>
    /// 检查背包是否可以接受指定物品。
    /// 交互系统在 CanInteract 时调用。
    /// </summary>
    public bool CanAcceptItem(ItemData item);

    /// <summary>
    /// 将物品添加到背包。
    /// 交互系统在 OnInteractComplete 时调用。
    /// </summary>
    public bool AddItem(ItemData item, int count = 1);
}

// 背包系统向资源系统提供的接口（用于消耗管理）
public class InventoryResourceBridge
{
    /// <summary>
    /// 查询指定物品的总数量。
    /// 资源系统用于检查是否有足够资源。
    /// </summary>
    public int GetItemCount(string itemId);

    /// <summary>
    /// 消耗指定数量的物品。
    /// 资源系统在执行效果时调用。
    /// </summary>
    public bool ConsumeItem(string itemId, int count = 1);
}
```

## 调节旋钮

| 旋钮 | 类型 | 默认值 | 范围 | 影响 |
|------|------|--------|------|------|
| `slotCount` | int | 6 | 4–8 | 物品栏槽位总数。太少→玩家频繁丢弃，挫败感强；太多→不需要决策，降低资源紧张感 |
| `maxStackSize` | int | 3 | 1–5 | 消耗品最大堆叠数。太高→消耗品不稀缺；太低→物品栏被消耗品占满 |
| `pickUpDuration` | float | 0.5s | 0.3–1.0 | 拾取动画时长。太短→无仪式感；太长→拾取烦躁（与交互系统共享） |
| `dropDistance` | float | 1.5m | 0.5–3.0 | 丢弃物品的默认距离。太近→丢在脚下碍事；太远→丢弃动画不合理 |
| `dropFallbackDistance` | float | 0.5m | 0.3–1.0 | 有障碍物时的回退丢弃距离 |
| `dropPickupDelay` | float | 0.0s | 0–2.0 | 丢弃后多久可被拾取。默认 0（立即可拾取）。增加延迟可防止误拾取 |
| `consumableDefaultMaxStack` | int | 3 | 2–5 | 消耗品默认最大堆叠数（如果物品数据未指定） |
| `selectionHighlightColor` | Color | 白色 | — | 选中槽位的高亮颜色 |
| `fullWarningColor` | Color | 橙色 | — | 物品栏满载警告颜色 |
| `emptySlotAlpha` | float | 0.3 | 0–0.5 | 空槽位图标的透明度 |
| `slotUISize` | float | 64px | 48–96 | 物品栏槽位的 UI 尺寸 |

## 视觉/音频

### 物品栏 HUD 视觉

| 元素 | 位置 | 内容 | 样式 |
|------|------|------|------|
| 槽位背景 | 屏幕底部居中 | 6 个并排的方框 | 半透明深色背景，圆角矩形 |
| 物品图标 | 槽位内 | 物品的 Sprite 图标 | 居中显示，适配槽位大小 |
| 堆叠数量 | 槽位右下角 | 数字（2, 3...） | 小字号，白色，仅堆叠数 > 1 时显示 |
| 槽位编号 | 槽位顶部 | 数字键编号 (1-6) | 极小字号，灰色，始终显示 |
| 选中高亮 | 选中槽位边框 | 白色发光边框 | 脉冲动画（亮度在 0.7-1.0 之间循环） |
| 满载警告 | 物品栏整体边框 | 橙色闪烁边框 | 所有槽位满时显示 |
| 空槽位 | 空槽位内 | 虚线方框 | 半透明，表示"这里可以放东西" |

### 拾取视觉

| 效果 | 描述 | 实现方式 |
|------|------|---------|
| 拾取动画 | 角色弯腰/伸手，物品飞向屏幕 | 第一人称手臂动画 + 物品缩放/位移动画（参考交互系统 PickUp 动画） |
| 物品入栏 | 物品图标从屏幕中央飞向物品栏对应槽位 | UI 动画（DOTween 或 Coroutine），0.3 秒 |
| 拾取提示 | 屏幕中央偏下显示物品名称 | 与交互系统共享提示 UI |

### 使用视觉

| 效果 | 描述 | 实现方式 |
|------|------|---------|
| 即时使用 | 物品图标闪烁一下，然后消失/减少 | UI 动画 + 粒子效果（可选） |
| 持续使用 | 选中槽位显示环形进度条 | UI 进度环，从 0% 填充到 100% |
| 使用失败 | 物品图标抖动 + 红色闪烁 | UI 动画，0.5 秒 |

### 丢弃视觉

| 效果 | 描述 | 实现方式 |
|------|------|---------|
| 丢弃动画 | 物品从物品栏"飞出"到游戏世界 | UI 图标缩小消失 + 物品 Prefab 在丢弃位置淡入 |
| 丢弃延迟指示 | 物品在延迟期间半透明显示 | 物品材质 alpha 设为 0.5，延迟结束后恢复为 1.0 |

### 音频反馈

| 事件 | 音效 | FMOD 事件 | 传播距离 | 说明 |
|------|------|----------|---------|------|
| 拾取物品 | 物体拿起声 | `SFX/Inventory/PickUp` | 3m | 根据物品类型变化音色（金属/纸质/塑料） |
| 使用物品 | 物品使用声 | `SFX/Inventory/Use` | 0（仅本地） | 根据物品类型变化（电池安装声、药丸吞咽声） |
| 丢弃物品 | 物体落地声 | `SFX/Inventory/Drop` | 5m | 根据物品重量变化音调 |
| 槽位选中 | 轻微点击声 | `SFX/Inventory/Select` | 0（仅本地） | 极轻 UI 反馈音 |
| 背包已满 | 拒绝提示声 | `SFX/Inventory/Full` | 0（仅本地） | 短促低沉提示音 |
| 物品入栏 | 收纳声 | `SFX/Inventory/Store` | 0（仅本地） | 轻微，物品放入背包的质感声 |

**设计说明**：
- 拾取和丢弃音效有传播距离（3-5m），可能吸引追猎者——背包操作不是无声的
- 使用和选中音效仅本地播放，不影响恐怖氛围
- 所有音效使用 FMOD 参数化事件，支持根据物品材质/重量变化音色

## UI 需求

| UI 元素 | 位置 | 内容 | 可见性 |
|---------|------|------|--------|
| 物品栏容器 | 屏幕底部居中 | 6 个并排槽位 | 始终可见 |
| 槽位图标 | 槽位内 | 物品 Sprite | 有物品时显示 |
| 堆叠数量 | 槽位右下角 | 数字 | 堆叠数 > 1 时显示 |
| 槽位编号 | 槽位顶部 | 1-6 | 始终显示 |
| 选中高亮 | 选中槽位边框 | 白色发光 | 有选中时显示 |
| 使用进度环 | 选中槽位外围 | 环形进度条 | 使用持续性物品时显示 |
| 满载警告 | 物品栏边框 | 橙色闪烁 | 所有槽位满时显示 |
| 拾取提示 | 屏幕中央偏下 | "背包已满" | 拾取失败时显示 2 秒 |
| 物品名称 | 物品栏上方 | 选中物品的名称 | 有选中时显示，2 秒后淡出 |

**UI 设计原则**：
- 物品栏始终可见但不喧宾夺主——半透明背景，不遮挡关键视野
- 选中状态清晰——白色发光边框，脉冲动画
- 堆叠数量一目了然——右下角数字，不需要悬停查看
- 满载警告明确——橙色边框 + 拾取提示文字，双重反馈
- 支持手柄操作——D-Pad 映射到数字键 1-4，LB/RB 映射到滚轮切换

## 验收标准

| # | 标准 | 验证方法 |
|---|------|---------|
| AC-1 | 玩家面对地面物品按 E，物品进入物品栏第一个空槽位，地面物品消失 | 手动测试：拾取电池，验证物品栏出现电池图标、地面物体销毁、拾取音效播放 |
| AC-2 | 物品栏已满时按 E 拾取，屏幕显示"背包已满"，物品不被拾取 | 手动测试：填满 6 个槽位后尝试拾取，验证提示出现、物品仍在地面 |
| AC-3 | 消耗品可堆叠：拾取 3 个电池，它们占据同一个槽位，显示数量 "3" | 手动测试：连续拾取 3 个电池，验证同一槽位堆叠、数量正确 |
| AC-4 | 堆叠满后拾取同类物品，物品进入下一个空槽位 | 手动测试：槽位 1 电池 × 3（满），拾取第 4 个电池，验证进入槽位 2 |
| AC-5 | 按数字键选中槽位，按鼠标右键使用消耗品，堆叠数减少 1 | 手动测试：选中电池槽位，右键使用，验证堆叠数减 1、电池效果触发 |
| AC-6 | 使用最后一个堆叠物品，槽位清空为空 | 手动测试：电池 × 1，右键使用，验证槽位变为空 |
| AC-7 | 选中物品按 G，物品丢在玩家前方地面，物品栏槽位清空 | 手动测试：丢弃电池，验证物品出现在前方 1.5m、槽位清空、落地音效播放 |
| AC-8 | 鼠标滚轮切换选中槽位，循环遍历所有非空槽位 | 手动测试：有 3 个物品，滚轮切换，验证按顺序在 3 个物品间循环 |
| AC-9 | 多人游戏中，Host 拾取物品后客户端同步看到 Host 的物品栏变化 | 多人测试：Host 拾取电池，客户端通过队友状态面板验证同步 |
| AC-10 | 拾取动画期间（0.5s）无法触发新的拾取 | 手动测试：拾取中对另一物品按 E，验证无反应 |

## 开放问题

| # | 问题 | 选项 | 当前倾向 |
|---|------|------|---------|
| Q1 | 是否支持物品栏内物品的位置交换（拖拽排序）？ | A) 不支持，物品按拾取顺序排列；B) 支持拖拽排序 | A — 恐怖游戏中不需要精细的背包管理。物品按拾取顺序排列足够。数字键绑定固定的物理位置更直觉 |
| Q2 | 是否支持"快速丢弃"——不选中直接丢弃最近拾取的物品？ | A) 不支持，必须先选中再丢弃；B) 支持长按 G 丢弃最后拾取的物品 | A — 先选中再丢弃的操作流程更安全，防止误丢弃。恐怖游戏中误丢弃关键道具的挫败感太强 |
| Q3 | 物品栏是否应该显示物品的详细信息（悬停提示）？ | A) 仅显示图标和堆叠数；B) 悬停显示物品名称和简短描述 | B — 物品名称帮助区分同类物品的不同变体（如不同颜色的钥匙卡）。描述保持简短（一行） |
| Q4 | 是否需要"物品栏整理"功能（自动排序/合并堆叠）？ | A) 不需要，手动管理；B) 需要，按 T 键自动整理 | B — 自动整理减少琐碎操作，让玩家专注于恐怖体验。整理时播放轻微的物品碰撞声（2m 传播距离） |
| Q5 | 丢弃物品是否应该有物理效果（弹跳、滚动）？ | A) 无物理效果，物品直接放置在地面；B) 轻微物理效果（小弹跳） | A — Kinematic 放置最简单，防止物品弹入墙壁或飞出地图。MVP 不做物理，Phase 3 可考虑 |
| Q6 | 是否需要"交换物品"功能——与地面物品直接交换？ | A) 不支持，必须先丢弃再拾取；B) 支持，背包满时按 E 直接与地面物品交换 | B — 交换功能减少操作步骤，降低背包满时的挫败感。但需要 UI 确认（选择丢弃哪个物品） |
| Q7 | 关键道具（钥匙卡、规则碎片）是否应该有独立的"任务物品栏"？ | A) 所有物品共用同一个物品栏；B) 关键道具有独立的 2 个槽位，不占普通槽位 | A — 共用物品栏增加取舍决策。独立槽位会降低关键道具的"成本感"。但规则碎片数量可能超过 6 个——需要在规则碎片设计中限制数量 |
| Q8 | 多人游戏中是否支持物品交易（直接给队友物品）？ | A) 不支持，只能丢在地上让队友捡；B) 支持面对面按交互键直接给予 | A — 丢弃再拾取的过程有风险（物品暴露在地上），这是有意的设计张力。Phase 3 可考虑直接给予 |

---

### 脚注

- 咨询了 game-designer：背包系统的"有限槽位"设计与恐怖体验一致——Lethal Company 的 4 格背包和 Phasmophobia 的 3 格背包都证明了"少即是多"。末班地铁的 6 个槽位稍微宽松，因为物品种类更多（钥匙卡、规则碎片等任务物品需要空间）。
- 咨询了 technical-director：`InventorySlot` 使用值类型（struct）而非引用类型，减少 GC 压力。物品数据使用 ScriptableObject 引用，避免运行时数据复制。多人同步仅在物品变化时发送 RPC，不做每帧同步。
- 咨询了 ui-designer：物品栏 UI 使用 UGUI 的 GridLayoutGroup 实现 6 个并排槽位，选中动画使用 DOTween。物品图标建议使用 64×64 像素的 Sprite，确保在小尺寸下清晰可辨。
