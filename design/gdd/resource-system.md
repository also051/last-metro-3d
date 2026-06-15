# 资源系统 (Resource System) — 系统 #7

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 悬疑探索（资源决策）、社交紧张（资源分配）、都市怪谈（稀缺恐惧）
> **层**: Layer 2 — Feature（上游：背包系统 #10、交互系统 #11、站点生成 #13）

## 概述

**资源系统**管理末班地铁中消耗品的使用逻辑——电池给手电筒充电、药丸恢复理智、钥匙卡开门、对讲机呼叫增援、地图碎片揭示隐藏区域、规则碎片补全生存指南。背包系统管"携带"，资源系统管"消耗"。玩家拾取一个电池，它进入背包；玩家使用这个电池，资源系统决定手电筒充了多少电。每种物品有独特的使用效果、使用条件和使用反馈——资源系统是这些效果的调度中心。

**玩家感知**：你不知道"资源系统"的存在。但你知道电池用完了手电筒会灭，药丸吃了理智会涨，钥匙卡刷了门会开。你在黑暗中摸到背包里只剩一颗药丸和一节电池——药丸现在吃还是等理智更低？电池现在用还是留到更黑的区域？这种"什么时候用"的焦虑，就是资源系统制造的恐惧。**不是你没有东西，而是你不知道该不该现在用掉它。**

**设计哲学**：
- **效果多样** — 每种物品有独特的使用逻辑，不是简单的"加数值"
- **条件使用** — 不是所有物品随时可用，使用条件本身是决策的一部分
- **资源稀缺** — 物品数量有限，每局随机生成，用完就没了
- **即时反馈** — 使用效果必须在 0.5 秒内有可感知的反馈

## 玩家体验

**情感锚点**：你和队友在异常站点探索了三分钟。手电筒电量只剩 30%，理智值降到 45，背包里有一节电池和一颗药丸。转角处有一扇锁着的门——你需要钥匙卡，但你没有。队友说"我有钥匙卡，但我在另一头"。你先用药丸还是先用电池？药丸能让你理智回到 75，但电池能让手电筒再亮五分钟——黑暗中没有手电筒，你什么都看不见。你选择先用药丸，因为理智低于 50 时你开始听到幻觉的低语。吞下药丸的瞬间，理智条从模糊变清晰了一点。但手电筒还在衰减。你开始跑向队友。

**情绪弧线**：
```
物品充足(初期) → 开始消耗(中期) → 稀缺焦虑(后期) → 关键抉择(高潮)
    放心探索         谨慎使用         每个物品都是决策      "用还是不用"
```

**涌现玩法**：
- 玩家发展出"团队资源分配策略"——一人管电池，一人管药丸，一人管钥匙卡
- 玩家故意留着钥匙卡不用，等到确定安全后再开门——避免开门后遇到实体
- 玩家在低理智时纠结是否用药丸——吃了理智恢复，但也许之后更需要
- 玩家利用对讲机呼叫队友支援，但对讲机电量有限——什么时候用？
- 地图碎片揭示隐藏房间后，玩家必须决定是否冒险探索
- 规则碎片的收集进度影响玩家对站点规则的理解深度

## 详细设计

### 1. 物品类型总览

资源系统管理以下 6 种消耗品/道具的使用逻辑：

| 物品 | itemId | 类型 | 堆叠 | 使用方式 | 使用时长 | 设计角色 |
|------|--------|------|------|---------|---------|---------|
| 电池 | `battery` | Consumable | 3 | 手动使用 | 1.5s | 手电筒续航，黑暗中的生命线 |
| 镇定剂 | `sedative` | Consumable | 3 | 手动使用 | 2.0s | 理智恢复，防止崩溃 |
| 钥匙卡 | `keycard` | KeyItem | 1 | 接触触发 | 0.5s | 区域解锁，探索推进 |
| 对讲机 | `walkie_talkie` | Tool | 1 | 手动激活 | 即时 | 远程通讯，团队协作 |
| 地图碎片 | `map_fragment` | KeyItem | 1 | 拾取即生效 | 即时 | 揭示隐藏区域/路径 |
| 规则碎片 | `rule_fragment` | KeyItem | 1 | 拾取即生效 | 即时 | 补全站点规则信息 |

**设计说明**：
- **手动使用**（电池、镇定剂、对讲机）：玩家选中后按右键使用，有使用时长
- **接触触发**（钥匙卡）：玩家携带钥匙卡靠近上锁门时自动触发交互提示
- **拾取即生效**（地图碎片、规则碎片）：拾取瞬间自动执行效果，物品留在背包中作为"已收集"标记

### 2. 物品使用效果

#### 2.1 电池 (battery)

电池为手电筒充电。使用时播放"安装电池"动画（1.5 秒），期间玩家无法移动。

| 参数 | 值 | 说明 |
|------|-----|------|
| 充电量 | 40% | 每节电池恢复手电筒 40% 电量 |
| 使用时长 | 1.5s | 安装动画，期间锁定移动 |
| 使用条件 | 手电筒电量 < 100% | 满电时无法使用 |
| 消耗数量 | 1 | 使用 1 节消耗 1 个堆叠 |

**使用流程**：
```
玩家选中电池 → 右键使用
    ├── 手电筒电量 = 100% → 提示"手电筒已满电"，不使用
    │
    ▼
播放安装动画 (1.5s)，锁定移动
    ├── 被攻击/打断 → 使用中断，电池不消耗
    │
    ▼
手电筒电量 = min(100%, 当前电量 + 40%)
    ├── 消耗 1 个电池堆叠
    ├── 播放充电音效 + 电量条视觉反馈
    └── 发布 ResourceEvents.BatteryUsed 事件
```

#### 2.2 镇定剂 (sedative)

镇定剂恢复理智值。使用时播放"吞咽"动画（2 秒），期间玩家移动速度降低 50%。

| 参数 | 值 | 说明 |
|------|-----|------|
| 恢复量 | +30 理智 | 与理智系统 #6 的 sedativeRecovery 对齐 |
| 使用时长 | 2.0s | 吞咽动画，期间减速 |
| 使用条件 | 理智 < 100 且非崩溃状态 | 崩溃状态无法使用任何物品 |
| 消耗数量 | 1 | 使用 1 颗消耗 1 个堆叠 |

**使用流程**：
```
玩家选中镇定剂 → 右键使用
    ├── 理智 = 100 → 提示"不需要使用"，不使用
    ├── 玩家处于崩溃状态 → 无法使用（崩溃状态禁用物品操作）
    │
    ▼
播放吞咽动画 (2.0s)，移动速度 × 0.5
    ├── 被攻击/打断 → 使用中断，镇定剂不消耗
    │
    ▼
理智值 = min(100, 当前理智 + 30)
    ├── 消耗 1 个镇定剂堆叠
    ├── 播放吞咽音效 + 理智条恢复动画
    └── 发布 ResourceEvents.SedativeUsed 事件
```

**与理智系统的接口**：
- 资源系统调用 `ISanitySystem.ApplySanityChange(+30, SanityChangeReason.Sedative)`
- 理智系统内部处理上限 clamp 和区间切换

#### 2.3 钥匙卡 (keycard)

钥匙卡用于解锁上锁的门/区域。不是"使用"而是"接触触发"——玩家携带钥匙卡靠近上锁门时，交互系统显示刷卡提示。

| 参数 | 值 | 说明 |
|------|-----|------|
| 解锁目标 | 对应的锁 | 每张钥匙卡有 targetLockId，匹配特定锁 |
| 使用方式 | 接触触发 | 靠近上锁门时按 E 刷卡 |
| 使用时长 | 0.5s | 刷卡动画 |
| 消耗行为 | 一次性消耗 | 刷卡后钥匙卡消失 |

**使用流程**：
```
玩家携带钥匙卡 → 靠近上锁门（交互系统检测到 Lock 类型）
    │
    ▼
交互系统查询 ResourceSystem.HasKeyForLock(lockId)
    ├── 玩家背包中有匹配的钥匙卡 → 显示"E · 刷卡开门"
    └── 无匹配钥匙卡 → 显示"需要钥匙卡"（红色提示）
    │
    ▼
玩家按 E → 播放刷卡动画 (0.5s)
    ├── 消耗对应的钥匙卡
    ├── 门解锁动画
    └── 发布 ResourceEvents.KeycardUsed(lockId) 事件
```

**钥匙卡变体**：

| 钥匙卡 | targetLockId | 说明 |
|--------|-------------|------|
| 员工通道卡 | `staff_passage` | 打开员工通道门 |
| 设备房卡 | `equipment_room` | 打开设备房门 |
| 万能卡 | `*` | 打开所有锁（极稀有） |

#### 2.4 对讲机 (walkie_talkie)

对讲机是工具类物品，提供远程语音通讯功能。选中后按右键激活，进入"呼叫模式"——对队友发送一条预设消息或语音（通过 Photon Voice）。

| 参数 | 值 | 说明 |
|------|-----|------|
| 通讯距离 | 无限 | 对讲机不受语音接近聊天的距离限制 |
| 电量 | 3 次使用 | 每次激活消耗 1 次电量 |
| 使用方式 | 选中 → 右键激活 | 激活后进入 5 秒通讯窗口 |
| 通讯窗口 | 5s | 激活后 5 秒内语音不受距离衰减 |

**使用流程**：
```
玩家选中对讲机 → 右键激活
    ├── 电量 = 0 → 提示"对讲机没电了"，无法使用
    │
    ▼
进入通讯模式 (5 秒)
    ├── 玩家语音通过 Photon Voice 发送给所有队友
    ├── 语音不受距离衰减（覆盖接近聊天的距离限制）
    ├── 播放对讲机静电噪音音效
    ├── 5 秒后自动退出通讯模式
    └── 消耗 1 次电量
    │
    ▼
电量耗尽后 → 对讲机变为"没电的对讲机"（不可使用，可丢弃）
```

**与语音接近聊天系统的接口**：
- 激活时调用 `IVoiceChat.SetOverrideMode(VoiceOverrideMode.WalkieTalkie, 5f)`
- 语音系统在覆盖模式下跳过距离衰减计算

#### 2.5 地图碎片 (map_fragment)

地图碎片拾取时自动生效，揭示站点地图的一个区域。碎片留在背包中作为"已收集"标记，不消耗。

| 参数 | 值 | 说明 |
|------|-----|------|
| 揭示范围 | 1 个模块区域 | 揭示站点地图上一个未显示的模块 |
| 生效时机 | 拾取瞬间 | 拾取时自动触发，无需手动使用 |
| 消耗行为 | 不消耗 | 碎片留在背包中，不可堆叠 |

**使用流程**：
```
玩家拾取地图碎片
    ├── 碎片进入背包（占用 1 个槽位，不可堆叠）
    ├── 立即揭示对应模块区域的地图
    ├── 播放"地图展开"视觉效果
    ├── 播放纸张音效
    └── 发布 ResourceEvents.MapFragmentCollected(fragmentId) 事件
```

**与站点生成系统的接口**：
- 调用 `IStationMap.RevealArea(moduleId)` 揭示地图区域
- 地图碎片的 moduleId 在 StationLayoutConfig 中配置

#### 2.6 规则碎片 (rule_fragment)

规则碎片拾取时自动生效，向玩家展示站点规则的一个片段。碎片留在背包中作为"已收集"标记，不消耗。

| 参数 | 值 | 说明 |
|------|-----|------|
| 揭示内容 | 1 条规则片段 | 显示规则文本的一部分 |
| 生效时机 | 拾取瞬间 | 拾取时自动触发，无需手动使用 |
| 消耗行为 | 不消耗 | 碎片留在背包中，不可堆叠 |
| 收集进度 | 拼凑完整规则 | 收集全部碎片后显示完整规则 |

**使用流程**：
```
玩家拾取规则碎片
    ├── 碎片进入背包（占用 1 个槽位，不可堆叠）
    ├── 立即显示规则碎片文本（屏幕中央，3 秒后淡出）
    ├── 更新规则收集进度（HUD 显示 X/Y 碎片）
    ├── 播放"发现线索"音效
    └── 发布 ResourceEvents.RuleFragmentCollected(fragmentId, currentIndex, totalCount) 事件
```

**与规则怪谈系统的接口**：
- 调用 `IRuleSystem.AddFragment(fragmentId)` 注册碎片
- 规则系统判断是否已收集全部碎片，若是则解锁完整规则

### 3. 物品生成配置

资源系统的物品通过站点生成系统（#13）的 `ItemSpawnPoint` 生成。以下是每个站点推荐的物品池配置。

#### 3.1 物品池权重

| 物品 | 基础权重 | 稀有度 | 设计理由 |
|------|---------|--------|---------|
| 电池 | 5 | 常见 | 手电筒是核心生存工具，电池必须充足但不能过剩 |
| 镇定剂 | 3 | 中等 | 理智恢复是关键但不应过于频繁，保持紧张感 |
| 钥匙卡 | 1 | 稀有 | 钥匙卡解锁新区域，稀有性保证探索的价值感 |
| 对讲机 | 1 | 稀有 | 工具类物品，每局 1-2 个足够 |
| 地图碎片 | 2 | 中等 | 信息类物品，帮助探索但不直接影响生存 |
| 规则碎片 | 2 | 中等 | 信息类物品，帮助理解规则但不直接影响生存 |

#### 3.2 每站推荐物品数量

| 难度 | 物品生成点数 | 电池 | 镇定剂 | 钥匙卡 | 对讲机 | 地图碎片 | 规则碎片 |
|------|------------|------|--------|--------|--------|---------|---------|
| Tutorial | 8-10 | 3-4 | 2-3 | 1 | 1 | 1-2 | 1-2 |
| Easy | 6-8 | 2-3 | 1-2 | 1 | 1 | 1 | 1-2 |
| Medium | 5-7 | 2 | 1-2 | 1 | 0-1 | 1 | 1 |
| Hard | 4-6 | 1-2 | 1 | 0-1 | 0-1 | 0-1 | 0-1 |
| Boss | 3-5 | 1 | 0-1 | 1 | 0 | 0-1 | 0-1 |

**设计说明**：难度越高，物品越少。这是恐怖感的核心来源之一——资源稀缺迫使玩家做出更艰难的决策。

### 4. 核心接口

#### 4.1 IResourceSystem 接口

```csharp
public interface IResourceSystem
{
    // === 物品使用 ===
    /// <summary>
    /// 尝试使用指定物品。返回是否成功使用。
    /// 内部检查使用条件、执行效果、消耗物品。
    /// </summary>
    bool TryUseItem(int slotIndex);

    /// <summary>
    /// 检查指定物品是否可以使用（条件检查，不执行）。
    /// </summary>
    bool CanUseItem(int slotIndex);

    /// <summary>
    /// 获取物品无法使用的原因（用于 UI 提示）。
    /// </summary>
    string GetUseFailureReason(int slotIndex);

    // === 钥匙卡查询 ===
    /// <summary>
    /// 检查玩家背包中是否有匹配指定锁的钥匙卡。
    /// </summary>
    bool HasKeyForLock(string lockId);

    /// <summary>
    /// 消耗匹配指定锁的钥匙卡。
    /// </summary>
    bool ConsumeKeyForLock(string lockId);

    // === 碎片查询 ===
    /// <summary>
    /// 获取已收集的规则碎片数量。
    /// </summary>
    int GetCollectedRuleFragmentCount(string ruleSetId);

    /// <summary>
    /// 获取规则碎片总数。
    /// </summary>
    int GetTotalRuleFragmentCount(string ruleSetId);

    /// <summary>
    /// 获取已收集的地图碎片数量。
    /// </summary>
    int GetCollectedMapFragmentCount(string stationId);

    // === 资源稀缺度（恐怖导演 #21 依赖） ===
    /// <summary>
    /// 获取当前资源稀缺度（0.0 = 充足，1.0 = 极度稀缺）。
    /// 基于剩余物品总量与预期总量的比值计算。
    /// </summary>
    float GetResourceScarcity();
}
```

#### 4.2 物品效果策略接口

```csharp
/// <summary>
/// 物品使用效果的策略接口。每种物品类型实现此接口。
/// 通过 useEffectId 查表分发到具体实现。
/// </summary>
public interface IItemEffect
{
    /// <summary>
    /// 检查物品是否可以使用。
    /// </summary>
    bool CanApply(PlayerController user, ItemData item);

    /// <summary>
    /// 获取无法使用的原因。
    /// </summary>
    string GetFailureReason(PlayerController user, ItemData item);

    /// <summary>
    /// 执行物品使用效果。
    /// </summary>
    void Apply(PlayerController user, ItemData item);
}
```

**效果注册表**：

```csharp
/// <summary>
/// 物品效果注册表。将 useEffectId 映射到具体效果实现。
/// </summary>
public class ItemEffectRegistry
{
    private Dictionary<string, IItemEffect> _effects = new();

    public void Register(string useEffectId, IItemEffect effect)
    {
        _effects[useEffectId] = effect;
    }

    public IItemEffect GetEffect(string useEffectId)
    {
        return _effects.TryGetValue(useEffectId, out var effect) ? effect : null;
    }
}
```

**具体效果实现示例**：

```csharp
public class BatteryEffect : IItemEffect
{
    private const float ChargeAmount = 40f; // 每节电池充电量 %

    public bool CanApply(PlayerController user, ItemData item)
    {
        var flashlight = user.GetComponent<FlashlightSystem>();
        return flashlight != null && flashlight.CurrentBattery < 100f;
    }

    public string GetFailureReason(PlayerController user, ItemData item)
    {
        var flashlight = user.GetComponent<FlashlightSystem>();
        if (flashlight == null) return "没有手电筒";
        if (flashlight.CurrentBattery >= 100f) return "手电筒已满电";
        return null;
    }

    public void Apply(PlayerController user, ItemData item)
    {
        var flashlight = user.GetComponent<FlashlightSystem>();
        flashlight.AddBattery(ChargeAmount);
    }
}
```

#### 4.3 事件系统

```csharp
public static class ResourceEvents
{
    // 物品使用成功
    public static event Action<ItemUsedSuccessData> ItemUsedSuccess;
    // 物品使用失败（条件不满足）
    public static event Action<ItemUsedFailData> ItemUsedFail;
    // 钥匙卡使用
    public static event Action<KeycardUsedData> KeycardUsed;
    // 地图碎片收集
    public static event Action<FragmentCollectedData> MapFragmentCollected;
    // 规则碎片收集
    public static event Action<FragmentCollectedData> RuleFragmentCollected;
    // 对讲机激活
    public static event Action WalkieTalkieActivated;
    // 对讲机电量耗尽
    public static event Action WalkieTalkieDepleted;
    // 电池使用成功（手电筒系统 #34 依赖此事件）
    public static event Action<ItemUsedSuccessData> BatteryUsed;
}

public struct ItemUsedSuccessData
{
    public ItemData item;
    public int slotIndex;
    public PlayerController user;
    public string useEffectId;
}

public struct ItemUsedFailData
{
    public ItemData item;
    public int slotIndex;
    public string reason;
}

public struct KeycardUsedData
{
    public string lockId;
    public string keycardId;
    public PlayerController user;
}

public struct FragmentCollectedData
{
    public string fragmentId;
    public int currentIndex;
    public int totalCount;
}
```

### 5. 使用流程（完整）

资源系统的使用流程与背包系统的"使用流程"（inventory-system.md 1.4 节）紧密衔接。

```
背包系统触发 InventoryEvents.ItemUsed 事件
        │
        ▼
资源系统监听事件，获取 ItemData.useEffectId
        │
        ├── useEffectId 为空 → 无效果，仅消耗物品
        │
        ▼
从 ItemEffectRegistry 查找对应 IItemEffect
        │
        ├── 未找到 → 记录警告，仅消耗物品
        │
        ▼
调用 IItemEffect.CanApply(user, item)
        │
        ├── false → 发布 ItemUsedFail 事件，显示失败原因
        │           物品不消耗（保留堆叠）
        │
        ▼
调用 IItemEffect.Apply(user, item)
        │
        ├── 执行效果（充电/恢复理智/解锁...）
        ├── 发布 ItemUsedSuccess 事件
        ├── 播放使用反馈（视觉 + 音频）
        │
        ▼
使用完成
```

**关键设计决策**：使用条件检查失败时，物品不消耗。这避免了"误操作浪费物品"的挫败感。背包系统负责从堆叠中移除物品，资源系统只负责判定"能不能用"和"用了什么效果"。

## 公式

### 1. 电池充电计算

```
NewBattery = min(BatteryMax, CurrentBattery + ChargeAmount)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| NewBattery | float | 0–100 | 充电后的手电筒电量 (%) |
| BatteryMax | float | 100 | 手电筒最大电量 |
| CurrentBattery | float | 0–100 | 当前手电筒电量 (%) |
| ChargeAmount | float | 40 | 每节电池的充电量 (%) |

**输出范围**：[0, 100]，clamped。不会超过最大电量。

**Worked Example**：
- 当前电量 25%，使用 1 节电池
- NewBattery = min(100, 25 + 40) = 65%
- 当前电量 80%，使用 1 节电池
- NewBattery = min(100, 80 + 40) = 100%（溢出部分丢失）

### 2. 镇定剂理智恢复计算

```
NewSanity = min(SanityMax, CurrentSanity + RecoveryAmount)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| NewSanity | float | 0–100 | 恢复后的理智值 |
| SanityMax | float | 100 | 理智最大值 |
| CurrentSanity | float | 0–100 | 当前理智值 |
| RecoveryAmount | float | 30 | 镇定剂恢复量 |

**输出范围**：[0, 100]，clamped。与理智系统的 `ApplySanityChange(+30)` 一致。

**Worked Example**：
- 当前理智 45，使用镇定剂
- NewSanity = min(100, 45 + 30) = 75（从恐慌区间恢复到警觉区间）
- 当前理智 90，使用镇定剂
- NewSanity = min(100, 90 + 30) = 100（溢出部分丢失）

### 3. 钥匙卡匹配判定

```
IsMatch = (keycard.targetLockId == lock.lockId) OR (keycard.targetLockId == "*")
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| keycard.targetLockId | string | — | 钥匙卡的目标锁 ID |
| lock.lockId | string | — | 门/区域的锁 ID |
| IsMatch | bool | true/false | 是否匹配 |

**输出范围**：布尔值。万能卡（targetLockId = "*"）匹配所有锁。

**Worked Example**：
- 钥匙卡 targetLockId = "staff_passage"，锁 lockId = "staff_passage"
- IsMatch = true → 可以刷卡
- 钥匙卡 targetLockId = "staff_passage"，锁 lockId = "equipment_room"
- IsMatch = false → 不能刷卡
- 钥匙卡 targetLockId = "*"，锁 lockId = "任意"
- IsMatch = true → 万能卡可以刷卡

### 4. 物品生成加权随机选择

与站点数据系统（#14）的公式一致，使用加权随机：

```
P(item_i) = weight_i / Σ(weight_j)
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| weight_i | float | > 0 | 第 i 种物品的权重 |
| Σ(weight_j) | float | > 0 | 池中所有物品权重之和 |
| P(item_i) | float | 0–1 | 第 i 种物品被选中的概率 |

**Worked Example**（基础权重）：
- 电池(5) + 镇定剂(3) + 钥匙卡(1) + 对讲机(1) + 地图碎片(2) + 规则碎片(2) = 14
- 电池概率 = 5/14 ≈ 35.7%
- 镇定剂概率 = 3/14 ≈ 21.4%
- 钥匙卡概率 = 1/14 ≈ 7.1%
- 对讲机概率 = 1/14 ≈ 7.1%
- 地图碎片概率 = 2/14 ≈ 14.3%
- 规则碎片概率 = 2/14 ≈ 14.3%

### 5. 难度修正系数

难度影响物品生成数量和权重。

```
AdjustedWeight = BaseWeight × DifficultyMultiplier[itemType]
AdjustedSpawnCount = BaseSpawnCount × DifficultySpawnMultiplier
```

| 符号 | 类型 | 范围 | 描述 |
|------|------|------|------|
| BaseWeight | float | > 0 | 物品基础权重 |
| DifficultyMultiplier[itemType] | float | 0.3–1.5 | 难度对该物品类型的权重修正 |
| AdjustedWeight | float | > 0 | 修正后的权重 |
| BaseSpawnCount | int | 1–10 | 基础生成点数量 |
| DifficultySpawnMultiplier | float | 0.5–1.2 | 难度对生成点数量的修正 |
| AdjustedSpawnCount | int | 1–12 | 修正后的生成点数量 |

**难度修正表**：

| 物品 | Tutorial | Easy | Medium | Hard | Boss |
|------|----------|------|--------|------|------|
| 电池 | 1.5 | 1.2 | 1.0 | 0.7 | 0.5 |
| 镇定剂 | 1.5 | 1.2 | 1.0 | 0.8 | 0.5 |
| 钥匙卡 | 1.0 | 1.0 | 1.0 | 0.8 | 1.0 |
| 对讲机 | 1.2 | 1.0 | 0.8 | 0.5 | 0.3 |
| 地图碎片 | 1.5 | 1.2 | 1.0 | 0.7 | 0.5 |
| 规则碎片 | 1.5 | 1.2 | 1.0 | 0.7 | 0.5 |

**生成点数量修正**：

> **注**：生成点数量修正统一从 DifficultyManager.ResourceSpawnMultiplier 获取，本表仅用于物品权重修正。表中数值为参考值，实际运行时由难度管理器统一调度，避免多处维护导致不一致。

| 难度 | 修正系数 |
|------|---------|
| Tutorial | 1.2 |
| Easy | 1.0 |
| Medium | 0.9 |
| Hard | 0.7 |
| Boss | 0.6 |

**Worked Example**（Hard 难度，电池）：
- BaseWeight = 5, DifficultyMultiplier["battery"] = 0.7
- AdjustedWeight = 5 × 0.7 = 3.5
- 电池在 Hard 难度下的有效权重从 5 降到 3.5，被选中概率降低

## 边界情况

| # | 边界情况 | 触发条件 | 处理策略 |
|---|---------|---------|---------|
| 1 | **使用物品时被攻击** | 玩家正在播放使用动画（电池 1.5s / 镇定剂 2.0s）期间被实体攻击 | 使用中断，物品不消耗（保留堆叠），玩家进入受伤状态。中断通过 `IItemEffect` 的 `CancelApply()` 方法处理 |
| 2 | **电池充电溢出** | 手电筒电量 80%，使用电池充 40% → 120% | clamp 到 100%，溢出部分丢失。不提示"浪费"——玩家应该自己判断何时使用 |
| 3 | **镇定剂恢复溢出** | 理智 90%，使用镇定剂恢复 30% → 120% | clamp 到 100%，溢出部分丢失。同上 |
| 4 | **钥匙卡目标锁不存在** | 钥匙卡的 targetLockId 在当前站点找不到对应锁 | 钥匙卡正常进入背包，但无法使用。不报错——钥匙卡可能用于后续站点（跨站钥匙设计） |
| 5 | **背包中有多张同类型钥匙卡** | 玩家有 2 张员工通道卡，刷卡时使用哪张？ | 使用背包中第一张匹配的钥匙卡（按槽位顺序）。不弹出选择界面——减少操作步骤 |
| 6 | **对讲机电量耗尽后丢弃** | 对讲机 3 次电量用完，变为"没电的对讲机" | 物品 ID 变为 `walkie_talkie_dead`，图标变为灰色，不可使用，可丢弃。丢弃后地面物品也是灰色版本 |
| 7 | **拾取碎片时背包已满** | 地图碎片/规则碎片拾取即生效，但背包已满 | 碎片效果仍然触发（揭示地图/显示规则），但碎片不进入背包。发布 FragmentCollected 事件但不占用槽位。碎片效果是"信息"，不应该被背包空间限制 |
| 8 | **多人同时使用同一把钥匙卡** | 两个玩家同时携带同一把钥匙卡到同一扇门 | Host 权威：Host 的刷卡优先。客户端的刷卡请求被 Host 拒绝，客户端看到"门已解锁"提示 |
| 9 | **规则碎片收集进度跨站保留** | 规则碎片是按站点分组的，进入新站点后进度重置 | 每个站点的规则碎片独立计数。进入新站点时 `RuleFragmentCount` 重置为 0。旧站点的碎片仍在背包中但不再有用（可以丢弃腾空间） |
| 10 | **使用物品时网络断线** | 玩家使用物品期间断线重连 | 使用操作在本地完成，效果通过 Host 同步。断线期间 Host 不执行该玩家的使用操作。重连后从 Host 同步物品状态 |
| 11 | **地图碎片揭示的区域已被探索** | 玩家已经手动探索了某个区域，然后拾取该区域的地图碎片 | 碎片效果仍然触发（已探索区域在地图上变为"已确认"状态），但不产生新的信息。碎片仍进入背包占槽位——这是玩家"浪费"了一个碎片，属于策略失误 |
| 12 | **钥匙卡被丢弃后门的状态** | 玩家用钥匙卡开了门，然后丢弃钥匙卡 | 门保持解锁状态。钥匙卡是一次性消耗品，使用后已从背包移除。但如果钥匙卡未使用就被丢弃，门保持锁定——其他队友可以捡起钥匙卡使用 |

## 依赖关系

### 上游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 背包系统 #10 | 物品使用事件、物品堆叠管理、槽位查询 | `InventoryEvents.ItemUsed`, `IInventorySystem.GetItemCount()`, `IInventorySystem.RemoveItem()` |
| 交互系统 #11 | 物品拾取事件（碎片拾取即生效）、钥匙卡交互 | `InteractionEvents.PickUpComplete`, `IInteractable` 接口 |
| 站点生成 #13 | 物品生成点配置、物品池权重 | `StationLayoutConfig.itemSpawnPoints[]`, `ItemSpawnPool` |

### 下游依赖（本系统被依赖）

| 系统 | 依赖内容 | 事件/接口 |
|------|---------|----------|
| 手电筒系统 #34 | 电池充电、电量查询 | `IFlashlightSystem.AddBattery()`, `IFlashlightSystem.CurrentBattery` |
| 理智系统 #6 | 镇定剂恢复理智 | `ISanitySystem.ApplySanityChange(+30, Sedative)` |
| 规则怪谈系统 #3 | 规则碎片收集 | `IRuleSystem.AddFragment()` |
| 站点生成 #13 | 地图碎片揭示区域 | `IStationMap.RevealArea()` |
| 语音接近聊天 #18 | 对讲机远程通讯 | `IVoiceChat.SetOverrideMode()` |
| 玩家HUD #26 | 资源数量显示、使用反馈 | `ResourceEvents.ItemUsedSuccess`, `ResourceEvents.FragmentCollected` |
| 恐怖导演 #21 | 资源稀缺度影响恐怖强度 | `IResourceSystem.GetResourceScarcity()` |

### 接口契约

```csharp
// 资源系统向手电筒系统提供的接口
public interface IBatteryConsumer
{
    /// <summary>
    /// 为手电筒充电。
    /// </summary>
    void AddBattery(float amount);
}

// 资源系统向理智系统提供的接口（直接使用理智系统 #6 的 ISanitySystem）
// ISanitySystem.ApplySanityChange(float amount, SanityChangeReason reason)
// 不再定义 ISanityRestorer，避免接口重复

// 资源系统向语音系统提供的接口
public interface IWalkieTalkieOverride
{
    /// <summary>
    /// 设置语音覆盖模式（对讲机远程通讯）。
    /// </summary>
    void SetOverrideMode(VoiceOverrideMode mode, float duration);
}

// 语音接近聊天系统接口扩展（对讲机覆盖模式）
public interface IVoiceProximityChat
{
    // ... 现有接口 ...

    /// <summary>
    /// 设置语音覆盖模式，用于对讲机远程通讯。
    /// 覆盖模式下跳过距离衰减计算，持续 duration 秒后自动恢复。
    /// </summary>
    /// <param name="mode">覆盖模式类型</param>
    /// <param name="duration">覆盖持续时间（秒）</param>
    void SetOverrideMode(VoiceOverrideMode mode, float duration);
}

// 资源系统向规则系统提供的接口
public interface IRuleFragmentCollector
{
    /// <summary>
    /// 注册已收集的规则碎片。
    /// </summary>
    void AddFragment(string fragmentId);
}

// 资源系统向地图系统提供的接口
public interface IMapRevealer
{
    /// <summary>
    /// 揭示站点地图的一个区域。
    /// </summary>
    void RevealArea(string moduleId);
}
```

## 调节旋钮

| 旋钮 | 类型 | 默认值 | 范围 | 影响 |
|------|------|--------|------|------|
| `batteryChargeAmount` | float | 40% | 20–60 | 每节电池充电量。太高→电池不稀缺；太低→电池无用 |
| `sedativeRecoveryAmount` | float | 30 | 15–50 | 镇定剂恢复量。太高→理智不紧张；太低→镇定剂无用 |
| `sedativeUseDuration` | float | 2.0s | 1.0–3.0 | 镇定剂使用时长。太短→无风险；太长→使用烦躁 |
| `batteryUseDuration` | float | 1.5s | 0.5–2.5 | 电池使用时长。太短→无仪式感；太长→使用烦躁 |
| `walkieTalkieCharges` | int | 3 | 1–5 | 对讲机电量次数。太少→不敢用；太多→对讲机不稀缺 |
| `walkieTalkieWindow` | float | 5.0s | 3–10 | 对讲机通讯窗口时长。太短→说不完话；太长→对讲机太强 |
| `keycardMatchMode` | enum | Exact | Exact/Wildcard | 钥匙卡匹配模式。Exact=精确匹配，Wildcard=万能卡存在 |
| `fragmentAutoActivate` | bool | true | — | 碎片是否拾取即生效。false=需要手动使用 |
| `useInterruptOnDamage` | bool | true | — | 被攻击是否中断使用。false=使用期间无敌（太强） |
| `batteryBaseWeight` | float | 5 | 2–10 | 电池在物品池中的基础权重 |
| `sedativeBaseWeight` | float | 3 | 1–8 | 镇定剂在物品池中的基础权重 |
| `keycardBaseWeight` | float | 1 | 0.5–3 | 钥匙卡在物品池中的基础权重 |
| `spawnCountDifficultyMultiplier` | curve | — | 0.5–1.2 | 难度对生成点数量的修正曲线 |

## 视觉/音频

### 使用视觉效果

| 物品 | 效果 | 实现方式 |
|------|------|---------|
| 电池 | 手电筒光圈短暂扩大后恢复，电量条跳动 | Light.intensity 脉冲 + UI 电量条动画 |
| 镇定剂 | 屏幕边缘短暂变亮（镇静感），理智条恢复动画 | URP Vignette 强度降低 + UI 理智条填充动画 |
| 钥匙卡 | 门锁指示灯从红变绿，刷卡火花粒子 | Material color 切换 + Particle System |
| 对讲机 | 屏幕边缘静电噪点，对讲机模型发光 | UI 噪点 overlay + Material emission |
| 地图碎片 | 地图 UI 展开动画，新区域从模糊变清晰 | UI 动画 + 地图材质 alpha 渐变 |
| 规则碎片 | 屏幕中央文本浮现，3 秒后淡出 | UI TextMeshPro 动画 |

### 使用音频效果

| 物品 | 音效 | FMOD 事件 | 传播距离 | 说明 |
|------|------|----------|---------|------|
| 电池 | 电池安装声 | `SFX/Resource/BatteryInstall` | 0（仅本地） | 金属卡扣声 |
| 镇定剂 | 吞咽声 | `SFX/Resource/SedativeSwallow` | 0（仅本地） | 药丸吞咽 + 呼吸声 |
| 钥匙卡 | 刷卡声 | `SFX/Resource/KeycardSwipe` | 3m | 电子刷卡声 + 门锁解锁声 |
| 对讲机 | 静电噪音 | `SFX/Resource/WalkieTalkieStatic` | 0（仅本地） | 对讲机特有的静电声 |
| 地图碎片 | 纸张展开声 | `SFX/Resource/MapUnfold` | 0（仅本地） | 纸张摩擦声 |
| 规则碎片 | 发现线索声 | `SFX/Resource/FragmentDiscover` | 0（仅本地） | 与可读物品系统共享 |

**设计说明**：
- 电池和镇定剂的使用音效仅本地播放，不影响恐怖氛围
- 钥匙卡刷卡声有 3m 传播距离，可能吸引追猎者——开门不是无声的
- 对讲机激活时的静电噪音可能让玩家紧张——"这个声音会不会暴露我？"

## UI 需求

| UI 元素 | 位置 | 内容 | 可见性 |
|---------|------|------|--------|
| 使用失败提示 | 屏幕中央偏下 | 红色文字（如"手电筒已满电"） | 使用失败时显示 2 秒 |
| 使用成功提示 | 屏幕中央偏下 | 绿色文字（如"+40% 电量"） | 使用成功时显示 1.5 秒 |
| 电量条 | 屏幕左下角（手电筒 HUD） | 当前电量百分比 | 始终可见 |
| 钥匙卡提示 | 屏幕中央偏下 | "E · 刷卡开门" / "需要钥匙卡" | 靠近上锁门时显示 |
| 对讲机电量 | 物品栏对讲机图标旁 | 剩余次数（1/2/3） | 携带对讲机时显示 |
| 规则碎片进度 | 屏幕右上角 | "规则碎片 X/Y" | 有规则碎片时显示 |
| 地图碎片效果 | 地图 UI | 新揭示区域高亮闪烁 | 拾取地图碎片时 |
| 使用进度环 | 物品栏选中槽位外围 | 环形进度条（电池/镇定剂） | 使用持续性物品时显示 |

**UI 设计原则**：
- 使用反馈必须即时——成功/失败提示在 0.5 秒内出现
- 数值反馈模糊化——显示"+电量"而非"+40%"，保持不确定性
- 钥匙卡提示不打断游戏流——靠近门时自然出现，离开后消失
- 规则碎片进度提示克制——不频繁弹出，仅在收集时短暂显示

## 验收标准

| # | 标准 | 验证方法 |
|---|------|---------|
| AC-1 | 使用电池时手电筒电量增加 40%，不超过 100% | 手动测试：电量 25% 时使用电池，验证电量变为 65%；电量 80% 时使用，验证变为 100% |
| AC-2 | 手电筒满电时使用电池，显示"手电筒已满电"，电池不消耗 | 手动测试：电量 100% 时右键使用电池，验证提示出现、堆叠数不变 |
| AC-3 | 使用镇定剂恢复 30 理智，与理智系统同步 | 手动测试：理智 45 时使用镇定剂，验证理智变为 75，理智条动画正确 |
| AC-4 | 崩溃状态无法使用任何物品 | 手动测试：触发崩溃后尝试使用电池/镇定剂，验证无法使用 |
| AC-5 | 携带匹配钥匙卡靠近上锁门，显示刷卡提示；刷卡后门解锁、钥匙卡消失 | 手动测试：携带员工通道卡靠近员工通道门，验证提示、刷卡动画、门解锁、物品消耗 |
| AC-6 | 携带不匹配钥匙卡靠近上锁门，显示"需要钥匙卡" | 手动测试：携带设备房卡靠近员工通道门，验证红色提示 |
| AC-7 | 拾取地图碎片时自动揭示对应区域，碎片进入背包 | 手动测试：拾取地图碎片，验证地图 UI 更新、碎片出现在物品栏 |
| AC-8 | 拾取规则碎片时自动显示规则文本，碎片进入背包 | 手动测试：拾取规则碎片，验证文本浮现、规则进度更新 |
| AC-9 | 使用物品期间被攻击，使用中断，物品不消耗 | 手动测试：使用电池期间被注视者攻击，验证中断、堆叠数不变 |
| AC-10 | 对讲机激活后 5 秒内语音不受距离衰减 | 多人测试：玩家 A 激活对讲机，远处玩家 B 能清晰听到 A 的语音 |
| AC-11 | 对讲机 3 次电量用完后变为不可使用状态 | 手动测试：使用对讲机 3 次，验证图标变灰、无法激活 |
| AC-12 | 难度越高物品生成越少 | 统计测试：Easy 和 Hard 各运行 10 局，统计平均物品数量，Hard 应显著少于 Easy |

## 开放问题

| # | 问题 | 选项 | 当前倾向 |
|---|------|------|---------|
| Q1 | 电池充电量是否应该与手电筒剩余电量成反比（低电量时充更多）？ | A) 固定 40%；B) 剩余电量越低充越多（20%-60%） | A — 固定值更可预测，玩家能快速心算。变值增加认知负担但更真实 |
| Q2 | 镇定剂是否有"过量使用"惩罚？ | A) 无惩罚，可连续使用；B) 短时间内多次使用效果递减（第 2 次 20，第 3 次 10） | A — MVP 保持简单。Phase 3 可考虑过量惩罚增加决策深度 |
| Q3 | 钥匙卡是否应该有"万能卡"变体？ | A) 有万能卡（极稀有）；B) 没有万能卡，每张卡只能开特定门 | A — 万能卡是 Roguelike 的经典"大奖"，稀有性保证平衡 |
| Q4 | 对讲机是否应该有"噪音吸引实体"的风险？ | A) 激活时产生噪音，可能吸引追猎者；B) 无噪音风险 | A — 对讲机应该是有风险的工具，不只是"免费远程语音"。噪音范围 5m |
| Q5 | 地图碎片是否应该显示隐藏物品位置？ | A) 仅显示区域布局；B) 显示区域布局 + 隐藏物品位置 | A — 仅显示布局保持探索价值。物品位置应该通过探索发现 |
| Q6 | 规则碎片收集进度是否应该跨站保留？ | A) 不跨站，每站独立；B) 跨站保留，收集够一定数量解锁全局奖励 | A — 每站独立更符合 Roguelike 单局设计。跨站保留属于 Meta 进度，Phase 3 考虑 |
| Q7 | 使用物品时是否应该有"使用确认"弹窗？ | A) 无确认，右键直接使用；B) 高价值物品（钥匙卡、对讲机）需确认 | A — 恐怖游戏中弹窗打断节奏。误操作的后果是玩家应承担的风险 |
| Q8 | 资源系统是否应该支持"快速使用"——不选中直接使用背包中第一个指定物品？ | A) 不支持，必须先选中再使用；B) 支持快捷键（如按 B 直接使用第一个电池） | B — 快捷键减少操作步骤，但仅限消耗品（电池、镇定剂），钥匙卡和碎片不支持。支持快捷键 1-6 直接选中并使用（按两下数字键：第一下选中，第二下使用） |

---

### 脚注

- 咨询了 game-designer：资源系统的"使用条件"设计（电池满电不能用、崩溃不能用药丸）是刻意的摩擦——玩家必须在正确时机使用物品，而不是无脑消耗。这与 Lethal Company 的"有限道具"设计哲学一致。
- 咨询了 technical-director：`IItemEffect` 策略模式使用 `Dictionary<string, IItemEffect>` 查表，避免 switch 分发。效果注册在 `GameManager.Awake()` 时完成，运行时零分配。碎片拾取即生效的逻辑通过 `InteractionEvents.PickUpComplete` 事件触发，不阻塞拾取流程。
- 咨询了 audio-director：钥匙卡刷卡声建议有 3m 传播距离（通过 FMOD 3D Event），制造"开门有风险"的紧张感。对讲机静电噪音使用 FMOD 的 SFX Event，支持参数化调节噪音强度。
