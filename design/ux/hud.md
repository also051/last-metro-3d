# HUD Design — 末班地铁 (Last Metro)

> **Status**: In Design
> **Author**: ux-designer
> **Last Updated**: 2026-06-12
> **Template**: HUD Design
> **Source**: player-hud.md GDD (#26), art-bible.md §UI/HUD视觉方向

---

## HUD Philosophy

**"信息越少，玩家越不安"** — Minimal but present, with intentional information scarcity.

HUD 是恐惧的杠杆：理智条不告诉你精确数值，倒计时只给你模糊的紧迫感，物品栏只显示图标。你永远不知道自己"还剩多少"，你只知道"不太对劲"。

参考风格：Dark Souls（最小化但存在）+ Lethal Company（环境载体感）

---

## Information Architecture

### Full Information Inventory

From GDD UI Requirements across all systems:

| # | Information | Source System | GDD |
|---|------------|---------------|-----|
| 1 | 理智状态（模糊条） | SanitySystem #6 | player-hud.md |
| 2 | 物品栏（6格图标） | InventorySystem #10 | player-hud.md |
| 3 | 交互提示 | InteractionSystem #11 | player-hud.md |
| 4 | 倒计时指示器 | RunFlow #23 | player-hud.md |
| 5 | 队友状态（3人） | TeamStatusPanel #27 | team-status-panel.md |
| 6 | 站序（第N站/总M站） | RunFlow #23 | player-hud.md |
| 7 | 实体注视警告 | WatcherGaze #5 | watcher-gaze.md |
| 8 | 规则显示（已发现规则） | RuleHorror #3 | rule-reading-ui.md |

### Categorization

| Category | Items | Rationale |
|----------|-------|-----------|
| **Must Show** | 理智指示器, 物品栏 | 始终可见，影响核心决策 |
| **Contextual** | 交互提示, 实体注视警告, 规则显示 | 仅在相关情境出现 |
| **On Demand** | 队友详情（Tab 按住查看） | 需主动请求 |
| **Hidden** | 精确理智数值, 精确倒计时秒数 | 通过环境/音频传达，不在屏幕显示 |

**哲学一致性检查**: Must Show 仅 2 项（理智 + 物品栏），符合"最小化但存在"哲学。✅

---

## Layout Zones

```
┌─────────────────────────────────────────────────────────────────┐
│ [理智指示器]                                    [站序: 3/5]    │  ← 顶部条区
│ ▓▓▓▓▓▓▓▓░░░░░░░░                                        │
│                                                                 │
│                                                                 │
│                        [交互提示]                               │  ← 屏幕中央偏下
│                      E · 拾取 电池                              │
│                                                                 │
│                                                                 │
│ [队友状态]                      [倒计时指示器]                   │  ← 底部上方
│ ▪ 张三 (正常)                   ▓▓▓▓▓▓░░░░                     │
│ ▪ 李四 (警觉)                   ≈ 2分钟                          │
│ ▪ 王五 (崩溃!)                                                  │
│                                                                 │
│    [1] [2] [3] [4] [5] [6]                                      │  ← 最底部
│    物品栏（6格）                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Zone 设计原则**:
- 屏幕中央 1/3 区域不放置任何 HUD 元素（恐怖视野保护）
- 所有元素使用半透明背景（隧道黑 #0D0F12, 70% opacity）
- 边缘安全区: 上下左右各留 5% 屏幕边距

---

## HUD Elements

### 1. 理智指示器 (Sanity Indicator)

| 属性 | 值 |
|------|-----|
| Category | Must Show |
| Position | 屏幕左上角 |
| Visual Form | 水平条状，无精确数值 |
| Update | 实时（每帧） |
| Pattern | Status Indicator (interaction-patterns.md #9) |

**视觉状态**:

| 理智区间 | 条状颜色 | 边缘效果 | 动画 |
|---------|---------|---------|------|
| 正常 (100-70) | 理智蓝 #5B7B9A | 完整、清晰 | 无 |
| 警觉 (70-50) | 蓝→青渐变 | 轻微模糊 | 轻微脉冲（2s 周期） |
| 恐慌 (50-30) | 黄绿色 | 边缘碎裂纹理 | 明显脉冲（1.5s 周期） |
| 崩溃边缘 (30-10) | 橙→红渐变 | 严重碎裂 + 闪烁 | 快速脉冲（0.8s 周期） |
| 崩溃 (10-0) | 暗红 #8B2D2D | 几乎不可见 | 破碎消失 |

**模糊机制**:
- 条状长度有 ±5% 随机抖动，防止像素测量
- 填充颜色有 ±10° 色相偏移，同一值呈现不同色调
- 低理智时边缘不规则（碎裂纹理）

### 2. 物品栏 (Inventory Bar)

| 属性 | 值 |
|------|-----|
| Category | Must Show |
| Position | 屏幕底部居中 |
| Visual Form | 6 格图标槽 |
| Update | 事件驱动（拾取/使用时） |
| Pattern | — (新 pattern，flag for library) |

**设计**:
- 6 格，每格 48×48px @ 1080p
- 当前选中格: 车厢暖黄 #E8C87A 边框高亮
- 空格: 地铁灰 #4A4E54 边框 + 50% 透明度
- 物品图标 + 右下角数量数字
- 数字 1-6 键盘快捷选择

### 3. 交互提示 (Interaction Prompt)

| 属性 | 值 |
|------|-----|
| Category | Contextual |
| Position | 屏幕中央偏下（安全区外但不遮挡中心） |
| Visual Form | 文字标签 + 按键图标 |
| Update | 事件驱动（进入/离开交互范围） |
| Pattern | Proximity Prompt (interaction-patterns.md #13) |

**格式**: `[按键] · [动词] [物品名]` — 例: `E · 拾取 电池`

**出现**: 进入交互范围时淡入（0.2s）
**消失**: 离开范围或交互完成时淡出（0.15s）

### 4. 倒计时指示器 (Countdown Timer)

| 属性 | 值 |
|------|-----|
| Category | Contextual（站点转换期间出现） |
| Position | 屏幕右下角 |
| Visual Form | 模糊进度条 + 模糊时间文字 |
| Update | 实时 |
| Pattern | Countdown Timer (interaction-patterns.md #12) |

**模糊机制**:
- 进度条：填充比例有 ±8% 随机抖动
- 时间文字：显示"≈ 2分钟"而非"02:15"
- 最后 30 秒：文字开始水平抖动（±3px）
- 最后 10 秒：数字精确显示，伴随广播杂音

### 5. 队友状态 (Team Status)

| 属性 | 值 |
|------|-----|
| Category | On Demand（按住 Tab 查看） |
| Position | 屏幕左下角 |
| Visual Form | 3 个玩家名 + 状态指示点 |
| Update | 事件驱动 |
| Pattern | Status Indicator (interaction-patterns.md #9) |

**状态色**:
- 正常: 蓝色点
- 警觉: 黄色点 + 轻微脉冲
- 崩溃: 红色点 + 快速脉冲
- 断线: 灰色点 + 灰色名字

### 6. 站序指示 (Station Counter)

| 属性 | 值 |
|------|-----|
| Category | Must Show |
| Position | 屏幕右上角 |
| Visual Form | 文字 "3/5" |
| Update | 事件驱动（进入新站点时） |

### 7. 实体注视警告 (Gaze Warning)

| 属性 | 值 |
|------|-----|
| Category | Contextual |
| Position | 屏幕边缘描边效果 |
| Visual Form | 屏幕边缘红色渐变描边 |
| Update | 事件驱动（被实体注视时） |
| Duration | 实体注视期间持续 |

### 8. 规则显示 (Rule Display)

| 属性 | 值 |
|------|-----|
| Category | Contextual |
| Position | 屏幕右侧（规则面板，可展开） |
| Visual Form | 已发现规则文字列表 |
| Update | 事件驱动（发现新规则时） |
| Interaction | Tab 键展开/收起 |

---

## Dynamic Behaviors

| 触发条件 | HUD 变化 |
|---------|---------|
| 理智 < 70 | 理智条开始脉冲，边缘模糊 |
| 理智 < 30 | 全屏轻微色差效果（后处理） |
| 理智 < 10 | 理智条几乎消失，屏幕严重扭曲 |
| 实体靠近 | 屏幕边缘红色描边警告 |
| 交互范围内 | 交互提示淡入 |
| 站点转换 | 倒计时指示器出现 |
| 按住 Tab | 队友状态面板展开 |

---

## Platform & Input Variants

| Platform | 变化 |
|---------|------|
| PC 1080p | 基准设计 |
| PC 1440p/4K | 元素按 DPI 缩放，保持比例 |
| Gamepad | 交互提示显示手柄按键图标（A/X/Y） |

---

## Accessibility

From `design/accessibility-requirements.md`:

- [ ] 理智条: 颜色 + 脉冲频率 + 边缘纹理三重状态编码（不依赖颜色 alone）
- [ ] 交互提示: 按键图标 + 文字描述（不依赖图标 alone）
- [ ] 物品栏: 图标 + 数量文字（不依赖图标 alone）
- [ ] 队友状态: 色点 + 文字状态名（不依赖颜色 alone）
- [ ] 所有文字 >= 14px @ 1080p（WCAG AA）
- [ ] 关键信息对比度 >= 7:1（WCAG AAA）
- [ ] 倒计时: 屏幕阅读器在 30s/10s/5s 通报
- [ ] 减速运动模式: 禁用理智条脉冲动画

---

## Open Questions

1. Player journey map 尚未创建。HUD 的情感节奏应与玩家旅程对齐。
2. 规则显示面板的展开/收起交互是否需要支持 gamepad？
3. 实体注视警告的描边效果是否需要强度滑块（accessibility）？
4. 物品栏是否需要"快速使用"快捷键（如 Shift+数字键丢弃）？

---

## Acceptance Criteria

- [ ] 理智指示器在 100→0 全范围内正确显示 5 种视觉状态
- [ ] 物品栏 6 格正确显示物品图标和数量
- [ ] 交互提示在进入/离开交互范围时正确淡入/淡出
- [ ] 倒计时指示器在站点转换期间正确显示和模糊
- [ ] 队友状态按住 Tab 正确展开，松开收起
- [ ] 所有 HUD 元素不遮挡屏幕中央 1/3 区域
- [ ] 文字对比度 >= 4.5:1（WCAG AA）
- [ ] 减速运动模式禁用所有脉冲/抖动动画
- [ ] 理智条模糊机制（±5% 抖动 + ±10° 色相偏移）正确工作
