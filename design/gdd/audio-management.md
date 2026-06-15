# 音频管理系统 (Audio Management) — 系统 #20

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 悬疑探索（环境音频叙事）、都市怪谈（中式音效素材）
> **层**: Layer 0 — Foundation（无上游依赖）

## 概述

**音频管理系统**是末班地铁所有音频的基础设施层。它基于 FMOD 构建，为游戏提供统一的音频播放接口——BGM、环境音、音效、UI 音效的分层混音、空间音频、动态参数控制。恐怖游戏的音频是 50% 的恐怖感来源：走廊深处的水滴声、广播里模糊的低语、灯光闪烁时的电流嗡鸣、切换瞬间的沉闷"咚"声。音频管理不决定"放什么"（那是恐怖导演 #21 和环境音效叙事 #16 的职责），它决定"怎么放"——音量、位置、混响、衰减、优先级、混音平衡。

**Player Fantasy**：我走进一个空旷的地铁站大厅，脚步声在大理石地面上回响。远处传来模糊的广播声，我听不清内容，但能感觉到声音从头顶的喇叭传来。突然，身后传来一声金属碰撞——我猛地转身，手电筒照向黑暗的走廊。什么都没有。但那声音……是从左边传来的吗？音频让我相信这个世界是真实的，也让我相信危险无处不在。

## 玩家体验

**情感锚点**：声音的空间感。你走进一个隧道，脚步声突然有了回声，空气变得压抑。你能"听出"这是一个封闭空间，而不是从视觉上看到。当你听到远处传来异常的嗡鸣声时，你能判断它在左边还是右边、在靠近还是远离。音频让恐怖不只是"看到可怕的东西"，而是"感觉到可怕的东西在附近"。

**核心时刻**：

| 时刻 | 体验 | 情感效果 |
|------|------|---------|
| 进入新站点 | 环境音从列车噪音切换到空旷站台的寂静 | 从安全到不安的过渡 |
| 正常探索 | 脚步声回响、空调嗡鸣、远处广播 | 沉浸感、空间感 |
| 异常切换瞬间 | 灯光闪烁的电流声、广播失真、沉闷的"咚"声 | 集体警觉、恐惧开始 |
| 异常状态持续 | 环境音轨切换为异常版本——低频嗡鸣、不规则的金属声 | 持续不安、偏执 |
| 实体接近 | 心跳声渐强、低频压迫感 | 生理恐惧 |
| 理智下降 | 声音开始扭曲——回声变长、高频衰减、混入低语 | 自我怀疑 |
| 逃离追逐 | 喘息声、脚步声、心跳声交织 | 肾上腺素 |
| 静止躲藏 | 只有自己的呼吸声，远处传来实体的低吼 | 极度紧张的寂静 |

**音频分层设计**：

恐怖游戏的音频不是"播放音效"那么简单。它是多层声音的动态混合，每一层都有不同的角色：

| 层 | 角色 | 示例 | 更新频率 |
|----|------|------|---------|
| BGM | 情绪基调、紧张度引导 | 低频 drone、弦乐 tension | 随恐怖导演参数变化 |
| 环境音 | 空间感、存在感 | 空调、水滴、风声、广播 | 随区域切换 |
| SFX | 事件反馈、惊吓点 | 脚步、门响、实体吼叫 | 事件触发 |
| UI | 系统反馈 | 拾取物品、菜单点击 | 事件触发 |
| 语音 | 玩家沟通 | Photon Voice 2（不走 FMOD） | 实时 |

**恐怖游戏音频的特殊性**：

- **寂静是武器**：恐怖游戏中，没有声音比有声音更可怕。系统需要支持"主动降噪"——在关键时刻降低所有环境音，制造令人窒息的寂静
- **声音是线索**：异常切换时的音效变化是玩家识别异常的重要线索。音效需要有辨识度，但不能太明显（那会降低恐怖感）
- **空间感是沉浸**：3D 音频让玩家相信声音来自游戏世界，而不是扬声器。脚步声从脚下传来，广播从头顶传来，实体的低吼从身后传来

## 详细设计

### 1. FMOD 总线架构

**设计目标**：构建清晰的 FMOD 总线层级，实现分层混音控制。每个总线可以独立调节音量、应用效果、响应 Snapshot。

**总线结构**：

```
Master
├── BGM          — 背景音乐（情绪基调、紧张度）
├── Ambience     — 环境音（空间感、区域特征）
├── SFX          — 音效（事件反馈、惊吓点）
│   ├── SFX_3D   — 3D 空间化音效（脚步、门响、实体）
│   └── SFX_2D   — 2D 非空间化音效（UI 反馈、全局音效）
├── UI           — UI 音效（菜单、拾取、系统提示）
└── Voice        — 语音（Photon Voice 2 输出，由语音系统管理）
```

**设计决策**：语音（Voice）总线存在但不由音频管理系统直接控制。Photon Voice 2 有自己的混音管线，音频管理系统只提供总线路由，让玩家可以在设置中统一调节音量。

**FMOD 事件分类**：

| 事件路径前缀 | 总线 | 示例 |
|-------------|------|------|
| `bgm/` | BGM | `bgm/main_theme`, `bgm/tension_drone` |
| `amb/` | Ambience | `amb/station_normal`, `amb/station_abnormal`, `amb/tunnel` |
| `sfx/3d/` | SFX_3D | `sfx/3d/footstep`, `sfx/3d/door_open`, `sfx/3d/entity_growl` |
| `sfx/2d/` | SFX_2D | `sfx/2d/anomaly_switch`, `sfx/2d/sanity_pulse` |
| `ui/` | UI | `ui/pickup`, `ui/menu_click`, `ui/notification` |

**FMOD 事件路径命名规范**：统一使用小写斜杠风格（`category/subcategory/name`），单词间用下划线分隔（`anomaly_switch_begin`）。所有事件路径必须在 FMOD Studio 中按此规范命名，代码中引用路径字符串时需与 FMOD 项目保持一致。

### 2. 空间音频

**设计目标**：所有 3D 音效使用 FMOD 的内置空间化，支持距离衰减、方向性、遮挡。

**FMOD 空间化设置**：

FMOD 提供内置的 3D 音频空间化，不需要自定义衰减曲线（与语音系统的分段线性衰减不同）。音频管理系统使用 FMOD 的默认设置，并通过 Attenuation Override 进行微调。

| 参数 | 默认值 | 说明 |
|------|--------|------|
| Min Distance | 1.0m | 此距离内音量无衰减 |
| Max Distance | 50.0m | 此距离外音量为 0 |
| Attenuation | Inverse | 反比衰减（自然的物理衰减） |
| 3D Spread | 0°–90° | 声源的空间宽度（点源 vs 扩展源） |

**空间音频事件示例**：

```csharp
// 播放 3D 音效
AudioManager.Instance.Play3D("sfx/3d/door_open", doorTransform.position);

// 播放跟随声源的 3D 音效（如实体移动）
AudioManager.Instance.Play3DAttached("sfx/3d/entity_growl", entityGameObject);

// 播放 2D 音效（无空间化）
AudioManager.Instance.Play2D("sfx/2d/anomaly_switch");
```

**遮挡处理**：

FMOD 支持内置的遮挡（Occlusion）系统，但需要 Unity 物理层配合。音频管理系统使用 FMOD 的 StudioEventEmitter 组件，配置 Obstruction/Occlusion 参数：

| 场景 | Obstruction | Occlusion | 听感 |
|------|------------|-----------|------|
| 无遮挡 | 0.0 | 0.0 | 清晰 |
| 轻微遮挡（1 面墙） | 0.5 | 0.3 | 略微沉闷 |
| 重度遮挡（2+ 面墙） | 1.0 | 0.7 | 明显沉闷、音量降低 |

**实现**：使用 FMOD 的 `RuntimeManager` 配合 Unity 的 `Physics.RaycastNonAlloc` 检测遮挡，通过 `eventInstance.setProperty(FMOD.CONSTANTS.EVENT_PROPERTY.OBSTRUCTION, value)` 设置遮挡参数。

### 3. 恐怖导演接口

**设计目标**：恐怖导演 #21 通过 FMOD Global Parameters 控制音频氛围，音频管理系统负责参数的路由和混音响应。

**FMOD Global Parameters**：

| 参数名 | 类型 | 范围 | 说明 |
|--------|------|------|------|
| `TensionLevel` | float | 0.0–1.0 | 紧张度。0 = 平静，1 = 极度紧张 |
| `AnomalyIntensity` | float | 0.0–1.0 | 异常强度。0 = 正常，1 = 完全异常 |
| `SanityLevel` | float | 0.0–1.0 | 理智值。1.0 = 正常，0.0 = 崩溃 |
| `EntityProximity` | float | 0.0–1.0 | 实体接近度。0 = 远离，1 = 紧贴 |
| `GamePhase` | int | 0–4 | 游戏阶段（探索/潜伏/切换/适应/逃离） |

**恐怖导演控制流程**：

```
恐怖导演 #21
    │
    ├─ 分析游戏状态（理智值、实体距离、异常状态）
    ├─ 计算恐怖参数（TensionLevel、EntityProximity）
    │
    ▼
AudioManager.SetGlobalParameter("TensionLevel", value)
    │
    ▼
FMOD 混音引擎
    │
    ├─ BGM 事件响应 TensionLevel → 切换音乐层次、调整节奏
    ├─ Ambience 事件响应 AnomalyIntensity → 混合正常/异常环境音
    ├─ SFX 事件响应 EntityProximity → 调整心跳声强度
    └─ Snapshot 混音 → 整体音量平衡变化
```

**Snapshot 混音**：

FMOD Snapshot 用于在不同游戏状态下切换整体混音平衡：

| Snapshot | 触发条件 | 效果 |
|----------|---------|------|
| `snapshot/exploration` | 正常探索 | BGM 低音量、Ambience 高音量、SFX 正常 |
| `snapshot/tension` | 紧张状态 | BGM 高音量、Ambience 降低、SFX 增强 |
| `snapshot/chase` | 实体追逐 | BGM 暂停、Ambience 最低、SFX 最高、心跳声突出 |
| `snapshot/sanity_low` | 低理智 | 全频段轻微失真、高频衰减、混响增强 |
| `snapshot/silence` | 主动寂静 | 所有层降低到极低音量，只有关键 SFX 保留 |

### 4. 异常切换音频

**设计目标**：与异常切换系统 #2 联动，在切换过程中播放标志性音效，切换后环境音轨自动切换。

**切换音效时间线**：

| 阶段 | 时间点 | 音效 | FMOD 事件 |
|------|--------|------|----------|
| 预兆 | T-0.5s | 灯泡嗡鸣声变调、电流杂音 | `sfx/2d/anomaly_pre_switch` |
| 切换开始 | T+0s | 低频隆隆声 + 金属摩擦 | `sfx/2d/anomaly_switch_begin` |
| 切换中 | T+0.5s–2.5s | 广播杂音渐强、空间扭曲音效 | `sfx/2d/anomaly_broadcast_distortion` |
| 切换完成 | T+2.5s | 沉闷的"咚"声 + 长回音 | `sfx/2d/anomaly_switch_complete` |
| 异常持续 | T+3s+ | 环境音轨切换为异常版本 | `amb/station_abnormal` |
| 假异常 | 独立 | 短暂杂音后恢复 | `sfx/2d/false_anomaly` |

**环境音轨切换**：

```csharp
// 异常切换系统发布事件后，音频管理系统响应
EventBus.Subscribe(AnomalyEvents.SwitchBegin, OnAnomalySwitchBegin);
EventBus.Subscribe(AnomalyEvents.SwitchComplete, OnAnomalySwitchComplete);

private void OnAnomalySwitchBegin(object data)
{
    // 播放切换开始音效
    Play2D("sfx/2d/anomaly_switch_begin");

    // 开始淡出正常环境音
    FadeOutAmbience(2.0f); // 2 秒淡出
}

private void OnAnomalySwitchComplete(object data)
{
    // 播放切换完成音效
    Play2D("sfx/2d/anomaly_switch_complete");

    // 淡入异常环境音
    FadeInAmbience("amb/station_abnormal", 1.5f); // 1.5 秒淡入
}
```

### 5. 理智系统联动

**设计目标**：当玩家理智值下降时，音频产生可感知的畸变效果——不是简单的音量变化，而是声音的"质感"改变。

**理智音频效果**：

| 理智值范围 | 效果 | 实现方式 |
|----------|------|---------|
| 100–60 | 正常 | 无额外效果 |
| 60–40 | 轻微失真 | FMOD 参数：`SanityLevel` 驱动低频嗡鸣混入 |
| 40–20 | 高频衰减、混响增强 | Snapshot `snapshot/sanity_low` 激活 |
| 20–0 | 严重畸变、低语混入 | 低语音效随机播放、空间扭曲 |

**低理智低语系统**：

当理智值低于阈值时，随机播放"低语"音效，让玩家怀疑自己是否听到了真实的声音：

```csharp
// 理智低于 30 时，随机播放低语
private IEnumerator SanityWhispers(float sanity)
{
    while (sanity < 30f)
    {
        float waitTime = Random.Range(5f, 15f); // 5-15 秒随机间隔
        yield return new WaitForSeconds(waitTime);

        // 随机选择低语音效
        string[] whispers = { "sfx/2d/whisper_1", "sfx/2d/whisper_2", "sfx/2d/whisper_3" };
        string selected = whispers[Random.Range(0, whispers.Length)];

        // 随机 3D 位置（让玩家不确定声音来源）
        Vector3 randomPos = GetRandomPositionNearPlayer(3f);
        Play3D(selected, randomPos);
    }
}
```

### 6. 游戏状态响应

**设计目标**：根据游戏状态自动切换音频行为。

| 游戏状态 | BGM | Ambience | SFX | UI | 特殊 |
|----------|-----|----------|-----|-----|------|
| MainMenu | 主菜单音乐 | 无 | 无 | 菜单音效 | — |
| Lobby | 轻松背景音乐 | 大厅环境音 | 无 | 菜单音效 | — |
| Loading | 静音 | 静音 | 静音 | 无 | — |
| Playing | 动态（恐怖导演控制） | 区域环境音 | 事件触发 | 交互反馈 | 空间音频激活 |
| Paused | 暂停 | 暂停 | 暂停 | 菜单音效 | 暂停 FMOD |
| GameOver | 失败音乐 | 静音 | 静音 | 结算音效 | — |
| Victory | 胜利音乐 | 静音 | 静音 | 结算音效 | — |

**实现**：

```csharp
public class AudioGameStateHandler : MonoBehaviour
{
    private void OnEnable()
    {
        EventBus.Subscribe(GameEvents.StateChanged, OnGameStateChanged);
    }

    private void OnGameStateChanged(object data)
    {
        var changeData = (StateChangeData)data;

        switch (changeData.NewState)
        {
            case GameState.MainMenu:
                AudioManager.Instance.SetSnapshot("snapshot/menu", 1.0f);
                break;
            case GameState.Playing:
                AudioManager.Instance.SetSnapshot("snapshot/exploration", 2.0f);
                break;
            case GameState.Paused:
                AudioManager.Instance.PauseAll();
                break;
            case GameState.GameOver:
                AudioManager.Instance.SetSnapshot("snapshot/gameover", 1.0f);
                break;
        }
    }
}
```

### 7. 优先级系统

**设计目标**：当同时播放过多音效时，系统自动淘汰低优先级音效，保证关键音效不被挤掉。

**优先级层级**：

| 优先级 | 数值 | 示例 |
|--------|------|------|
| Critical | 0 | 异常切换音效、实体吼叫、玩家受伤 |
| High | 32 | 门响、物品掉落、广播 |
| Medium | 64 | 脚步声、环境装饰音效 |
| Low | 96 | 背景嗡鸣、远处装饰音效 |
| Lowest | 128 | 可忽略的环境细节 |

**最大同时播放数**：

| 类型 | 最大数量 | 超出处理 |
|------|---------|---------|
| SFX_3D | 32 | 淘汰最低优先级 |
| SFX_2D | 16 | 淘汰最低优先级 |
| BGM | 2 | 不允许新事件（除非淡出旧事件） |
| Ambience | 4 | 淘汰最旧的 |

### 8. 淡入淡出系统

**设计目标**：所有音轨切换使用平滑的淡入淡出，避免硬切造成的听觉断裂。

**淡入淡出曲线**：

```
Volume
  1.0 ┤              ████████████
      │             ╱
      │            ╱
      │           ╱
  0.0 ┤──────────╱
      0    fade_time
```

使用 EaseInOut 曲线，避免线性淡入淡出的"机械感"。

**接口**：

```csharp
// 淡入新环境音
AudioManager.Instance.FadeInAmbience("amb/station_abnormal", duration: 2.0f);

// 淡出当前环境音
AudioManager.Instance.FadeOutAmbience(duration: 1.5f);

// 交叉淡入淡出（同时淡入新音轨、淡出旧音轨）
AudioManager.Instance.CrossfadeAmbience("amb/station_abnormal", duration: 3.0f);
```

### 9. 代码结构

```csharp
// 主管理器（单例）
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    // FMOD 引用
    private FMOD.Studio.Bus _masterBus;
    private FMOD.Studio.Bus _bgmBus;
    private FMOD.Studio.Bus _ambienceBus;
    private FMOD.Studio.Bus _sfxBus;
    private FMOD.Studio.Bus _uiBus;
    private FMOD.Studio.Bus _voiceBus;

    // 当前活跃的事件实例
    private Dictionary<string, EventInstance> _activeEvents;

    // 配置
    [SerializeField] private AudioConfig _config;

    // 初始化
    private void Awake()
    {
        Instance = this;
        InitializeBuses();
    }

    // 播放接口
    public void Play2D(string eventPath);
    public void Play3D(string eventPath, Vector3 position);
    public void Play3DAttached(string eventPath, GameObject target);

    // 混音接口
    public void SetGlobalParameter(string name, float value);
    public void SetSnapshot(string snapshotPath, float fadeTime);
    public void FadeInAmbience(string eventPath, float duration);
    public void FadeOutAmbience(float duration);
    public void CrossfadeAmbience(string newEventPath, float duration);

    // 控制接口
    public void PauseAll();
    public void ResumeAll();
    public void StopAll(float fadeTime);
}

// 配置
[CreateAssetMenu(fileName = "AudioConfig", menuName = "LastMetro/Audio/AudioConfig")]
public class AudioConfig : ScriptableObject
{
    [Header("音量默认值")]
    public float masterVolume = 1.0f;
    public float bgmVolume = 0.7f;
    public float ambienceVolume = 0.8f;
    public float sfxVolume = 1.0f;
    public float uiVolume = 0.8f;
    public float voiceVolume = 1.0f;

    [Header("淡入淡出")]
    public float defaultFadeTime = 1.0f;
    public float crossfadeTime = 2.0f;

    [Header("优先级")]
    public int maxSFX3D = 32;
    public int maxSFX2D = 16;
    public int maxAmbience = 4;

    [Header("理智效果")]
    public float sanityWhisperThreshold = 30f;
    public float sanityWhisperMinInterval = 5f;
    public float sanityWhisperMaxInterval = 15f;
}

// 事件常量
public static class AudioEvents
{
    public const string AmbienceChanged = "Audio.AmbienceChanged";
    public const string SnapshotChanged = "Audio.SnapshotChanged";
    public const string VolumeChanged = "Audio.VolumeChanged";
}
```

## 公式

### 1. FMOD 距离衰减

FMOD 使用内置的反比衰减模型（Inverse Distance），公式为：

```
Volume = MinDistance / (MinDistance + RollOff × (Distance - MinDistance))
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| MinDistance | float | 0.1–100m | 此距离内音量无衰减 |
| RollOff | float | 0.1–10.0 | 衰减速率（越大衰减越快） |
| Distance | float | 0–∞ m | 声源与听者之间的距离 |
| Volume | float | 0.0–1.0 | 音量因子 |

**输出范围**：0.0–1.0。Distance < MinDistance 时钳制为 1.0。

**工作示例**（MinDistance = 1.0, RollOff = 1.0）：

- Distance = 0.5m: Volume = 1.0 / (1.0 + 1.0 × (0.5 - 1.0)) = 1.0（钳制）
- Distance = 5m: Volume = 1.0 / (1.0 + 1.0 × (5.0 - 1.0)) = 0.2
- Distance = 10m: Volume = 1.0 / (1.0 + 1.0 × (10.0 - 1.0)) = 0.1
- Distance = 50m: Volume = 1.0 / (1.0 + 1.0 × (50.0 - 1.0)) = 0.02

### 2. 遮挡因子

```
O_factor = 1.0 - Occlusion × OcclusionDirect
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| Occlusion | float | 0.0–1.0 | FMOD 遮挡值（0 = 无遮挡，1 = 完全遮挡） |
| OcclusionDirect | float | 0.0–1.0 | 直达声遮挡权重 |
| O_factor | float | 0.0–1.0 | 遮挡后的音量因子 |

**输出范围**：0.0–1.0。

**工作示例**（OcclusionDirect = 0.7）：

- 无遮挡（Occlusion = 0.0）: O_factor = 1.0 - 0.0 × 0.7 = 1.0
- 轻微遮挡（Occlusion = 0.3）: O_factor = 1.0 - 0.3 × 0.7 = 0.79
- 重度遮挡（Occlusion = 1.0）: O_factor = 1.0 - 1.0 × 0.7 = 0.3

### 3. 混音音量

```
V_final = V_event × V_bus × V_master × O_factor × SnapshotModifier
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| V_event | float | 0.0–1.0 | 事件自身音量 |
| V_bus | float | 0.0–1.0 | 总线音量（如 SFX 总线） |
| V_master | float | 0.0–1.0 | 主总线音量 |
| O_factor | float | 0.0–1.0 | 遮挡因子 |
| SnapshotModifier | float | 0.0–2.0 | Snapshot 对该总线的音量修正 |
| V_final | float | 0.0–2.0 | 最终音量 |

**输出范围**：0.0–2.0（Snapshot 可能提升音量）。实际输出被 FMOD 钳制在 0.0–1.0。

**工作示例**：

- 普通音效: V_final = 1.0 × 0.8 × 1.0 × 1.0 × 1.0 = 0.8
- 遮挡音效: V_final = 1.0 × 0.8 × 1.0 × 0.5 × 1.0 = 0.4
- 追逐状态（Snapshot 提升 SFX）: V_final = 1.0 × 0.8 × 1.0 × 1.0 × 1.5 = 1.2（钳制为 1.0）

### 4. 淡入淡出插值

```
V(t) = V_start + (V_end - V_start) × EaseInOut(t / T)
```

其中 EaseInOut 曲线：

```
EaseInOut(x) = 3x² - 2x³  （smoothstep）
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| V_start | float | 0.0–1.0 | 起始音量 |
| V_end | float | 0.0–1.0 | 目标音量 |
| T | float | 0.1–10s | 淡入淡出时长 |
| t | float | 0–T | 当前时间 |
| V(t) | float | 0.0–1.0 | 当前音量 |

**输出范围**：V_start 到 V_end 之间。

**工作示例**（淡出，V_start = 0.8, V_end = 0.0, T = 2.0s）：

- t = 0.0s: V = 0.8 + (0.0 - 0.8) × EaseInOut(0.0) = 0.8
- t = 1.0s: V = 0.8 + (0.0 - 0.8) × EaseInOut(0.5) = 0.8 - 0.8 × 0.5 = 0.4
- t = 2.0s: V = 0.8 + (0.0 - 0.8) × EaseInOut(1.0) = 0.0

### 5. 优先级评分

当同时播放音效超过最大数量时，使用优先级评分决定淘汰顺序：

```
Score = Priority × 1000 + Distance × 10 + Age
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| Priority | int | 0–128 | 优先级（0 = 最高） |
| Distance | float | 0–100m | 声源距离（越远越低优先级） |
| Age | float | 0–∞ s | 已播放时长（越长越可能被淘汰） |
| Score | float | 0–∞ | 评分（越低越优先保留） |

**设计说明**：Priority=0 且 Distance=0 时 Score 极低（接近 0），这是有意设计——近距离关键音效（如实体吼叫、异常切换）永远不被淘汰，即使在音效洪泛场景中也能保证玩家听到关键声音。

**输出范围**：0–∞。评分最低的事件被淘汰。

**工作示例**：

- 关键音效（Priority=0, Distance=5m, Age=0.1s）: Score = 0 × 1000 + 5 × 10 + 0.1 = 50.1
- 远处脚步（Priority=64, Distance=30m, Age=2.0s）: Score = 64 × 1000 + 30 × 10 + 2.0 = 64302.0
- 远处脚步被淘汰

## 边界情况

| # | 场景 | 触发条件 | 处理策略 |
|---|------|---------|---------|
| 1 | **FMOD 初始化失败** | FMOD Runtime 未正确安装或版本不兼容 | 启动时检测 FMOD 初始化状态，失败则显示错误提示并禁用音频 |
| 2 | **事件路径不存在** | 代码引用了未创建的 FMOD 事件 | FMOD 默认忽略缺失事件，系统记录警告日志到控制台 |
| 3 | **同时播放过多 3D 音效** | 实体群聚 + 环境音效 + 脚步声同时触发 | 优先级系统自动淘汰低优先级事件，保证关键音效不被挤掉 |
| 4 | **快速连续切换环境音** | 玩家快速进出不同区域 | 使用交叉淡入淡出，新事件启动时自动淡出旧事件 |
| 5 | **暂停时音效仍在播放** | 游戏暂停但 FMOD 事件未暂停 | PauseAll() 暂停所有 FMOD 事件，ResumeAll() 恢复 |
| 6 | **场景卸载时事件未释放** | 切换场景时忘记停止 FMOD 事件 | 在 OnDestroy 中自动停止所有事件，防止内存泄漏 |
| 7 | **语音总线与 FMOD 总线冲突** | Photon Voice 2 和 FMOD 同时输出到音频设备 | 语音走独立的 Photon Voice 管线，FMOD 不处理语音音频 |
| 8 | **异常切换时正在播放 BGM** | 切换音效与 BGM 重叠 | 切换音效使用 SFX_2D 总线，BGM 独立，两者不冲突 |
| 9 | **玩家在菜单中调节音量** | 设置界面的音量滑块变化 | 实时更新对应总线的 volume，立即生效 |
| 10 | **FMOD CPU 占用过高** | 大量 3D 音效 + 复杂 DSP 效果 | 限制同时播放数、使用 FMOD Profiler 监控 CPU 占用 |
| 11 | **多人游戏中每个客户端音效不同步** | 网络延迟导致音效触发时间不同 | 音效触发由主机广播，客户端延迟执行；关键音效（如异常切换）使用 RPC 同步 |
| 12 | **理智低语在玩家静止时过于明显** | 玩家躲藏不动时低语声清晰可闻 | 低语音量根据玩家移动速度动态调整——静止时降低低语音量。公式：`whisperVolume = baseVolume × Lerp(0.3, 1.0, playerSpeed / walkSpeed)`，静止时音量为基准的 30% |

## 依赖关系

### 上游依赖

无。音频管理是 Layer 0 Foundation，不依赖任何其他系统。

### 下游依赖（本系统被依赖）

| 系统 | 依赖内容 | 事件/接口 |
|------|---------|----------|
| 恐怖导演 #21 | 通过 FMOD Global Parameters 控制音频氛围 | `AudioManager.SetGlobalParameter(name, value)` |
| 环境音效叙事 #16 | 播放环境音效（广播、录音、低语） | `AudioManager.Play3D(eventPath, position)` |
| 异常切换 #2 | 切换时播放音效、切换环境音轨 | `AudioEvents.AmbienceChanged`, `EventBus.Subscribe(AnomalyEvents.*)` |
| 语音接近聊天 #18 | 语音总线路由（由语音系统管理） | `AudioManager._voiceBus` |
| 理智系统 #6 | 理智值驱动音频效果 | `AudioManager.SetGlobalParameter("SanityLevel", value)` |
| 实体系统 #4 | 实体接近度驱动心跳声 | `AudioManager.SetGlobalParameter("EntityProximity", value)` |
| 菜单系统 #28 | 音量设置界面 | `AudioManager.SetVolume(bus, value)` |

### 接口契约

```csharp
public interface IAudioManager
{
    // 播放
    void Play2D(string eventPath);
    void Play3D(string eventPath, Vector3 position);
    void Play3DAttached(string eventPath, GameObject target);

    // 混音
    void SetGlobalParameter(string name, float value);
    void SetSnapshot(string snapshotPath, float fadeTime);

    // 环境音
    void FadeInAmbience(string eventPath, float duration);
    void FadeOutAmbience(float duration);
    void CrossfadeAmbience(string newEventPath, float duration);

    // 音量
    void SetVolume(string busName, float volume);
    float GetVolume(string busName);

    // 控制
    void PauseAll();
    void ResumeAll();
    void StopAll(float fadeTime);

    // 查询
    bool IsPlaying(string eventPath);
}
```

## 调节旋钮

| 旋钮 | 类型 | 默认值 | 范围 | 说明 |
|------|------|--------|------|------|
| `masterVolume` | float | 1.0 | 0.0–1.0 | 主音量 |
| `bgmVolume` | float | 0.7 | 0.0–1.0 | BGM 音量 |
| `ambienceVolume` | float | 0.8 | 0.0–1.0 | 环境音音量 |
| `sfxVolume` | float | 1.0 | 0.0–1.0 | 音效音量 |
| `uiVolume` | float | 0.8 | 0.0–1.0 | UI 音效音量 |
| `voiceVolume` | float | 1.0 | 0.0–1.0 | 语音音量 |
| `defaultFadeTime` | float | 1.0s | 0.1–5.0s | 默认淡入淡出时长 |
| `crossfadeTime` | float | 2.0s | 0.5–10.0s | 交叉淡入淡出时长 |
| `maxSFX3D` | int | 32 | 8–64 | 最大同时 3D 音效数 |
| `maxSFX2D` | int | 16 | 4–32 | 最大同时 2D 音效数 |
| `maxAmbience` | int | 4 | 1–8 | 最大同时环境音数 |
| `sanityWhisperThreshold` | float | 30 | 10–50 | 开始播放低语的理智阈值 |
| `sanityWhisperMinInterval` | float | 5s | 2–10s | 低语最短间隔 |
| `sanityWhisperMaxInterval` | float | 15s | 5–30s | 低语最长间隔 |
| `minDistance` | float | 1.0m | 0.1–5.0m | 3D 音效最小距离 |
| `maxDistance` | float | 50.0m | 10–100m | 3D 音效最大距离 |

## 视觉/音频

**音频本身就是核心**。本系统的"视觉/音频"部分描述的是音频如何与其他系统联动，创造恐怖体验。

**音频与视觉的联动**：

| 视觉事件 | 音频响应 | FMOD 参数 |
|----------|---------|----------|
| 灯光闪烁 | 电流嗡鸣声变调 | `AnomalyIntensity` 驱动 |
| 异常切换 | 沉闷"咚"声 + 环境音切换 | `AnomalyEvents.SwitchComplete` |
| 实体出现 | 低频压迫感 + 心跳声 | `EntityProximity` 驱动 |
| 理智下降 | 声音畸变 + 低语 | `SanityLevel` 驱动 |
| 玩家受伤 | 短促的冲击音效 + 耳鸣 | 独立 SFX 事件 |

**音频设计原则**：

1. **寂静比声音更恐怖**：在关键时刻主动降低所有音量，制造令人窒息的寂静
2. **方向性是线索**：3D 音效让玩家判断威胁方向，增加紧张感
3. **渐变比突变更持久**：缓慢的音调变化比突然的惊吓更能制造持久的不安
4. **低频是恐惧的基础**：低频嗡鸣和振动能引起生理不适，是恐怖游戏的核心工具

## UI 需求

**音量设置界面**（由菜单系统 #28 实现）：

| 设置项 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| 主音量 | 滑块 | 1.0 | 控制 Master 总线 |
| 背景音乐 | 滑块 | 0.7 | 控制 BGM 总线 |
| 环境音效 | 滑块 | 0.8 | 控制 Ambience 总线 |
| 游戏音效 | 滑块 | 1.0 | 控制 SFX 总线 |
| UI 音效 | 滑块 | 0.8 | 控制 UI 总线 |
| 语音音量 | 滑块 | 1.0 | 控制 FMOD Voice 总线的增益 |

**语音音量说明**：语音音量滑块控制 FMOD Voice 总线的增益，仅影响游戏内环境语音（如广播、NPC 对话），不影响 Photon Voice 2 的玩家语音通话音量。玩家通话音量由 Photon Voice 2 独立管理，在设置界面中另设滑块。

**设计原则**：

- 音量滑块使用非线性映射（对数曲线），让低音量区间的调节更精细
- 滑块标签使用中文："背景音乐"而非"BGM"
- 设置变更立即生效，无需确认
- 提供"重置为默认值"按钮

## 验收标准

| # | 标准 | 验证方法 |
|---|------|---------|
| AC-1 | 播放 3D 音效时，音量随距离衰减，方向感正确 | 手动测试：播放 3D 音效，移动玩家，验证音量变化和方向 |
| AC-2 | 异常切换时，预兆/切换/完成三个阶段的音效正确播放 | 集成测试：触发异常切换，验证三个音效按时间线播放 |
| AC-3 | 切换后环境音轨从正常版本平滑过渡到异常版本 | 手动测试：触发异常切换，验证环境音交叉淡入淡出 |
| AC-4 | 恐怖导演设置 TensionLevel 参数后，BGM 响应变化 | 自动化测试：设置参数，验证 BGM 事件的参数值 |
| AC-5 | 同时播放超过 maxSFX3D 个 3D 音效时，低优先级音效被淘汰 | 压力测试：播放 40 个 3D 音效，验证播放数不超过 32 |
| AC-6 | 玩家调节音量滑块后，对应总线音量立即变化 | 手动测试：拖动滑块，验证音量变化 |
| AC-7 | 理智值低于 30 时，随机播放低语音效 | 自动化测试：设置理智值为 20，等待 15 秒，验证低语播放 |
| AC-8 | 游戏暂停时所有音频暂停，恢复后继续 | 手动测试：暂停游戏，验证音频暂停；恢复后验证音频继续 |
| AC-9 | 场景卸载时所有 FMOD 事件正确释放 | 内存测试：切换场景 10 次，验证无内存泄漏 |
| AC-10 | 语音音量设置不影响 Photon Voice 2 的实际音量 | 集成测试：调节语音音量滑块，验证 Photon Voice 2 音量独立 |

## 开放问题

| # | 问题 | 选项 | 当前倾向 |
|---|------|------|---------|
| Q1 | **是否使用 FMOD 的内置遮挡系统？** | A) 使用 FMOD Studio Occlusion；B) 自定义遮挡（射线检测 + 低通滤波） | A — FMOD 内置遮挡更简单，性能更好。如果效果不自然再切换到自定义 |
| Q2 | **低语音效是否需要空间化？** | A) 3D 空间化（有方向感）；B) 2D 非空间化（来自"脑海中"） | A — 3D 空间化让玩家不确定声音来源，更恐怖。但需要随机位置生成 |
| Q3 | **是否支持自定义音频设备选择？** | A) 使用系统默认设备；B) 提供设备选择下拉菜单 | B — 部分玩家有多个音频设备（耳机/扬声器），应提供选择 |
| Q4 | **BGM 是否使用自适应音乐系统？** | A) 简单的音乐切换（播放/停止）；B) 自适应音乐（多层混合、参数驱动） | B — FMOD 支持自适应音乐，恐怖导演可以通过参数控制音乐层次 |
| Q5 | **是否需要音频可视化调试工具？** | A) 不需要；B) 开发版本提供音频总线可视化 | B — 开发版本提供简单的音量仪表，帮助调试混音平衡 |
| Q6 | **多人游戏中音效触发是否需要同步？** | A) 所有音效本地触发；B) 关键音效（异常切换）通过 RPC 同步 | B — 关键音效需要同步，装饰性音效本地触发即可 |

---

### 脚注

- 咨询了 audio-director：FMOD 的 Snapshot 系统是实现动态混音的最佳方式，通过一个全局参数控制所有音频层的平衡变化。建议为每个游戏状态创建独立的 Snapshot。
- 咨询了 technical-director：FMOD 的 CPU 占用主要来自 3D 音效的空间化计算，限制同时播放数是关键优化手段。建议使用 FMOD Profiler 监控实际占用。
- 咨询了 game-designer：恐怖游戏中"寂静"是最重要的音频效果之一。系统需要支持"主动降噪"——在关键时刻降低所有环境音，制造令人窒息的寂静。
