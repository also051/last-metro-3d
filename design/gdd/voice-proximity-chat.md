# 语音接近聊天系统 (Voice Proximity Chat) — 系统 #18

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 社交紧张（语音距离衰减 + 信息不对称）
> **层**: Layer 2 — Feature（上游：多人网络 #17、玩家控制器 #9）

## 概述

**语音接近聊天系统**是末班地铁社交紧张体验的核心基础设施。它基于 Photon Voice 2 构建，让四名玩家通过麦克风实时交流。但与普通语音聊天不同，这个系统将声音锚定在游戏世界中——你只能听到附近队友的声音，距离越远声音越小，隔着墙壁声音会变闷，走廊里会有回声。当你和队友分散在站点不同区域时，你听不到他们的声音，不知道他们发现了什么、遭遇了什么。这种信息不对称是恐怖体验的关键来源。

**Player Fantasy**：我在空旷的地铁站里呼喊队友的名字，声音在隧道里回荡。远处传来模糊的回应——我听不清他在说什么，只能隐约辨认出"不要……过来……"。我不知道他是遇到了异常，还是只是在告诉我不要过去。恐惧来自于不确定——而语音系统让这种不确定成为可能。

## 玩家体验

**情感锚点**：四人分散探索时的沉默。大厅里你们还能正常交谈，但进入站点后，距离拉开，队友的声音逐渐消失。你突然意识到——你独自一人，听不到任何人的声音。那种孤独感比任何视觉恐怖都强烈。

**核心时刻**：

| 时刻 | 体验 | 情感效果 |
|------|------|---------|
| 大厅交谈 | 4 人清晰对话，讨论策略 | 安全感、社交连接 |
| 刚进入站点 | 声音仍然清晰，但距离拉开后开始变小 | 逐渐紧张 |
| 分散探索 | 只能听到 1-2 个队友的声音，其他人消失 | 孤独、不安 |
| 异常切换 | 突然所有人同时惊呼，但你只能听到附近的人 | 信息缺失的恐惧 |
| 实体追击 | 队友的尖叫声从远处传来，方向可辨 | 方向性恐惧 |
| 耐力耗尽 | 你自己的沉重呼吸声在耳机里回响 | 自我暴露的焦虑 |
| 全员阵亡前 | 最后一个存活者的呼吸声，其他人沉默 | 绝望 |

**信息不对称设计**：

语音接近聊天创造了自然的信息屏障——不是游戏机制强制的，而是物理模拟的结果。这比任何 UI 提示都更真实：

- 你在 A 区域发现出口，呼喊队友，但他们分散在 B、C、D 区域，只有 B 区域的队友听到了
- 队友在远处遭遇异常，你只听到模糊的惊叫，不知道具体情况
- 有人被模仿者替换，你在远处听不到他的声音变化，只有附近的队友能察觉

**涌现玩法**：

- "喊话接力"：玩家通过中间位置的队友传递信息
- "声音诱饵"：故意在远处制造噪音吸引实体，为队友争取时间
- "沉默信号"：约定好"不说话 = 遇到危险"的暗号
- "呼吸窃听"：蹲伏静止时，可以听到远处队友的呼吸声（极低音量）

## 详细设计

### 1. 核心规则

**设计目标**：基于 Photon Voice 2 构建空间化语音系统，实现距离衰减、障碍物遮挡、环境混响、噪音传播。系统将语音作为游戏机制的一部分——声音有物理属性，可以被传播、遮挡、反射。

**核心原则**：

| 原则 | 说明 |
|------|------|
| **空间化** | 语音是 3D 音源，具有位置、方向、距离属性 |
| **物理模拟** | 声音传播受距离、障碍物、环境影响 |
| **机制整合** | 语音与游戏机制联动（噪音等级、实体感知、理智系统） |
| **不阻断通信** | 物理限制降低清晰度，但不完全阻止紧急通信 |
| **可调节** | 提供"全局语音"选项，照顾不同玩家偏好 |

### 2. 距离衰减模型

**衰减公式**：

```
V_received = V_base × D_falloff(distance) × O_factor(obstacles) × E_factor(environment)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| V_base | float | 0.0–1.0 | 原始语音音量（麦克风输入增益） |
| D_falloff | float | 0.0–1.0 | 距离衰减因子 |
| O_factor | float | 0.0–1.0 | 障碍物遮挡因子 |
| E_factor | float | 0.8–1.2 | 环境混响因子 |
| V_received | float | 0.0–1.2 | 接收到的语音音量 |

**距离衰减曲线**：

采用分段线性衰减，在近距离保持较高音量，远距离快速衰减：

```
D_falloff(d) =
    1.0,                        if d ≤ d_near
    1.0 - (d - d_near) / (d_mid - d_near) × (1.0 - mid_vol),  if d_near < d ≤ d_mid
    mid_vol - (d - d_mid) / (d_far - d_mid) × mid_vol,        if d_mid < d ≤ d_far
    0.0,                        if d > d_far
```

| 参数 | 默认值 | 范围 | 说明 |
|------|--------|------|------|
| d_near | 3m | 1–5m | 近距离阈值，此范围内音量无衰减 |
| d_mid | 10m | 5–20m | 中距离阈值 |
| mid_vol | 0.4 | 0.1–0.6 | 中距离音量 |
| d_far | 25m | 15–50m | 远距离阈值，超出此距离完全听不到 |

**距离衰减曲线可视化**：

```
音量
1.0 ┤████████████
    │            ╲
0.8 ┤             ╲
    │              ╲
0.6 ┤               ╲
    │                ╲
0.4 ┤                 ╲████
    │                      ╲
0.2 ┤                       ╲
    │                        ╲
0.0 ┤─────────────────────────████████
    0    3    5    10   15   20   25  距离(m)
        近距离  中距离      远距离
```

**工作示例**：

- 队友在 2m 处说话：V_received = 1.0 × 1.0 × 1.0 × 1.0 = 1.0（清晰）
- 队友在 8m 处说话：V_received = 1.0 × 0.69 × 1.0 × 1.0 = 0.69（可听但较弱）
- 队友在 20m 处说话：V_received = 1.0 × 0.14 × 1.0 × 1.0 = 0.14（模糊）
- 队友在 30m 处说话：V_received = 0.0（听不到）

### 3. 障碍物遮挡

**遮挡检测**：从声源到听者发射射线，检测中间是否有障碍物。

```
O_factor = max(O_min, 1.0 - N_walls × O_per_wall)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| N_walls | int | 0–5 | 声源与听者之间的墙壁数量 |
| O_per_wall | float | 0.1–0.5 | 每面墙壁的遮挡系数 |
| O_min | float | 0.0–0.3 | 最小遮挡因子（即使有多面墙也不会完全静音） |
| O_factor | float | O_min–1.0 | 最终遮挡因子 |

**默认参数**：O_per_wall = 0.3, O_min = 0.1

**工作示例**：

- 无墙壁：O_factor = 1.0
- 1 面墙：O_factor = max(0.1, 1.0 - 1 × 0.3) = 0.7
- 2 面墙：O_factor = max(0.1, 1.0 - 2 × 0.3) = 0.4
- 3 面墙：O_factor = max(0.1, 1.0 - 3 × 0.3) = 0.1（最低值）

**实现方式**：

使用 LayerMask（obstructionMask）检测障碍物，与注视者视线检测一致，替代 CompareTag 方案。

```csharp
// 使用 Physics.RaycastNonAlloc + LayerMask 检测墙壁
private float CalculateObstructionFactor(Vector3 sourcePos, Vector3 listenerPos)
{
    Vector3 direction = listenerPos - sourcePos;
    float distance = direction.magnitude;

    int wallCount = 0;
    RaycastHit[] hits = new RaycastHit[10];
    int hitCount = Physics.RaycastNonAlloc(sourcePos, direction.normalized, hits, distance, obstructionMask);

    for (int i = 0; i < hitCount; i++)
    {
        wallCount++;
    }

    return Mathf.Max(O_min, 1.0f - wallCount * O_per_wall);
}
```

**音频效果**：墙壁遮挡不仅降低音量，还应用低通滤波器（LowPassFilter），让声音变得沉闷：

| 墙壁数量 | 低通截止频率 | 听感 |
|----------|------------|------|
| 0 | 20000 Hz（无滤波） | 清晰 |
| 1 | 3000 Hz | 略微沉闷 |
| 2 | 1000 Hz | 明显沉闷 |
| 3+ | 500 Hz | 非常沉闷，几乎听不清词语 |

### 4. 环境混响

**混响模型**：根据玩家所在的站点区域类型，应用不同的混响效果。

| 区域类型 | 混响时间 (RT60) | 混响强度 | 预延迟 | 听感描述 |
|----------|----------------|---------|--------|---------|
| 站台大厅 | 1.5s | 0.6 | 20ms | 空旷、回声明显 |
| 走廊 | 0.8s | 0.4 | 10ms | 中等回声 |
| 小房间 | 0.3s | 0.2 | 5ms | 干燥、近距离感 |
| 隧道 | 2.0s | 0.7 | 30ms | 长回声、幽闭感 |
| 电梯井 | 1.2s | 0.5 | 15ms | 金属质感回声 |

**混响实现**：通过 Unity Audio Mixer 的 Reverb Filter 组件，根据区域类型动态切换预设。

```csharp
public class VoiceReverbZone : MonoBehaviour
{
    public ReverbPreset reverbPreset; // ScriptableObject 定义混响参数

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            var voiceReverb = other.GetComponent<VoiceReverbHandler>();
            voiceReverb?.SetReverb(reverbPreset);
        }
    }
}
```

**E_factor 计算**：

```
E_factor = 1.0 + (reverb_intensity × 0.2)
```

混响会略微提升感知音量（因为反射声叠加），但主要效果是空间感而非音量变化。

### 5. 噪音传播

**噪音等级关联**：玩家控制器 (#9) 定义了噪音等级（0.0–1.0），语音系统将其与语音音量叠加。

```
V_noise = noise_level × N_multiplier
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| noise_level | float | 0.0–1.0 | 玩家当前噪音等级（来自玩家控制器） |
| N_multiplier | float | 0.5–2.0 | 噪音传播倍率 |
| V_noise | float | 0.0–2.0 | 噪音产生的声音能量 |

**噪音等级对应表**（来自玩家控制器 #9）：

| 移动状态 | 噪音等级 | 语音效果 |
|----------|---------|---------|
| 静止 | 0.0 | 仅语音本身传播 |
| 蹲伏静止 | 0.0 | 仅语音本身传播 |
| 蹲伏行走 | 0.1 | 语音 + 极轻微脚步声 |
| 行走 | 0.3 | 语音 + 脚步声 |
| 冲刺 | 1.0 | 语音 + 重脚步声 + 喘气声 |
| 被迫慢走 | 0.8 | 语音 + 沉重呼吸声 |

**语音与噪音的关系**：噪音不改变语音音量，但会作为额外的声源传播。实体系统 (#4) 使用噪音等级判断是否被吸引。当玩家说话时，麦克风输入本身也产生噪音：

```
effective_noise = max(noise_level, voice_activity × voice_noise_factor)
```

| 符号 | 默认值 | 说明 |
|------|--------|------|
| voice_activity | 0.0–1.0 | 麦克风检测到的语音活动强度 |
| voice_noise_factor | 0.3 | 说话本身产生的噪音系数 |

**设计意义**：说话会暴露位置。在需要隐藏的场景中，玩家需要在"沟通信息"和"保持沉默"之间做出选择。这是社交紧张的核心来源。

### 6. 回声系统

**回声模型**：在特定环境（隧道、大厅）中，语音产生回声效果。

```
echo_delay = 2 × distance_to_nearest_wall / speed_of_sound
echo_volume = V_received × echo_reflection × echo_decay
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| distance_to_nearest_wall | float | 0–100m | 声源到最近反射面的距离 |
| speed_of_sound | float | 343 m/s | 声速（常量） |
| echo_reflection | float | 0.1–0.5 | 反射系数 |
| echo_decay | float | 0.3–0.8 | 每次反射的衰减 |

**简化实现**：不进行真实声学模拟，使用预设的回声参数：

| 环境 | 回声延迟 | 回声音量 | 反射次数 |
|------|---------|---------|---------|
| 站台大厅 | 200ms | 0.3 | 2 |
| 走廊 | 100ms | 0.2 | 1 |
| 隧道 | 300ms | 0.4 | 3 |
| 小房间 | 50ms | 0.1 | 1 |

**实现**：通过 Unity Audio Echo Filter 或自定义 DSP 处理。

### 7. 理智系统联动

**低理智语音畸变**：当说话者的理智值低于阈值时，他们的语音产生畸变效果，听者也能感知到异常。

| 理智值范围 | 语音效果 | 听者感知 |
|----------|---------|---------|
| 100–60 | 正常 | 正常 |
| 60–40 | 轻微颤抖 | 声音略微不稳定 |
| 40–20 | 明显失真 | 声音有电流感、偶尔断续 |
| 20–0 | 严重畸变 | 声音变形、混入低语声、听不清词语 |

**实现**：

```csharp
public class SanityVoiceEffect : MonoBehaviour
{
    private AudioDistortionFilter _distortion;
    private AudioEchoFilter _echo;
    private AudioLowPassFilter _lowPass;

    public void UpdateSanityEffect(float sanity)
    {
        float normalizedSanity = sanity / 100f;

        // 理智越低，失真越强
        _distortion.distortionLevel = Mathf.Lerp(0.8f, 0f, normalizedSanity);

        // 理智越低，增加诡异回声
        _echo.delay = Mathf.Lerp(50f, 0f, normalizedSanity);
        _echo.wetMix = Mathf.Lerp(0.3f, 0f, normalizedSanity);

        // 理智越低，高频衰减（声音变闷）
        _lowPass.cutoffFrequency = Mathf.Lerp(1000f, 20000f, normalizedSanity);
    }
}
```

**设计意义**：队友能通过声音判断你的理智状态——"你的声音听起来不对劲"成为一种非 UI 的信息传递方式。这也与队友状态面板 (#27) 形成互补：面板显示数字，语音传递感受。

### 8. 大厅全局语音

**设计决策**：在大厅（Lobby）阶段使用全局语音，所有玩家可以清晰交谈。进入游戏（Playing）后切换为接近聊天。

| 游戏阶段 | 语音模式 | 说明 |
|----------|---------|------|
| MainMenu | 无语音 | 未连接 |
| Lobby | 全局语音 | 所有玩家清晰对话，讨论策略 |
| Loading | 静音 | 加载期间不传输语音 |
| Playing | 接近聊天 | 距离衰减 + 障碍物遮挡 + 环境混响 |
| Paused | 本地静音 | 暂停时麦克风静音 |
| GameOver | 全局语音 | 结算时恢复全局对话 |
| Victory | 全局语音 | 胜利时恢复全局对话 |

**切换实现**：

```csharp
public class VoiceModeManager : MonoBehaviour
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
            case GameState.Lobby:
                SetVoiceMode(VoiceMode.Global);
                break;
            case GameState.Playing:
                SetVoiceMode(VoiceMode.Proximity);
                break;
            case GameState.GameOver:
            case GameState.Victory:
                SetVoiceMode(VoiceMode.Global);
                break;
            case GameState.Paused:
                MuteLocalPlayer(true);
                break;
            case GameState.Playing when changeData.PreviousState == GameState.Paused:
                MuteLocalPlayer(false);
                break;
        }
    }
}
```

### 9. 断线与语音

**语音连接与游戏连接独立**：Photon Voice 2 使用独立的 Voice 客户端连接，与游戏连接分离。

| 场景 | 游戏连接 | 语音连接 | 玩家体验 |
|------|---------|---------|---------|
| 正常 | 正常 | 正常 | 正常语音 |
| 游戏断线 | 断开 | 可能正常 | 语音短暂继续，然后随游戏断线一起中断 |
| 语音断线 | 正常 | 断开 | 游戏正常，语音中断，显示"语音连接中断"提示 |
| 语音重连 | 正常 | 重连中 | 语音短暂中断后自动恢复 |

**语音断线重连**：Photon Voice 2 内置自动重连机制，通常在 2-5 秒内恢复。

### 10. 代码结构

```csharp
// 主管理器
public class VoiceProximityChat : MonoBehaviour
{
    public static VoiceProximityChat Instance { get; private set; }

    // Photon Voice 2 引用
    private PhotonVoiceNetwork _voiceNetwork;

    // 配置
    [SerializeField] private VoiceProximityConfig _config;

    // 初始化
    private void Awake() { /* 初始化 Photon Voice 2 */ }

    // 每帧更新空间化参数
    private void Update() { /* 更新所有语音接收器的 3D 参数 */ }
}

// 语音空间化处理器（挂在每个玩家的语音 Speaker 上）
public class VoiceSpatializer : MonoBehaviour
{
    private AudioSource _audioSource;
    private AudioLowPassFilter _lowPassFilter;
    private AudioEchoFilter _echoFilter;

    public void UpdateSpatialParams(Vector3 sourcePos, Vector3 listenerPos, float sanity)
    {
        float distance = Vector3.Distance(sourcePos, listenerPos);
        float distanceFactor = CalculateDistanceFalloff(distance);
        float obstructionFactor = CalculateObstructionFactor(sourcePos, listenerPos);
        float environmentFactor = GetEnvironmentFactor();

        _audioSource.volume = distanceFactor * obstructionFactor * environmentFactor;
        _audioSource.spatialBlend = 1.0f; // 完全 3D

        // 墙壁遮挡的低通滤波
        int wallCount = CountWalls(sourcePos, listenerPos);
        _lowPassFilter.cutoffFrequency = GetCutoffForWalls(wallCount);

        // 环境混响
        ApplyReverb(GetCurrentZoneType());
    }
}

// 理智语音效果
public class SanityVoiceEffect : MonoBehaviour { /* 根据理智值调整语音效果 */ }

// 噪音传播
public class NoisePropagation : MonoBehaviour { /* 将噪音等级与语音关联 */ }

// 语音模式管理
public class VoiceModeManager : MonoBehaviour { /* 根据游戏状态切换全局/接近模式 */ }

// 配置
[CreateAssetMenu(fileName = "VoiceProximityConfig", menuName = "LastMetro/Voice/ProximityConfig")]
public class VoiceProximityConfig : ScriptableObject
{
    [Header("距离衰减")]
    public float nearDistance = 3f;
    public float midDistance = 10f;
    public float midVolume = 0.4f;
    public float farDistance = 25f;

    [Header("障碍物遮挡")]
    public float obstructionPerWall = 0.3f;
    public float minObstruction = 0.1f;
    public float lowPassCutoffBase = 20000f;
    public float lowPassCutoffPerWall = 5000f;

    [Header("噪音传播")]
    public float voiceNoiseFactor = 0.3f;
    public float noiseMultiplier = 1.0f;

    [Header("理智效果")]
    public float sanityDistortionThreshold = 60f;
    public float sanityEchoThreshold = 40f;
    public float sanityMuffleThreshold = 20f;

    [Header("大厅设置")]
    public bool useGlobalVoiceInLobby = true;
}

// 事件常量
public static class VoiceEvents
{
    public const string VoiceModeChanged = "Voice.ModeChanged";
    public const string PlayerMuted = "Voice.PlayerMuted";
    public const string VoiceConnectionLost = "Voice.ConnectionLost";
    public const string VoiceConnectionRestored = "Voice.ConnectionRestored";
}
```

### 11. 带宽估算

| 数据类型 | 带宽（每人） | 4 人房间总计 |
|----------|------------|-------------|
| 语音数据（Opus 编码） | ~16 KB/s | ~64 KB/s |
| 语音元数据（位置等） | ~0.5 KB/s | ~2 KB/s |
| **总计** | ~16.5 KB/s | ~66 KB/s |

**优化**：静音检测（VAD）不传输静音数据，实际带宽通常 < 50 KB/s。

## 公式

### 1. 距离衰减因子

```
D_falloff(d) =
    1.0,                                                     if d ≤ d_near
    1.0 - (d - d_near) / (d_mid - d_near) × (1.0 - mid_vol), if d_near < d ≤ d_mid
    mid_vol × (1.0 - (d - d_mid) / (d_far - d_mid)),        if d_mid < d ≤ d_far
    0.0,                                                     if d > d_far
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| d | float | 0–∞ m | 声源与听者之间的距离 |
| d_near | float | 1–5 m | 近距离阈值（无衰减） |
| d_mid | float | 5–20 m | 中距离阈值 |
| mid_vol | float | 0.1–0.6 | 中距离音量 |
| d_far | float | 15–50 m | 远距离阈值（完全静音） |
| D_falloff | float | 0.0–1.0 | 距离衰减因子 |

**输出范围**：0.0–1.0。钳制到此范围。

**工作示例**：

- d = 2m, d_near = 3m: D_falloff = 1.0（近距，无衰减）
- d = 7m, d_near = 3m, d_mid = 10m, mid_vol = 0.4: D_falloff = 1.0 - (7-3)/(10-3) × (1.0-0.4) = 1.0 - 0.571 × 0.6 = 0.657
- d = 18m, d_mid = 10m, d_far = 25m, mid_vol = 0.4: D_falloff = 0.4 × (1.0 - (18-10)/(25-10)) = 0.4 × 0.467 = 0.187
- d = 30m, d_far = 25m: D_falloff = 0.0（超距，完全静音）

### 2. 障碍物遮挡因子

```
O_factor = max(O_min, 1.0 - N_walls × O_per_wall)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| N_walls | int | 0–5 | 声源与听者之间的墙壁数量 |
| O_per_wall | float | 0.1–0.5 | 每面墙的遮挡系数 |
| O_min | float | 0.0–0.3 | 最小遮挡因子 |
| O_factor | float | O_min–1.0 | 遮挡因子 |

**输出范围**：O_min–1.0。

**工作示例**（O_per_wall = 0.3, O_min = 0.1）：

- 0 面墙: O_factor = 1.0
- 1 面墙: O_factor = max(0.1, 1.0 - 0.3) = 0.7
- 2 面墙: O_factor = max(0.1, 1.0 - 0.6) = 0.4
- 3 面墙: O_factor = max(0.1, 1.0 - 0.9) = 0.1

### 3. 接收音量

```
V_received = V_base × D_falloff(d) × O_factor × E_factor
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| V_base | float | 0.0–1.0 | 原始语音音量 |
| D_falloff | float | 0.0–1.0 | 距离衰减因子 |
| O_factor | float | 0.1–1.0 | 障碍物遮挡因子 |
| E_factor | float | 0.8–1.2 | 环境因子 |
| V_received | float | 0.0–1.2 | 接收音量 |

**输出范围**：0.0–1.2（环境因子可能略微提升）。

**工作示例**：

- 近距离无遮挡: V_received = 1.0 × 1.0 × 1.0 × 1.0 = 1.0
- 中距离 1 面墙: V_received = 1.0 × 0.657 × 0.7 × 1.0 = 0.46
- 远距离 2 面墙: V_received = 1.0 × 0.187 × 0.4 × 1.0 = 0.075（几乎听不到）

### 4. 有效噪音等级

```
effective_noise = max(noise_level, voice_activity × voice_noise_factor)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| noise_level | float | 0.0–1.0 | 玩家移动产生的噪音等级 |
| voice_activity | float | 0.0–1.0 | 麦克风语音活动强度 |
| voice_noise_factor | float | 0.1–0.5 | 说话产生的噪音系数 |
| effective_noise | float | 0.0–1.0 | 有效噪音等级 |

**输出范围**：0.0–1.0。

**工作示例**：

- 静止不说话: effective_noise = max(0.0, 0.0 × 0.3) = 0.0
- 静止但说话: effective_noise = max(0.0, 0.8 × 0.3) = 0.24
- 冲刺不说话: effective_noise = max(1.0, 0.0 × 0.3) = 1.0
- 冲刺且说话: effective_noise = max(1.0, 0.8 × 0.3) = 1.0

## 边界情况

| # | 场景 | 触发条件 | 处理策略 |
|---|------|---------|---------|
| 1 | **玩家无麦克风** | 未检测到麦克风设备 | 禁用语音输入，显示"未检测到麦克风"提示；仍可听到其他人的语音 |
| 2 | **麦克风权限被拒** | 操作系统拒绝麦克风访问 | 提示玩家授予麦克风权限；降级为无语音模式 |
| 3 | **语音连接断开** | Photon Voice 2 连接中断 | 自动重连（2-5 秒），期间显示"语音连接中断"提示 |
| 4 | **回声/啸叫** | 扬声器播放被麦克风拾取 | 建议使用耳机；实现回声消除（AEC）；在设置中提供回声消除开关 |
| 5 | **背景噪音过大** | 玩家环境噪音持续触发 VAD | 提供噪音抑制开关；VAD 阈值可调节 |
| 6 | **多人同时说话** | 4 人同时发言 | Photon Voice 2 自动混合多路语音；距离衰减自然降低远距离语音优先级 |
| 7 | **玩家在不同房间/楼层** | 垂直距离的遮挡处理 | 墙壁检测射线使用 LayerMask 过滤地板/天花板；垂直距离通过距离衰减自然处理 |
| 8 | **语音延迟** | 网络延迟导致语音不同步 | Photon Voice 2 内置抖动缓冲（默认 60ms）；延迟 > 200ms 时语音体验受损 |
| 9 | **全局语音滥用** | 大厅阶段使用全局语音干扰他人 | 提供单人静音功能；Host 可踢出恶意玩家 |
| 10 | **语音设置重置** | 更换麦克风设备 | 监听设备变更事件，自动切换到新设备；提示玩家确认 |
| 11 | **极端距离** | 声源距离 > 100m | 距离 > d_far 时直接跳过音频处理，节省性能 |
| 12 | **实体对语音的反应** | 玩家说话是否吸引实体 | 追猎者在噪音 > 0.7 时可在 15m 范围内感知（与实体系统 #4 追猎者阈值 NoiseLevel > 0.7 一致）；冲刺 + 说话噪音最高 |

**防御性编码要点**：

- **性能优化**：距离 > d_far 的语音直接跳过处理，不消耗 DSP 资源
- **VAD（语音活动检测）**：静音时不传输数据，节省带宽
- **AEC（回声消除）**：内置回声消除算法，防止扬声器-麦克风循环
- **设备热插拔**：监听麦克风设备变更，自动切换

## 依赖关系

### 上游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 多人网络 #17 | 玩家位置数据（计算距离）、Photon Voice 2 基础设施 | `NetworkManager.GetPlayerPosition(actorId)`, `PlayerInfo.Position` |
| 多人网络 #17 | 游戏状态（决定语音模式） | `GameManager.CurrentState`, `EventBus.Subscribe(GameEvents.StateChanged)` |
| 玩家控制器 #9 | 玩家噪音等级（与语音叠加） | `PlayerController.NoiseLevel` (float 0.0–1.0) |
| 玩家控制器 #9 | 玩家移动状态（冲刺时喘气声） | `PlayerController.MovementState` (enum) |

### 下游被依赖（本系统被依赖）

| 系统 | 依赖内容 | 事件/接口 |
|------|---------|----------|
| 实体系统 #4 | 语音产生的噪音可用于实体感知 | `VoiceProximityChat.GetEffectiveNoise(playerId)` |
| 理智系统 #6 | 语音畸变效果的触发条件 | `EventBus.Subscribe(SanityEvents.SanityChanged)` |
| 恐怖导演 #21 | 语音活动作为恐怖节奏的输入 | 语音沉默/恐慌状态作为导演决策依据 |
| 队友状态面板 #27 | 语音连接状态显示 | `VoiceEvents.VoiceConnectionLost` |
| 资源系统 #7 | 对讲机远程通讯覆盖模式 | `IVoiceProximityChat.SetOverrideMode(VoiceOverrideMode, float)` |
| 菜单系统 #28 | 语音设置界面 | 麦克风选择、音量调节、噪音抑制开关 |

### 接口契约

```csharp
public interface IVoiceProximityChat
{
    // 语音模式（游戏状态切换用）
    VoiceMode CurrentMode { get; }
    void SetVoiceMode(VoiceMode mode);

    // 覆盖模式（对讲机等临时覆盖，用于资源系统 #7）
    void SetOverrideMode(VoiceOverrideMode mode, float duration);

    // 玩家控制
    void MuteLocalPlayer(bool mute);
    void MutePlayer(int actorId, bool mute);
    bool IsLocalPlayerMuted { get; }

    // 查询
    float GetEffectiveNoise(int actorId);
    float GetReceivedVolume(int sourceActorId, int listenerActorId);

    // 设置
    void SetMicrophoneDevice(string deviceName);
    void SetMicGain(float gain);
    void SetNoiseSuppression(bool enabled);
}

public enum VoiceMode
{
    Global,     // 大厅全局语音
    Proximity,  // 接近聊天
    Muted       // 静音
}

// 覆盖模式枚举（用于对讲机等临时语音覆盖场景）
public enum VoiceOverrideMode
{
    None,           // 无覆盖，使用正常 VoiceMode
    WalkieTalkie,   // 对讲机模式，跳过距离衰减
    Emergency       // 紧急模式，全局语音（预留）
}
```

## 调节旋钮

| 旋钮 | 类型 | 默认值 | 范围 | 说明 |
|------|------|--------|------|------|
| `nearDistance` | float | 3m | 1–5m | 近距离阈值，此范围内无衰减 |
| `midDistance` | float | 10m | 5–20m | 中距离阈值 |
| `midVolume` | float | 0.4 | 0.1–0.6 | 中距离音量 |
| `farDistance` | float | 25m | 15–50m | 远距离阈值，超出完全静音 |
| `obstructionPerWall` | float | 0.3 | 0.1–0.5 | 每面墙的遮挡系数 |
| `minObstruction` | float | 0.1 | 0.0–0.3 | 最小遮挡因子 |
| `voiceNoiseFactor` | float | 0.3 | 0.1–0.5 | 说话产生的噪音系数 |
| `noiseMultiplier` | float | 1.0 | 0.5–2.0 | 噪音传播倍率 |
| `sanityDistortionThreshold` | float | 60 | 30–80 | 开始产生语音畸变的理智阈值 |
| `sanityEchoThreshold` | float | 40 | 20–60 | 开始产生诡异回声的理智阈值 |
| `sanityMuffleThreshold` | float | 20 | 5–40 | 开始严重沉闷的理智阈值 |
| `vadThreshold` | float | 0.02 | 0.005–0.1 | 语音活动检测阈值 |
| `jitterBufferSizeMs` | float | 60ms | 30–200ms | 抖动缓冲大小 |
| `globalVoiceInLobby` | bool | true | — | 大厅是否使用全局语音 |
| `lowPassCutoffPerWall` | float | 5000 Hz | 2000–8000 Hz | 每面墙的低通截止频率降低量 |

## 视觉/音频需求

**语音指示 UI**：

| 状态 | 视觉效果 | 音频效果 |
|------|---------|---------|
| 本地玩家正在说话 | 麦克风图标在屏幕左下角亮起（绿色声波） | — |
| 远处队友在说话 | 队友名字旁的声波图标亮起（颜色随距离变化：绿→黄→红） | 声音随距离衰减 |
| 语音连接中断 | 屏幕右上角显示麦克风图标 + 红色叉号 | — |
| 本地麦克风静音 | 麦克风图标显示红色斜杠 | — |

**声波图标颜色**：

| 距离范围 | 颜色 | 含义 |
|----------|------|------|
| 0–3m（近距） | 绿色 | 清晰可听 |
| 3–10m（中距） | 黄色 | 可听但较弱 |
| 10–25m（远距） | 红色 | 模糊难辨 |
| > 25m | 灰色/不显示 | 听不到 |

**设计原则**：语音 UI 应极度克制。正常情况下几乎不可见，仅在说话/接收时短暂显示。不使用复杂的声波可视化——一个简单的图标足以。

## UI 需求

**语音设置界面**（由菜单系统 #28 实现）：

| 设置项 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| 麦克风设备 | 下拉菜单 | 系统默认 | 选择输入设备 |
| 麦克风音量 | 滑块 | 1.0 | 输入增益 |
| 语音音量 | 滑块 | 1.0 | 接收音量 |
| 噪音抑制 | 开关 | 开 | 抑制背景噪音 |
| 回声消除 | 开关 | 开 | AEC 开关 |
| 全局语音（大厅） | 开关 | 开 | 大厅阶段是否全局 |
| 语音活动检测阈值 | 滑块 | 0.02 | VAD 灵敏度 |

**HUD 语音指示**（由玩家 HUD #26 实现）：

- 左下角麦克风图标：本地玩家说话时亮起
- 队友名字旁声波图标：队友说话时亮起，颜色随距离变化

## 验收标准

| AC-1 | **GIVEN** 4 名玩家在大厅中 **WHEN** 任何人说话 **THEN** 所有玩家清晰听到，无距离衰减 |
| AC-2 | **GIVEN** 两名玩家相距 5m **WHEN** 其中一人说话 **THEN** 另一人听到音量约为 70%（无墙壁） |
| AC-3 | **GIVEN** 两名玩家相距 15m，中间有 1 面墙 **WHEN** 其中一人说话 **THEN** 另一人听到音量约为 30%，声音略微沉闷 |
| AC-4 | **GIVEN** 两名玩家相距 30m **WHEN** 其中一人说话 **THEN** 另一人完全听不到 |
| AC-5 | **GIVEN** 玩家理智值为 30 **WHEN** 该玩家说话 **THEN** 其他听到的玩家感知到声音有轻微失真和电流感 |
| AC-6 | **GIVEN** 玩家蹲伏静止 **WHEN** 不说话 **THEN** 噪音等级为 0.0，实体无法通过声音感知 |
| AC-7 | **GIVEN** 玩家冲刺 **WHEN** 同时说话 **THEN** 有效噪音等级为 1.0，实体在 15m 内可感知 |
| AC-8 | **GIVEN** 语音连接中断 **WHEN** 检查 HUD **THEN** 显示"语音连接中断"提示 |
| AC-9 | **GIVEN** 语音连接中断后恢复 **WHEN** 检查 HUD **THEN** 提示消失，语音自动恢复 |
| AC-10 | **GIVEN** 玩家在隧道区域 **WHEN** 说话 **THEN** 听者感知到明显的回声效果（延迟 ~300ms） |

## 开放问题

| # | 问题 | 选项 | 当前倾向 |
|---|------|------|---------|
| Q1 | **是否支持按键说话（PTT）模式？** | A) 仅开放麦；B) 仅 PTT；C) 两者可选 | C — 默认开放麦，设置中提供 PTT 选项。恐怖游戏中开放麦更能制造紧张感 |
| Q2 | **语音是否会被录制/回放？** | A) 不录制；B) 录制最近 30 秒可回放 | A — 隐私考虑，不录制语音。Phase 3 可考虑"电台录音"机制作为可选功能 |
| Q3 | **是否需要语音转文字？** | A) 不需要；B) 可选的语音转文字字幕 | B — Phase 2+ 实现。为听障玩家提供无障碍支持 |
| Q4 | **实体能否"模仿"玩家声音？** | A) 不能；B) 模仿者实体可以播放玩家的历史语音片段 | B — Phase 3+。模仿者实体可播放目标玩家最近的语音片段，制造信任危机。需要 Q2 的录制功能 |
| Q5 | **语音是否受异常站点影响？** | A) 不受影响；B) 异常站点中语音有额外效果（失真、延迟、回声增强） | B — 异常站点中所有语音添加轻微失真和延迟，增加不安感。与异常切换系统 #2 联动 |
| Q6 | **距离衰减曲线是否需要更复杂的模型？** | A) 分段线性足够；B) 使用对数/指数曲线更真实 | A — 分段线性已足够，且便于调节。如果测试中发现不自然再切换到对数曲线 |
| Q7 | **是否需要"喊叫"功能？** | A) 不需要；B) 按特定键可以增大语音传播距离 | B — Phase 2+。按住特定键（如 V）增大传播距离（d_far 扩展到 40m），但同时大幅增加噪音等级 |
