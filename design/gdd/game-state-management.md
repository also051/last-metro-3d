# 游戏状态管理系统 (Game State Management)

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 所有支柱的基础设施

## 概述

**游戏状态管理系统**是末班地铁的核心基础设施，管理整个游戏从启动到结束的生命周期。它由两层组成：

**数据层**：一个有限状态机（FSM），定义游戏的所有合法状态及状态之间的转换规则。每个状态对应一个游戏阶段，每个转换由特定事件触发。其他系统通过查询当前状态来决定自身行为（例如，实体系统只在 `Playing` 状态下更新 AI，菜单系统只在 `Menu` 状态下显示 UI）。

**玩家感知层**：玩家看到的是一个流畅的体验流——启动游戏后进入主菜单，创建或加入房间，进入地铁车厢开始探索，完成或失败后看到结算画面，然后返回菜单或继续下一局。状态转换伴随着场景切换、UI 过渡和音效变化，让玩家始终清楚自己"在哪里"。

这个系统不存在，游戏就无法运转——它是所有其他系统的时钟和舞台。

## 玩家体验

**情感锚点**：每次状态转换像末班列车驶向下一站——你无法下车，只能向前进入更黑暗的站点。

**核心时刻**：大厅倒计时归零的那一刻。四名玩家沉默，灯光闪烁，屏幕渐暗，地铁车厢内部突然涌入视野——荧光灯嗡鸣、刹车声、车门关闭。这个不可逆的"车门关闭"时刻就是游戏的情感宣言：一旦出发，只有到达终点或死在路上。

**状态即站点**：
- **Menu** = 入站闸机——你还站在安全的地面
- **Lobby** = 站台等待——最后的安全空间，列车即将到站
- **Playing** = 列车行驶——隧道吞没你，无法回头
- **GameOver** = 到站下车——但站台不对，下一班车还在等你
- **Victory** = 终点站——终于逃出

**彩蛋**：GameOver 后返回主菜单时，有小概率（~10%）菜单出现轻微异常——站名闪烁、地图上多了不存在的线路、背景音效微弱失真。这是对"恐怖渗入界面"概念的致敬，不作为核心设计，实现成本极低（随机替换几个 UI 元素）。

## 详细设计

### 核心规则

**设计目标**：构建一个基于事件驱动的有限状态机（FSM），用于管理游戏全局生命周期。采用 C# 枚举定义状态、状态机类管理转换逻辑，由 GameManager 单例持有并对外提供服务。

**核心原则**：

| 原则 | 说明 |
|------|------|
| **单一激活状态** | 任意时刻仅有一个全局状态处于激活状态，无并行状态 |
| **事件驱动转换** | 状态转换由事件触发，不依赖轮询（Update 检查） |
| **合法转换表** | 仅预定义的转换路径被允许，非法请求被拒绝并记录警告 |
| **原子性** | 状态转换是原子操作：Exit 回调 -> 状态切换 -> Enter 回调，不可被中断 |
| **幂等性** | 对当前已激活的状态重复发送"进入该状态"事件不会产生副作用 |

**状态枚举定义**：

```csharp
public enum GameState
{
    None,           // 初始占位，不应作为运行时状态
    MainMenu,       // 主菜单
    Loading,        // 加载场景/资源
    Lobby,          // 大厅 — 创建/加入房间，等待其他玩家，最后的安全空间
    Playing,        // 游戏进行中
    Paused,         // 暂停
    Inventory,      // 背包/菜单界面（游戏暂停叠加层）
    Cutscene,       // 过场动画
    GameOver,       // 游戏结束（失败）
    Victory,        // 胜利
    Credits,        // 制作人员名单
    Quitting        // 正在退出
}
```

**事件定义**：

```csharp
public static class GameEvents
{
    // 状态请求事件（外部系统发起）
    public const string RequestMainMenu  = "Game.RequestMainMenu";
    public const string RequestPlay      = "Game.RequestPlay";
    public const string RequestPause     = "Game.RequestPause";
    public const string RequestResume    = "Game.RequestResume";
    public const string RequestInventory = "Game.RequestInventory";
    public const string RequestCutscene  = "Game.RequestCutscene";
    public const string RequestGameOver  = "Game.RequestGameOver";
    public const string RequestVictory   = "Game.RequestVictory";
    public const string RequestCredits   = "Game.RequestCredits";
    public const string RequestQuit      = "Game.RequestQuit";

    // 状态生命周期事件（状态机内部发出，供其他系统订阅）
    public const string StateEntered     = "Game.StateEntered";
    public const string StateExited      = "Game.StateExited";
    public const string StateChanged     = "Game.StateChanged";  // 携带 PreviousState, NewState
}
```

### 状态与转换

**合法转换表**：

| 当前状态 | 允许转换到 |
|----------|-----------|
| `None` | `MainMenu` |
| `MainMenu` | `Loading`, `Quitting` |
| `Loading` | `Playing`, `MainMenu`（加载失败回退） |
| `Playing` | `Paused`, `Inventory`, `Cutscene`, `GameOver`, `Victory`, `Quitting` |
| `Paused` | `Playing`, `MainMenu`, `Quitting` |
| `Inventory` | `Playing`, `Paused` |
| `Cutscene` | `Playing`, `MainMenu`（过场结束返回菜单） |
| `GameOver` | `MainMenu`, `Loading`（重新开始）, `Quitting` |
| `Victory` | `Credits`, `MainMenu`, `Quitting` |
| `Credits` | `MainMenu`, `Quitting` |
| `Quitting` | （无，终态） |

**状态行为注册**：每个状态关联 Enter / Exit 回调，通过字典注册而非继承：

```csharp
public class StateCallbacks
{
    public Action OnEnter;
    public Action OnExit;
}

// 注册示例（在 GameManager 初始化时）
_stateCallbacks = new Dictionary<GameState, StateCallbacks>
{
    { GameState.Playing, new StateCallbacks {
        OnEnter = () => { Time.timeScale = 1f; AudioListener.pause = false; },
        OnExit  = () => { /* 保存检查点等 */ }
    }},
    { GameState.Paused, new StateCallbacks {
        OnEnter = () => { Time.timeScale = 0f; AudioListener.pause = true; },
        OnExit  = () => { /* 清除暂停 UI */ }
    }},
    { GameState.Loading, new StateCallbacks {
        OnEnter = () => { SceneManager.LoadSceneAsync(_pendingSceneName); },
        OnExit  = () => { /* 隐藏加载界面 */ }
    }},
    // ... 其他状态
};
```

**状态转换流程**：

```
外部事件到达
    │
    ▼
检查：是否同一状态？ ── 是 ──> 静默忽略（幂等）
    │ 否
    ▼
检查：转换是否合法？ ── 否 ──> Debug.LogWarning，拒绝
    │ 是
    ▼
_isTransitioning = true（防止重入）
    │
    ▼
执行 OnExit（旧状态）
    │
    ▼
更新 _currentState
    │
    ▼
发布 StateExited + StateChanged 事件
    │
    ▼
执行 OnEnter（新状态）
    │
    ▼
发布 StateEntered 事件
_isTransitioning = false
```

### 与其他系统的交互

**GameManager 单例结构**：

```csharp
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private GameState _currentState = GameState.None;
    private GameState _previousState = GameState.None;
    private bool _isTransitioning = false;
    private Dictionary<GameState, StateCallbacks> _stateCallbacks;
    private Dictionary<GameState, HashSet<GameState>> _transitions;

    public GameState CurrentState => _currentState;
    public GameState PreviousState => _previousState;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        InitializeTransitions();
        RegisterCallbacks();
        BindEvents();
    }

    public bool TransitionTo(GameState newState)
    {
        if (newState == _currentState) return true; // 幂等
        if (_isTransitioning) { Debug.LogWarning(...); return false; }
        if (!IsLegalTransition(_currentState, newState)) { Debug.LogWarning(...); return false; }

        _isTransitioning = true;
        _previousState = _currentState;

        // Exit -> Switch -> Events -> Enter
        if (_stateCallbacks.TryGetValue(_currentState, out var exitCb)) exitCb.OnExit?.Invoke();
        EventBus.Publish(GameEvents.StateExited, new StateEventData(_currentState));
        _currentState = newState;
        EventBus.Publish(GameEvents.StateChanged, new StateChangeData(_previousState, _currentState));
        if (_stateCallbacks.TryGetValue(_currentState, out var enterCb)) enterCb.OnEnter?.Invoke();
        EventBus.Publish(GameEvents.StateEntered, new StateEventData(_currentState));

        _isTransitioning = false;
        return true;
    }

    public bool IsInState(GameState state) => _currentState == state;
    public bool CanTransitionTo(GameState target) => /* 检查转换表 */;
}
```

**事件总线接口**：

```csharp
public static class EventBus
{
    private static readonly Dictionary<string, List<Action<object>>> _subscribers = new();

    public static void Subscribe(string eventName, Action<object> handler) { ... }
    public static void Unsubscribe(string eventName, Action<object> handler) { ... }
    // 注意：EventBus.Publish 必须在主线程调用。Unity API 不是线程安全的，
    // 如果从工作线程调用 Publish，需要先调度到主线程（如使用 UnityMainThreadDispatcher）。
    public static void Publish(string eventName, object data = null)
    {
        // 迭代副本，防止在回调中修改集合
        foreach (var handler in list.ToArray())
            handler.Invoke(data);
    }
}
```

**下游系统订阅**：

| 系统 | 订阅事件 | 行为 |
|------|---------|------|
| UIManager | `StateChanged` | 根据新状态切换 UI 面板（菜单/HUD/暂停面板/背包） |
| AudioManager | `StateChanged` | 切换背景音乐，暂停/恢复音效 |
| InputManager | `StateChanged` | Playing 时启用游戏输入；Paused/Inventory 时仅允许 UI 输入 |
| SaveSystem | `StateExited(Playing)` | 自动保存检查点 |
| SceneManager | `StateEntered(Loading)` | 触发异步场景加载 |
| PauseMenu | 发布 `RequestResume` | 用户按 ESC 恢复游戏 |

**典型交互序列 — 玩家按 ESC 暂停游戏**：

```
InputManager (检测到 ESC 键)
    → EventBus.Publish(RequestPause)
    → GameManager.TransitionTo(Paused)
        ├─ Exit Playing: SaveSystem 自动保存
        ├─ StateChanged → UIManager 显示暂停面板
        │                → AudioManager 暂停 BGM
        │                → InputManager 禁用游戏输入
        └─ Enter Paused: Time.timeScale = 0
```

## 公式

本系统无数学公式。游戏状态管理是纯逻辑 FSM，不涉及数值计算。

## 边界情况

| # | 边界情况 | 触发条件 | 处理策略 |
|---|---------|---------|---------|
| 1 | **转换期间的重入请求** | OnEnter/OnExit 回调中发布新的状态请求事件 | `_isTransitioning` 标志位拒绝，打印警告日志 |
| 2 | **幂等转换** | 当前已是 Playing，再次收到 RequestPlay | 直接返回 `true`，不触发回调，不发布事件 |
| 3 | **非法转换** | 当前 Loading，收到 RequestPause（不在转换表中） | 返回 `false`，打印 `LogWarning`，状态不变 |
| 4 | **Loading 场景加载失败** | `SceneManager.LoadSceneAsync` 回调错误 | OnEnter 中注册失败回调，自动回退到 `MainMenu`。失败时显示错误 UI（简短提示文本 + 自动回退倒计时 3 秒后回到 MainMenu） |
| 5 | **Quitting 终态** | 进入 Quitting 后收到任何事件 | Quitting 的转换集为空，所有请求被拒绝；OnEnter 中调用 `Application.Quit()` |
| 6 | **单例重复实例** | 场景切换时 GameManager 被重复创建 | Awake 中检测 `Instance != null`，销毁多余实例 |
| 7 | **事件订阅内存泄漏** | 系统销毁时未取消订阅 | 提供 `Unsubscribe`；系统在 `OnDestroy` 中调用 |
| 8 | **Time.timeScale 恢复** | 从 Paused 转到 Playing 时 timeScale 未恢复 | 在 Playing 的 OnEnter 中强制 `Time.timeScale = 1f`（防御性编程） |
| 9 | **快速连续切换** | 玩家极快地按 ESC 两次 | 第二次事件到达时若仍在转换中则被拒绝 |
| 10 | **None 初始状态** | 游戏启动时状态为 None | 启动序列自动触发 `TransitionTo(MainMenu)`；None 不在任何转换目标集中 |

**防御性编码要点**：

- **重入保护**：`_isTransitioning` 标志位在转换开始时设为 `true`，结束后设为 `false`
- **事件分发安全**：`EventBus.Publish` 迭代订阅列表的副本（`list.ToArray()`），防止回调中修改集合
- **状态查询防御**：对外暴露 `IsInState(GameState)` 和 `CanTransitionTo(GameState)` 方法
- **日志与调试**：所有转换均输出结构化日志，包含时间戳、源状态、目标状态、是否成功

## 依赖关系

**上游依赖**：无（Foundation 层，无依赖）

**下游被依赖**：

| 系统 | 依赖类型 | 数据接口 |
|------|---------|---------|
| 多人网络 (17) | 硬依赖 | 查询 `CurrentState` 决定是否同步；订阅 `StateChanged` 管理连接生命周期 |
| 大厅系统 (19) | 硬依赖 | 发布 `RequestPlay` 触发游戏开始；订阅 `StateChanged` 管理大厅 UI |
| 存档系统 (25) | 硬依赖 | 订阅 `StateExited(Playing)` 触发自动保存 |
| Steam集成 (33) | 软依赖 | 订阅 `StateChanged` 管理 Steam 在线状态显示 |
| 单局流程 (23) | 硬依赖 | 查询 `CurrentState` 决定流程推进；发布 `RequestGameOver`/`RequestVictory` |
| 难度管理 (24) | 软依赖 | 订阅 `StateChanged` 重置/更新难度参数 |
| 菜单系统 (28) | 硬依赖 | 订阅 `StateChanged` 切换 UI 面板；发布 `RequestMainMenu` |

**接口契约**：
- `GameManager.CurrentState` — 只读，其他系统查询当前状态
- `GameManager.TransitionTo(GameState)` — 请求状态转换，返回 bool 表示成功/失败
- `GameManager.IsInState(GameState)` — 预检方法
- `GameManager.CanTransitionTo(GameState)` — 预检方法
- `EventBus.Subscribe/Unsubscribe/Publish` — 事件通信接口

## 调节旋钮

| 旋钮 | 类型 | 默认值 | 范围 | 说明 |
|------|------|--------|------|------|
| Loading 超时时间 | float | 30s | 10–120s | 超时后自动回退 MainMenu |
| 状态转换日志级别 | enum | Warning | Off/Warning/Verbose | 开发阶段用 Verbose，发布用 Off |
| GameOver 后菜单腐蚀概率 | float | 0.1 | 0–1 | 彩蛋：GameOver 后菜单异常的概率 |
| 大厅倒计时长度 | float | 5s | 3–30s | Lobby → Playing 的等待时间 |
| 场景加载淡入淡出时间 | float | 1.0s | 0–3s | 状态转换的视觉过渡时间 |

## 视觉/音频需求

**状态转换视觉效果**：

| 转换 | 视觉效果 | 音频效果 |
|------|---------|---------|
| MainMenu → Loading | 屏幕渐暗（1s），显示加载进度条 | 地铁刹车声渐入 |
| Loading → Playing | 加载完成，画面渐亮，地铁车厢内景 | 荧光灯嗡鸣 + 车门关闭声 |
| Playing → Paused | 暂停面板叠加，游戏画面冻结 | 所有音效暂停，低频嗡鸣 |
| Playing → GameOver | 画面扭曲，噪点增加，渐暗 | 心跳声停止，沉默2s，广播播报 |
| Playing → Victory | 画面渐亮，暖色调 | 地铁到站广播，车门打开声 |
| GameOver → MainMenu | 渐暗后回到菜单（10%概率有异常） | 正常菜单BGM（异常时微弱失真） |

**后处理联动**：状态转换期间通过 URP Volume 控制 Bloom、Vignette、Film Grain 参数变化。

## UI 需求

**状态相关 UI 面板**：

| 状态 | UI 面板 | 说明 |
|------|---------|------|
| MainMenu | 主菜单 | 地铁线路图风格，开始/设置/退出 |
| Loading | 加载界面 | 进度条 + 站名提示 + 恐怖小贴士 |
| Playing | HUD | 理智条、资源、倒计时、队友状态（由其他系统管理） |
| Paused | 暂停面板 | 继续/设置/返回主菜单 |
| Inventory | 背包界面 | 叠加层，游戏画面可见但冻结 |
| GameOver | 结算画面 | 死亡原因、统计数据、重新开始/返回菜单 |
| Victory | 胜利画面 | 逃脱成功、统计数据、继续/返回菜单 |

**注意**：具体 UI 设计由菜单系统(28)和玩家HUD(26)负责，本系统仅定义需要哪些面板。

## 验收标准

**GIVEN** 游戏启动 **WHEN** GameManager 初始化完成 **THEN** 状态为 `None`，自动转换到 `MainMenu`

**GIVEN** 当前状态 `MainMenu` **WHEN** 发布 `RequestPlay` **THEN** 状态转换为 `Loading`，触发场景加载

**GIVEN** 当前状态 `Loading` **WHEN** 场景加载完成 **THEN** 状态转换为 `Playing`，`Time.timeScale = 1f`

**GIVEN** 当前状态 `Playing` **WHEN** 发布 `RequestPause` **THEN** 状态转换为 `Paused`，`Time.timeScale = 0f`

**GIVEN** 当前状态 `Paused` **WHEN** 发布 `RequestResume` **THEN** 状态转换为 `Playing`，`Time.timeScale = 1f`

**GIVEN** 当前状态 `Loading` **WHEN** 发布 `RequestPause` **THEN** 转换被拒绝，返回 `false`，状态不变

**GIVEN** 当前状态 `Playing` **WHEN** OnExit 回调中触发 `RequestMainMenu` **THEN** 第二次调用返回 `false`（重入保护）

**GIVEN** 当前状态 `Playing` **WHEN** 发布 `RequestPlay`（幂等） **THEN** 返回 `true`，无回调执行，无事件发布

**GIVEN** 当前状态 `Loading` **WHEN** 场景加载失败 **THEN** 自动回退到 `MainMenu`

**GIVEN** 当前状态 `Quitting` **WHEN** 发布任何请求事件 **THEN** 转换被拒绝

**GIVEN** 状态从 `Playing` 转换到 `Paused` **WHEN** 检查事件顺序 **THEN** `StateExited(Playing)` 先于 `StateChanged` 先于 `StateEntered(Paused)`

**GIVEN** 所有状态转换 **WHEN** 检查日志 **THEN** 每次转换都有结构化日志输出（成功/失败、源状态、目标状态）

## 开放问题

| # | 问题 | 影响 | 建议 |
|---|------|------|------|
| 1 | **Lobby 是独立状态还是 Playing 的子状态？** | 影响转换表和 UI 切换逻辑 | 当前设计 Lobby = MainMenu → Loading → Playing 的中间流程；如果需要大厅内聊天/准备，可考虑添加 `Lobby` 状态 |
| 2 | **Inventory 是否需要独立状态？** | 暂停叠加层 vs 独立状态 | 当前设计为独立状态（Playing → Inventory），如果背包不暂停游戏则改为 Playing 的子状态 |
| 3 | **多人环境下状态由谁决定？** | Host 决定还是全员投票 | **已决定**：Host（房主）拥有状态转换权限，客户端通过 Photon RPC 同步状态。客户端发送 `RequestXxx` RPC，Host 验证合法性后执行转换并广播 `StateChanged` |
| 4 | **GameOver 后是否直接回 MainMenu 还是显示结算画面？** | 影响 GameOver → MainMenu 的转换路径 | 当前设计支持 GameOver → Loading（重新开始）和 GameOver → MainMenu（返回），结算画面在 GameOver 状态内显示 |
