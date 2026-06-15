# 环境音效叙事系统 (Ambient Narrative) — 系统 #16

> **状态**: 设计中
> **作者**: 用户 + AI
> **最后更新**: 2026-06-11
> **实现支柱**: 悬疑探索（声音线索）、都市怪谈（站点故事）
> **层**: Layer 2 — Feature（上游：音频管理 #20、站点生成 #13、异常切换 #2）

## 概述

**环境音效叙事系统**通过声音讲述站点的故事——广播播报、环境低语、录音设备、地铁噪音。玩家听到的每一个声音都可能是线索：广播在报站还是在倒放？走廊尽头的低语是风声还是人声？录音设备里的前任乘客留下了什么信息？

**玩家幻想**：你在昏暗的地铁站中行走，广播里传来模糊的声音——你不确定是在报站还是在低语。走廊尽头传来脚步声，但你身边没有队友。这些声音是真实的还是你的幻觉？环境音效是你判断这个世界是否正常的线索之一。

**玩家感知**：你走进一个空旷的站台，广播突然响起——"下一站：回声巷"。但你已经在回声巷了。广播为什么报本站的站名？你停下脚步，仔细听——广播声里混着微弱的低语，像是有人在说"不要回头"。你不确定这是游戏设计还是你的幻觉。这就是环境音效叙事的核心体验：**声音本身就是线索**。

## 玩家体验

**情感锚点**：广播倒放的那一刻。你正在阅读墙上的规则，突然广播响起——但声音是反的，语调扭曲，像有人在倒着念经文。你放下规则，竖起耳朵——广播里混着脚步声，但站台里只有你一个人。

**探索节奏**：
- **到达**：列车广播报站 → 建立"正常"基线
- **探索**：环境音效暗示站点历史（广播、录音、低语）
- **异常**：广播内容变化 → 提示异常状态
- **紧张**：低理智时出现不存在的声音 → 质疑感知

## 详细设计

### 1. 音效类型

| 类型 | 正常状态 | 异常状态 | 触发方式 |
|------|---------|---------|---------|
| 站点广播 | 报站、乘客提示 | 倒放、无人声、错误报站 | 到达站点时自动播放 |
| 环境低语 | 无 | 低频低语、呼唤玩家名 | 理智 < 50 时随机触发 |
| 录音设备 | 前任乘客的录音 | 录音内容扭曲 | 按 E 交互播放 |
| 地铁噪音 | 列车进出站、刹车声 | 异常列车声（无车但有声音） | 站点事件触发 |
| 环境音 | 人群嘈杂、空调嗡鸣 | 突然寂静、异常响动 | 持续播放，异常时切换 |

### 2. 广播系统

```csharp
[System.Serializable]
public class BroadcastConfig
{
    public string broadcastId;
    public AudioClip normalClip;            // 正常广播
    public AudioClip abnormalClip;          // 异常广播
    public float triggerDelay;              // 到达后延迟播放（秒）
    public bool loops;                      // 是否循环
    public float volume;                    // 音量 (0-1)
    public BroadcastTrigger trigger;        // 触发条件
}

public enum BroadcastTrigger
{
    OnStationEnter,     // 进入站点时 — StationIntro 阶段完成后触发，播放配置的 triggerDelay 后开始广播
    OnAnomalySwitch,    // 异常切换时 — AnomalyEvents.SwitchComplete 事件触发，立即切换到异常广播版本
    OnTimer,            // 定时触发 — 以配置的 interval 秒为周期循环触发，仅在 Exploring 阶段生效
    OnPlayerProximity   // 玩家靠近时 — 任意玩家进入 proximityRange 米范围内触发，有 3 秒去抖防止重复
}
```

**广播内容示例**：

| 站点 | 正常广播 | 异常广播 |
|------|---------|---------|
| 回声巷 | "下一站：回声巷，请注意脚下安全" | "下一站：回声巷……回声巷……回声巷……"（无限循环） |
| 镜湖 | "欢迎来到镜湖站，请保管好随身物品" | "不要……看……水面……"（断续低语） |
| 无名广场 | "无名广场站到了，请从右侧车门下车" | （完全无声，只有电流嗡鸣） |

### 3. 环境低语系统

低理智时出现的幻觉音效，仅对低理智玩家播放：

```csharp
public class WhisperSystem
{
    // 触发条件：理智 < 50
    // 间隔：20-60 秒随机
    // 内容：3D 空间化，随机方向
    // 类型：脚步声、呼吸声、呼唤声、低语声

    private float GetWhisperInterval(float sanity)
    {
        // 理智越低，低语越频繁
        return Mathf.Lerp(60f, 20f, 1f - sanity / 50f);
    }
}
```

**低语类型**：

| 类型 | 内容 | 触发理智 | 空间化 |
|------|------|---------|--------|
| 脚步声 | 身后的脚步声，与玩家节奏不同步 | < 50 | 3D，身后 3-5m |
| 呼吸声 | 附近的沉重呼吸 | < 40 | 3D，随机方向 |
| 呼唤声 | 似有似无的"喂……" | < 30 | 3D，远处 |
| 低语声 | 无法辨识的低语 | < 20 | 3D，耳边 |

### 4. 录音设备

可交互的音频日志，按 E 播放：

```csharp
[System.Serializable]
public class AudioLogConfig
{
    public string logId;
    public string logTitle;                 // 显示标题
    public AudioClip normalContent;         // 正常内容
    public AudioClip abnormalContent;       // 异常内容
    public float duration;                  // 时长（秒）
    public bool isClue;                     // 是否为谜题线索
    public string relatedPuzzleId;          // 关联谜题 ID
}
```

**录音内容示例**：
- "这是我的第三天……广播开始变得不对劲了……"
- "如果你听到这段录音，不要相信墙上的规则……特别是第三条……"
- "出口在……（杂音）……不在原来的位置了……"

### 5. 异常状态联动

当 AnomalyEvents.SwitchComplete 触发时：

| 音效类型 | 响应 |
|----------|------|
| 站点广播 | 切换到 abnormalClip |
| 环境低语 | 无变化（低语由理智系统控制） |
| 录音设备 | 内容切换（已播放的重新播放） |
| 地铁噪音 | 切换到异常版本 |
| 环境音 | 交叉淡入淡出到异常版本 |

## 公式

### 1. 低语触发间隔

**触发条件**：低语仅在 Sanity < 50 时触发。当 Sanity ≥ 50 时，WhisperInterval 不执行，不生成低语。

```
WhisperInterval = Lerp(60, 20, 1 - Sanity / 50) × Random(0.8, 1.2)
```

- 理智 50：60 秒间隔
- 理智 30：36 秒间隔
- 理智 10：20 秒间隔

### 2. 广播触发延迟

```
BroadcastDelay = BaseDelay + Random(0, JitterRange)
```

- BaseDelay：配置的延迟时间
- JitterRange：随机抖动范围（默认 2 秒）

### 3. 环境音切换过渡

```
TransitionTime = CrossfadeDuration × (1 + AnomalyIntensity × 0.5)
```

- 异常强度越高，过渡越慢（更明显的切换感）

## 边界情况

| # | 场景 | 处理方式 |
|---|------|---------|
| 1 | 广播播放中异常切换 | 中断当前广播，延迟 1 秒后播放异常版本 |
| 2 | 多个广播同时触发 | 排队播放，优先级：异常广播 > 定时广播 > 接近广播 |
| 3 | 低理智玩家断线重连 | 低语系统重置，延迟 10 秒后重新开始 |
| 4 | 录音设备播放中被攻击 | 中断播放，保留进度，下次继续 |
| 5 | 环境音切换时音量突变 | 使用交叉淡入淡出（2-4 秒） |
| 6 | 广播内容与规则矛盾 | 设计意图——广播可能是假线索 |
| 7 | 低语声音与其他玩家听到的真实声音相同 | 低语使用独立音色，可区分 |
| 8 | 站点没有配置广播 | 静默，不播放任何广播 |
| 9 | 录音设备内容在异常状态下变短 | 保持原时长，内容在后半段变为杂音 |
| 10 | 玩家快速进出站点 | 广播有 3 秒去抖，防止重复播放 |

## 依赖关系

### 上游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 音频管理 #20 | FMOD 事件播放 | `AudioManager.Play3DSFX()` |
| 站点生成 #13 | 音效位置 | `StationLayoutConfig` |
| 异常切换 #2 | 状态查询 | `AnomalyEvents.SwitchComplete` |
| 站点数据 #14 | 广播配置 | `StationAudioProfile` |

### 下游依赖

| 系统 | 依赖内容 | 接口 |
|------|---------|------|
| 理智系统 #6 | 理智值查询（低语触发） | `ISanitySystem.CurrentSanity` |
| 谜题系统 #8 | 录音线索 | `AudioLogConfig.isClue` |
| 恐怖导演 #21 | 紧张度查询 | `TerrorDirector.CurrentTension` |

### 接口契约

```csharp
public interface IAmbientNarrative
{
    void PlayBroadcast(string broadcastId);
    void StopBroadcast(string broadcastId);
    void PlayAudioLog(string logId);
    void StopAudioLog();
    bool IsBroadcastPlaying(string broadcastId);
}
```

## 调节旋钮

| 旋钮 | 类型 | 范围 | 默认值 | 影响 |
|------|------|------|--------|------|
| `whisperMinInterval` | float | 10-60 | 20 | 低语最小间隔 |
| `whisperMaxInterval` | float | 30-120 | 60 | 低语最大间隔 |
| `whisperTriggerSanity` | float | 30-70 | 50 | 低语触发理智阈值 |
| `broadcastCrossfade` | float | 1-5 | 2 | 广播切换交叉淡入淡出时间 |
| `ambientCrossfade` | float | 2-8 | 4 | 环境音切换交叉淡入淡出时间 |
| `audioLogInterruptOnDamage` | bool | true/false | true | 被攻击是否中断录音 |
| `broadcastDebounce` | float | 1-5 | 3 | 广播去抖时间 |

## 视觉/音频

### 音频效果列表

| 事件 | FMOD 事件 | 说明 |
|------|----------|------|
| 广播正常 | `ambient/broadcast_normal` | 清晰的地铁广播 |
| 广播异常 | `ambient/broadcast_abnormal` | 倒放/失真的广播 |
| 低语脚步 | `whisper/footsteps` | 身后的脚步声 |
| 低语呼吸 | `whisper/breathing` | 附近的呼吸声 |
| 低语呼唤 | `whisper/calling` | 远处的呼唤声 |
| 录音播放 | `ambient/audio_log_play` | 录音设备播放声 |
| 录音异常 | `ambient/audio_log_abnormal` | 扭曲的录音内容 |
| 地铁进站 | `ambient/train_arrive` | 列车进站声 |
| 地铁异常 | `ambient/train_abnormal` | 无车但有声音 |

## UI 需求

| UI 元素 | 说明 |
|---------|------|
| 广播字幕 | 广播播放时显示字幕（正常文字/异常文字） |
| 录音标题 | 播放录音时显示标题和进度条 |
| 字幕异常效果 | 异常状态下字幕显示为乱码/倒放文字 |

## 验收标准

| # | 标准 | 验证方法 |
|---|------|---------|
| AC-1 | 到达站点后广播在配置延迟内播放 | 自动化测试 |
| AC-2 | 异常切换后广播切换到异常版本 | 集成测试 |
| AC-3 | 理智 < 50 时低语触发 | 自动化测试 |
| AC-4 | 低语只对目标玩家播放 | 多人测试 |
| AC-5 | 录音设备按 E 播放，再按停止 | 手动测试 |
| AC-6 | 环境音切换使用交叉淡入淡出 | 手动测试 |
| AC-7 | 广播去抖防止重复播放 | 自动化测试 |
| AC-8 | 录音播放中被攻击中断 | 手动测试 |

## 开放问题

| # | 问题 | 选项 | 当前倾向 |
|---|------|------|---------|
| Q1 | 低语是否使用预录音效还是程序化生成？ | A) 预录；B) 程序化 | A — 预录质量更高 |
| Q2 | 广播字幕是否显示在屏幕上？ | A) 显示；B) 仅音频 | A — 增强信息获取 |
| Q3 | 录音设备是否可以带走？ | A) 不可；B) 可以（背包中播放） | A — 简化设计 |
| Q4 | 低语内容是否对所有玩家相同？ | A) 相同；B) 各不相同 | B — 增加不确定感 |

---

### 脚注
- 咨询了 audio-director：低语音效建议使用 FMOD 3D Event，随机球面位置生成。广播使用 2D Event + 空间化混响模拟广播喇叭效果。
- 咨询了 narrative-director：录音内容应暗示站点历史和危险，不直接告诉玩家该做什么。
