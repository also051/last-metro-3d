# Steam 集成系统 (Steam Integration)

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **系统编号**: #33
> **层级**: Layer 1（依赖存档系统 #25、游戏状态管理 #22）
> **实现支柱**: 基础设施

## 概述

**Steam 集成系统**是末班地铁与 Steam 平台的对接层，负责成就、云存档同步、好友邀请和 Steam 在线状态管理。作为 Steam 抢先体验（EA）发布的核心基础设施，它让玩家的元进度跨设备保留、让成就成为探索的额外奖励、让好友邀请降低组队门槛。

**Player Fantasy**：我在地铁系统中留下的每一步都被记录在某个更大的档案库里。不只是本地的存档文件，而是 Steam 云端的永久记录。当我解锁一个成就时，它像地铁系统给我的一张纪念车票——证明我曾经到达过那个站点。

## 玩家体验

**成就感知**：成就以地铁线路图风格呈现。解锁时，屏幕右上角弹出一张"车票"样式的通知，上面印着成就名称和地铁线路图标。通知持续 3 秒后淡出。不打断游戏节奏，但足够独特让玩家注意到。

**云存档感知**：玩家几乎不感知云存档的存在。它在后台静默同步——启动时拉取最新存档，退出时推送本地存档。玩家只在以下场景意识到云存档：
- 换一台电脑登录 Steam，发现进度完好
- 启动时检测到云端与本地冲突，弹出选择界面

**好友邀请**：通过 Steam 好友列表直接邀请，或在游戏内大厅生成邀请链接。被邀请者收到 Steam 弹窗通知，点击即可加入房间。

## 详细设计

### 核心规则

**设计目标**：构建一个薄封装层，将 Steamworks.NET 的原生 API 封装为游戏内可用的服务。采用单例模式，由 GameManager 初始化时创建，对外提供简洁接口。

**核心原则**：

| 原则 | 说明 |
|------|------|
| **薄封装** | 不重复实现 Steam 功能，仅做接口适配和错误处理 |
| **优雅降级** | Steam 不可用时（离线模式、Steam 未启动），所有功能静默降级，不影响核心游戏 |
| **异步优先** | 所有 Steam API 调用使用异步模式，不阻塞主线程 |
| **事件驱动** | Steam 回调通过事件总线分发，其他系统订阅即可 |

**Steam 初始化流程**：

```
游戏启动
    │
    ▼
SteamManager.Awake()
    │
    ▼
SteamClient.Init(appId) ── 失败 ──> SteamAvailable = false，日志警告，继续启动
    │ 成功
    ▼
SteamAvailable = true
    │
    ▼
注册回调：UserStatsReceived, GameOverlayActivated, etc.
    │
    ▼
拉取用户统计数据和成就状态
```

### Steam 可用性检测

```csharp
public class SteamManager : MonoBehaviour
{
    public static SteamManager Instance { get; private set; }
    public static bool SteamAvailable { get; private set; }

    private const uint APP_ID = 480; // 开发阶段使用 Steamworks 测试 App ID 480，发布前替换为正式 ID

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        try
        {
            SteamClient.Init(APP_ID);
            SteamAvailable = true;
            Debug.Log("[Steam] 初始化成功");
        }
        catch (Exception ex)
        {
            SteamAvailable = false;
            Debug.LogWarning($"[Steam] 初始化失败: {ex.Message}，以离线模式运行");
        }
    }

    private void Update()
    {
        if (SteamAvailable)
            SteamClient.RunCallbacks();
    }

    private void OnDestroy()
    {
        if (SteamAvailable)
            SteamClient.Shutdown();
    }
}
```

### 成就系统

**成就定义**（ScriptableObject）：

```csharp
[CreateAssetMenu(fileName = "SteamAchievement", menuName = "LastMetro/Steam/Achievement")]
public class SteamAchievementDef : ScriptableObject
{
    public string achievementId;    // Steam 后台定义的 API Name
    public string displayName;      // 显示名称
    public string description;      // 描述
    public Sprite icon;             // 图标
    public AchievementCategory category; // 分类
}

public enum AchievementCategory
{
    Exploration,    // 探索类（访问站点、发现异常）
    Survival,       // 生存类（存活时长、不死亡次数）
    Social,         // 社交类（多人合作相关）
    Secret          // 隐藏成就
}
```

**成就触发流程**：

```
游戏事件（如：首次访问某站点）
    │
    ▼
AchievementTracker 检测条件
    │
    ▼
条件满足
    │
    ▼
SteamManager.UnlockAchievement(achievementId)
    │
    ▼
SteamAvailable? ── 否 ──> 本地缓存，下次可用时同步
    │ 是
    ▼
SteamUserStats.SetAchievement(achievementId)
    │
    ▼
SteamUserStats.StoreStats() ── 失败 ──> 本地缓存，重试队列
    │ 成功
    ▼
EventBus.Publish(SteamEvents.AchievementUnlocked, achievementId)
    │
    ▼
UI 显示成就通知
```

**成就列表（MVP）**：

| ID | 名称 | 类型 | 触发条件 |
|----|------|------|---------|
| `first_ride` | 首次乘车 | 探索 | 完成第一局游戏 |
| `station_explorer_5` | 站点探索者 | 探索 | 访问 5 个不同站点 |
| `anomaly_detector` | 异常感知 | 探索 | 首次正确检测异常站点 |
| `survivor_10min` | 十分钟幸存者 | 生存 | 单局存活超过 10 分钟 |
| `no_death_run` | 完美通勤 | 生存 | 一局游戏内未死亡 |
| `rule_master` | 规则大师 | 探索 | 连续遵守 10 条规则 |
| `team_escape` | 团队逃脱 | 社交 | 4 名玩家全部存活通关 |
| `lone_wolf` | 孤狼 | 社交 | 单人模式通关（注：单人模式为 MVP 简化方案，4 人合作仍为主要体验） |
| `???'s_secret` | ??? | 隐藏 | 发现隐藏站点 |

**成就进度追踪**：

部分成就是累积型的（如"访问 5 个不同站点"），需要追踪进度：

```csharp
public class AchievementTracker : MonoBehaviour
{
    // 监听游戏事件，更新成就进度
    private void OnEnable()
    {
        EventBus.Subscribe(StationEvents.StationVisited, OnStationVisited);
        EventBus.Subscribe(RunEvents.RunCompleted, OnRunCompleted);
        // ... 其他事件
    }

    private void OnStationVisited(object data)
    {
        var stationId = (string)data;
        _visitedStations.Add(stationId);

        if (_visitedStations.Count >= 5)
            SteamManager.Instance.UnlockAchievement("station_explorer_5");
    }
}
```

### 云存档同步

**同步时机**：

| 触发点 | 方向 | 内容 | 条件 |
|--------|------|------|------|
| 游戏启动 | 拉取 | settings.json + progress.json + metadata.json | Steam 可用 |
| 局结束 | 推送 | progress.json + metadata.json | Steam 可用 |
| 退出游戏 | 推送 | 所有存档文件 | Steam 可用 |
| 手动触发 | 双向 | 所有存档文件 | 玩家在设置中点击"同步" |

**冲突解决策略**：

```
启动时拉取云端存档
    │
    ▼
云端存档存在？ ── 否 ──> 使用本地存档，退出时推送
    │ 是
    ▼
本地存档存在？ ── 否 ──> 使用云端存档
    │ 是
    ▼
比对 metadata.json 的 lastModified
    │
    ▼
云端更新？ ── 是 ──> 使用云端存档
    │ 否
    ▼
本地更新？ ── 是 ──> 使用本地存档
    │ 否（时间相同）
    ▼
弹出冲突解决 UI：让玩家选择
```

**冲突解决 UI**：

| 选项 | 效果 |
|------|------|
| 使用云端存档 | 用云端数据覆盖本地 |
| 使用本地存档 | 用本地数据覆盖云端 |
| 查看详情 | 显示两个存档的统计摘要（总游戏时间、总次数、最后游玩时间）供玩家判断 |

**云存档实现**：

```csharp
public class SteamCloudSync : MonoBehaviour
{
    private const string SAVE_REMOTE_DIR = "saves";

    // 拉取云端存档
    public async Task<bool> PullFromCloud()
    {
        if (!SteamManager.SteamAvailable) return false;

        try
        {
            // 列出云端文件
            var files = SteamRemoteStorage.GetFiles();

            foreach (var fileName in new[] { "settings.json", "progress.json", "metadata.json" })
            {
                if (SteamRemoteStorage.FileExists(fileName))
                {
                    byte[] data = SteamRemoteStorage.ReadFile(fileName);
                    string json = Encoding.UTF8.GetString(data);
                    string localPath = Path.Combine(SaveSystem.Instance.SaveDirectory, fileName);

                    // 写入本地（不触发保存事件，这是同步操作）
                    await File.WriteAllTextAsync(localPath, json);
                }
            }

            EventBus.Publish(SteamEvents.CloudSyncCompleted, "pull");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SteamCloud] 拉取失败: {ex.Message}");
            return false;
        }
    }

    // 推送到云端
    public async Task<bool> PushToCloud()
    {
        if (!SteamManager.SteamAvailable) return false;

        try
        {
            string saveDir = SaveSystem.Instance.SaveDirectory;

            foreach (var fileName in new[] { "settings.json", "progress.json", "metadata.json" })
            {
                string localPath = Path.Combine(saveDir, fileName);
                if (File.Exists(localPath))
                {
                    byte[] data = await File.ReadAllBytesAsync(localPath);
                    SteamRemoteStorage.WriteFile(fileName, data);
                }
            }

            EventBus.Publish(SteamEvents.CloudSyncCompleted, "push");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SteamCloud] 推送失败: {ex.Message}");
            return false;
        }
    }

    // 检测冲突
    public SaveConflict DetectConflict()
    {
        // 读取云端 metadata
        if (!SteamRemoteStorage.FileExists("metadata.json"))
            return SaveConflict.NoConflict; // 云端无存档

        byte[] cloudData = SteamRemoteStorage.ReadFile("metadata.json");
        var cloudMeta = JsonUtility.FromJson<SaveMetadata>(Encoding.UTF8.GetString(cloudData));

        // 读取本地 metadata
        string localPath = Path.Combine(SaveSystem.Instance.SaveDirectory, "metadata.json");
        if (!File.Exists(localPath))
            return SaveConflict.NoConflict; // 本地无存档

        var localMeta = JsonUtility.FromJson<SaveMetadata>(File.ReadAllText(localPath));

        // 比较时间戳（使用 ParseExact 确保格式一致）
        var cloudTime = DateTime.ParseExact(cloudMeta.lastModified, "yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        var localTime = DateTime.ParseExact(localMeta.lastModified, "yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

        if (cloudTime > localTime.AddMinutes(1))
            return SaveConflict.CloudNewer;
        if (localTime > cloudTime.AddMinutes(1))
            return SaveConflict.LocalNewer;

        return SaveConflict.NoConflict; // 时间接近，视为相同
    }
}

public enum SaveConflict
{
    NoConflict,
    CloudNewer,
    LocalNewer
}
```

### 好友邀请

**邀请方式**：

1. **Steam 好友列表**：通过 Steamworks 的 Invite Friends 功能，玩家在 Steam Overlay 中选择好友邀请
2. **游戏内邀请**：大厅界面的"邀请好友"按钮，打开 Steam 邀请界面
3. **Steam Join**：好友在 Steam 好友列表中点击"加入游戏"，直接进入房间

**实现**：

```csharp
public class SteamInvitation : MonoBehaviour
{
    // 打开 Steam 邀请界面
    public void OpenInviteOverlay()
    {
        if (!SteamManager.SteamAvailable) return;

        SteamFriends.OpenGameInviteOverlay(LobbyManager.Instance.CurrentLobbyId);
    }

    // 处理来自 Steam 的加入请求
    private void OnGameLobbyJoinRequested(Friend friend, SteamId lobbyId)
    {
        // 玩家通过 Steam 好友列表点击"加入游戏"
        LobbyManager.Instance.JoinLobby(lobbyId);
    }

    // 监听 Steam 好友状态
    private void OnEnable()
    {
        if (SteamManager.SteamAvailable)
        {
            SteamFriends.OnGameLobbyJoinRequested += OnGameLobbyJoinRequested;
        }
    }
}
```

### Steam 在线状态

**Rich Presence**：在 Steam 好友列表中显示玩家当前游戏状态。

| 游戏状态 | Steam 显示 |
|----------|-----------|
| MainMenu | "末班地铁 - 主菜单" |
| Lobby | "末班地铁 - 大厅 (3/4)" |
| Playing | "末班地铁 - 探索中" |
| GameOver | "末班地铁 - 已阵亡" |
| Victory | "末班地铁 - 已逃脱" |

```csharp
public class SteamRichPresence : MonoBehaviour
{
    private void OnEnable()
    {
        EventBus.Subscribe(GameEvents.StateChanged, OnGameStateChanged);
    }

    private void OnGameStateChanged(object data)
    {
        var changeData = (StateChangeData)data;

        string presenceText = changeData.NewState switch
        {
            GameState.MainMenu => "末班地铁 - 主菜单",
            GameState.Playing => "末班地铁 - 探索中",
            GameState.GameOver => "末班地铁 - 已阵亡",
            GameState.Victory => "末班地铁 - 已逃脱",
            _ => "末班地铁"
        };

        SteamFriends.SetRichPresence("status", presenceText);
    }
}
```

### 代码结构

```csharp
// 主管理器
public class SteamManager : MonoBehaviour { /* 初始化、可用性检测、回调分发 */ }

// 子系统
public class SteamAchievement : MonoBehaviour { /* 成就解锁、进度追踪 */ }
public class SteamCloudSync : MonoBehaviour { /* 云存档拉取/推送/冲突检测 */ }
public class SteamInvitation : MonoBehaviour { /* 好友邀请、加入处理 */ }
public class SteamRichPresence : MonoBehaviour { /* 在线状态显示 */ }
public class AchievementTracker : MonoBehaviour { /* 监听游戏事件，触发成就条件检查 */ }

// 事件常量
public static class SteamEvents
{
    public const string AchievementUnlocked = "Steam.AchievementUnlocked";
    public const string CloudSyncCompleted  = "Steam.CloudSyncCompleted";
    public const string CloudSyncFailed     = "Steam.CloudSyncFailed";
    public const string ConflictDetected    = "Steam.ConflictDetected";
}
```

## 公式

本系统无数学公式。Steam 集成是纯平台对接逻辑，不涉及数值计算。

## 边界情况

| # | 边界情况 | 触发条件 | 处理策略 |
|---|---------|---------|---------|
| 1 | **Steam 未启动** | 游戏启动时 Steam 客户端未运行 | `SteamClient.Init` 抛异常，`SteamAvailable = false`，所有功能静默降级 |
| 2 | **Steam 离线模式** | Steam 在离线模式下运行 | 部分功能可用（本地成就缓存），云存档不可用，好友邀请不可用 |
| 3 | **App ID 未配置** | 开发阶段未填写 App ID | 使用 Steamworks 测试 App ID（480），日志警告 |
| 4 | **云存档冲突** | 本地和云端存档都有修改 | 比较 lastModified 时间戳，差值 > 1 分钟视为冲突，弹出选择 UI |
| 5 | **云存档拉取失败** | 网络中断、Steam 服务不可用 | 使用本地存档继续游戏，日志警告，不阻塞启动 |
| 6 | **云存档推送失败** | 网络中断、存储空间不足 | 本地存档不受影响，加入重试队列（最多 3 次），日志警告 |
| 7 | **成就解锁失败** | Steam API 调用失败 | 本地缓存成就状态，下次启动时重新同步 |
| 8 | **成就进度丢失** | 云端成就数据与本地不一致 | 以 Steam 云端为准（Steam 是权威来源） |
| 9 | **好友邀请时房间已满** | 4/4 玩家已满 | Steam 邀请仍可发送，但被邀请者收到"房间已满"提示 |
| 10 | **Overlay 被禁用** | 玩家在 Steam 设置中禁用了 Overlay | 好友邀请功能不可用，其他功能正常；提示玩家启用 Overlay |
| 11 | **Steam 用户切换** | 游戏运行时切换 Steam 账号 | 监听 `SteamClient.IsValid`，账号变更时重新初始化，提示玩家 |
| 12 | **大量成就同时解锁** | 一次性满足多个成就条件 | 队列化处理，每个成就间隔 0.5s 解锁，避免通知堆叠 |

**防御性编码要点**：

- **所有 Steam API 调用包裹在 try-catch 中**：Steamworks.NET 可能在任何调用时抛异常
- **SteamAvailable 检查**：每个公开方法入口检查 `SteamAvailable`，不可用时静默返回
- **本地缓存**：成就和统计数据本地缓存，Steam 可用时同步
- **重试队列**：云存档推送和成就同步失败时加入重试队列

## 依赖关系

### 上游依赖

| 系统 | 依赖类型 | 数据接口 |
|------|---------|---------|
| 存档系统 #25 | 硬依赖 | 读取存档路径（`SaveSystem.Instance.SaveDirectory`）用于云同步；订阅存档事件（`SaveCompleted`）触发推送 |
| 游戏状态管理 #22 | 软依赖 | 订阅 `StateChanged` 更新 Rich Presence；查询 `CurrentState` 决定同步时机 |

### 下游被依赖

| 系统 | 依赖类型 | 数据接口 |
|------|---------|---------|
| 大厅系统 #19 | 软依赖 | 调用 `SteamInvitation.OpenInviteOverlay()` 处理好友邀请；`OnGameLobbyJoinRequested` 回调 |
| 菜单系统 #28 | 软依赖 | 显示成就通知 UI；显示云存档冲突解决 UI |
| 玩家HUD #26 | 软依赖 | 成就解锁时的通知动画 |

### 接口契约

```csharp
// Steam 管理器接口
public interface ISteamManager
{
    bool SteamAvailable { get; }
    void UnlockAchievement(string achievementId);
    void SetRichPresence(string key, string value);
    Task<bool> SyncCloudSave();
    SaveConflict DetectConflict();
}

// 成就系统接口
public interface ISteamAchievement
{
    void Unlock(string achievementId);
    bool IsUnlocked(string achievementId);
    void UpdateProgress(string achievementId, int current, int target); // 用于进度型成就
}

// 云存档接口
public interface ISteamCloudSync
{
    Task<bool> PullFromCloud();
    Task<bool> PushToCloud();
    SaveConflict DetectConflict();
}
```

## 调节旋钮

| 旋钮 | 类型 | 默认值 | 范围 | 说明 |
|------|------|--------|------|------|
| 成就通知显示时间 | float | 3.0s | 1–5s | 通知在屏幕上的停留时间 |
| 成就通知间隔 | float | 0.5s | 0.2–2.0s | 多个成就同时解锁时的通知间隔 |
| 云存档拉取超时 | float | 10s | 5–30s | 启动时拉取云端存档的超时时间 |
| 云存档推送重试次数 | int | 3 | 0–5 | 推送失败后的重试次数 |
| 云存档推送重试间隔 | float | 5s | 2–30s | 每次重试的等待时间 |
| 冲突时间阈值 | float | 60s | 10–300s | 本地与云端 lastModified 差值超过此值视为冲突 |
| 云存档同步频率 | enum | 局结束 | 启动/局结束/实时 | 何时自动同步云端存档 |
| Rich Presence 更新延迟 | float | 1.0s | 0–5s | 状态变化后延迟多久更新 Steam 显示，避免频繁更新 |

## 视觉/音频需求

**成就通知**：

| 元素 | 视觉效果 | 音频效果 |
|------|---------|---------|
| 通知弹出 | 屏幕右上角滑入一张"车票"样式卡片（0.3s 缓动） | 轻微的"叮"声（音量较低，不打断氛围） |
| 通知内容 | 成就图标 + 成就名称 + 地铁线路装饰 | — |
| 通知消失 | 向右滑出（0.5s 缓动） | — |
| 隐藏成就解锁 | 通知显示"???"作为名称，解锁后显示真名 | 同上 |

**云存档同步指示**：

| 事件 | 视觉效果 | 音频效果 |
|------|---------|---------|
| 同步中 | 屏幕右下角云朵图标旋转 | 无 |
| 同步完成 | 云朵图标变为勾号，2s 后消失 | 无 |
| 同步失败 | 云朵图标变为感叹号 | 轻微警告音 |
| 冲突检测 | 弹出模态对话框 | 警告音 |

**设计原则**：Steam 相关的 UI 应使用统一的地铁线路图风格，与游戏整体美术一致。通知不应遮挡游戏核心视野。

## UI 需求

**成就通知 UI**（由菜单系统 #28 实现，本系统定义数据需求）：

- 右上角滑入卡片，显示成就图标和名称
- 隐藏成就解锁时先显示"???"，点击查看后显示真名
- 支持队列化显示，不堆叠

**云存档冲突 UI**（由菜单系统 #28 实现）：

- 模态对话框，标题"存档冲突"
- 显示本地和云端的摘要信息（最后修改时间、总游戏时间、总次数）
- 两个按钮："使用云端" / "使用本地"
- 提供"查看详情"展开更多统计对比

**成就画廊 UI**（Phase 3+，可选）：

- 主菜单中可查看所有成就
- 已解锁成就显示彩色图标和解锁时间
- 未解锁成就显示灰色图标和解锁条件（隐藏成就除外）
- 按分类筛选：探索 / 生存 / 社交 / 隐藏

## 验收标准

**GIVEN** 游戏启动且 Steam 可用 **WHEN** 检查 `SteamManager.SteamAvailable` **THEN** 返回 `true`

**GIVEN** 游戏启动且 Steam 不可用 **WHEN** 检查 `SteamManager.SteamAvailable` **THEN** 返回 `false`，游戏正常运行，无崩溃

**GIVEN** 首次访问某站点 **WHEN** 成就条件满足 **THEN** `SteamUserStats.SetAchievement` 被调用，成就通知 UI 显示

**GIVEN** 成就解锁 API 调用失败 **WHEN** 检查本地缓存 **THEN** 成就状态已缓存，下次启动时重新同步

**GIVEN** 游戏启动且云端有存档 **WHEN** 拉取云端存档 **THEN** 本地存档被云端数据覆盖，游戏正常加载

**GIVEN** 本地存档比云端新 **WHEN** 启动时拉取 **THEN** 使用本地存档，退出时推送本地存档到云端

**GIVEN** 本地和云端存档都有修改且时间差 > 1 分钟 **WHEN** 启动时拉取 **THEN** 弹出冲突解决 UI，玩家选择后执行相应操作

**GIVEN** 玩家在大厅中 **WHEN** 点击"邀请好友" **THEN** Steam Overlay 打开，显示好友邀请界面

**GIVEN** 好友通过 Steam 列表点击"加入游戏" **WHEN** 房间未满 **THEN** 好友直接加入房间

**GIVEN** 好友通过 Steam 列表点击"加入游戏" **WHEN** 房间已满 **THEN** 好友收到"房间已满"提示

**GIVEN** 游戏状态从 Playing 变为 GameOver **WHEN** 检查 Steam 好友列表 **THEN** 显示"末班地铁 - 已阵亡"

**GIVEN** 3 个成就同时解锁 **WHEN** 显示通知 **THEN** 通知依次显示，间隔 0.5s，不堆叠

## 开放问题

| # | 问题 | 影响 | 建议 |
|---|------|------|------|
| 1 | **Steamworks.NET 还是 Steamworks.NET Standard 2.0？** | 包管理和 API 差异 | 使用 Steamworks.NET Standard 2.0（官方推荐，支持 .NET Standard 2.1） |
| 2 | **云存档是否同步 settings.json？** | 玩家可能在不同设备需要不同设置 | 同步 settings.json，但冲突时以本地为准（设置是设备相关的） |
| 3 | **成就是否需要服务端验证？** | 防作弊需求 | EA 阶段不需要，单机/合作游戏无竞争性排行 |
| 4 | **Steam Deck 支持？** | 输入方式和 UI 适配 | Phase 3+ 考虑，MVP 不需要 |
| 5 | **Steam 创意工坊？** | 自定义站点/规则的社区内容 | Phase 4+ 考虑，不在 EA 范围内 |
| 6 | **Steam 统计（Stats）是否需要？** | Steam 页面显示的游戏统计 | 使用 Steam Stats 显示：总游戏时间、总逃脱次数、总死亡次数 |
| 7 | **多语言成就名称？** | Steam 成就支持多语言描述 | 使用 Steam 后台的多语言配置，游戏内通知使用当前语言 |
| 8 | **云存档大小限制？** | Steam Remote Storage 有容量限制（通常 100MB） | 存档文件预估 < 1MB，远在限制内，无需担心 |
