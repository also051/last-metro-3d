# 存档系统 (Save System)

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **系统编号**: #25
> **层级**: Layer 1（依赖游戏状态管理 #22）
> **实现支柱**: 基础设施

## 概述

**存档系统**管理末班地铁中所有需要跨局持久化的玩家数据。作为 Roguelike 游戏，每局游戏是独立的——玩家死亡或胜利后，单局状态不会被保存。但玩家的**元进度**会永久保留：解锁了哪些站点、累计统计数据、游戏设置偏好。存档系统确保玩家关闭游戏后，下次打开时一切如故。

**Player Fantasy**：我在这条地铁线上留下了足迹。每一次失败的探索都不是白费——我的经验累积在某个看不见的档案里。即使换一台电脑登录，地铁系统依然记得我来过。

## 玩家体验

**存档感知**：玩家不会频繁感知到存档系统的存在。它在后台静默工作——设置修改即时保存，统计数据在每局结束后更新，解锁进度在满足条件时写入。玩家只在以下时刻意识到"存档"：

- 首次启动游戏，看到欢迎/新玩家提示
- 重新打开游戏，发现统计数据和设置完好
- 切换设备后发现进度同步（Steam Cloud，Phase 2+）

**跨设备体验**：Phase 1 仅本地存档，换设备会丢失进度。Phase 2+ 通过 Steam Cloud 实现跨设备同步，玩家在任何设备上登录 Steam 都能恢复进度。冲突解决策略：以最新修改时间戳为准，云端与本地取较新者。

**情感设计**：存档完成时不应有明显的"已保存"提示（破坏沉浸感）。取而代之的是极简的视觉反馈——屏幕角落一个地铁线路图上的小圆点短暂亮起，暗示"系统已记录"。

## 详细设计

### 数据结构

存档数据分为三个独立的 JSON 文件，便于分别加载和容错：

**1. settings.json — 游戏设置**

```json
{
  "version": 1,
  "audio": {
    "masterVolume": 1.0,
    "musicVolume": 0.8,
    "sfxVolume": 1.0,
    "voiceVolume": 1.0
  },
  "video": {
    "resolution": "1920x1080",
    "fullscreen": true,
    "qualityLevel": 2,
    "vsync": true,
    "brightness": 1.0
  },
  "controls": {
    "mouseSensitivity": 1.0,
    "invertY": false,
    "keyBindings": {}
  },
  "language": "zh-CN"
}
```

**2. progress.json — 解锁进度与统计数据**

```json
{
  "version": 1,
  "stats": {
    "totalRuns": 0,
    "totalDeaths": 0,
    "totalVictories": 0,
    "totalPlayTimeSeconds": 0,
    "longestSurvivalSeconds": 0,
    "stationsVisited": 0,
    "anomaliesDetected": 0,
    "rulesFollowed": 0,
    "rulesBroken": 0,
    "entitiesEncountered": 0
  },
  "unlocks": {
    "visitedStations": [],
    "unlockedAnomalyTypes": [],
    "seenEntities": [],
    "completedObjectives": []
  },
  "achievements": [],
  "lastPlayedTimestamp": "2026-06-11T12:00:00Z"
}
```

**3. metadata.json — 存档元数据**

```json
{
  "saveVersion": 1,
  "createdAt": "2026-06-11T12:00:00Z",
  "lastModified": "2026-06-11T14:30:00Z",
  "platform": "Windows",
  "gameVersion": "0.1.0"
}
```

### 保存流程

```
触发事件（设置修改 / 局结束 / 解锁达成）
    │
    ▼
SaveSystem.SaveAsync(dataType)
    │
    ▼
序列化为 JSON（JsonUtility 或 Newtonsoft.Json）
    │
    ▼
写入临时文件 [filename].tmp
    │
    ▼
校验：读取临时文件，与源数据比对
    │
    ▼
原子替换：将 .tmp 重命名为正式文件名
    │
    ▼
备份：将正式文件复制为 .bak
    │
    ▼
更新 metadata.json 的 lastModified
```

### 加载流程

```
游戏启动 / 请求加载
    │
    ▼
SaveSystem.LoadAsync(dataType)
    │
    ▼
检查文件是否存在 ── 否 ──> 创建默认数据
    │ 是
    ▼
读取 JSON 字符串
    │
    ▼
反序列化 ── 失败 ──> 尝试从 .bak 恢复 ── 失败 ──> 创建默认数据
    │ 成功
    ▼
版本迁移（如果 version < 当前版本）
    │
    ▼
验证数据完整性（必填字段存在、值在合法范围）
    │
    ▼
返回数据对象
```

### 版本兼容

- 每个数据文件包含 `version` 字段
- 加载时检查版本，若低于当前版本则执行迁移链
- 迁移链：`v1 -> v2 -> v3 -> ...`，每个版本提供 `Migrate_v1_to_v2()` 方法
- 新增字段使用默认值填充，删除字段静默忽略
- 版本不兼容（版本号高于当前游戏支持的最高版本）时：拒绝加载，提示玩家游戏版本过旧

### 保存时机

| 触发点 | 保存内容 | 频率 |
|--------|---------|------|
| 设置修改 | settings.json | 即时（防抖 0.5s） |
| 局结束（胜利/死亡） | progress.json | 一次 |
| 解锁达成 | progress.json | 一次 |
| 退出游戏 | settings.json + progress.json | 一次 |
| 定时自动保存 | progress.json | 每 60 秒自动保存（仅在 Playing 状态下） |

### 代码结构

```csharp
public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }
    
    private readonly SaveQueue _saveQueue = new SaveQueue();
    private string _saveDirectory;
    
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        _saveDirectory = Path.Combine(Application.persistentDataPath, "LastMetro", "saves");
    }
    
    // 加载
    public async Task<T> LoadAsync<T>(SaveDataType type) where T : class, new()
    {
        string path = GetFilePath(type);
        if (!File.Exists(path))
        {
            Debug.Log($"[SaveSystem] 存档不存在: {type}，创建默认数据");
            return new T();
        }
        
        try
        {
            string json = await File.ReadAllTextAsync(path);
            T data = JsonUtility.FromJson<T>(json);
            
            if (data == null) throw new JsonException("反序列化返回 null");
            
            // 版本迁移
            data = MigrateIfNeeded(data, type);
            
            // 数据验证
            ValidateData(data);
            
            OnLoadCompleted?.Invoke(type);
            return data;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveSystem] 加载失败: {type}, {ex.Message}");
            return await TryLoadBackup<T>(type);
        }
    }
    
    // 保存
    public async Task SaveAsync<T>(SaveDataType type, T data) where T : class
    {
        await _saveQueue.Enqueue(() => WriteToFileAsync(type, data));
    }
    
    private async Task WriteToFileAsync<T>(SaveDataType type, T data)
    {
        string path = GetFilePath(type);
        string tmpPath = path + ".tmp";
        string bakPath = path + ".bak";
        
        try
        {
            string json = JsonUtility.ToJson(data, true);
            
            // 写入临时文件
            await File.WriteAllTextAsync(tmpPath, json);
            
            // 校验
            string verify = await File.ReadAllTextAsync(tmpPath);
            if (verify != json) throw new IOException("写入校验失败");
            
            // 备份旧文件
            if (File.Exists(path))
            {
                File.Copy(path, bakPath, true);
            }
            
            // 原子替换：先检查目标文件是否存在，存在则删除，再执行 File.Move
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmpPath, path);
            
            // 更新元数据
            UpdateMetadata();
            
            OnSaveCompleted?.Invoke(type);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveSystem] 保存失败: {type}, {ex.Message}");
            OnSaveFailed?.Invoke(type);
            
            // 清理临时文件
            if (File.Exists(tmpPath)) File.Delete(tmpPath);
        }
    }
    
    // 事件
    public event Action<SaveDataType> OnSaveCompleted;
    public event Action<SaveDataType> OnSaveFailed;
    public event Action<SaveDataType> OnLoadCompleted;
    public event Action<SaveDataType> OnLoadFailed;
}

public enum SaveDataType
{
    Settings,
    Progress,
    Metadata
}

// 写入队列，串行化所有保存操作
public class SaveQueue
{
    private readonly Queue<Func<Task>> _queue = new Queue<Func<Task>>();
    private bool _isProcessing;
    
    public async Task Enqueue(Func<Task> saveOperation)
    {
        _queue.Enqueue(saveOperation);
        if (!_isProcessing) await ProcessQueue();
    }
    
    private async Task ProcessQueue()
    {
        _isProcessing = true;
        while (_queue.Count > 0)
        {
            var operation = _queue.Dequeue();
            await operation();
        }
        _isProcessing = false;
    }
}
```

## 公式

本系统无数学公式。存档系统是纯数据持久化逻辑，不涉及数值计算。

## 边界情况

| # | 边界情况 | 触发条件 | 处理策略 |
|---|---------|---------|---------|
| 1 | **存档文件损坏** | JSON 解析失败（格式错误、截断） | 尝试从 .bak 备份恢复；若 .bak 也损坏，创建默认数据并通知玩家 |
| 2 | **存档文件不存在** | 首次启动 / 手动删除 | 创建默认数据，标记为新玩家 |
| 3 | **版本不兼容（向前）** | 存档版本号高于当前游戏支持的最高版本 | 拒绝加载，提示"存档由更新版本创建，请更新游戏" |
| 4 | **版本不兼容（向后）** | 存档版本号低于当前版本 | 执行迁移链，逐版本升级 |
| 5 | **磁盘空间不足** | 写入 .tmp 文件失败 | 捕获 IOException，通知玩家磁盘空间不足，不破坏现有存档 |
| 6 | **并发写入** | 设置修改触发保存的同时，局结束也触发保存 | 使用写入队列 + 锁，串行化所有写入操作 |
| 7 | **写入过程中断电/崩溃** | .tmp 写入一半，正式文件尚未替换 | 下次启动时检测 .tmp 文件存在，忽略它（正式文件完好）或用 .bak 恢复 |
| 8 | **存档路径无权限** | 系统权限限制，无法写入 Application.persistentDataPath | 降级到 Application.temporaryCachePath，提示玩家 |
| 9 | **数据验证失败** | 必填字段缺失 / 值超出合法范围 | 对缺失字段填充默认值，对非法值钳制到合法范围，记录警告日志 |
| 10 | **Steam Cloud 冲突** | 本地和云端存档都有修改，时间戳不同 | 以 lastModified 更新者为准；若无法判断，提示玩家选择（Phase 2+） |

**防御性编码要点**：

- **双文件策略**：每次保存先写 .tmp 再原子替换，崩溃时正式文件不受损
- **备份策略**：每次成功保存后，将正式文件复制为 .bak
- **写入队列**：所有保存请求进入队列，由单一写入线程串行处理
- **数据校验**：加载后验证所有字段的存在性和范围
- **临时文件清理**：启动时检测并清理残留的 .tmp 文件

## 依赖关系

### 上游依赖

| 系统 | 依赖类型 | 数据接口 |
|------|---------|---------|
| 游戏状态管理 #22 | 硬依赖 | 订阅 `StateExited(Playing)` 触发自动保存；查询 `CurrentState` 决定是否允许保存 |

### 下游被依赖

| 系统 | 依赖类型 | 数据接口 |
|------|---------|---------|
| Steam集成 #33 | 硬依赖 | 读取存档路径用于 Cloud 同步；订阅存档事件管理冲突 |
| 菜单系统 #28 | 硬依赖 | 读取 settings.json 渲染设置界面；调用 SaveSettings() |
| 难度管理 #24 | 软依赖 | 读取 progress.json 中的统计数据调整难度 |
| 单局流程 #23 | 硬依赖 | 局结束时调用 SaveProgress() 更新统计数据 |

### 接口契约

```csharp
// 对外暴露的接口
public interface ISaveSystem
{
    // 加载
    Task<T> LoadAsync<T>(SaveDataType type) where T : class, new();
    T Load<T>(SaveDataType type) where T : class, new();
    
    // 保存
    Task SaveAsync<T>(SaveDataType type, T data) where T : class;
    void Save<T>(SaveDataType type, T data) where T : class;
    
    // 查询
    bool HasSave(SaveDataType type);
    void DeleteSave(SaveDataType type);
    
    // 事件
    event Action<SaveDataType> OnSaveCompleted;
    event Action<SaveDataType> OnSaveFailed;
    event Action<SaveDataType> OnLoadCompleted;
    event Action<SaveDataType> OnLoadFailed;
}

// 数据类型
public enum SaveDataType
{
    Settings,   // settings.json
    Progress,   // progress.json
    Metadata    // metadata.json
}

// 事件总线事件
public static class SaveEvents
{
    public const string SaveCompleted = "Save.Completed";
    public const string SaveFailed    = "Save.Failed";
    public const string LoadCompleted = "Save.LoadCompleted";
    public const string LoadFailed    = "Save.LoadFailed";
}
```

## 调节旋钮

| 旋钮 | 类型 | 默认值 | 范围 | 说明 |
|------|------|--------|------|------|
| 设置保存防抖时间 | float | 0.5s | 0.1–2.0s | 设置修改后等待多久才写入磁盘，避免频繁滑块操作触发多次写入 |
| 自动保存间隔 | float | 60s | 30–300s | 非 Playing 状态下的自动保存频率 |
| 最大备份数量 | int | 1 | 0–3 | .bak 备份数量（0 = 不备份） |
| 写入超时时间 | float | 5s | 2–15s | 单次写入操作的最大等待时间 |
| 数据验证严格度 | enum | Warn | Silent/Warn/Reject | 字段缺失/非法值时的行为：静默填充 / 警告+填充 / 拒绝加载 |
| 迁移链最大步数 | int | 10 | 5–20 | 单次加载最多执行的版本迁移步数 |

## 视觉/音频需求

**保存指示**：

| 事件 | 视觉效果 | 音频效果 |
|------|---------|---------|
| 保存中 | 屏幕右下角地铁线路图上的小圆点亮起（0.3s 渐入） | 无（保持沉浸感） |
| 保存完成 | 小圆点熄灭（0.5s 渐出） | 无 |
| 保存失败 | 小圆点变为红色闪烁 3 次 | 轻微的错误提示音 |
| 首次创建存档 | 无 | 无 |

**设计原则**：存档反馈应极度克制，不打断游戏节奏。仅在失败时给予明确提示。

**实现说明**：保存指示 UI 由菜单系统 #28 实现，SaveSystem 仅通过事件通知 UI 层。

## UI 需求

**设置界面**（由菜单系统 #28 实现，本系统定义数据需求）：

- 设置修改即时保存，无"应用"按钮
- 设置分组：音频 / 视频 / 控制 / 语言
- 每个设置项提供"恢复默认"按钮
- 关键设置修改（分辨率、全屏）需要确认对话框

**存档管理界面**（可选，Phase 2+）：

- 查看存档创建时间、最后修改时间、统计摘要
- "删除存档"按钮（需二次确认，输入"DELETE"）
- "重置所有进度"按钮（需二次确认）

## 验收标准

**GIVEN** 首次启动游戏 **WHEN** 检查存档目录 **THEN** 创建默认的 settings.json、progress.json、metadata.json

**GIVEN** 修改音频设置 **WHEN** 等待防抖时间过后 **THEN** settings.json 中 masterVolume 字段更新为新值

**GIVEN** 完成一局游戏（胜利或死亡） **WHEN** 局结算完成 **THEN** progress.json 中 totalRuns 增加 1，对应统计字段更新

**GIVEN** 存档文件被手动损坏（写入非法 JSON） **WHEN** 游戏加载存档 **THEN** JSON 解析失败，尝试从 .bak 恢复；若 .bak 也损坏，创建默认数据并通知玩家

**GIVEN** 存档版本为 v1 **WHEN** 游戏当前版本支持 v3 **THEN** 执行 v1 -> v2 -> v3 迁移链，新增字段使用默认值

**GIVEN** 两个保存请求同时到达（设置修改 + 局结束） **WHEN** 处理写入队列 **THEN** 两个请求串行执行，不发生数据竞争

**GIVEN** 写入过程中程序崩溃 **WHEN** 下次启动游戏 **THEN** 正式存档文件完好（.tmp 文件被忽略），游戏正常加载

**GIVEN** 磁盘空间不足 **WHEN** 尝试保存 **THEN** 捕获异常，通知玩家，现有存档不受损

## 开放问题

| # | 问题 | 影响 | 建议 |
|---|------|------|------|
| 1 | **使用 JsonUtility 还是 Newtonsoft.Json？** | JsonUtility 不支持 Dictionary 序列化，Newtonsoft 需要额外包 | MVP 使用 JsonUtility，如遇到 Dictionary 序列化问题则切换到 Newtonsoft.Json（com.unity.nuget.newtonsoft-json） |
| 2 | **统计数据是否需要更细粒度的分类？** | 当前按全局统计，是否需要按站点/按局的细分统计 | MVP 先做全局统计，Phase 3+ 按需扩展 |
| 3 | **存档是否需要加密？** | 单机游戏，统计数据可被轻易修改 | MVP 不加密；若后续有排行榜需求再考虑 |
| 4 | **Steam Cloud 同步时机？** | 启动时拉取？退出时推送？实时？ | 建议：启动时拉取，退出时推送，局结束时推送（Phase 2+） |
| 5 | **多人模式下存档归属？** | 4人合作，统计数据记在谁头上？ | 统计数据记在每个玩家各自的本地存档中（多人游戏各存各的） |
| 6 | **存档路径策略？** | Application.persistentDataPath 在不同平台的行为 | 使用 persistentDataPath 作为主路径，子目录 `[gameName]/saves/` |
| 7 | **是否需要导入/导出存档功能？** | 方便玩家备份和分享 | Phase 2+ 考虑，MVP 不需要 |
| 8 | **解锁进度的数据量预估？** | visitedStations 数组可能增长 | 预估 50 个站点上限，使用 HashSet 去重，JSON 序列化为数组 |
