# 多人网络系统 (Multiplayer Network) — 系统 #17

> **状态**: 已设计
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 社交紧张（多人合作）、悬疑探索（信息不对称）
> **层**: Layer 1 — Core（上游：游戏状态管理 #22）

## 概述

**多人网络系统**是末班地铁四人合作的基础设施。它让四名玩家能够进入同一个地铁车厢，共同面对站点中的异常与恐惧。玩家通过互联网连接，在同一个世界中移动、交互、交流。系统负责确保四个人看到的世界是一致的——当你看到出口消失时，队友也看到了；当实体向你冲来时，它对所有人来说都在同一个位置。当有人掉线时，系统会尝试将他们拉回这个正在崩溃的世界。

**玩家感知**：玩家不会意识到"网络系统"的存在。他们只会感受到——创建房间时一切顺畅，加入好友的房间只需一键，四个人的世界始终同步，偶尔网络波动时画面微微一抖然后恢复正常，掉线后重新连接时发现自己还站在原来的位置、世界状态和离开时一样。最好的网络系统是玩家完全忘记它的存在。

**Player Fantasy**：你和三名队友站在地铁站台上，列车即将到站。你们通过耳机里的声音确认彼此的存在——"我在检票口""我看到出口了""等等……你们那边灯是不是在闪？"当恐怖降临时，你们不是一个人面对。网络系统让这个幻想成为可能：四个人共享同一个噩梦。

## 玩家体验

**情感锚点**：四个人在同一个恐怖世界中——你的恐惧因队友的存在而减轻，也因队友的处境而加剧。

**多人合作体验**：

- **共同探索**：四人分散在站点不同区域，通过语音分享发现——"我这边有条走廊""出口在右边"。信息不对称是核心玩法：每个人看到的环境细节不同，合在一起才能拼出全貌。
- **集体恐慌**：异常切换发生时，四个人几乎同时意识到"不对劲"——灯光闪了、广播变了、出口消失了。语音频道里的惊呼和沉默比任何音效都恐怖。
- **信任与怀疑**：当你听到队友说"我这边正常"，你不确定他是真的正常，还是已经被替换（模仿者机制）。网络同步保证了每个人看到的世界一致，但不保证每个人说的是真话。
- **共同逃生**：找到正确出口的那一刻，四个人向同一个方向狂奔——谁跑得慢、谁被实体追上，都是团队的损失。

**延迟感知**：

| 延迟范围 | 玩家感知 | 场景示例 |
|----------|---------|---------|
| 0-50ms | 完全无感 | 所有操作实时响应 |
| 50-150ms | 轻微延迟 | 玩家位置更新略有滞后，不影响游戏 |
| 150-300ms | 可感知 | 交互有轻微卡顿，实体位置偶尔"跳"一下 |
| 300-500ms | 明显不适 | 交互延迟明显，实体移动出现瞬移 |
| 500ms+ | 严重问题 | 玩家位置大幅跳变，游戏体验受损 |

**设计决策**：系统在延迟 > 300ms 时启用预测补偿，> 500ms 时显示网络状态警告。

**断线体验**：

- **短暂断线（< 5秒）**：画面冻结，显示"正在重新连接..."提示，队友看到该玩家原地静止。重连后一切恢复，玩家不丢失任何状态。
- **中等断线（5-30秒）**：画面冻结后变为加载界面，队友看到该玩家变成半透明（幽灵状态）。重连后从断线位置恢复，异常状态、物品、理智值保持不变。
- **长时间断线（> 30秒）**：画面变为"连接已断开"，提供"重新连接"和"返回主菜单"两个选项。队友看到该玩家消失。如果玩家选择重连，系统尝试恢复到当前房间。
- **无法重连**：如果玩家完全断开，房间继续以 3 人模式运行。该玩家的物品掉落在原地，其他队友可以拾取。

**涌现玩法**：

- 信息不对称制造社交紧张——"你确定出口在左边？我看到的在右边"
- 延迟导致的"时间差"——队友比你早半秒看到异常，他的惊呼成为你的预警
- 断线重连后的"信息缺失"——你掉线了，回来后发现队友已经推进到新区域，你不知道发生了什么
- 四人同时被实体追时的混乱——语音频道里的尖叫和方向指令交织

## 详细设计

### 1. 核心规则

**设计目标**：基于 Photon PUN2 构建 4 人合作网络层，采用 Host 权威模型，实现玩家同步、游戏状态同步、断线重连。系统作为其他多人系统的通信基础设施，不包含游戏逻辑。

**核心原则**：

| 原则 | 说明 |
|------|------|
| **Host 权威** | Host（房主）是唯一有权修改游戏状态的客户端；Client 通过请求-确认模式操作 |
| **最小同步** | 只同步必须同步的数据，非关键数据低频同步或不同步 |
| **事件驱动** | 游戏逻辑事件通过 RPC 广播，不使用轮询同步 |
| **确定性优先** | 能用确定性计算（随机种子）解决的，不用网络同步 |
| **优雅降级** | 网络波动时保证核心体验（玩家位置、实体位置），非核心体验（粒子效果、UI 动画）可延迟 |
| **断线透明** | 短暂断线对玩家几乎不可见，长时间断线提供明确的状态反馈 |

### 2. 权威模型

#### 2.1 Host 权威定义

```
Host 客户端
├─ 拥有权威的游戏状态
├─ 运行所有计时器（异常切换、实体AI、谜题计时等）
├─ 处理物品拾取/使用/丢弃的最终判定
├─ 处理实体AI决策和移动
├─ 发起所有状态转换（GameState、AnomalyState）
└─ 广播事件给所有Client

Client 客户端
├─ 拥有权威的本地玩家输入
├─ 发送输入/请求给Host
├─ 接收Host的状态更新
├─ 执行本地预测（移动、动画）
└─ 回滚错误预测
```

#### 2.2 权威分配表

| 数据类型 | 权威方 | 同步方式 | 频率 |
|----------|--------|---------|------|
| 本地玩家位置/旋转 | 本地客户端 | PhotonTransformView + 服务器修正 | 10 Hz |
| 其他玩家位置/旋转 | Host（转发） | PhotonTransformView（插值） | 10 Hz |
| 实体位置/旋转 | Host | PhotonTransformView（插值） | 10 Hz |
| 游戏状态（GameState） | Host | Photon Custom Properties | 状态变更时 |
| 异常状态（AnomalyState） | Host | RPC Reliable | 切换时（每站1次） |
| 物品状态 | Host | RPC Reliable | 变更时 |
| 玩家输入 | 本地客户端 | RPC Unreliable | 每帧（采样后发送） |
| 语音数据 | Photon Voice 2 | 自有协议 | 实时 |
| 理智值 | Host | Custom Properties | 变更时（阈值触发） |

#### 2.3 Host 迁移

当 Host 断线时，Photon 自动将 MasterClient 身份转移给下一个 Client。系统执行以下流程：

```
Host 断线检测
    │
    ▼
Photon 回调 OnMasterClientSwitched(newHost)
    │
    ▼
新 Host 恢复游戏状态
├─ 从 Photon Room Properties 读取 GameState
├─ 从 Photon Room Properties 读取 AnomalyState
├─ 恢复所有计时器（基于 ServerTimestamp 计算已过时间）
├─ 接管实体 AI 控制权
└─ 广播 HostMigrated 事件
    │
    ▼
所有 Client 更新 Host 引用
    │
    ▼
游戏继续（可能出现 1-2 秒卡顿）
```

**Host 迁移时间**：Photon 默认检测超时约 5-10 秒。在此期间所有 Client 看到"正在重新连接..."提示。

### 3. 房间管理

#### 3.1 房间生命周期

```
创建房间 → 等待玩家 → 游戏进行中 → 游戏结束 → 房间关闭
    │           │           │           │
    ▼           ▼           ▼           ▼
RoomOptions  Lobby状态    Playing状态  结算画面
MaxPlayers=4 准备/取消准备 游戏同步     返回菜单
```

#### 3.2 房间配置

```csharp
public class NetworkRoomConfig
{
    public int MaxPlayers = 4;           // 最大玩家数
    public bool IsVisible = true;        // 房间是否在大厅可见
    public bool IsOpen = true;           // 房间是否接受新玩家
    public string Password = "";         // 房间密码（空=无密码）
    public float LobbyCountdown = 5f;    // 大厅倒计时（秒）
    public int MinPlayersToStart = 2;    // 最少玩家数才能开始
}
```

#### 3.3 房间属性（Photon Room Properties）

```csharp
// 通过 PhotonNetwork.CurrentRoom.SetCustomProperties() 同步
public static class RoomPropertyKeys
{
    public const string GameState = "gs";        // 当前游戏状态 (int)
    public const string AnomalyState = "as";     // 当前异常状态 (int)
    public const string StationId = "sid";       // 当前站点 ID (string)
    public const string Difficulty = "diff";     // 当前难度等级 (int)
    public const string GameStartTime = "gst";   // 游戏开始的 ServerTimestamp (int)
    public const string RunSeed = "seed";        // 当局随机种子 (int)
}
```

#### 3.4 玩家属性（Photon Player Properties）

```csharp
// 通过 PhotonNetwork.LocalPlayer.SetCustomProperties() 同步
public static class PlayerPropertyKeys
{
    public const string PlayerName = "pn";       // 玩家显示名称 (string)
    public const string IsReady = "rdy";         // 大厅准备状态 (bool)
    public const string Sanity = "san";          // 理智值 (float, 0-100)
    public const string IsAlive = "alive";       // 是否存活 (bool)
    public const string InventorySlots = "inv";  // 背包物品 ID 数组 (int[])
    public const string CurrentRoomId = "rid";   // 当前所在房间/区域 (string)
}
```

### 4. 同步策略

#### 4.1 玩家位置同步

**本地玩家**：使用 `PhotonTransformView` 组件，本地客户端拥有权威。

```csharp
// PhotonView 配置
photonView.OwnershipTransfer = OwnershipOption.Takeover;
photonView.Synchronization = ViewSynchronization.UnreliableOnChange;

// PhotonTransformView 配置
transformView.m_SynchronizePosition = true;
transformView.m_SynchronizeRotation = true;
transformView.m_UseLocal = true;  // 使用本地坐标
```

**其他玩家/实体**：Host 拥有权威，Client 接收并插值。

**插值策略**：

| 场景 | 插值方式 | 延迟 |
|------|---------|------|
| 玩家位置 | 线性插值 + 外推 | 100ms 缓冲 |
| 实体位置 | 线性插值（无外推） | 100ms 缓冲 |
| 玩家旋转 | Slerp | 100ms 缓冲 |

**为什么实体位置不用外推？** 实体行为由 Host 控制，外推可能导致实体"穿过"墙壁或做出不可能的动作。宁可有轻微延迟，也不要物理穿模。

#### 4.2 游戏状态同步

游戏状态通过 Photon Custom Properties 同步，而非 RPC。原因：
- Custom Properties 持久存储在 Photon 服务器，新加入的玩家自动获取最新状态
- 不需要维护 RPC 历史记录
- 适合低频变更的数据

```csharp
// Host 设置游戏状态
var props = new ExitGames.Client.Photon.Hashtable();
props[RoomPropertyKeys.GameState] = (int)GameState.Playing;
props[RoomPropertyKeys.StationId] = "station_01";
PhotonNetwork.CurrentRoom.SetCustomProperties(props);

// Client 监听状态变化
public override void OnRoomPropertiesUpdate(ExitGames.Client.Photon.Hashtable changedProps)
{
    if (changedProps.ContainsKey(RoomPropertyKeys.GameState))
    {
        var newState = (GameState)(int)changedProps[RoomPropertyKeys.GameState];
        EventBus.Publish(GameEvents.StateChanged, newState);
    }
}
```

#### 4.3 异常切换同步

异常切换使用 RPC Reliable，由 Host 发起：

```csharp
// Host 发起异常切换
[PunRPC]
private void RPC_AnomalySwitchBegin(string stationId, int anomalyState, int[] activeAnomalies)
{
    // 所有客户端执行切换
    AnomalySwitchingSystem.Instance.ApplySwitch(stationId, (AnomalyState)anomalyState, activeAnomalies);
}

// Host 调用
photonView.RPC("RPC_AnomalySwitchBegin", RpcTarget.All, stationId, (int)newState, anomalyIds);
```

#### 4.4 物品状态同步

物品拾取/使用/丢弃通过 RPC 请求-确认模式：

```
Client 请求拾取物品
    │
    ▼
Client → Host: RPC_RequestPickup(itemId)
    │
    ▼
Host 验证
├─ 物品是否可拾取？
├─ 玩家背包是否有空间？
├─ 物品是否已被其他人拾取？
└─ 验证通过？
    │
    ├─ 是 → Host: RPC_ConfirmPickup(itemId, playerId) → All
    │       更新物品状态，从场景中移除
    │
    └─ 否 → Host: RPC_DenyPickup(itemId, reason) → Requester
            显示拒绝原因（背包满了等）
```

#### 4.5 实体同步

实体 AI 完全由 Host 运行，Client 只接收位置和动画状态：

```csharp
// Host: 实体 AI 决策
void Update()
{
    if (!PhotonNetwork.IsMasterClient) return;

    // AI 决策
    var target = SelectTarget();
    var movement = CalculateMovement(target);

    // 应用移动
    transform.position += movement * Time.deltaTime;

    // 动画状态通过 Custom Properties 同步
    photonView.CustomProperties["anim"] = currentAnimState;
}

// Client: 接收并插值
void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
{
    if (stream.IsReading)
    {
        targetPosition = (Vector3)stream.ReceiveNext();
        targetRotation = (Quaternion)stream.ReceiveNext();
    }
}
```

### 5. RPC 设计

#### 5.1 RPC 分类

| 类别 | 可靠性 | 目标 | 示例 |
|------|--------|------|------|
| 游戏事件 | Reliable | All | 异常切换、游戏状态变更 |
| 物品操作 | Reliable | Host → All | 拾取确认、使用确认 |
| 玩家输入 | Unreliable | Host | 移动输入、交互请求 |
| 状态查询 | Reliable | Host → Requester | 断线重连后状态恢复 |
| 实体事件 | Reliable | All | 实体攻击、实体状态变更 |

#### 5.2 核心 RPC 列表

```csharp
public static class NetworkRPCs
{
    // === 房间管理 ===
    public const string PlayerReady = "RPC_PlayerReady";           // 玩家准备状态变更
    public const string GameStart = "RPC_GameStart";               // 游戏开始
    public const string GameEnd = "RPC_GameEnd";                   // 游戏结束

    // === 游戏状态 ===
    public const string StateChange = "RPC_StateChange";           // 游戏状态变更
    public const string AnomalySwitch = "RPC_AnomalySwitch";       // 异常切换
    public const string AnomalySwitchComplete = "RPC_AnomalySwitchComplete"; // 异常切换完成

    // === 物品操作 ===
    public const string RequestPickup = "RPC_RequestPickup";       // 请求拾取
    public const string ConfirmPickup = "RPC_ConfirmPickup";       // 确认拾取
    public const string DenyPickup = "RPC_DenyPickup";             // 拒绝拾取
    public const string RequestUseItem = "RPC_RequestUseItem";     // 请求使用物品
    public const string ConfirmUseItem = "RPC_ConfirmUseItem";     // 确认使用
    public const string DropItem = "RPC_DropItem";                 // 丢弃物品

    // === 实体事件 ===
    public const string EntityAttack = "RPC_EntityAttack";         // 实体攻击
    public const string EntityStateChange = "RPC_EntityStateChange"; // 实体状态变更

    // === 玩家事件 ===
    public const string PlayerDamaged = "RPC_PlayerDamaged";       // 玩家受伤
    public const string PlayerDeath = "RPC_PlayerDeath";           // 玩家死亡
    public const string PlayerSanityChange = "RPC_PlayerSanityChange"; // 理智值变化

    // === 断线重连 ===
    public const string RequestGameState = "RPC_RequestGameState"; // 请求游戏状态快照
    public const string GameStateSnapshot = "RPC_GameStateSnapshot"; // 游戏状态快照
}
```

### 6. 断线重连

#### 6.1 重连流程

```
玩家断线
    │
    ▼
Photon 回调 OnPlayerLeftRoom(player)
    │
    ▼
Host: 标记玩家为"离线"
├─ 保存玩家位置、旋转、背包、理智值
├─ 玩家角色变为半透明（幽灵状态）
├─ 启动重连计时器（默认 60 秒）
└─ 发布 PlayerDisconnected 事件
    │
    ▼
断线玩家客户端
├─ 检测到连接断开
├─ 显示"正在重新连接..."界面
├─ 尝试重新连接到房间
└─ 成功？
    │
    ├─ 是 → 进入重连恢复流程
    │
    └─ 否 → 超时后显示"连接失败"，提供返回主菜单选项

重连恢复流程：
    │
    ▼
重连玩家 → Host: RPC_RequestGameState()
    │
    ▼
Host 收集当前游戏状态快照
├─ GameState
├─ AnomalyState + 异常类型
├─ 当前站点 ID
├─ 所有玩家位置/状态
├─ 所有物品状态
├─ 实体位置/状态
├─ 已过时间
└─ 随机种子
    │
    ▼
Host → 重连玩家: RPC_GameStateSnapshot(snapshot)
    │
    ▼
重连玩家应用快照
├─ 恢复位置/旋转
├─ 恢复背包物品
├─ 恢复理智值
├─ 恢复游戏状态
├─ 加载当前站点（如果需要）
└─ 重新加入游戏
    │
    ▼
Host: 取消玩家"离线"标记，角色恢复正常
```

#### 6.2 重连时间窗口

| 参数 | 默认值 | 说明 |
|------|--------|------|
| `reconnectTimeout` | 60 秒 | 超过此时间，玩家无法重连 |
| `reconnectGracePeriod` | 10 秒 | 断线后 10 秒内不踢出玩家 |
| `maxReconnectAttempts` | 3 次 | 最大重连尝试次数 |

#### 6.3 断线期间玩家状态

| 状态 | 断线期间行为 | 重连后恢复 |
|------|-------------|-----------|
| 位置 | 冻结在断线位置 | 恢复到断线位置 |
| 理智值 | 暂停变化 | 恢复到断线时的值 |
| 背包 | 保留 | 完全恢复 |
| 存活状态 | 如果断线时存活，保持存活 | 恢复 |
| 异常状态 | 继续推进（Host 控制） | 恢复到当前状态 |
| 实体交互 | 实体不会攻击离线玩家 | 重连后恢复正常交互 |

### 7. 带宽优化

#### 7.1 同步频率分层

| 数据类型 | 同步频率 | 带宽估算（4人房间） |
|----------|---------|-------------------|
| 玩家位置/旋转 | 10 Hz | 4 × 10 × 40B = 1.6 KB/s |
| 实体位置/旋转 | 10 Hz | 3 × 10 × 40B = 1.2 KB/s（假设 3 个实体） |
| 游戏状态 | 状态变更时 | < 0.1 KB/s |
| 异常切换 | 每站 1 次 | < 0.01 KB/s |
| 物品操作 | 事件触发 | < 0.1 KB/s |
| RPC 事件 | 事件触发 | < 0.5 KB/s |
| 语音数据 | Photon Voice 2 | ~16 KB/s（Opus 编码） |
| **总计** | — | **~19.5 KB/s** |

#### 7.2 优化策略

| 策略 | 说明 | 节省量 |
|------|------|--------|
| **距离裁剪** | 只同步视野范围内的实体位置（50m 半径） | ~30% 实体带宽 |
| **变化阈值** | 位置变化 < 0.01m 不发送 | ~20% 位置带宽 |
| **旋转量化** | 旋转压缩为 2 字节（每轴 10 位精度） | ~50% 旋转带宽 |
| **批量发送** | 多个属性变更合并为一次 CustomProperties 更新 | 减少 RPC 开销 |
| **LOD 同步** | 远距离实体降频同步（5 Hz） | ~50% 远距实体带宽 |

### 8. 数据流

```
本地玩家输入
    │
    ▼
PlayerInputSystem
    ├─ 本地应用（立即响应）
    └─ 发送给 Host（RPC Unreliable, 10Hz）
            │
            ▼
        Host 验证
        ├─ 验证通过 → 应用到权威状态
        └─ 验证失败 → 发送修正（RPC Reliable）
                │
                ▼
            权威状态更新
            ├─ PhotonTransformView 同步到所有 Client
            ├─ CustomProperties 更新游戏状态
            └─ RPC 广播事件
                    │
                    ▼
                所有 Client 接收
                ├─ 插值其他玩家/实体位置
                ├─ 更新本地游戏状态
                └─ 响应事件（音效、动画、UI）
```

## 公式

### 1. 位置同步带宽

```
BW_position = N_players × F_sync × S_packet
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| N_players | int | 1–4 | 当前房间玩家数 |
| F_sync | float | 1–30 Hz | 位置同步频率 |
| S_packet | int | 32–64 bytes | 单次位置数据包大小（位置 12B + 旋转 8B + 头部 12B） |
| BW_position | float | unbounded | 位置同步带宽（bytes/s） |

**输出范围**：无上限，但设计目标 < 5 KB/s（不含语音）。

**工作示例**：

- 4 人房间，10 Hz 同步，40B 数据包
- BW_position = 4 × 10 × 40 = 1,600 B/s = 1.6 KB/s

### 2. 实体同步带宽

```
BW_entity = N_entities × F_entity × S_packet
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| N_entities | int | 0–5 | 当前站点活跃实体数（3 种实体各有 1-2 个实例，与实体系统 #4 对齐） |
| F_entity | float | 5–15 Hz | 实体同步频率 |
| S_packet | int | 32–64 bytes | 单次实体数据包大小 |
| BW_entity | float | unbounded | 实体同步带宽（bytes/s） |

**输出范围**：无上限，通过距离裁剪和 LOD 降频控制。

**工作示例**：

- 3 个实体，10 Hz 同步，40B 数据包
- BW_entity = 3 × 10 × 40 = 1,200 B/s = 1.2 KB/s

### 3. 总带宽估算

```
BW_total = BW_position + BW_entity + BW_events + BW_voice
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| BW_position | float | 0–5 KB/s | 位置同步带宽 |
| BW_entity | float | 0–5 KB/s | 实体同步带宽 |
| BW_events | float | 0–2 KB/s | RPC 事件 + CustomProperties |
| BW_voice | float | 16–32 KB/s | Photon Voice 2 语音数据 |
| BW_total | float | unbounded | 总带宽 |

**输出范围**：设计目标 < 50 KB/s（含语音）。

**工作示例**：

- BW_total = 1.6 + 1.2 + 0.5 + 16 = 19.3 KB/s
- 上行带宽（每客户端）≈ BW_total / N_players ≈ 4.8 KB/s（主要是自己的位置 + 语音）

### 4. 插值延迟

```
T_interp = T_buffer × (1 + jitter_factor)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| T_buffer | float | 50–200 ms | 基础缓冲时间 |
| jitter_factor | float | 0–0.5 | 网络抖动补偿系数 |
| T_interp | float | 50–300 ms | 实际插值延迟 |

**输出范围**：50–300ms。低于 50ms 会导致抖动，高于 300ms 感知明显。

**工作示例**：

- T_buffer = 100ms, jitter_factor = 0.2
- T_interp = 100 × (1 + 0.2) = 120ms

### 5. 重连超时判定

```
T_reconnect_deadline = T_disconnect + T_grace_period + T_reconnect_timeout
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| T_disconnect | float | — | 断线发生的 ServerTimestamp |
| T_grace_period | float | 5–30 s | 断线宽限期（不踢出） |
| T_reconnect_timeout | float | 30–120 s | 最大重连等待时间 |
| T_reconnect_deadline | float | — | 重连截止时间 |

**输出范围**：T_disconnect + 35s 到 T_disconnect + 150s。

**工作示例**：

- T_disconnect = 1000s, T_grace_period = 10s, T_reconnect_timeout = 60s
- T_reconnect_deadline = 1000 + 10 + 60 = 1070s
- 玩家必须在 1070s 前完成重连

### 6. 旋转压缩精度

```
angle_quantized = round(angle × (2^bits / 360)) × (360 / 2^bits)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| angle | float | 0–360° | 原始角度 |
| bits | int | 8–16 | 量化位数 |
| angle_quantized | float | 0–360° | 量化后的角度 |

**输出范围**：0–360°，精度取决于 bits。

**工作示例**：

- angle = 127.3°, bits = 10（每轴 10 位，3 轴共 30 位 = 4 字节）
- 量化步长 = 360 / 1024 ≈ 0.35°
- angle_quantized = round(127.3 × 1024 / 360) × 360 / 1024 ≈ 127.27°
- 精度损失 < 0.1°，玩家不可感知

## 边界情况

| # | 场景 | 触发条件 | 处理策略 |
|---|------|---------|---------|
| 1 | **Host 在游戏进行中断线** | Host 网络中断或关闭游戏 | Photon 自动迁移 MasterClient；新 Host 从 Room Properties 恢复游戏状态；所有 Client 显示"正在重新连接..." 2-5 秒 |
| 2 | **所有玩家同时断线** | 服务器问题或网络中断 | Photon Cloud 自动处理；房间保留 30 秒（可配置）；最后重连的玩家成为 Host |
| 3 | **玩家在异常切换瞬间断线** | RPC 发送中途断线 | 重连后从 Room Properties 读取最新 AnomalyState，跳过过渡动画直接应用最终状态 |
| 4 | **玩家在拾取物品请求发出后断线** | Host 收到请求但玩家已断线 | Host 检测到玩家断线后，取消所有待处理的该玩家请求 |
| 5 | **两个玩家同时请求拾取同一物品** | 并发请求 | Host 按接收顺序处理，第一个请求成功，第二个被拒绝（RPC_DenyPickup） |
| 6 | **实体在断线玩家附近** | 玩家断线时实体正在追踪 | Host 将断线玩家从实体目标列表中移除；实体切换到最近的在线玩家 |
| 7 | **Host 迁移期间收到 RPC** | MasterClient 切换期间有未处理的 RPC | Photon 自动缓存 RPC，新 Host 接管后按顺序处理 |
| 8 | **玩家网络延迟 > 1 秒** | 极端网络条件 | 启用激进的位置预测；如果延迟持续 > 2 秒，显示网络警告；如果 > 5 秒，建议断开重连 |
| 9 | **房间满员时玩家尝试加入** | 4 人房间，第 5 人尝试加入 | Photon 自动拒绝；大厅系统显示"房间已满" |
| 10 | **玩家在加载场景时断线** | 场景加载中途断线 | 重连后重新加载当前场景；Host 等待所有玩家加载完成后再推进游戏状态 |
| 11 | **CustomProperties 更新冲突** | 两个 Client 同时更新同一属性 | Photon 以后写入为准（Last Write Wins）；设计上只有 Host 写入 Room Properties 避免冲突 |
| 12 | **重连玩家的版本不一致** | 重连时游戏版本不同 | 连接时检查版本号，不匹配则拒绝连接并提示更新 |
| 13 | **Host 恶意操作** | Host 篡改游戏状态 | MVP 不做反作弊；Phase 2 可加入 Client 侧校验（记录异常操作日志） |
| 14 | **语音连接断开但游戏连接正常** | Photon Voice 2 独立连接断线 | 语音自动重连；游戏不受影响；玩家看到"语音连接中断"提示 |

## 依赖关系

### 上游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 游戏状态管理 #22 | 游戏状态查询（决定是否同步、何时同步） | `GameManager.CurrentState`, `GameManager.IsInState()` |
| 游戏状态管理 #22 | 状态变更事件（同步游戏状态到所有客户端） | `EventBus.Subscribe(GameEvents.StateChanged)` |

### 下游被依赖（本系统被依赖）

| 系统 | 依赖内容 | 事件/接口 |
|------|---------|----------|
| 大厅系统 #19 | 房间创建/加入/退出、玩家准备状态 | `NetworkManager.CreateRoom()`, `JoinRoom()`, `LeaveRoom()` |
| 语音接近聊天 #18 | 玩家位置数据（计算距离衰减） | `NetworkManager.GetPlayerPosition(playerId)` |
| 实体系统 #4 | 实体位置/状态同步、实体目标选择 | `NetworkManager.GetOnlinePlayers()`, `EntitySync` 组件 |
| 队友状态面板 #27 | 玩家状态数据（理智值、存活状态） | `PlayerPropertyKeys`（Custom Properties） |
| 异常切换 #2 | 异常切换 RPC 广播 | `NetworkManager.SendRPC(NetworkRPCs.AnomalySwitch)` |
| 物品系统 | 物品拾取/使用/丢弃的网络同步 | `NetworkManager.SendRPC(NetworkRPCs.RequestPickup)` |

### 接口契约

```csharp
public interface INetworkManager
{
    // === 房间管理 ===
    void CreateRoom(string roomName, NetworkRoomConfig config);
    void JoinRoom(string roomName, string password = "");
    void JoinRandomRoom();
    void LeaveRoom();
    bool IsInRoom { get; }
    bool IsHost { get; }
    int PlayerCount { get; }
    int MaxPlayers { get; }

    // === 玩家查询 ===
    PlayerInfo GetLocalPlayer();
    PlayerInfo[] GetAllPlayers();
    PlayerInfo GetPlayerById(int actorId);
    Vector3 GetPlayerPosition(int actorId);
    bool IsPlayerOnline(int actorId);

    // === 游戏状态 ===
    GameState GetRoomGameState();
    AnomalyState GetRoomAnomalyState();
    string GetCurrentStationId();
    int GetRunSeed();

    // === RPC 发送 ===
    void SendRPC(string rpcName, RpcTarget target, params object[] parameters);
    void SendRPC(string rpcName, int targetPlayer, params object[] parameters);

    // === 事件订阅 ===
    void SubscribeToNetworkEvent(string eventName, Action<object> handler);
    void UnsubscribeFromNetworkEvent(string eventName, Action<object> handler);
}

public struct PlayerInfo
{
    public int ActorId;
    public string PlayerName;
    public bool IsHost;
    public bool IsOnline;
    public bool IsAlive;
    public float Sanity;
    public Vector3 Position;
    public Quaternion Rotation;
    public int[] InventorySlots;
}
```

### 网络事件定义

```csharp
public static class NetworkEvents
{
    // 房间事件
    public const string RoomCreated = "Network.RoomCreated";
    public const string RoomJoined = "Network.RoomJoined";
    public const string RoomLeft = "Network.RoomLeft";
    public const string PlayerJoined = "Network.PlayerJoined";
    public const string PlayerLeft = "Network.PlayerLeft";
    public const string PlayerDisconnected = "Network.PlayerDisconnected";
    public const string PlayerReconnected = "Network.PlayerReconnected";

    // 状态事件
    public const string GameStateSynced = "Network.GameStateSynced";
    public const string HostMigrated = "Network.HostMigrated";

    // 连接事件
    public const string ConnectionLost = "Network.ConnectionLost";
    public const string ConnectionRestored = "Network.ConnectionRestored";
    public const string ReconnectFailed = "Network.ReconnectFailed";
}
```

## 调节旋钮

| 旋钮 | 类型 | 范围 | 默认值 | 影响 |
|------|------|------|--------|------|
| `positionSyncRate` | int | 5–30 Hz | 10 | 位置同步频率。太高→带宽浪费；太低→位置跳变明显 |
| `entitySyncRate` | int | 5–20 Hz | 10 | 实体同步频率。影响实体移动平滑度 |
| `interpolationBufferMs` | float | 50–300 ms | 100 | 插值缓冲时间。太高→延迟感强；太低→抖动明显 |
| `jitterCompensation` | float | 0–0.5 | 0.2 | 网络抖动补偿系数。与 interpolationBufferMs 联动 |
| `positionThreshold` | float | 0.001–0.1 m | 0.01 | 位置变化阈值。低于此值不发送更新 |
| `rotationBitsPerAxis` | int | 8–16 | 10 | 旋转量化位数。精度与带宽的权衡 |
| `reconnectTimeout` | float | 30–120 s | 60 | 重连超时。太短→网络波动就踢出；太长→房间长期占位 |
| `reconnectGracePeriod` | float | 5–30 s | 10 | 断线宽限期。宽限期内不标记玩家为"离线" |
| `maxReconnectAttempts` | int | 1–5 | 3 | 最大重连尝试次数 |
| `entityDistanceCull` | float | 30–100 m | 50 | 实体同步距离裁剪。超出此距离的实体不同步 |
| `entityLODDistance` | float | 20–50 m | 30 | 实体 LOD 降频距离。超出此距离降为 5 Hz 同步 |
| `hostMigrationTimeout` | float | 5–10 s | 5–10 | Host 迁移超时。超过此时间判定 Host 迁移失败（与边界情况描述一致） |
| `roomPersistTimeout` | float | 10–60 s | 30 | 房间保留时间。所有玩家离开后房间保留的时间 |
| `lobbyCountdown` | float | 3–30 s | 5 | 大厅倒计时。所有玩家准备后开始游戏的等待时间 |
| `minPlayersToStart` | int | 1–4 | 2 | 最少玩家数。低于此数无法开始游戏 |
| `packetLossThreshold` | float | 0–0.5 | 0.1 | 丢包率警告阈值。超过此值显示网络警告 |
| `highLatencyThreshold` | float | 200–1000 ms | 500 | 高延迟警告阈值。超过此值显示延迟警告 |

## 视觉/音频需求

### 断线提示

| 状态 | 视觉效果 | 音频效果 |
|------|---------|---------|
| 轻微延迟（150-300ms） | 网络状态图标轻微闪烁（屏幕右上角小图标） | 无 |
| 中等延迟（300-500ms） | 网络状态图标持续显示，颜色变黄 | 无 |
| 高延迟（> 500ms） | 网络状态图标变红 + 屏幕边缘轻微闪烁 | 低频嗡鸣声（暗示不稳定） |
| 正在重新连接 | 屏幕中央显示"正在重新连接..."文字，游戏画面保持可见但略微变暗 | 静电噪音渐入 |
| 连接断开 | 屏幕变暗，中央显示"连接已断开"，提供两个按钮 | 地铁广播中断的"咔嗒"声 |

### 重连提示

| 状态 | 视觉效果 | 音频效果 |
|------|---------|---------|
| 重连成功 | 屏幕从暗渐亮，"已重新连接"文字淡入淡出（2秒） | 地铁广播恢复的"嗡"声 |
| 重连失败 | 屏幕保持暗，显示"无法连接" + 重试/返回菜单按钮 | 持续的静电噪音 |
| 玩家重连加入 | 该玩家角色从半透明渐变为实体（1秒） | 轻微的"嗡"声（类似实体化效果） |

### 玩家离线视觉

| 离线时长 | 视觉表现 | 说明 |
|----------|---------|------|
| 0-5 秒 | 角色原地静止，无特殊效果 | 短暂断线，可能只是卡顿 |
| 5-30 秒 | 角色变为半透明（alpha = 0.5），轻微闪烁 | 暗示"不在这个世界" |
| > 30 秒 | 角色淡出消失（1 秒渐变） | 玩家已离开 |

### Host 迁移视觉

| 阶段 | 视觉效果 | 持续时间 |
|------|---------|---------|
| 检测到 Host 断线 | 屏幕中央显示"正在重新连接主机..." | 0-10 秒 |
| 迁移成功 | 提示消失，游戏继续 | 即时 |
| 迁移失败 | 显示"连接丢失"，提供返回主菜单 | 持续 |

**设计原则**：所有网络状态提示应融入游戏氛围——使用地铁广播中断、静电噪音、灯光闪烁等意象，而非通用的"Loading..."转圈。恐怖游戏的沉浸感不应被技术提示破坏。

## UI 需求

### 网络状态指示器

| UI 元素 | 位置 | 说明 |
|---------|------|------|
| 网络延迟图标 | 屏幕右上角，HUD 区域外 | 3 格信号条：绿（< 150ms）、黄（150-300ms）、红（> 300ms）。仅在延迟 > 150ms 时显示 |
| 丢包率指示 | 网络延迟图标旁边 | 仅在丢包率 > 5% 时显示，红色数字 |
| 玩家连接状态 | 队友状态面板中 | 每个队友名字旁的小图标：绿色圆点（在线）、黄色闪烁（延迟高）、红色圆点（离线） |

### 断线重连 UI

| UI 元素 | 说明 |
|---------|------|
| 重连遮罩层 | 半透明黑色遮罩覆盖游戏画面，中央显示"正在重新连接..." + 动画 |
| 重连进度 | 遮罩层下方显示重连尝试次数："正在重连 (2/3)..." |
| 重连失败面板 | 全屏面板，显示"连接已断开"，两个按钮："重新连接"和"返回主菜单" |
| 版本不匹配提示 | 如果重连时版本不一致，显示"游戏版本不匹配，请更新后重试" |

### 房间管理 UI（与大厅系统 #19 共享）

| UI 元素 | 说明 |
|---------|------|
| 房间信息面板 | 房间名称、当前人数/最大人数、房间密码状态 |
| 玩家列表 | 显示房间内所有玩家名称、准备状态、延迟 |
| 连接状态指示 | 每个玩家旁的连接质量图标 |
| 房间设置面板 | Host 可调整：最大玩家数、密码、可见性 |

### 设计约束

- **不显示具体延迟数字**：只用图标颜色表示质量，避免玩家过度关注技术指标
- **融入游戏氛围**：网络提示使用地铁广播风格的字体和音效，不用通用 UI 样式
- **最小化屏幕占用**：正常游戏时网络指示器几乎不可见，仅在异常时才突出显示
- **不阻断游戏**：轻微延迟不暂停游戏，只有完全断线才显示遮罩层

## 验收标准

| # | 标准 | 验证方法 |
|---|------|---------|
| AC-1 | 4 名玩家可以创建/加入同一个房间，所有玩家看到相同的房间状态 | 多人测试：4 台设备加入同一房间，验证玩家列表、准备状态一致 |
| AC-2 | 玩家位置同步延迟 < 100ms（在正常网络条件下） | 多人测试：Host 和 Client 分别记录玩家位置时间戳，验证差值 < 100ms（与延迟感知表一致：0-50ms 完全无感，50-150ms 轻微延迟，100ms 为可接受上限） |
| AC-3 | 异常切换对所有客户端同步生效（延迟 < 200ms） | 多人测试：Host 触发异常切换，验证所有 Client 在 200ms 内进入相同状态 |
| AC-4 | 物品拾取请求-确认流程正确处理并发请求 | 多人测试：两个玩家同时拾取同一物品，验证只有一个成功，另一个收到拒绝 |
| AC-5 | 玩家断线后 60 秒内重连，恢复完整游戏状态 | 多人测试：玩家断线 → 重连，验证位置、背包、理智值、游戏状态完全恢复 |
| AC-6 | Host 断线后，新 Host 在 10 秒内接管游戏状态 | 多人测试：Host 断线，验证新 Host 恢复游戏状态，其他玩家继续游戏 |
| AC-7 | 带宽使用 < 50 KB/s（4 人房间，含语音） | 网络监控：使用 Photon Stats 监控带宽，验证总量 < 50 KB/s |
| AC-8 | 玩家在游戏进行中加入房间被正确拒绝 | 多人测试：游戏进行中尝试加入，验证收到"游戏已开始"拒绝 |
| AC-9 | 重连玩家看到的异常状态与当前游戏状态一致 | 多人测试：异常切换后玩家重连，验证站点状态为 Abnormal |
| AC-10 | 所有 RPC 在丢包率 10% 条件下仍能正确送达 | 网络模拟：使用 Network Link Conditioner 模拟 10% 丢包，验证 RPC 可靠性 |
| AC-11 | 玩家属性（理智值、存活状态）变更对所有客户端可见 | 多人测试：Host 更新玩家属性，验证所有 Client 收到更新 |
| AC-12 | 语音聊天与游戏网络独立运行，一方断线不影响另一方 | 多人测试：语音断线 → 游戏继续；游戏断线 → 语音继续（如果可能） |

## 开放问题

| # | 问题 | 选项 | 当前倾向 |
|---|------|------|---------|
| Q1 | **是否支持中途加入（Late Join）？** | A) 不支持，游戏开始后锁定房间；B) 支持，新玩家以"旁观者"加入；C) 支持，新玩家从当前站点开始 | A — MVP 锁定房间简化设计；恐怖游戏的完整性需要所有玩家从头经历。Phase 2 可考虑 B |
| Q2 | **Host 迁移时是否暂停游戏？** | A) 暂停，等待迁移完成；B) 继续，其他玩家继续游戏 | A — 暂停 5-10 秒比让 3 个玩家在 Host 迁移期间被实体杀死更好 |
| Q3 | **断线玩家的角色是否可被实体攻击？** | A) 不可，断线玩家角色"消失"；B) 可，角色留在原地可被攻击 | A — 断线已经够惨了，不应该因为网络问题被惩罚 |
| Q4 | **是否支持跨平台联机？** | A) 仅 PC；B) PC + 主机；C) PC + 移动端 | A — MVP 仅 PC；Photon PUN2 本身支持跨平台，但需要额外的输入适配和性能优化 |
| Q5 | **房间列表是否公开？** | A) 公开，所有玩家可见；B) 仅好友可见；C) 仅通过房间名/密码加入 | C — 恐怖游戏适合私密房间，避免陌生人加入破坏氛围。可配合 Steam 好友邀请 |
| Q6 | **是否需要房间内语音（非接近聊天）？** | A) 仅接近聊天；B) 大厅内有全局语音，游戏中仅接近聊天 | B — 大厅需要全局语音讨论策略；游戏中接近聊天增强恐怖感 |
| Q7 | **重连时是否回放断线期间的事件？** | A) 不回放，直接跳到当前状态；B) 简要回放关键事件（异常切换、队友死亡） | A — 回放增加复杂度，且恐怖游戏的"不知道发生了什么"本身是体验的一部分 |
| Q8 | **Host 权限是否可转移（非断线场景）？** | A) 不可，Host 固定；B) Host 可手动转移给其他玩家 | B — Phase 2 实现。Host 可以在大厅转移权限，游戏中不可转移 |
