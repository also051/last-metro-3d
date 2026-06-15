# 大厅系统 (Lobby System) — 系统 #19

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 社交紧张（多人合作准备）、悬疑探索（出发前的最后宁静）
> **层**: Layer 1 — Core（上游：游戏状态管理 #22、多人网络 #17）

## 概述

**大厅系统**是玩家进入恐怖地铁之前的最后安全空间。四名玩家在这里聚集，确认彼此的存在，准备面对即将到来的未知。系统负责房间的创建与加入、玩家的等待与准备、以及从安全的大厅到恐怖的游戏世界之间的那道不可逆的门槛。大厅不只是一个功能界面——它是末班车出发前的站台，荧光灯嗡嗡作响，广播播报着下一班列车的信息，四个人站在空旷的站台上，不知道列车会把他们带向哪里。

**玩家感知**：玩家在大厅中看到三个队友的头像和准备状态，听到队友通过语音聊天讨论策略。当所有人都准备好后，Host 按下"出发"按钮，倒计时开始——5 秒后，屏幕渐暗，地铁车厢的内景涌入视野，游戏正式开始。这个"车门关闭"的时刻是不可逆的：一旦出发，只有到达终点或死在路上。

**Player Fantasy**：你站在地铁站台上，周围是三个和你一样紧张的陌生人。荧光灯在头顶嗡嗡作响，广播里传来模糊的站名。你们通过耳机低声交谈——"我准备好了""等一下，我还在看地图""出发吧"。然后有人按下了按钮，倒计时开始。5、4、3、2、1——车门关闭，列车驶入黑暗的隧道。你最后看了一眼站台上的灯光，然后它消失了。

## 玩家体验

**情感锚点**：大厅是风暴前的宁静——你知道恐怖即将到来，但此刻你还是安全的。这种"即将失去安全"的焦虑感本身就是体验的一部分。

**核心流程**：

1. **创建/加入房间**：玩家从主菜单选择"创建房间"或"加入房间"。创建房间的玩家自动成为 Host，获得房间控制权。加入房间的玩家输入房间名（和可选密码）后进入大厅。
2. **等待队友**：大厅中显示所有已加入玩家的列表。每个玩家的头像旁显示准备状态（未准备/已准备）和网络延迟指示。玩家可以通过全局语音聊天交流。
3. **准备确认**：每个玩家点击"准备"按钮，将自己的状态标记为已准备。准备状态通过 Photon Custom Properties (`PlayerPropertyKeys.IsReady`) 同步到所有客户端。
4. **出发**：Host 在满足最低人数要求后可以发起出发。所有玩家准备就绪时自动触发倒计时（默认 5 秒）。倒计时期间可以取消准备来中止出发。倒计时结束后，游戏状态从 Lobby 切换到 Loading，开始加载游戏场景。

**社交紧张时刻**：

- **等待时的闲聊**：玩家在大厅中通过语音讨论策略、分配角色、互相调侃。这是恐怖游戏前最后的轻松时刻。
- **有人迟迟不准备**：三个玩家都准备好了，第四个人还在犹豫。语音频道里开始出现催促声——"你准备好了吗？""快点啊"。这种社交压力是大厅系统自然产生的。
- **倒计时的紧张感**：Host 按下出发，倒计时开始。5 秒的倒计时不长不短——刚好够你深吸一口气，又不够你改变主意。倒计时的滴答声像末班车的发车铃。
- **取消准备的博弈**：倒计时期间，如果有玩家取消准备，倒计时立即中止。这创造了微妙的社交博弈——你是在认真准备，还是在最后一刻退缩？

**时间预期**：

| 阶段 | 预期时长 | 说明 |
|------|---------|------|
| 创建/加入房间 | 5-15 秒 | 输入房间名，点击加入 |
| 等待队友 | 30 秒 - 5 分钟 | 取决于队友到齐速度 |
| 准备阶段 | 10-60 秒 | 点击准备，等待全员就绪 |
| 倒计时 | 5 秒 | 不可跳过，可取消中止 |
| **总计** | **1-6 分钟** | 从进入大厅到游戏开始 |

## 详细设计

### 1. 核心规则

**设计目标**：基于多人网络系统 #17 的房间管理基础设施，构建完整的房间创建/加入/等待/准备/出发流程。大厅系统是游戏状态从 MainMenu 到 Playing 之间的桥梁。

**核心原则**：

| 原则 | 说明 |
|------|------|
| **Host 权威** | Host 控制房间设置和出发时机；Client 只能控制自己的准备状态 |
| **状态驱动** | 大厅系统监听 GameState 变化，在 Lobby 状态下激活，离开 Lobby 状态时清理 |
| **实时同步** | 所有玩家的准备状态、房间信息通过 Photon 实时同步 |
| **可取消** | 倒计时期间任何玩家取消准备即可中止出发，防止误操作 |
| **恐怖氛围** | 大厅的视觉和音频设计融入地铁站台主题，不是通用的"匹配大厅" |

### 2. 游戏状态集成

**依赖变更**：本设计要求游戏状态管理 #22 在 `GameState` 枚举中添加 `Lobby` 状态。这是对 #22 的扩展，不影响现有状态转换逻辑。

**新增状态转换**：

| 当前状态 | 新增转换到 | 触发条件 |
|----------|-----------|---------|
| `MainMenu` | `Lobby` | 玩家成功创建或加入房间 |
| `Lobby` | `Loading` | Host 发起出发，倒计时结束 |
| `Lobby` | `MainMenu` | 玩家主动离开房间 / Host 关闭房间 / 连接断开 |

**修改后的合法转换表（#22 变更）**：

| 当前状态 | 允许转换到 |
|----------|-----------|
| `MainMenu` | **`Lobby`**, `Loading`, `Quitting` |
| **`Lobby`** | `Loading`, `MainMenu`, `Quitting` |
| `Loading` | `Playing`, `MainMenu`（加载失败回退） |

**状态行为**：

```csharp
// Lobby 状态的 Enter/Exit 回调
{ GameState.Lobby, new StateCallbacks {
    OnEnter = () => {
        // 加载大厅场景（地铁站台）
        SceneManager.LoadSceneAsync("LobbyScene");
        // 启用全局语音聊天
        VoiceChatManager.Instance.SetMode(VoiceMode.Global);
        // 显示大厅 UI
        UIManager.Instance.ShowPanel("LobbyPanel");
    },
    OnExit = () => {
        // 禁用全局语音（游戏内切换为接近聊天）
        VoiceChatManager.Instance.SetMode(VoiceMode.Proximity);
        // 隐藏大厅 UI
        UIManager.Instance.HidePanel("LobbyPanel");
        // 清理大厅状态
        LobbyManager.Instance.Cleanup();
    }
}}
```

### 3. 房间创建

**创建流程**：

```
玩家点击"创建房间"
    │
    ▼
显示房间配置面板
├─ 房间名（默认随机生成，如"地铁_7B"）
├─ 密码（可选）
├─ 最大玩家数（默认 4）
└─ 可见性（默认私密）
    │
    ▼
玩家确认配置
    │
    ▼
调用 NetworkManager.CreateRoom(roomName, config)
    │
    ▼
Photon 创建房间成功
    │
    ▼
设置本地玩家为 Host
    │
    ▼
GameManager.TransitionTo(Lobby)
    │
    ▼
进入大厅场景，显示房间信息
```

**房间配置**（复用 `NetworkRoomConfig`）：

```csharp
public class LobbyRoomConfig
{
    public string RoomName;              // 房间显示名称
    public string Password = "";         // 房间密码（空=无密码）
    public int MaxPlayers = 4;           // 最大玩家数
    public bool IsVisible = false;       // 是否在大厅列表可见（默认私密）
    public float LobbyCountdown = 5f;    // 出发倒计时（秒）
    public int MinPlayersToStart = 2;    // 最少玩家数才能出发
}
```

**默认房间名生成**：

系统从预设的地铁站名列表中随机选取，配合随机编号，生成符合游戏主题的房间名：

```
地铁_7B, 末班_站台3, 隧道_A12, 深夜_站台, 幽灵_列车_04, 地下_通道_8C
```

### 4. 房间加入

**加入方式**：

| 方式 | 说明 | MVP 支持 |
|------|------|---------|
| **房间名搜索** | 输入房间名精确匹配 | 是 |
| **密码验证** | 如果房间有密码，需要输入正确密码 | 是 |
| **好友邀请** | 通过 Steam 好友邀请加入 | 否（Phase 2） |
| **随机加入** | 加入任意可用房间 | 否（恐怖游戏不适合） |

**加入流程**：

```
玩家点击"加入房间"
    │
    ▼
显示加入面板
├─ 房间名输入框
├─ 密码输入框（如果房间需要密码）
└─ "加入"按钮
    │
    ▼
玩家输入房间名，点击加入
    │
    ▼
调用 NetworkManager.JoinRoom(roomName, password)
    │
    ▼
Photon 验证
├─ 房间存在？
├─ 房间未满？
├─ 密码正确？
├─ 游戏未开始？
└─ 版本匹配？
    │
    ├─ 验证通过 → 加入房间
    │       │
    │       ▼
    │   GameManager.TransitionTo(Lobby)
    │       │
    │       ▼
    │   进入大厅场景，同步房间状态
    │
    └─ 验证失败 → 显示错误提示
            ├─ "房间不存在"
            ├─ "房间已满"
            ├─ "密码错误"
            ├─ "游戏已开始"
            └─ "版本不匹配"
```

**房间搜索逻辑**：

```csharp
// 使用 Photon 的 JoinRandomRoom 或 JoinRoom
// 由于采用私密房间模式，不使用随机匹配
// 玩家必须知道房间名才能加入

public void JoinRoom(string roomName, string password)
{
    // 验证输入
    if (string.IsNullOrEmpty(roomName))
    {
        ShowError("请输入房间名");
        return;
    }

    // 尝试加入
    var expectedProperties = new ExitGames.Client.Photon.Hashtable();
    if (!string.IsNullOrEmpty(password))
    {
        expectedProperties["pwd"] = password;
    }

    PhotonNetwork.JoinRoom(roomName);
}
```

### 5. 准备机制

**准备状态定义**：

| 状态 | 值 | 说明 |
|------|---|------|
| 未准备 | `false` | 默认状态，玩家刚加入房间时 |
| 已准备 | `true` | 玩家点击"准备"按钮后 |

**准备状态同步**：

```csharp
// 通过 Photon Player Properties 同步
// 复用 PlayerPropertyKeys.IsReady

public void ToggleReady()
{
    bool newReady = !PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("rdy")
        || !(bool)PhotonNetwork.LocalPlayer.CustomProperties["rdy"];

    var props = new ExitGames.Client.Photon.Hashtable();
    props[PlayerPropertyKeys.IsReady] = newReady;
    PhotonNetwork.LocalPlayer.SetCustomProperties(props);

    // 本地立即更新 UI
    UpdateLocalReadyUI(newReady);

    // 检查是否可以出发
    CheckStartConditions();
}
```

**准备状态监听**：

```csharp
// 所有客户端监听其他玩家的准备状态变化
public override void OnPlayerPropertiesUpdate(Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps)
{
    if (changedProps.ContainsKey(PlayerPropertyKeys.IsReady))
    {
        bool isReady = (bool)changedProps[PlayerPropertyKeys.IsReady];
        UpdatePlayerReadyUI(targetPlayer.ActorNumber, isReady);

        // Host 检查出发条件
        if (PhotonNetwork.IsMasterClient)
        {
            CheckStartConditions();
        }
    }
}
```

### 6. 出发机制

**出发条件**：

| 条件 | 说明 | 检查方 |
|------|------|--------|
| 最低人数 | 房间内在线玩家数 >= `minPlayersToStart` | Host |
| Host 操作 | Host 点击"出发"按钮 | Host |
| 或全员准备 | 所有在线玩家都已准备 | Host（自动触发） |

**出发方式**：

| 方式 | 触发条件 | 说明 |
|------|---------|------|
| **全员准备自动出发** | 所有在线玩家 IsReady = true | 自动触发倒计时 |
| **Host 强制出发** | Host 点击"出发"按钮 | 无视未准备玩家，直接触发倒计时 |

**出发流程**：

```
出发条件满足（全员准备 或 Host 强制出发）
    │
    ▼
Host: 开始倒计时（默认 5 秒）
    │
    ▼
Host → All: RPC_LobbyCountdownStart(countdownDuration)
    │
    ▼
所有客户端显示倒计时 UI
├─ 屏幕中央：大字体倒计时数字
├─ 音效：滴答声（每秒一次）
└─ 氛围：灯光开始闪烁，背景音效渐变
    │
    ▼
倒计时期间检查：
├─ 有玩家取消准备？ → 中止倒计时，Host 发送 RPC_LobbyCountdownCancel
├─ 有玩家断线？ → 检查是否仍满足最低人数，不满足则中止
├─ Host 取消？ → 中止倒计时
└─ 倒计时归零？ → 继续
    │
    ▼
倒计时归零
    │
    ▼
Host: GameManager.TransitionTo(Loading)
    │
    ▼
Host → All: RPC_GameStart(runSeed, stationId)
    │
    ▼
所有客户端：
├─ 生成随机种子（如果 Host 未指定）
├─ 加载游戏场景
├─ 初始化游戏状态
└─ 从 Lobby 转换到 Loading → Playing
```

**倒计时中止规则**：

| 触发 | 结果 | 处理 |
|------|------|------|
| 玩家取消准备 | 倒计时立即停止 | 重置倒计时，等待重新触发 |
| 玩家断线 | 检查人数 | 仍满足最低人数 → 继续；不满足 → 中止 |
| Host 断线 | 倒计时中止 | Photon 自动迁移 Host，新 Host 可重新发起 |
| Host 取消 | 倒计时立即停止 | Host 发送 RPC 中止 |

### 7. 房间退出

**退出场景**：

| 场景 | 处理 |
|------|------|
| 玩家主动离开 | 点击"离开房间"按钮，回到 MainMenu |
| Host 离开 | Host 离开房间，Photon 自动迁移 Host 给下一个玩家 |
| Host 关闭房间 | Host 点击"关闭房间"，所有玩家被踢出，回到 MainMenu |
| 连接断开 | 参考多人网络 #17 的断线重连机制 |

**Host 离开时的处理**：

```
Host 点击"离开房间"
    │
    ▼
Photon 回调 OnMasterClientSwitched(newHost)
    │
    ▼
新 Host 接管房间控制权
├─ 更新本地 Host 标记
├─ 显示"你是新的房主"提示
└─ 启用 Host 专属 UI（出发按钮、踢出按钮）
    │
    ▼
其他玩家看到 Host 变更提示
    │
    ▼
游戏继续在大厅中等待
```

### 8. 玩家踢出

**踢出权限**：仅 Host 可以踢出其他玩家。

**踢出流程**：

```
Host 点击某玩家旁的"踢出"按钮
    │
    ▼
显示确认对话框："确定要踢出 [玩家名] 吗？"
    │
    ▼
Host 确认
    │
    ▼
Host → 目标玩家: RPC_KickPlayer(reason)
    │
    ▼
目标玩家：
├─ 收到踢出通知
├─ 显示"你已被房主踢出"提示
├─ 断开与房间的连接
└─ 回到 MainMenu
    │
    ▼
其他玩家看到"[玩家名] 已被踢出"提示
```

## 公式

### 1. 倒计时触发判定

```
can_start = (online_count >= min_players) AND (all_ready OR host_force)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| online_count | int | 1–4 | 当前房间内在线玩家数 |
| min_players | int | 1–4 | 最少玩家数才能出发（默认 2） |
| all_ready | bool | true/false | 所有在线玩家是否都已准备 |
| host_force | bool | true/false | Host 是否点击了强制出发 |
| can_start | bool | true/false | 是否可以开始倒计时 |

**输出范围**：布尔值，true 或 false。

**工作示例**：

- 场景 1：3 人在线，全部准备 → can_start = (3 >= 2) AND (true OR false) = true
- 场景 2：2 人在线，1 人未准备，Host 未强制 → can_start = (2 >= 2) AND (false OR false) = false
- 场景 3：2 人在线，1 人未准备，Host 强制出发 → can_start = (2 >= 2) AND (false OR true) = true
- 场景 4：1 人在线，已准备 → can_start = (1 >= 2) AND (true OR false) = false（人数不足）

### 2. 倒计时中止判定

```
should_cancel = (any_player_unready) OR (online_count < min_players) OR (host_cancel)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| any_player_unready | bool | true/false | 倒计时期间是否有玩家取消准备 |
| online_count | int | 1–4 | 倒计时期间在线玩家数 |
| min_players | int | 1–4 | 最少玩家数 |
| host_cancel | bool | true/false | Host 是否取消了出发 |
| should_cancel | bool | true/false | 是否应该中止倒计时 |

**输出范围**：布尔值，true 或 false。

**工作示例**：

- 场景 1：倒计时进行中，1 人取消准备 → should_cancel = true OR false OR false = true
- 场景 2：倒计时进行中，1 人断线，剩余 2 人（>= min_players=2）→ should_cancel = false OR false OR false = false
- 场景 3：倒计时进行中，1 人断线，剩余 1 人（< min_players=2）→ should_cancel = false OR true OR false = true

### 3. 房间可用性判定

```
room_available = room_exists AND (player_count < max_players) AND password_match AND NOT game_started AND version_match
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| room_exists | bool | true/false | 房间是否存在于 Photon 服务器 |
| player_count | int | 0–4 | 当前房间内玩家数 |
| max_players | int | 1–4 | 房间最大玩家数 |
| password_match | bool | true/false | 输入的密码是否匹配（无密码房间始终为 true） |
| game_started | bool | true/false | 游戏是否已开始（已开始的房间不可加入） |
| version_match | bool | true/false | 客户端版本是否匹配 |
| room_available | bool | true/false | 房间是否可加入 |

**输出范围**：布尔值，true 或 false。

**工作示例**：

- 场景 1：房间存在，3/4 人，密码正确，游戏未开始 → room_available = true AND (3 < 4) AND true AND NOT false AND true = true
- 场景 2：房间存在，4/4 人 → room_available = true AND (4 < 4) AND ... = false（房间已满）
- 场景 3：房间存在，密码错误 → room_available = true AND ... AND false AND ... = false

## 边界情况

| # | 场景 | 触发条件 | 处理策略 |
|---|------|---------|---------|
| 1 | **Host 在倒计时期间断线** | Host 网络中断或关闭游戏 | 倒计时立即中止；Photon 自动迁移 Host；新 Host 接管房间控制权；其他玩家看到"房主已变更"提示 |
| 2 | **最后一个玩家离开房间** | 房间内只剩 1 人，该玩家离开 | Photon 自动关闭空房间；玩家回到 MainMenu |
| 3 | **玩家在倒计时最后一秒取消准备** | 玩家在倒计时 1 秒时取消准备 | 倒计时立即中止，重置为 0；所有玩家看到"出发已取消"提示；需要重新全员准备或 Host 再次强制出发 |
| 4 | **玩家在大厅中断线** | 玩家网络中断 | 参考多人网络 #17 的断线重连机制；如果重连成功，玩家回到大厅，准备状态保留；如果重连失败，玩家从房间移除 |
| 5 | **两个玩家同时加入同一房间** | 房间只剩 1 个空位，2 人同时点击加入 | Photon 处理并发：先到者成功加入，后到者收到"房间已满"错误 |
| 6 | **玩家加入时游戏已开始但尚未进入 Playing** | 玩家在倒计时进行中加入 | 房间应标记为 `IsOpen = false`（倒计时开始时关闭），新玩家收到"游戏已开始"错误 |
| 7 | **Host 踢出正在准备的玩家** | Host 在倒计时期间踢出已准备的玩家 | 踢出操作中止倒计时；检查剩余人数是否满足最低要求；如果满足，等待重新触发 |
| 8 | **房间名包含特殊字符** | 玩家输入房间名包含 Photon 不支持的字符 | 在客户端验证房间名，拒绝非法字符，显示"房间名只能包含中文、英文、数字和下划线" |
| 9 | **密码暴力破解** | 玩家反复尝试错误密码 | 客户端限制：同一房间 5 次密码错误后，该房间 60 秒内不可再尝试加入 |
| 10 | **大厅场景加载失败** | LobbyScene 加载超时或错误 | 参考游戏状态管理 #22 的 Loading 失败处理：自动回退到 MainMenu，显示错误提示 |
| 11 | **玩家快速进出房间** | 玩家反复加入/离开房间 | 每次离开后 3 秒冷却期，防止恶意刷屏 |
| 12 | **全员准备但 Host 不出发** | 所有玩家准备完毕但 Host 不点击出发 | 全员准备时自动触发倒计时（默认行为），Host 无需手动操作 |

## 依赖关系

### 上游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 游戏状态管理 #22 | Lobby 状态定义、状态转换 | `GameManager.TransitionTo(GameState.Lobby)`, `GameManager.IsInState(GameState.Lobby)` |
| 游戏状态管理 #22 | 状态变更事件 | `EventBus.Subscribe(GameEvents.StateChanged)` |
| 多人网络 #17 | 房间创建/加入/退出 | `NetworkManager.CreateRoom()`, `JoinRoom()`, `LeaveRoom()` |
| 多人网络 #17 | 玩家属性同步 | `PlayerPropertyKeys.IsReady` (Custom Properties) |
| 多人网络 #17 | 网络事件 | `NetworkEvents.PlayerJoined`, `PlayerLeft`, `HostMigrated` |
| 多人网络 #17 | RPC 通信 | `NetworkRPCs.PlayerReady`, `NetworkRPCs.GameStart` |
| 多人网络 #17 | 房间配置 | `NetworkRoomConfig` (LobbyCountdown, MinPlayersToStart) |

### 下游被依赖（本系统被依赖）

| 系统 | 依赖内容 | 事件/接口 |
|------|---------|----------|
| 菜单系统 #28 | 大厅 UI 面板显示/隐藏 | `LobbyEvents.LobbyEntered`, `LobbyExited` |
| 语音接近聊天 #18 | 语音模式切换（大厅全局 → 游戏接近） | `VoiceChatManager.SetMode()` |
| 单局流程 #23 | 游戏开始信号 | `LobbyEvents.GameStarted` (携带 runSeed, stationId) |
| 队友状态面板 #27 | 大厅中的玩家列表 | `LobbyManager.GetAllPlayers()` |

### 接口契约

```csharp
public interface ILobbyManager
{
    // === 房间管理 ===
    void CreateRoom(LobbyRoomConfig config);
    void JoinRoom(string roomName, string password = "");
    void LeaveRoom();
    void KickPlayer(int actorId);
    void CloseRoom();

    // === 准备机制 ===
    void ToggleReady();
    void ForceStart();  // Host only

    // === 状态查询 ===
    bool IsInLobby { get; }
    bool IsHost { get; }
    bool IsLocalReady { get; }
    bool AreAllReady { get; }
    int OnlinePlayerCount { get; }
    int MinPlayersToStart { get; }

    // === 玩家查询 ===
    LobbyPlayerInfo[] GetAllPlayers();
    LobbyPlayerInfo GetLocalPlayer();
    LobbyPlayerInfo GetPlayerById(int actorId);
}

public struct LobbyPlayerInfo
{
    public int ActorId;
    public string PlayerName;
    public bool IsHost;
    public bool IsReady;
    public bool IsOnline;
    public int PingMs;  // 网络延迟
}

public class LobbyRoomConfig
{
    public string RoomName;
    public string Password = "";
    public int MaxPlayers = 4;
    public bool IsVisible = false;
    public float LobbyCountdown = 5f;
    public int MinPlayersToStart = 2;
}

// 大厅事件定义
public static class LobbyEvents
{
    public const string LobbyEntered = "Lobby.Entered";
    public const string LobbyExited = "Lobby.Exited";
    public const string PlayerReadyChanged = "Lobby.PlayerReadyChanged";
    public const string CountdownStarted = "Lobby.CountdownStarted";
    public const string CountdownCancelled = "Lobby.CountdownCancelled";
    public const string GameStarted = "Lobby.GameStarted";
    public const string PlayerKicked = "Lobby.PlayerKicked";
    public const string RoomClosed = "Lobby.RoomClosed";
    public const string HostChanged = "Lobby.HostChanged";
}
```

### 新增 RPC 定义

```csharp
// 大厅系统新增的 RPC（添加到 NetworkRPCs）
public static class NetworkRPCs
{
    // ... 现有 RPC ...

    // === 大厅系统 ===
    public const string LobbyCountdownStart = "RPC_LobbyCountdownStart";   // 倒计时开始
    public const string LobbyCountdownCancel = "RPC_LobbyCountdownCancel"; // 倒计时取消
    public const string KickPlayer = "RPC_KickPlayer";                     // 踢出玩家
    public const string GameStart = "RPC_GameStart";                       // 游戏开始（已在 #17 中定义）
}
```

## 调节旋钮

| 旋钮 | 类型 | 范围 | 默认值 | 影响 |
|------|------|------|--------|------|
| `lobbyCountdown` | float | 3–30 s | 5 | 出发倒计时长度。太短→玩家来不及反应；太长→等待焦虑 |
| `minPlayersToStart` | int | 1–4 | 2 | 最少玩家数。太低→单人游戏体验差；太高→匹配困难 |
| `maxPlayers` | int | 1–4 | 4 | 房间最大人数。固定为 4，不可调节（游戏设计决定） |
| `roomNameMaxLength` | int | 4–20 | 12 | 房间名最大长度。太短→命名受限；太长→UI 显示问题 |
| `passwordMaxLength` | int | 0–16 | 8 | 密码最大长度。0=禁用密码功能 |
| `joinCooldown` | float | 0–10 s | 3 | 离开房间后的加入冷却。防止恶意刷屏 |
| `passwordAttemptLimit` | int | 1–10 | 5 | 密码错误尝试次数上限。超过后锁定 60 秒 |
| `passwordLockoutDuration` | float | 30–300 s | 60 | 密码错误锁定时长 |
| `autoReadyOnAllJoin` | bool | — | false | 全员到齐后是否自动标记为准备。减少操作但降低控制感 |
| `countdownTickVolume` | float | 0–1 | 0.7 | 倒计时滴答声音量 |
| `lobbyIdleTimeout` | float | 5–30 min | 10 | 大厅空闲超时。超过此时间无人操作，自动关闭房间 |

## 视觉/音频需求

### 大厅场景

**场景主题**：地铁站台——深夜，空旷，荧光灯嗡嗡作响。

**环境细节**：

| 元素 | 视觉效果 | 说明 |
|------|---------|------|
| 站台 | 地铁站台环境，有长椅、柱子、站名标识 | 3D 场景，玩家角色以第一人称视角站立 |
| 荧光灯 | 头顶荧光灯轻微闪烁，投射不均匀的光线 | 暗示不稳定性，为恐怖氛围做铺垫 |
| 广告牌 | 墙壁上有褪色的地铁广告 | 环境叙事元素，可包含游戏提示 |
| 地图 | 墙壁上有地铁线路图，显示"末班车"路线 | 游戏内道具的预览 |
| 列车轨道 | 站台下方的黑暗隧道 | 视觉焦点，暗示即将到来的旅程 |
| 时钟 | 站台上方的时钟，显示当前时间 | 倒计时时钟可以替换为游戏内时钟 |

**氛围效果**：

| 效果 | 触发条件 | 说明 |
|------|---------|------|
| 荧光灯闪烁 | 始终 | 随机间隔（5-15 秒）轻微闪烁，持续 0.1-0.3 秒 |
| 广播播报 | 玩家加入/离开时 | 地铁广播风格："列车即将到站，请注意安全" |
| 背景环境音 | 始终 | 低频嗡鸣 + 远处列车行驶声 + 偶尔的金属摩擦声 |
| 倒计时氛围 | 倒计时进行中 | 灯光逐渐变暗，环境音效渐变，广播播报"列车即将发车" |
| 出发瞬间 | 倒计时归零 | 屏幕渐暗，车门关闭声，列车启动的震动感 |

### 音频设计

| 音效 | 触发时机 | 说明 |
|------|---------|------|
| 大厅 BGM | 进入大厅 | 低沉的环境音乐，带有地铁站台的氛围感 |
| 玩家加入音效 | 新玩家加入房间 | 地铁广播："乘客已上车"（轻微失真） |
| 玩家离开音效 | 玩家离开房间 | 地铁广播："乘客已下车" |
| 准备音效 | 玩家点击准备 | 清脆的"叮"声（类似地铁刷卡声） |
| 取消准备音效 | 玩家取消准备 | 低沉的"嘟"声 |
| 倒计时滴答声 | 倒计时进行中 | 每秒一次的滴答声，逐渐加快 |
| 倒计时中止音效 | 倒计时被中止 | 刺耳的刹车声 |
| 出发音效 | 倒计时归零 | 车门关闭声 + 列车启动声 + 隧道风声 |
| 错误提示音 | 操作失败 | 低沉的蜂鸣声 |
| 踢出音效 | 玩家被踢出 | 地铁广播："请下车"（带有静电噪音） |

## UI 需求

### 大厅主界面

```
┌─────────────────────────────────────────────────────┐
│  ┌─────────────────────────────────────────────┐    │
│  │  房间名：地铁_7B                    [设置]  │    │
│  │  房主：玩家A  |  人数：2/4  |  延迟：45ms  │    │
│  └─────────────────────────────────────────────┘    │
│                                                     │
│  ┌─────────────────────────────────────────────┐    │
│  │  玩家列表                                    │    │
│  │  ┌───────────────────────────────────────┐  │    │
│  │  │ 👤 玩家A (房主)    [已准备]  ● 32ms   │  │    │
│  │  │ 👤 玩家B           [已准备]  ● 45ms   │  │    │
│  │  │ 👤 玩家C           [未准备]  ● 78ms   │  │    │
│  │  │ 👤 空位            —                  │  │    │
│  │  └───────────────────────────────────────┘  │    │
│  └─────────────────────────────────────────────┘    │
│                                                     │
│  ┌─────────────────────────────────────────────┐    │
│  │  语音聊天状态：已连接                        │    │
│  │  🎤 玩家A ■■■■■□□  玩家B ■■□□□□□  玩家C ■■■□□□ │
│  └─────────────────────────────────────────────┘    │
│                                                     │
│  ┌──────────┐  ┌──────────┐  ┌──────────────────┐  │
│  │ [准备]   │  │ [离开]   │  │ [出发] (仅房主)  │  │
│  └──────────┘  └──────────┘  └──────────────────┘  │
│                                                     │
│           按住 Tab 查看房间信息                      │
└─────────────────────────────────────────────────────┘
```

### UI 元素清单

| UI 元素 | 位置 | 说明 | 交互 |
|---------|------|------|------|
| **房间信息栏** | 顶部 | 显示房间名、房主、人数、延迟 | 只读 |
| **玩家列表** | 中央 | 4 个玩家槽位，显示头像、名字、准备状态、延迟 | 点击玩家可查看详细信息 |
| **准备按钮** | 底部左侧 | 切换准备状态 | 点击切换：已准备 ↔ 未准备 |
| **离开按钮** | 底部中间 | 离开房间 | 点击后确认对话框 |
| **出发按钮** | 底部右侧 | 仅 Host 可见，发起出发 | 点击开始倒计时 |
| **踢出按钮** | 玩家列表中 | 仅 Host 可见，每个其他玩家旁 | 点击后确认对话框 |
| **语音状态** | 底部 | 显示语音连接状态和各玩家音量 | 只读 |
| **房间设置** | 顶部右侧 | Host 可调整房间设置 | 点击展开设置面板 |
| **倒计时** | 屏幕中央 | 倒计时进行时覆盖显示 | 只读，显示剩余秒数 |

### 倒计时 UI

```
┌─────────────────────────────────────┐
│                                     │
│                                     │
│           列车即将发车              │
│                                     │
│              ┌─────┐                │
│              │  3  │                │
│              └─────┘                │
│                                     │
│        按 [准备] 取消出发           │
│                                     │
│                                     │
└─────────────────────────────────────┘
```

### 错误提示 UI

| 错误类型 | 显示方式 | 持续时间 |
|---------|---------|---------|
| 房间不存在 | 屏幕中央红色文字 + 错误音效 | 3 秒 |
| 房间已满 | 屏幕中央红色文字 + 错误音效 | 3 秒 |
| 密码错误 | 密码输入框变红 + 错误音效 | 3 秒 |
| 密码锁定 | 屏幕中央红色文字 + 锁定倒计时 | 锁定期间持续显示 |
| 游戏已开始 | 屏幕中央红色文字 + 错误音效 | 3 秒 |
| 版本不匹配 | 屏幕中央红色文字 + 错误音效 | 持续显示直到关闭 |
| 你已被踢出 | 全屏面板 + 错误音效 | 点击确认后关闭 |

### 房间创建 UI

```
┌─────────────────────────────────────┐
│         创建房间                     │
│                                     │
│  房间名：[地铁_7B          ]  [随机] │
│  密码：  [        ]（可选）         │
│  最大人数：[4] ▼                    │
│  可见性：  [私密] ▼                 │
│                                     │
│  ┌──────────┐  ┌──────────┐        │
│  │ [创建]   │  │ [取消]   │        │
│  └──────────┘  └──────────┘        │
└─────────────────────────────────────┘
```

### 房间加入 UI

```
┌─────────────────────────────────────┐
│         加入房间                     │
│                                     │
│  房间名：[            ]             │
│  密码：  [        ]（如果需要）     │
│                                     │
│  ┌──────────┐  ┌──────────┐        │
│  │ [加入]   │  │ [取消]   │        │
│  └──────────┘  └──────────┘        │
└─────────────────────────────────────┘
```

## 验收标准

| # | 标准 | 验证方法 |
|---|------|---------|
| AC-1 | 玩家可以创建房间，房间名正确显示，自己成为 Host | 单人测试：创建房间，验证房间名显示、Host 标记、UI 元素（出发按钮、踢出按钮可见） |
| AC-2 | 玩家可以通过房间名加入已有房间 | 两人测试：一人创建房间，另一人输入房间名加入，验证玩家列表更新 |
| AC-3 | 玩家可以切换准备状态，状态同步到所有客户端 | 两人测试：一人点击准备，验证另一人的 UI 同步更新准备状态 |
| AC-4 | 全员准备后自动触发倒计时，倒计时结束后游戏开始 | 四人测试：全员准备，验证倒计时显示、倒计时结束后 GameState 从 Lobby 变为 Loading |
| AC-5 | 倒计时期间玩家取消准备，倒计时中止 | 三人测试：全员准备触发倒计时，一人取消准备，验证倒计时停止 |
| AC-6 | Host 可以强制出发，无视未准备玩家 | 三人测试：2 人准备、1 人未准备，Host 点击出发，验证倒计时开始 |
| AC-7 | Host 可以踢出其他玩家，被踢出者回到主菜单 | 两人测试：Host 踢出另一玩家，验证被踢出者收到提示并回到 MainMenu |
| AC-8 | 密码正确才能加入有密码的房间 | 两人测试：创建带密码房间，用错误密码加入（失败），用正确密码加入（成功） |
| AC-9 | 房间已满时新玩家收到"房间已满"错误 | 四人测试：房间已满（4人），第5台设备尝试加入，验证错误提示。测试方法：使用 4 台设备 + 1 台额外设备，或使用 Photon 模拟器 |
| AC-10 | Host 离开后新 Host 接管，房间继续运作 | 三人测试：Host 离开，验证新 Host 标记、出发按钮转移到新 Host |
| AC-11 | 密码错误 5 次后锁定 60 秒 | 测试：连续输入 5 次错误密码，验证锁定提示和锁定时长 |
| AC-12 | 大厅场景正确加载，地铁站台环境可见 | 视觉测试：进入大厅，验证 3D 场景、荧光灯、广播音效 |

## 开放问题

| # | 问题 | 选项 | 当前倾向 |
|---|------|------|---------|
| Q1 | **大厅是否需要独立的 GameState.Lobby 状态？** | A) 需要，添加到 #22 的枚举中；B) 不需要，嵌入 MainMenu 或 Loading 中 | A — 独立状态使大厅生命周期清晰，便于其他系统（语音、UI）响应。需要修改 #22 的 GameState 枚举 |
| Q2 | **大厅场景是否为 3D 地铁站台？** | A) 是，第一人称 3D 站台；B) 否，纯 2D UI 界面；C) 3D 站台但玩家不可移动 | C — 玩家以第一人称视角站在站台上，可以环顾四周但不能移动。MVP 最简方案 |
| Q3 | **倒计时是否可以跳过？** | A) 不可以，固定 5 秒；B) Host 可以跳过；C) 所有玩家可以投票跳过 | A — 5 秒倒计时是情感缓冲，跳过会削弱"出发"的仪式感 |
| Q4 | **大厅中是否显示玩家角色模型？** | A) 是，显示 3D 角色模型；B) 否，仅显示头像和名字 | B — MVP 无角色选择系统，所有玩家外观相同，显示 3D 模型无意义 |
| Q5 | **房间名是否支持中文？** | A) 支持；B) 仅英文+数字 | A — 中文房间名更符合中国玩家习惯，Photon 支持 UTF-8 |
| Q6 | **大厅空闲超时如何处理？** | A) 超时后自动关闭房间；B) 超时后发送提醒，不自动关闭；C) 无超时 | A — 防止玩家忘记关闭房间。默认 10 分钟空闲超时 |
| Q7 | **被踢出的玩家是否可以重新加入同一房间？** | A) 可以；B) 不可以，永久封禁；C) 冷却期后可以加入 | C — 30 秒冷却期后可以重新加入，防止误踢导致无法恢复 |
| Q8 | **大厅中是否支持文字聊天？** | A) 支持；B) 仅语音聊天 | B — MVP 仅语音聊天，符合恐怖游戏的沉浸感。文字聊天破坏氛围 |
