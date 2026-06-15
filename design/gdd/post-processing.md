# 后处理系统 (Post-Processing System) — 系统 #31

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 悬疑探索（异常视觉提示）、都市怪谈（氛围渲染）
> **层**: Layer 0 — Foundation（无上游依赖）

## 概述

**后处理系统**是末班地铁所有视觉恐怖效果的渲染基础设施层。它管理 URP Volume Profile 的运行时参数修改——色差、暗角、色调映射、雾气、画面噪点等。恐怖游戏 50% 的视觉恐怖来自后处理效果：低理智时屏幕边缘的色差让世界开始扭曲，异常切换时色温骤变让熟悉的地铁站变得陌生，实体靠近时画面失色让你本能地感到危险。后处理系统不决定"何时触发效果"（那是理智系统 #6、异常切换 #2、恐怖导演 #21 的职责），它决定"怎么渲染"——参数混合、过渡动画、性能优化、效果叠加。

**Player Fantasy**：你在一个看似正常的地铁站里走着，突然感觉画面不太对——边缘有一点点色差，色温好像冷了一度。你不确定是自己眼花还是环境真的变了。三秒后，灯光闪了一下，色差加重，雾气从走廊深处涌来——你终于确认：异常已经开始了。后处理系统让恐怖不是"突然弹出一个可怕的画面"，而是"世界在你眼前慢慢扭曲"。

## 玩家体验

**情感锚点**：微妙的视觉畸变。后处理效果最恐怖的时候不是全强度，而是"似有似无"——你不确定屏幕边缘的暗角是自己看错了还是真的在加重。这种不确定性是恐怖感的核心来源。

**核心时刻**：

| 时刻 | 体验 | 后处理效果 |
|------|------|-----------|
| 正常探索 | 画面干净，偶尔轻微暗角 | 无效果或极轻微效果 |
| 理智下降到警觉 | 屏幕边缘出现轻微色差 | Chromatic Aberration 0.15 |
| 异常切换瞬间 | 色温骤变、雾气涌入、画面抖动 | Color Temp -1500K, Fog 0.5, Grain 0.3 |
| 实体靠近 | 画面失色、噪点增加 | Saturation -30%, Grain 0.4 |
| 理智崩溃 | 视野收缩到黑色、画面破碎 | 自定义 Shader: 圆形收缩 + 裂纹 |
| 手电筒关闭 | 完全黑暗、暗角加深 | Vignette 0.8, Exposure -2.0 |

**效果叠加的关键体验**：

当多个系统同时触发效果时（如低理智 + 异常状态 + 实体靠近），后处理系统将效果合理叠加——不会出现"画面全黑什么都看不见"的挫败感，而是多种恐怖效果的有机融合。玩家感受到的是"所有坏事同时发生"的绝望，而不是"游戏在惩罚我"。

## 详细设计

### 1. 核心规则

| 原则 | 说明 |
|------|------|
| **渲染层** | 系统只负责"怎么渲染"，不决定"何时触发"——效果强度由上游系统控制 |
| **效果通道** | 每个 URP 后处理参数是一个独立的"效果通道"，各通道独立解析 |
| **最大值混合** | 同一通道有多个源时，取最大值（防止效果过饱和） |
| **平滑过渡** | 所有效果变化使用 smoothstep 插值，避免硬切 |
| **优先级覆盖** | 崩溃状态（Collapsed）覆盖所有其他效果 |
| **脏标记优化** | 仅在参数变化时更新 URP Volume，避免每帧写入 |
| **性能预算** | 后处理总开销不超过 2ms/帧 |

### 2. Volume 架构

**设计目标**：使用单个全局 URP Volume，通过代码动态修改 Profile 参数。

```
Main Camera
    │
    └── Global Volume (Priority: 100)
         └── Volume Profile
              ├── Chromatic Aberration (Intensity: 动态)
              ├── Vignette (Intensity: 动态)
              ├── Lens Distortion (Intensity: 动态)
              ├── Color Adjustments (Temperature, Tint, Saturation, Post Exposure)
              ├── Bloom (Intensity, Threshold)
              ├── Film Grain (Intensity)
              └── Depth of Field (Focal Length)
```

**为什么用单 Volume 而不是多 Volume 叠加？**

URP 的 Volume 系统设计用于空间混合（如从室内走到室外），不擅长同一空间内多个独立效果源的叠加。使用单 Volume + 代码控制参数可以精确控制每个通道的最终值，避免 Volume 优先级冲突。

### 3. 效果通道

每个 URP 后处理参数是一个独立的效果通道：

| 通道 | URP 组件 | 参数 | 范围 | 默认值 |
|------|---------|------|------|--------|
| ChromaticAberration | Chromatic Aberration | intensity | 0.0–1.0 | 0.0 |
| Vignette | Vignette | intensity | 0.0–1.0 | 0.0 |
| LensDistortion | Lens Distortion | intensity | -1.0–1.0 | 0.0 |
| ColorTemperature | Color Adjustments | temperature | -2000–2000 | 0.0 |
| ColorTint | Color Adjustments | tint | -1.0–1.0 | 0.0 |
| Saturation | Color Adjustments | saturation | -100–100 | 0.0 |

> **色彩参数单位说明**：所有色彩调整参数（Saturation、ColorTemperature、ColorTint、PostExposure）单位为 URP Color Adjustments 标准。Saturation 范围 -100 到 100（0 = 原始饱和度，-100 = 完全去色，+100 = 最大饱和度）。
| PostExposure | Color Adjustments | postExposure | -5.0–5.0 | 0.0 |
| BloomIntensity | Bloom | intensity | 0.0–5.0 | 0.0 |
| BloomThreshold | Bloom | threshold | 0.0–5.0 | 0.9 |
| FilmGrain | Film Grain | intensity | 0.0–1.0 | 0.0 |
| FogDensity | 雾气（自定义或 URP 雾） | density | 0.0–1.0 | 0.0 |

**通道分组**（用于调试和配置）：

| 分组 | 通道 | 说明 |
|------|------|------|
| 畸变 | ChromaticAberration, Vignette, LensDistortion | 画面几何畸变 |
| 色彩 | ColorTemperature, ColorTint, Saturation, PostExposure | 色彩空间调整 |
| 粒子 | BloomIntensity, FilmGrain | 光学粒子效果 |
| 环境 | FogDensity | 环境雾气 |

### 4. 效果源系统

每个上游系统注册为一个"效果源"，提供它对各通道的强度值：

```csharp
public class EffectSource
{
    public string SourceId;        // 唯一标识（如 "sanity", "anomaly"）
    public int Priority;           // 优先级（数值越大优先级越高）
    public Dictionary<PostProcessChannel, float> ChannelIntensities; // 通道强度
    public float TransitionDuration; // 过渡时长（秒）
}
```

**预定义效果源**：

| 源 ID | 优先级 | 驱动系统 | 通道 |
|-------|--------|---------|------|
| `sanity` | 10 | 理智系统 #6 | ChromaticAberration, Vignette, LensDistortion, Saturation, FilmGrain |
| `anomaly` | 20 | 异常切换 #2 | ColorTemperature, ColorTint, FogDensity, ChromaticAberration, Vignette |
| `entity` | 15 | 实体系统 #4 | Saturation, FilmGrain, PostExposure |
| `flashlight` | 5 | 手电筒系统 #34 | Vignette, PostExposure |
| `terror` | 8 | 恐怖导演 #21 | BloomIntensity, FilmGrain, Vignette |
| `collapsed` | 100 | 理智系统 #6 | 全部通道（崩溃覆盖） |

### 5. 混合解析

**设计目标**：当多个效果源同时影响同一通道时，使用"最大值"策略解析最终值。

**解析规则**：

```
对于每个通道 C:
    如果 collapsed 源激活:
        resolved[C] = collapsed[C]  // 崩溃覆盖一切
    否则:
        resolved[C] = max(所有活跃源对通道 C 的强度值)
```

**为什么用最大值而不是叠加？**

- 叠加会导致效果过饱和（色差 0.6 + 0.4 = 1.0，画面全花）
- 最大值保证效果不会超过单个源的最大设计值
- 符合玩家直觉："最严重的那个效果"决定了画面感受
- 设计师可以独立调每个源的强度，不用担心组合爆炸

**崩溃状态特殊处理**：

崩溃状态使用自定义 Shader 实现视野收缩动画，不走标准通道混合。当崩溃激活时：
1. 所有标准通道设为最大值（暗角 1.0、色差 1.0、噪点 1.0）
2. 同时激活自定义崩溃 Shader（圆形收缩 + 裂纹效果）
3. 崩溃恢复后，所有通道平滑过渡回正常值

### 6. 过渡动画

**设计目标**：所有效果变化使用平滑过渡，避免硬切造成的视觉断裂。

**过渡公式**（smoothstep 插值）：

```
V(t) = V_start + (V_target - V_start) × Smoothstep(t / T)
```

其中 Smoothstep 曲线：

```
Smoothstep(x) = 3x² - 2x³
```

**每个通道独立过渡**：

每个效果源的每个通道有独立的过渡状态：

```csharp
private struct ChannelTransition
{
    public float CurrentValue;    // 当前值
    public float TargetValue;     // 目标值
    public float StartValue;      // 过渡开始时的值
    public float ElapsedTime;     // 已用时间
    public float Duration;        // 过渡时长
    public bool IsTransitioning;  // 是否正在过渡
}
```

**过渡时长**：

| 源 | 默认过渡时长 | 说明 |
|----|------------|------|
| sanity | 0.3s | 理智变化较快，过渡要跟上 |
| anomaly | 1.5s | 异常切换是重大事件，过渡要沉稳 |
| entity | 0.5s | 实体靠近需要可感知但不突兀 |
| flashlight | 0.2s | 手电筒开关要快 |
| terror | 1.0s | 恐怖氛围渐变 |
| collapsed | 2.0s | 崩溃是缓慢的视野收缩 |

### 7. 每帧更新流程

```
每帧更新（仅在有脏标记时执行）:
    │
    ├─ 1. 收集所有活跃效果源的通道强度
    │
    ├─ 2. 对每个通道，更新过渡动画
    │     ChannelTransition.Update(deltaTime)
    │
    ├─ 3. 解析最终值（最大值策略）
    │     对每个通道 C:
    │       resolved[C] = max(所有源的过渡后值[C])
    │
    ├─ 4. 检查值是否变化（与上一帧比较）
    │     如果无变化 → 跳过步骤 5
    │
    ├─ 5. 应用到 URP Volume Profile
    │     chromaticAberration.intensity = resolved[ChromaticAberration]
    │     vignette.intensity = resolved[Vignette]
    │     ...
    │
    └─ 6. 清除脏标记
```

### 8. 性能优化

| 优化策略 | 说明 | 预期节省 |
|---------|------|---------|
| 脏标记 | 仅在源强度变化时标记脏，不每帧更新 | 70% 帧跳过更新 |
| 值缓存 | 缓存上一帧的解析值，仅在变化时写入 URP | 减少 URP 参数写入 |
| 通道跳过 | 值为 0 的通道不写入 URP Profile | 减少无效写入 |
| 批量更新 | 所有通道在一次操作中更新，避免多次 Volume.Update() | 减少 Volume 重建 |

**性能预算分配**：

| 操作 | 预算 |
|------|------|
| 源收集 + 解析 | < 0.1ms |
| 过渡动画更新 | < 0.2ms |
| URP Volume 参数写入 | < 0.5ms |
| URP 渲染（由 URP 管理） | < 1.2ms |
| **总计** | **< 2.0ms** |

### 9. 代码结构

```csharp
// 效果通道枚举
public enum PostProcessChannel
{
    ChromaticAberration,
    Vignette,
    LensDistortion,
    ColorTemperature,
    ColorTint,
    Saturation,
    PostExposure,
    BloomIntensity,
    BloomThreshold,
    FilmGrain,
    FogDensity
}

// 效果源
public class EffectSource
{
    public string SourceId;
    public int Priority;
    public float TransitionDuration;
    public Dictionary<PostProcessChannel, float> ChannelIntensities;
}

// 主管理器（单例）
public class PostProcessingManager : MonoBehaviour
{
    public static PostProcessingManager Instance { get; private set; }

    // URP Volume 引用
    [SerializeField] private Volume _globalVolume;
    private VolumeProfile _profile;

    // 效果源注册表
    private Dictionary<string, EffectSource> _activeSources;

    // 每个通道的过渡状态
    private Dictionary<PostProcessChannel, ChannelTransition> _channelTransitions;

    // 脏标记
    private bool _isDirty;

    // 上一帧的解析值（用于变化检测）
    private Dictionary<PostProcessChannel, float> _lastResolvedValues;

    // 初始化
    private void Awake()
    {
        Instance = this;
        _profile = _globalVolume.profile;
        InitializeChannels();
    }

    // 公共接口
    public void RegisterSource(string sourceId, int priority, float transitionDuration);
    public void UnregisterSource(string sourceId);
    public void SetChannelIntensity(string sourceId, PostProcessChannel channel, float intensity);
    public void SetChannelIntensities(string sourceId, Dictionary<PostProcessChannel, float> intensities);
    public float GetResolvedIntensity(PostProcessChannel channel);
    public void ResetAll(float transitionDuration);

    // 每帧更新
    private void LateUpdate()
    {
        if (!_isDirty) return;
        UpdateTransitions(Time.deltaTime);
        ResolveAndApply();
        _isDirty = false;
    }
}
```

### 10. 接口契约

```csharp
public interface IPostProcessingManager
{
    // 注册/注销效果源
    void RegisterSource(string sourceId, int priority, float transitionDuration);
    void UnregisterSource(string sourceId);

    // 设置通道强度
    void SetChannelIntensity(string sourceId, PostProcessChannel channel, float intensity);
    void SetChannelIntensities(string sourceId, Dictionary<PostProcessChannel, float> intensities);

    // 查询
    float GetResolvedIntensity(PostProcessChannel channel);
    float GetSourceIntensity(string sourceId, PostProcessChannel channel);
    bool IsSourceActive(string sourceId);

    // 重置
    void ResetAll(float transitionDuration);
    void ResetSource(string sourceId, float transitionDuration);
}
```

## 公式

### 1. 通道解析（最大值策略）

```
R_c = max(S₁_c, S₂_c, ..., Sₙ_c)    (collapsed 未激活时)
R_c = C_c                              (collapsed 激活时)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| R_c | float | 通道定义范围 | 通道 c 的最终解析值 |
| Sᵢ_c | float | 通道定义范围 | 效果源 i 对通道 c 的过渡后强度值 |
| C_c | float | 通道定义范围 | 崩溃源对通道 c 的强度值 |
| n | int | 1–6 | 活跃效果源数量 |

**输出范围**：取决于通道定义（如 ChromaticAberration 为 0.0–1.0）。

**工作示例**（ChromaticAberration 通道）：

- 源 sanity 强度 0.3，源 anomaly 强度 0.5：R = max(0.3, 0.5) = 0.5
- 源 sanity 强度 0.6，源 anomaly 强度 0.4：R = max(0.6, 0.4) = 0.6
- 崩溃激活，崩溃强度 1.0：R = 1.0（覆盖一切）

### 2. 过渡插值（Smoothstep）

```
V(t) = V_start + (V_target - V_start) × Smoothstep(t / T)
Smoothstep(x) = 3x² - 2x³
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| V_start | float | 通道范围 | 过渡开始时的值 |
| V_target | float | 通道范围 | 目标值 |
| T | float | 0.1–5.0s | 过渡时长 |
| t | float | 0–T | 已用时间 |
| V(t) | float | 通道范围 | 当前值 |

**输出范围**：V_start 到 V_target 之间。

**工作示例**（Vignette，V_start = 0.0, V_target = 0.5, T = 1.0s）：

- t = 0.0s: V = 0.0 + 0.5 × Smoothstep(0.0) = 0.0
- t = 0.25s: V = 0.0 + 0.5 × Smoothstep(0.25) = 0.5 × 0.156 = 0.078
- t = 0.5s: V = 0.0 + 0.5 × Smoothstep(0.5) = 0.5 × 0.5 = 0.25
- t = 0.75s: V = 0.0 + 0.5 × Smoothstep(0.75) = 0.5 × 0.844 = 0.422
- t = 1.0s: V = 0.0 + 0.5 × Smoothstep(1.0) = 0.5

### 3. 理智→通道映射

```
I_c = TierBase_c + (SanityNorm × TierRange_c)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| I_c | float | 通道范围 | 通道 c 的目标强度 |
| TierBase_c | float | 通道范围 | 当前理智区间的基础强度 |
| SanityNorm | float | 0.0–1.0 | 区间内归一化理智值（0 = 区间底部，1 = 区间顶部） |
| TierRange_c | float | 通道范围 | 区间内的强度变化范围 |

**工作示例**（ChromaticAberration，恐慌区间 50–30）：

- 区间基础 TierBase = 0.3（恐慌底部强度）
- 区间范围 TierRange = 0.2（恐慌区间内从 0.3 到 0.5）
- 理智 45（恐慌区间内，SanityNorm = (45-30)/(50-30) = 0.75）：
  I = 0.3 + 0.75 × 0.2 = 0.45
- 理智 35（恐慌区间内，SanityNorm = (35-30)/(50-30) = 0.25）：
  I = 0.3 + 0.25 × 0.2 = 0.35

### 4. 异常强度→通道映射

```
I_c = AnomalyIntensity × MaxIntensity_c
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| I_c | float | 通道范围 | 通道 c 的目标强度 |
| AnomalyIntensity | float | 0.0–1.0 | 异常切换系统提供的异常强度（切换后 30s 渐变到 1.0） |
| MaxIntensity_c | float | 通道范围 | 该通道在完全异常状态下的最大强度 |

**工作示例**（ColorTemperature，MaxIntensity = -1500K）：

- 异常强度 0.0（正常）：I = 0.0 × (-1500) = 0K（无变化）
- 异常强度 0.5（切换后 15s）：I = 0.5 × (-1500) = -750K
- 异常强度 1.0（完全异常）：I = 1.0 × (-1500) = -1500K

### 5. 性能开销估算

```
T_frame = T_collect + T_transition + T_resolve + T_apply
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| T_collect | float | 0.01–0.05ms | 收集所有源的通道强度 |
| T_transition | float | 0.05–0.15ms | 更新过渡动画（11 通道 × smoothstep） |
| T_resolve | float | 0.02–0.08ms | 解析最终值（11 通道 × max） |
| T_apply | float | 0.1–0.5ms | 写入 URP Volume Profile |
| T_frame | float | 0.18–0.78ms | 总 CPU 开销（不含 URP 渲染） |

**输出范围**：远低于 2ms 预算。URP 渲染开销（~1.2ms）由 URP 管理，不计入本系统。

**工作示例**（典型帧，3 个活跃源，5 个活跃通道）：

- T_collect = 0.03ms
- T_transition = 0.08ms
- T_resolve = 0.04ms
- T_apply = 0.2ms（5 个通道写入）
- T_frame = 0.35ms

## 边界情况

| # | 场景 | 处理方式 |
|---|------|---------|
| 1 | **多个源同时驱动同一通道** | 最大值策略：取所有源中该通道的最大强度值。不会叠加导致过饱和 |
| 2 | **理智区间频繁切换（如在 70-72 之间）** | 过渡动画自然去抖：短于过渡时长的切换不会产生可感知的画面变化 |
| 3 | **崩溃状态与其他效果共存** | 崩溃优先级最高（100），覆盖所有其他源的通道值。崩溃恢复后其他源的效果平滑恢复 |
| 4 | **效果源突然注销（如实体死亡）** | 该源的所有通道目标值设为 0，平滑过渡回零。不会硬切 |
| 5 | **单帧内多个源同时变化** | 每个通道独立解析，互不影响。同一帧内 sanity 和 anomaly 同时变化，各自通道独立过渡 |
| 6 | **Volume Profile 缺失或损坏** | 启动时检测，失败则禁用后处理系统，记录错误日志。游戏仍可运行但无视觉效果 |
| 7 | **场景切换时的后处理状态** | 场景切换时调用 ResetAll(0.0f)，立即清除所有效果。新场景重新初始化 Volume Profile |
| 8 | **不同玩家的后处理效果不同** | 后处理是本地效果，每个客户端独立计算自己的效果。其他玩家的理智/崩溃不影响你的画面 |
| 9 | **过渡时长不同的通道同时变化** | 各通道独立计时。色差 0.3s 过渡完成时，暗角可能还在 1.5s 过渡中 |
| 10 | **游戏暂停时的过渡动画** | 暂停时 deltaTime = 0，过渡动画冻结。恢复后继续 |
| 11 | **效果强度超过通道范围** | 写入 URP 前钳制到通道定义范围。不会因 bug 导致异常画面 |
| 12 | **高频强度更新（如理智持续下降）** | 脏标记机制：同一帧内多次 SetChannelIntensity 只触发一次解析。过渡动画平滑处理高频变化 |

## 依赖关系

### 上游依赖

无。后处理是 Layer 0 Foundation，不依赖任何其他系统。

### 下游依赖（本系统被依赖）

| 系统 | 依赖内容 | 事件/接口 |
|------|---------|----------|
| 理智系统 #6 | 低理智视觉效果（色差、暗角、畸变） | `SetChannelIntensities("sanity", ...)`, `RegisterSource("sanity", 10, 0.3f)` |
| 异常切换 #2 | 切换时视觉变化（色温、雾气、畸变） | `SetChannelIntensities("anomaly", ...)`, `RegisterSource("anomaly", 20, 1.5f)` |
| 手电筒系统 #34 | 无光时暗角、曝光降低 | `SetChannelIntensities("flashlight", ...)`, `RegisterSource("flashlight", 5, 0.2f)` |
| 实体视觉 #32 | 实体靠近时画面效果 | `SetChannelIntensities("entity", ...)`, `RegisterSource("entity", 15, 0.5f)` |
| 恐怖导演 #21 | 紧张度驱动的画面效果 | `SetChannelIntensities("terror", ...)`, `RegisterSource("terror", 8, 1.0f)` |

### 接口契约

```csharp
public interface IPostProcessingManager
{
    // 生命周期
    void RegisterSource(string sourceId, int priority, float transitionDuration);
    void UnregisterSource(string sourceId);

    // 强度设置
    void SetChannelIntensity(string sourceId, PostProcessChannel channel, float intensity);
    void SetChannelIntensities(string sourceId, Dictionary<PostProcessChannel, float> intensities);

    // 查询
    float GetResolvedIntensity(PostProcessChannel channel);
    float GetSourceIntensity(string sourceId, PostProcessChannel channel);
    bool IsSourceActive(string sourceId);

    // 重置
    void ResetAll(float transitionDuration);
    void ResetSource(string sourceId, float transitionDuration);
}
```

## 调节旋钮

| 旋钮 | 类型 | 范围 | 默认值 | 影响 |
|------|------|------|--------|------|
| `sanityTransitionDuration` | float | 0.1–2.0s | 0.3 | 理智效果过渡时长。太短→画面抖动；太长→响应迟钝 |
| `anomalyTransitionDuration` | float | 0.5–5.0s | 1.5 | 异常切换过渡时长。太短→不够沉稳；太长→玩家等太久 |
| `entityTransitionDuration` | float | 0.2–2.0s | 0.5 | 实体效果过渡时长 |
| `flashlightTransitionDuration` | float | 0.1–1.0s | 0.2 | 手电筒效果过渡时长 |
| `terrorTransitionDuration` | float | 0.5–3.0s | 1.0 | 恐怖氛围过渡时长 |
| `collapsedTransitionDuration` | float | 1.0–5.0s | 2.0 | 崩溃效果过渡时长 |
| `collapsedPriority` | int | 50–200 | 100 | 崩溃状态优先级。确保覆盖所有其他源 |
| `maxChromaticAberration` | float | 0.0–1.0 | 0.8 | 色差上限。太高→画面全花 |
| `maxVignette` | float | 0.0–1.0 | 0.9 | 暗角上限。太高→什么都看不见 |
| `maxLensDistortion` | float | 0.0–1.0 | 0.5 | 畸变上限。太高→眩晕 |
| `maxFilmGrain` | float | 0.0–1.0 | 0.6 | 噪点上限。太高→画面太脏 |
| `maxFogDensity` | float | 0.0–1.0 | 0.7 | 雾气上限。太高→能见度过低 |
| `colorTemperatureRange` | float | 0–3000 | 1500 | 色温变化范围（±K）。控制异常状态的冷暖感 |
| `bloomIntensityMax` | float | 0.0–5.0 | 2.0 | 泛光上限。太高→光晕溢出 |
| `dirtyCheckInterval` | float | 0–0.1s | 0.0 | 脏标记检查间隔。0 = 每帧检查 |
| `effectIntensityMultiplier` | float | 0.5–2.0 | 1.0 | 全局效果强度乘数。应用于所有效果源的最终强度值，用于快速调节整体后处理浓度（如低配设备降低到 0.7） |

## 视觉/音频

### 效果通道详细参数

**理智系统效果（按区间）**：

| 区间 | ChromaticAberration | Vignette | LensDistortion | Saturation | FilmGrain |
|------|-------------------|----------|----------------|------------|-----------|
| 正常 (100-70) | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 警觉 (70-50) | 0.0–0.15 | 0.0–0.2 | 0.0 | 0.0 | 0.0–0.1 |
| 恐慌 (50-30) | 0.15–0.4 | 0.2–0.4 | 0.0–0.1 | 0.0–(-15) | 0.1–0.2 |
| 崩溃边缘 (30-10) | 0.4–0.7 | 0.4–0.7 | 0.1–0.2 | -15–(-30) | 0.2–0.4 |
| 崩溃 (10-0) | 0.7–1.0 | 0.7–1.0 | 0.2–0.3 | -30–(-50) | 0.4–0.6 + 自定义 Shader |

**异常切换效果**：

| 参数 | 正常状态 | 切换过渡中 | 完全异常 |
|------|---------|-----------|---------|
| ColorTemperature | 0K | 0 → -1500K（1.5s） | -1500K |
| ColorTint | 0.0 | 0.0 → -0.3 | -0.3 |
| FogDensity | 0.0 | 0.0 → 0.5 | 0.5 |
| ChromaticAberration | 0.0 | 0.0 → 0.2 | 0.2 |
| Vignette | 0.0 | 0.0 → 0.3 | 0.3 |

**实体靠近效果**（按距离）：

| 距离 | Saturation | FilmGrain | PostExposure |
|------|------------|-----------|--------------|
| > 20m | 0.0 | 0.0 | 0.0 |
| 20-10m | 0 → -10 | 0.0–0.1 | 0.0 |
| 10-5m | -10 → -25 | 0.1–0.3 | 0.0 → -0.3 |
| 5-2m | -25 → -40 | 0.3–0.5 | -0.3 → -0.6 |
| < 2m | -40 → -50 | 0.5 → 0.6 | -0.6 → -0.8 |

**崩溃状态效果**：

| 效果 | 值 | 说明 |
|------|------|------|
| ChromaticAberration | 1.0 | 最大色差 |
| Vignette | 1.0 | 全暗角 |
| LensDistortion | 0.3 | 轻度畸变 |
| Saturation | -80 | 几乎去色 |
| FilmGrain | 0.8 | 强噪点 |
| 自定义 Shader | — | 圆形视野收缩 + 裂纹效果 |

## UI 需求

后处理系统无 UI 需求。所有视觉效果直接渲染到游戏画面，不涉及 UI 元素。

**UI 与后处理的关系**：UI 不受后处理影响。恐怖游戏中 UI 必须始终可读——理智条、倒计时、交互提示等信息在玩家最紧张时反而最关键，不能被色差或暗角遮挡。技术实现上，UI Canvas 渲染在后处理之后（使用独立的 Camera 或 Canvas 排序层），确保 UI 始终清晰。

## 验收标准

| # | 标准 | 验证方法 |
|---|------|---------|
| AC-1 | 理智从 70 降到 50 时，色差从 0 平滑过渡到 0.15（无硬切） | 自动化测试：设置理智从 70 线性降到 50，每帧采样色差值，验证单调递增且无跳变 |
| AC-2 | 异常切换时，色温在 1.5s 内从 0K 平滑过渡到 -1500K | 手动测试：触发异常切换，观察色温变化是否平滑 |
| AC-3 | 理智 0.4 + 异常 0.6 同时影响色差时，最终值为 0.6（最大值策略） | 自动化测试：同时设置两个源，验证最终值为 max |
| AC-4 | 崩溃状态覆盖所有其他效果源 | 自动化测试：设置 sanity 和 anomaly 效果，触发崩溃，验证所有通道被崩溃值覆盖 |
| AC-5 | 崩溃恢复后，其他效果源的效果平滑恢复 | 手动测试：触发崩溃，等待恢复，验证效果回到崩溃前的状态 |
| AC-6 | 后处理 CPU 开销不超过 2ms/帧 | 性能测试：在最坏情况下（6 个源、11 个通道全部活跃），使用 Profiler 验证 CPU 开销 |
| AC-7 | 效果源注销后，对应通道平滑过渡回 0 | 自动化测试：注册源、设置强度、注销源，验证通道值平滑降回 0 |
| AC-8 | 场景切换时所有效果正确重置 | 手动测试：在效果激活时切换场景，验证新场景无残留效果 |

## 开放问题

| # | 问题 | 选项 | 当前倾向 |
|---|------|------|---------|
| Q1 | **崩溃状态是否使用自定义 Shader 还是纯 URP 后处理？** | A) 自定义 Shader（圆形收缩 + 裂纹）；B) 纯 URP 后处理（强暗角 + 色差模拟） | **已决定**：Phase 3 实现自定义 Shader（方案 A）。MVP 先用 URP Vignette + 色差模拟崩溃效果（方案 B），确保崩溃状态在 MVP 可体验，Shader 留到 Phase 3 精修 |
| Q2 | **异常切换时是否需要屏幕闪烁效果？** | A) 有短暂白闪/黑闪（1-2 帧）；B) 无闪烁，纯渐变 | A — 闪烁是异常切换的标志性瞬间，但需要控制时长避免癫痫风险 |
| Q3 | **色温偏移的方向（冷色 vs 暖色）？** | A) 异常状态偏冷（-1500K，蓝绿调）；B) 异常状态偏暖（+1500K，橙红调） | A — 冷色更符合"地铁站变阴冷"的恐怖感。但可作为调节旋钮 |
| Q4 | **是否支持玩家关闭部分后处理效果？** | A) 全部强制开启；B) 提供设置菜单关闭部分效果（色差、畸变、噪点） | B — 部分玩家对色差/畸变敏感（眩晕），应提供关闭选项 |
| Q5 | **实体靠近效果是否应该与实体类型关联？** | A) 所有实体相同效果；B) 不同实体不同效果（注视者偏蓝，追猎者偏红） | B — 增加辨识度，但增加设计复杂度。MVP 可先用 A |
| Q6 | **后处理效果是否影响游戏 UI（如理智条、倒计时）？** | A) 影响（UI 也受色差/畸变影响）；B) 不影响（UI 在后处理之后渲染） | B — UI 应该清晰可读，后处理只影响游戏画面 |

---

### 脚注

- 咨询了 art-director：恐怖游戏的后处理核心是"微妙的畸变"而非"猛烈的特效"。色差和暗角应该在 0.1-0.3 范围内就能制造不安感，而不是非要到 0.8-1.0。崩溃状态是唯一应该使用极端值的场景。
- 咨询了 technical-director：URP Volume Profile 的运行时修改性能良好，但应避免每帧重建 Volume。使用脏标记 + 值缓存可以将 CPU 开销控制在 0.5ms 以内。
- 咨询了 gameplay-programmer：最大值混合策略是最简单且最可控的方案。叠加策略会导致设计师无法预判多效果组合的最终画面，增加调试难度。
