# 恐怖导演系统 (Terror Director) — 系统 #21

> **状态**: 已设计
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 悬疑探索（节奏控制）、社交紧张（集体恐惧峰值）、都市怪谈（环境恐怖调度）
> **层**: Layer 2 — Feature（上游：音频管理 #20、理智系统 #6、异常切换 #2）

## 概述

**恐怖导演系统**是末班地铁的"隐形导演"，控制恐怖体验的节奏——何时紧张、何时释放、何时制造寂静、何时引爆恐惧。它不决定"放什么内容"（那是音频管理和实体系统的职责），它决定"何时放、放多强"。恐怖导演根据玩家状态（理智值、实体距离、异常状态）动态调整紧张度曲线，确保体验既不会太无聊（长时间无事发生）也不会太疲劳（持续高潮导致麻木）。核心设计原则：恐怖来自"节奏"，不是"堆砌"。

**Player Fantasy**：我走进一个安静的地铁站，只有空调嗡鸣和远处的广播声。气氛平静但不放松——我知道这种安静不会持续太久。果然，灯光开始微微闪烁，低频嗡鸣渐渐渗入。心跳加速。然后——一切恢复正常。我松了口气。但三分钟后，灯光再次闪烁，这次伴随广播失真。紧张感比上次更强。我开始跑。恐怖导演让我体验了一场精心编排的恐怖电影——我不是观众，我是主角。


## 玩家体验

**情感锚点**：波浪形的恐惧。你不会一直处于恐惧中（那会麻木），也不会一直安全（那会无聊）。恐怖导演像一个看不见的手，在你放松时拉紧弦，在你快要崩溃时给你喘息的空间。你永远不知道下一波恐惧何时到来，但你知道它一定会来。

**情绪弧线**：

```
探索期 (低紧张) → 铺垫期 (紧张渐升) → 高潮期 (紧张峰值) → 释放期 (紧张下降) → 探索期 ...
      安全感            不安感增加          肾上腺素           喘息空间
```

**核心时刻**：

| 时刻 | 体验 | 恐怖导演行为 |
|------|------|-------------|
| 进入新站点 | 短暂的安全感，环境音平静 | 紧张度重置为低值，开始新的周期 |
| 正常探索 | 偶尔的小音效提醒你"这里不安全" | 紧张度缓慢上升，触发零散的环境音效 |
| 灯光闪烁 | 紧张感突然拉高，你停下脚步 | 异常预兆触发紧张度尖峰 |
| 异常切换 | 恐惧爆发，全员警觉 | 紧张度飙升到接近 1.0，维持数秒 |
| 异常持续 | 持续不安，但不是持续恐惧 | 紧张度从峰值缓慢下降，维持中等水平 |
| 寂静时刻 | 什么都没发生，但更可怕了 | 紧张度降到极低，所有音效暂停 |
| 实体接近 | 生理恐惧，心跳加速 | 实体距离叠加紧张度，心跳声渐强 |
| 低理智时 | 你已经够害怕了，不需要外部刺激 | 恐怖导演降低外部紧张度（减法设计） |


## 详细设计

### 1. 紧张度曲线模型

恐怖导演使用**连续正弦波 + 事件修正**的混合模型驱动紧张度。基础节奏由正弦波提供平滑的波浪形变化，突发事件（异常切换、实体接近）叠加尖峰修正。

**核心公式**：

```
T_final = (T_base × SanityDampener × MasterMultiplier + T_anomaly + T_entity).Clamp(0, 1)
```

**基础正弦波**：

```
T_base = Baseline + Amplitude × sin(2π × t / Period + Phase)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| Baseline | float | 0.2–0.5 | 基线紧张度（波形中心） |
| Amplitude | float | 0.1–0.4 | 波形振幅（波峰与基线的距离） |
| Period | float | 60–300s | 周期时长（一个完整波浪的时间） |
| t | float | 0–∞ | 当前时间（秒） |
| Phase | float | 0–2π | 相位偏移（用于多人游戏中不同玩家的错开） |
| T_base | float | Baseline±Amplitude | 基础紧张度输出 |

**输出范围**：Baseline - Amplitude 到 Baseline + Amplitude。默认 Baseline=0.35, Amplitude=0.25 → 输出范围 0.10–0.60。

**工作示例**（Baseline=0.35, Amplitude=0.25, Period=90s）：

- t=0s: T_base = 0.35 + 0.25 × sin(0) = 0.35（基线）
- t=22.5s: T_base = 0.35 + 0.25 × sin(π/2) = 0.60（波峰）
- t=45s: T_base = 0.35 + 0.25 × sin(π) = 0.35（回到基线）
- t=67.5s: T_base = 0.35 + 0.25 × sin(3π/2) = 0.10（波谷）
- t=90s: T_base = 0.35 + 0.25 × sin(2π) = 0.35（回到基线，完成一个周期）

### 2. 理智抑制因子

当玩家理智值较低时，恐怖导演**降低**外部恐怖刺激。这是"减法设计"——玩家已经被自己吓到了，不需要外部再加压。

```
SanityDampener = 1.0 - SanityReduction × (1.0 - MinSanity / 100)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| SanityReduction | float | 0.0–0.8 | 理智抑制强度（调节旋钮） |
| MinSanity | float | 0–100 | 全队最低理智值（多人取最低值，非平均） |
| SanityDampener | float | 0.2–1.0 | 抑制因子（1.0 = 无抑制） |

**输出范围**：1.0 - SanityReduction 到 1.0。默认 SanityReduction=0.5 → 输出范围 0.50–1.00。

**工作示例**（SanityReduction=0.5）：

- MinSanity=100（正常）: Dampener = 1.0 - 0.5 × (1.0 - 1.0) = 1.00（无抑制）
- MinSanity=70（警觉）: Dampener = 1.0 - 0.5 × (1.0 - 0.7) = 0.85（轻微抑制）
- MinSanity=50（恐慌）: Dampener = 1.0 - 0.5 × (1.0 - 0.5) = 0.75（中等抑制）
- MinSanity=30（崩溃边缘）: Dampener = 1.0 - 0.5 × (1.0 - 0.3) = 0.65（强抑制）
- MinSanity=10（崩溃）: Dampener = 1.0 - 0.5 × (1.0 - 0.1) = 0.55（最大抑制）

**多人策略**：取全队最低理智值作为 `MinSanity`，确保最脆弱的玩家不会被过度刺激。

### 3. 异常切换尖峰

异常切换时，紧张度产生短暂的尖峰，随后缓慢衰减。

```
T_anomaly = AnomalySpike × DecayFactor(t - t_switch)
```

**衰减函数**：

```
DecayFactor(Δt) = max(0, 1.0 - Δt / AnomalyDecayTime)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| AnomalySpike | float | 0.0–1.0 | 异常切换尖峰强度 |
| Δt | float | 0–∞ s | 距离异常切换的时间（秒） |
| AnomalyDecayTime | float | 5–30s | 尖峰衰减时长 |
| T_anomaly | float | 0.0–AnomalySpike | 异常尖峰贡献 |

**输出范围**：0.0 到 AnomalySpike。默认 AnomalySpike=0.6, AnomalyDecayTime=15s。

**工作示例**（AnomalySpike=0.6, AnomalyDecayTime=15s）：

- Δt=0s（切换瞬间）: T_anomaly = 0.6 × 1.0 = 0.60（最大尖峰）
- Δt=5s: T_anomaly = 0.6 × (1.0 - 5/15) = 0.40
- Δt=10s: T_anomaly = 0.6 × (1.0 - 10/15) = 0.20
- Δt=15s: T_anomaly = 0.6 × 0.0 = 0.00（衰减完毕）

**假异常处理**：假异常触发较小的尖峰（AnomalySpike × 0.3），衰减时间减半。

### 4. 实体接近修正

当实体在玩家附近时，紧张度叠加额外贡献。

```
T_entity = EntityContribution × (1.0 - ProximityNormalized)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| EntityContribution | float | 0.0–0.5 | 实体接近的最大贡献值 |
| ProximityNormalized | float | 0.0–1.0 | 实体距离归一化（0=紧贴，1=远离） |
| T_entity | float | 0.0–EntityContribution | 实体接近贡献 |

**输出范围**：0.0 到 EntityContribution。默认 EntityContribution=0.4。

**工作示例**（EntityContribution=0.4）：

- 实体紧贴（Proximity=0.0）: T_entity = 0.4 × (1.0 - 0.0) = 0.40
- 实体中距离（Proximity=0.5）: T_entity = 0.4 × (1.0 - 0.5) = 0.20
- 实体远离（Proximity=1.0）: T_entity = 0.4 × (1.0 - 1.0) = 0.00

### 5. FMOD 参数输出

恐怖导演将计算结果写入 FMOD Global Parameters，由音频管理系统路由到各个音频事件。

| FMOD 参数 | 来源 | 说明 |
|-----------|------|------|
| `TensionLevel` | T_final（恐怖导演计算） | 0.0–1.0，驱动 BGM 层次、环境音强度 |
| `GamePhase` | 游戏状态（恐怖导演设置） | 0–4，影响整体混音 Snapshot |
| `AnomalyIntensity` | 异常切换系统 #2（直接查询） | 0.0–1.0，恐怖导演不修改 |
| `SanityLevel` | 理智系统 #6（直接查询） | 0.0–1.0，恐怖导演不修改 |
| `EntityProximity` | 实体系统 #4（直接查询） | 0.0–1.0，恐怖导演不修改 |

**写入流程**：

```csharp
// 每帧更新（或每 0.1 秒定时更新）
void UpdateTension()
{
    // 1. 计算基础正弦波
    float t_base = baseline + amplitude * Mathf.Sin(2f * Mathf.PI * timer / period);

    // 2. 计算理智抑制（取全队最低理智值）
    // 遍历所有玩家调用 ISanitySystem.GetSanityNormalized()，取最小值
    // 注：4 人遍历开销可忽略（< 0.01ms），未来扩展需注意
    float minSanity = 1f;
    foreach (var player in PlayerRegistry.AllPlayers)
    {
        float s = player.SanitySystem.GetSanityNormalized(); // 0-1
        if (s < minSanity) minSanity = s;
    }
    float dampener = 1f - sanityReduction * (1f - minSanity);

    // 3. 计算异常尖峰
    float t_anomaly = 0f;
    if (Time.time - lastAnomalySwitchTime < anomalyDecayTime)
    {
        float decay = 1f - (Time.time - lastAnomalySwitchTime) / anomalyDecayTime;
        t_anomaly = anomalySpike * Mathf.Max(0f, decay);
    }

    // 4. 计算实体接近
    float t_entity = 0f;
    float closestEntityDist = GetClosestEntityNormalizedDistance();
    if (closestEntityDist < 1f)
    {
        t_entity = entityContribution * (1f - closestEntityDist);
    }

    // 5. 合成最终紧张度
    float t_final = Mathf.Clamp01(t_base * dampener * masterMultiplier + t_anomaly + t_entity);

    // 6. 写入 FMOD
    AudioManager.Instance.SetGlobalParameter("TensionLevel", t_final);
}
```

### 6. 寂静时刻

恐怖导演偶尔会制造"寂静时刻"——所有音效降到极低，只保留最基础的环境音。寂静比声音更恐怖。

**触发条件**：
- 紧张度低于 SilenceThreshold（默认 0.15）
- 距上次寂静至少 SilenceCooldown（默认 45s）

**效果**：
- FMOD Snapshot 切换到 `snapshot/silence`
- 持续 SilenceDuration（3–8 秒）
- 结束后恢复正常 Snapshot

**寂静期间**：
- 脚步声保留（玩家需要空间感）
- 所有环境音降到极低
- BGM 暂停
- 远处偶尔传来一声金属声或水滴声（打破寂静的恐怖感）

### 7. 站点切换重置

进入新站点时，恐怖导演重置紧张度曲线，开始新的周期。

```
进入新站点
    │
    ├─ 紧张度重置为 Baseline（0.35）
    ├─ 计时器重置
    ├─ 周期随机化（Period ± 20%）
    └─ 短暂的安全期（SafetyWindow = 10s，期间紧张度不上升）
```

**设计理由**：每个站点是独立的恐怖体验。如果上一个站点的紧张度延续到新站点，玩家会感到疲惫而不是新鲜。

### 8. 紧张度对音频的具体影响

| TensionLevel | BGM 行为 | 环境音行为 | Snapshot |
|-------------|---------|-----------|----------|
| 0.0–0.2 | 静音或极低 drone | 正常环境音，偶尔装饰音效 | `snapshot/exploration` |
| 0.2–0.4 | 低频 drone 渐入 | 环境音正常，偶发不安音效 | `snapshot/exploration` |
| 0.4–0.6 | tension 弦乐层加入 | 低频嗡鸣混入，金属声偶发 | `snapshot/tension` |
| 0.6–0.8 | 多层 tension 音乐 | 异常环境音增强，广播失真 | `snapshot/tension` |
| 0.8–1.0 | 全层 tension + 低频压迫 | 最大强度异常音效 | `snapshot/chase` |


## 公式

### 1. 最终紧张度

```
T_final = clamp(T_base × D × M + T_anomaly + T_entity, 0, 1)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| T_base | float | 0.0–1.0 | 基础正弦波输出 |
| D (SanityDampener) | float | 0.2–1.0 | 理智抑制因子 |
| M (MasterMultiplier) | float | 0.5–2.0 | 主调节倍率 |
| T_anomaly | float | 0.0–0.6 | 异常切换尖峰 |
| T_entity | float | 0.0–0.4 | 实体接近贡献 |
| T_final | float | 0.0–1.0 | 最终紧张度（写入 FMOD） |

**输出范围**：0.0–1.0（钳制）。

**工作示例**（正常探索期，无异常，无实体）：

- T_base = 0.35（基线）, D = 1.0（满理智）, M = 1.0, T_anomaly = 0, T_entity = 0
- T_final = 0.35 × 1.0 × 1.0 + 0 + 0 = 0.35

**工作示例**（异常切换瞬间，理智 50）：

- T_base = 0.45, D = 0.75, M = 1.0, T_anomaly = 0.6, T_entity = 0
- T_final = 0.45 × 0.75 × 1.0 + 0.6 + 0 = 0.3375 + 0.6 = 0.94

**工作示例**（实体紧贴，理智 30）：

- T_base = 0.50, D = 0.65, M = 1.0, T_anomaly = 0, T_entity = 0.4
- T_final = 0.50 × 0.65 × 1.0 + 0 + 0.4 = 0.325 + 0.4 = 0.73

### 2. 基础正弦波

```
T_base = B + A × sin(2π × t / P + φ)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| B (Baseline) | float | 0.2–0.5 | 基线紧张度 |
| A (Amplitude) | float | 0.1–0.4 | 振幅 |
| P (Period) | float | 60–300s | 周期时长 |
| t | float | 0–∞ | 当前时间 |
| φ (Phase) | float | 0–2π | 相位偏移 |
| T_base | float | B-A ~ B+A | 基础紧张度 |

**输出范围**：B - A 到 B + A。

**工作示例**：见"详细设计"第 1 节。

### 3. 理智抑制因子

```
D = 1.0 - R × (1.0 - S / 100)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| R (SanityReduction) | float | 0.0–0.8 | 抑制强度 |
| S (MinSanity) | float | 0–100 | 全队最低理智值 |
| D (SanityDampener) | float | 1-R ~ 1.0 | 抑制因子 |

**输出范围**：1.0 - R 到 1.0。

**工作示例**：见"详细设计"第 2 节。

### 4. 异常尖峰衰减

```
T_anomaly = S_a × max(0, 1 - Δt / D_a)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| S_a (AnomalySpike) | float | 0.0–1.0 | 尖峰强度 |
| Δt | float | 0–∞ s | 距切换时间 |
| D_a (AnomalyDecayTime) | float | 5–30s | 衰减时长 |
| T_anomaly | float | 0.0–S_a | 尖峰贡献 |

**输出范围**：0.0 到 S_a。

**工作示例**：见"详细设计"第 3 节。

### 5. 紧张度更新频率

```
UpdateInterval = max(0.1, BaseInterval / PerformanceScale)
```

| 符号 | 类型 | 范围 | 说明 |
|------|------|------|------|
| BaseInterval | float | 0.1s | 基础更新间隔 |
| PerformanceScale | float | 0.5–2.0 | 性能缩放（低端设备降低频率） |
| UpdateInterval | float | 0.05–0.2s | 实际更新间隔 |

**输出范围**：0.05–0.2s。默认 0.1s（每秒 10 次），足够平滑且不影响性能。


## 边界情况

| # | 场景 | 触发条件 | 处理策略 |
|---|------|---------|---------|
| 1 | **T_final 超过 1.0** | 多个修正叠加（异常尖峰 + 实体接近 + 正弦波峰值） | Clamp 到 1.0。设计上 T_anomaly + T_entity 上限为 1.0，T_base × D × M 上限为 0.6，理论最大值 1.6，但实际触发罕见 |
| 2 | **T_final 低于 0.0** | 理智抑制 + 正弦波谷底 | Clamp 到 0.0。T_base 最低为 B-A=0.10，D 最低为 0.50，理论最低 0.05，不会到 0 |
| 3 | **多人理智差异极大** | 一个玩家理智 90，另一个理智 20 | 取最低理智值（20）计算 Dampener。设计意图：保护最脆弱的玩家 |
| 4 | **快速连续异常切换** | 假异常 → 真异常 → 假异常在 10 秒内连续发生 | 每次切换独立计算 T_anomaly，叠加应用。但 T_final 被 Clamp 到 1.0 |
| 5 | **实体长时间跟随玩家** | 追猎者持续追逐 60 秒以上 | T_entity 持续贡献，但 T_base 的正弦波会自然下降。追逐结束后 T_entity 归零，紧张度自然回落 |
| 6 | **长时间无事件（太无聊）** | 5 分钟内无异常切换、无实体出现 | 正弦波保证紧张度自然波动。如果周期结束仍无事件，缩短下一个周期 20% |
| 7 | **持续高潮（太疲劳）** | 异常切换后立即出现实体，紧张度持续 > 0.8 | SanityDampener 自动降低刺激（玩家理智下降 → D 降低 → T_base 贡献降低） |
| 8 | **站点切换时紧张度残留** | 从高紧张站点进入新站点 | 进入新站点时重置所有状态（timer、T_anomaly、T_entity），T_base 重置为 Baseline |
| 9 | **所有玩家同时崩溃** | 4 个玩家理智都降到 10 以下 | SanityDampener 降到最低（~0.55），外部恐怖刺激最小化。但崩溃状态本身已经是最恐怖的体验 |
| 10 | **游戏暂停后恢复** | 暂停 5 分钟后恢复 | 暂停时冻结 timer，恢复后从暂停点继续。不跳过暂停期间的时间 |
| 11 | **断线重连** | 玩家断线后重连 | 从 Host 同步当前 T_final 和 timer。重连后 3 秒内不触发异常尖峰（防止延迟导致的突兀尖峰） |
| 12 | **寂静时刻与异常切换冲突** | 寂静时刻期间发生异常切换 | 异常切换中断寂静，立即播放切换音效。寂静计时器重置 |


## 依赖关系

### 上游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 音频管理 #20 | FMOD 参数写入、Snapshot 切换 | `AudioManager.SetGlobalParameter("TensionLevel", value)`, `AudioManager.SetSnapshot(path, fadeTime)` |
| 理智系统 #6 | 理智值查询 | `ISanitySystem.GetSanityNormalized()` (0-1), `SanityEvents.Changed` |
| 异常切换 #2 | 异常状态查询、切换事件 | `IAnomalySwitching.GetCurrentState()`, `AnomalyEvents.SwitchBegin`, `AnomalyEvents.SwitchComplete` |
| 实体系统 #4 | 实体距离查询 | `IEntitySystem.GetClosestEntityDistance()` (归一化 0-1) |

### 下游依赖（本系统被依赖）

| 系统 | 依赖内容 | 事件/接口 |
|------|---------|----------|
| 音频管理 #20 | 恐怖导演设置的 TensionLevel 驱动 BGM 和环境音变化 | `TensionLevel` FMOD 参数 |
| 后处理系统 #31 | 紧张度影响视觉效果（可选） | `TerrorEvents.TensionChanged` |
| 玩家HUD #26 | 紧张度指示器（可选，MVP 不需要） | `TerrorEvents.TensionChanged` |

### 接口契约

```csharp
public interface ITerrorDirector
{
    /// <summary>
    /// 当前最终紧张度（0-1）
    /// </summary>
    float CurrentTension { get; }

    /// <summary>
    /// 当前游戏阶段
    /// </summary>
    GamePhase CurrentPhase { get; }

    /// <summary>
    /// 手动触发紧张度尖峰（用于脚本化事件）
    /// </summary>
    void TriggerSpike(float intensity, float decayTime);

    /// <summary>
    /// 设置游戏阶段（影响整体混音）
    /// </summary>
    void SetGamePhase(GamePhase phase);
}

public enum GamePhase
{
    Exploring = 0,   // 探索期：低紧张度，环境音主导
    Lurking = 1,     // 潜伏期：中等紧张度，不安感增加
    Switching = 2,   // 切换期：高紧张度，异常切换
    Adapting = 3,    // 适应期：中等紧张度，异常环境适应
    Escaping = 4     // 逃离期：最高紧张度，追逐/逃生
}

public static class TerrorEvents
{
    public const string TensionChanged = "Terror.TensionChanged";
    public const string SilenceBegin = "Terror.SilenceBegin";
    public const string SilenceEnd = "Terror.SilenceEnd";
    public const string PhaseChanged = "Terror.PhaseChanged";
}
```


## 调节旋钮

| 旋钮 | 类型 | 默认值 | 范围 | 说明 |
|------|------|--------|------|------|
| `baseline` | float | 0.35 | 0.2–0.5 | 基线紧张度。太高→始终紧张；太低→太平静 |
| `amplitude` | float | 0.25 | 0.1–0.4 | 波形振幅。太大→波动剧烈；太小→几乎不变 |
| `period` | float | 90s | 60–300s | 周期时长。太短→节奏太快；太长→长时间无变化 |
| `sanityReduction` | float | 0.5 | 0.0–0.8 | 理智抑制强度。0=低理智不抑制；0.8=低理智大幅抑制 |
| `masterMultiplier` | float | 1.0 | 0.5–2.0 | 主调节倍率。全局缩放紧张度 |
| `anomalySpike` | float | 0.6 | 0.2–1.0 | 异常切换尖峰强度。太大→惊吓过度；太小→切换无感 |
| `anomalyDecayTime` | float | 15s | 5–30s | 异常尖峰衰减时长。太短→紧张感消失太快；太长→持续高压 |
| `entityContribution` | float | 0.4 | 0.0–0.5 | 实体接近最大贡献。太大→实体=永远紧张；太小→实体无威胁感 |
| `silenceThreshold` | float | 0.15 | 0.05–0.30 | 触发寂静的紧张度阈值 |
| `silenceCooldown` | float | 45s | 20–120s | 寂静最短间隔 |
| `silenceDuration` | float | 5s | 3–8s | 寂静持续时长 |
| `safetyWindow` | float | 10s | 5–20s | 新站点安全期（紧张度不上升） |
| `updateInterval` | float | 0.1s | 0.05–0.2s | 紧张度更新频率 |
| `periodRandomRange` | float | 0.2 | 0.0–0.5 | 周期随机化范围（±20%） |


## 视觉/音频

恐怖导演本身不直接控制视觉效果，但通过 FMOD 参数间接影响音频，通过事件通知影响后处理。

**音频影响（通过 TensionLevel 参数）**：

| TensionLevel | BGM | 环境音 | 特殊效果 |
|-------------|-----|--------|---------|
| 0.0–0.2 | 静音或极低 drone | 正常环境音 | 偶尔水滴声、远处金属声 |
| 0.2–0.4 | 低频 drone 渐入 | 环境音正常，偶发不安音效 | 空调嗡鸣变调 |
| 0.4–0.6 | tension 弦乐层加入 | 低频嗡鸣混入 | 广播杂音偶发 |
| 0.6–0.8 | 多层 tension 音乐 | 异常环境音增强 | 金属摩擦声、低语声 |
| 0.8–1.0 | 全层 tension + 低频压迫 | 最大强度异常音效 | 心跳声、呼吸声加重 |

**寂静时刻音频**：

| 层 | 寂静期间行为 |
|----|-------------|
| BGM | 完全暂停 |
| Ambience | 降到极低（-20dB），只保留最基础的 hum |
| SFX_3D | 脚步声保留，其他暂停 |
| SFX_2D | 全部暂停（除异常切换中断） |

**后处理联动（可选，MVP 不需要）**：

| TensionLevel | URP 后处理效果 |
|-------------|---------------|
| 0.0–0.3 | 无 |
| 0.3–0.6 | 轻微暗角 (Vignette 0.1) |
| 0.6–0.8 | 暗角增强 (Vignette 0.3) + 轻微色差 |
| 0.8–1.0 | 强暗角 (Vignette 0.5) + 色差 + 噪声 |


## UI 需求

**无**。恐怖导演是"隐形"系统，玩家不应看到紧张度数值或导演状态。恐怖感来自体验，不是来自 UI。

（可选：开发版本提供调试 UI 显示当前 T_final、T_base、Dampener、T_anomaly、T_entity 的数值，仅用于调参。）


## 验收标准

| # | 标准 | 验证方法 |
|---|------|---------|
| AC-1 | 紧张度在 90 秒内完成一个完整的低→高→低周期 | 自动化测试：记录 90 秒内 T_base 的变化，验证波形 |
| AC-2 | 异常切换时 T_final 瞬间飙升到 > 0.8，15 秒内衰减回基线 | 自动化测试：触发异常切换，记录 T_final 曲线 |
| AC-3 | 理智 30 的玩家比理智 100 的玩家感受到更低的外部紧张度 | 对比测试：相同场景下两个理智值的 T_final，验证 Dampener 效果 |
| AC-4 | 寂静时刻在紧张度低于 0.15 时触发，持续 3-8 秒 | 自动化测试：等待紧张度自然下降到阈值，验证 Snapshot 切换 |
| AC-5 | 进入新站点后紧张度重置为基线，10 秒安全期内不上升 | 手动测试：切换站点，验证 T_final 在安全期内保持 Baseline |
| AC-6 | FMOD TensionLevel 参数每 0.1 秒更新一次 | 性能测试：监控 FMOD 参数更新频率 |
| AC-7 | 多人游戏中，取最低理智值计算 Dampener | 多人测试：不同理智值的玩家，验证 T_final 一致 |
| AC-8 | 实体紧贴玩家时 T_entity 贡献 0.4，远离时为 0 | 自动化测试：移动实体距离，验证 T_entity 变化 |
| AC-9 | 暂停游戏后 timer 冻结，恢复后从暂停点继续 | 手动测试：暂停 5 秒后恢复，验证紧张度曲线连续 |
| AC-10 | 开发版本可通过调节旋钮实时调整紧张度曲线 | 手动测试：修改 baseline/period，验证曲线响应 |


## 开放问题

| # | 问题 | 选项 | 当前倾向 |
|---|------|------|---------|
| Q1 | **紧张度是否影响后处理效果？** | A) 不影响（纯音频控制）；B) 通过事件通知后处理系统 | A — MVP 只控制音频。后处理由理智系统 #6 驱动，避免两个系统同时控制视觉效果导致冲突 |
| Q2 | **寂静时刻是否应该有预兆？** | A) 直接进入寂静（突兀更恐怖）；B) 缓慢降低音量（平滑过渡） | B — 缓慢降低更自然，但可以在降低过程中突然切到寂静（最后一刻的突兀） |
| Q3 | **周期时长是否应该随游戏进度缩短？** | A) 固定周期；B) 每过一个站点缩短 10%；C) 由难度系统 #24 动态调整 | C — 与难度递增一致，但 MVP 先用固定周期 |
| Q4 | **恐怖导演是否控制实体刷新时机？** | A) 不控制（实体系统独立决策）；B) 在紧张度高峰期附近增加实体刷新概率 | A — 恐怖导演控制"节奏"而非"内容"。实体刷新由实体系统和难度系统决定 |
| Q5 | **多人游戏中是否需要为每个玩家设置不同的 Phase（Phase offset）？** | A) 所有玩家共享同一紧张度曲线；B) 每个玩家有微小的相位偏移 | A — 共享曲线更简单，且恐怖是集体体验。相位偏移可能导致玩家之间交流时描述不一致 |
| Q6 | **假异常的紧张度尖峰强度应该是多少？** | A) 真异常的 30%；B) 真异常的 50%；C) 固定小值 0.15 | A — 假异常应该有轻微的紧张感但不要太强，30% 是合理的比例 |


---

### 脚注

- 咨询了 audio-director：FMOD 的 Global Parameter 系统是实现恐怖导演的最佳方式。通过一个 `TensionLevel` 参数，所有音频事件可以自动响应紧张度变化，不需要恐怖导演逐个控制每个音效。建议使用 FMOD 的自动化曲线（Automation）让音频事件内部定义对 TensionLevel 的响应方式。
- 咨询了 game-designer：恐怖游戏中"节奏"比"内容"更重要。Lethal Company 的恐怖感来自不可预测的节奏变化，而不是堆砌怪物。恐怖导演应该像电影导演一样控制"呼吸"——紧张之后必须有释放，否则观众（玩家）会麻木。
- 咨询了 technical-director：正弦波模型比状态机更适合连续的紧张度控制。状态机在状态转移时会产生"跳变"，而正弦波天然平滑。建议使用 `Mathf.Sin` 而不是预计算的查找表，因为计算量极小（每秒 10 次三角函数调用不构成性能瓶颈）。
