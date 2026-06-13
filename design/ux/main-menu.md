# UX Spec: Main Menu — 末班地铁 (Last Metro)

> **Status**: In Design
> **Author**: ux-designer
> **Last Updated**: 2026-06-12
> **Template**: UX Spec
> **Source**: menu-system.md GDD (#28), art-bible.md §菜单设计语言

---

## Purpose & Player Need

玩家到达主菜单想要：快速开始游戏（单人或多人）、调整设置、了解游戏。
主菜单是玩家对游戏的第一印象——必须建立"地铁"氛围感。

**设计载体**: 地铁售票机/查询机风格（art-bible.md §参考游戏差异）

---

## Player Context on Arrival

- **首次到达**: 启动游戏后的第一个画面
- **情感状态**: 好奇、期待
- **到达方式**: 自动到达（启动游戏）
- **信息需求**: "这个游戏是什么？我该怎么开始？"

---

## Navigation Position

```
[启动] → Main Menu → [游戏中]
                ├── 开始游戏 → [Loading → 游戏]
                ├── 多人游戏 → [大厅]
                ├── 设置 → [设置面板]
                ├── 退出
```

---

## Entry & Exit Points

| Entry Source | Trigger | Context |
|---|---|---|
| 游戏启动 | 自动 | 无状态 |
| 返回主菜单 | 游戏结束/退出到菜单 | 可能有存档数据 |

| Exit Destination | Trigger | Notes |
|---|---|---|
| 游戏场景 | 点击"开始游戏" | 加载屏过渡 |
| 多人大厅 | 点击"多人游戏" | — |
| 设置面板 | 点击"设置" | 菜单内覆盖 |
| 退出游戏 | 点击"退出" | 确认对话框 |

---

## Layout Specification

### Information Hierarchy

1. 游戏标题/Logo（品牌识别）
2. 核心操作（开始游戏）
3. 次要操作（多人、设置、退出）
4. 氛围元素（地铁环境背景）

### Layout Zones

采用地铁查询机风格：居中竖排按钮 + 暗色调背景

```
┌────────────────────────────────────────────┐
│                                            │
│           ┌──────────────────┐             │
│           │   末 班 地 铁    │             │  ← Logo 区
│           │   LAST METRO     │             │
│           └──────────────────┘             │
│                                            │
│                                            │
│           ┌──────────────────┐             │
│           │    开 始 游 戏    │             │  ← 主操作区
│           └──────────────────┘             │
│           ┌──────────────────┐             │
│           │    多 人 游 戏    │             │
│           └──────────────────┘             │
│           ┌──────────────────┐             │
│           │      设 置       │             │
│           └──────────────────┘             │
│           ┌──────────────────┐             │
│           │      退 出       │             │
│           └──────────────────┘             │
│                                            │
│  [版本号]                        [存档状态] │  ← 底部信息
└────────────────────────────────────────────┘
```

### Component Inventory

| Component | Type | Content | Interactive |
|-----------|------|---------|-------------|
| Logo | Image | 游戏标题 + 副标题 | No |
| 开始游戏 | Button | 文字按钮 | Yes |
| 多人游戏 | Button | 文字按钮 | Yes |
| 设置 | Button | 文字按钮 | Yes |
| 退出 | Button | 文字按钮 | Yes |
| 背景 | Image/Video | 地铁站台环境 | No |
| 版本号 | Text | "v0.1.0" | No |

**按钮样式** (art-bible.md):
- 默认态: 荧光冷白 #D6DEE6 文字, 地铁灰 #4A4E54 边框
- Hover: 车厢暖黄 #E8C87A 文字 + 边框
- 选中: 暖黄背景 + 隧道黑文字

---

## States & Variants

| State | Trigger | Changes |
|-------|---------|---------|
| Default | 正常加载 | 所有按钮可交互 |
| Loading | 点击"开始游戏"后 | 按钮禁用，显示加载动画 |
| No Save | 首次游玩 | "继续游戏"按钮不显示 |
| Error | 连接失败 | 弹出错误对话框 |

---

## Interaction Map

| Action | Input | Feedback | Outcome |
|--------|-------|----------|---------|
| 导航按钮 | 鼠标 Hover / ↑↓ 方向键 | 暖黄高亮 + UI hover 音效 | 选中按钮 |
| 确认 | 鼠标 Click / Enter | 按钮缩放 0.95 + UI click 音效 | 执行操作 |
| 返回 | Escape | — | 退出确认框 / 无操作 |

---

## Events Fired

| Player Action | Event Fired | Payload |
|---|---|---|
| 点击开始游戏 | `MenuStartGame` | mode: solo |
| 点击多人游戏 | `MenuMultiplayer` | — |
| 点击设置 | `MenuOpenSettings` | — |
| 点击退出 | `MenuQuit` | — |

---

## Transitions & Animations

- **进入**: 从黑屏淡入（1.0s），Logo 从上方滑入（0.5s, 延迟 0.3s）
- **退出**: 淡出到黑屏（0.5s）
- **按钮 Hover**: 颜色过渡 0.15s
- **背景**: 微妙的摄像机缓慢平移（5s 周期），制造不安感

---

## Data Requirements

| Data | Source | Read/Write | Notes |
|------|--------|------------|-------|
| 存档状态 | SaveSystem | Read | 判断是否显示"继续" |
| 版本号 | Application.version | Read | 显示在底部 |
| 设置数据 | SettingsManager | Read | 音量、语言等 |

---

## Accessibility

- [ ] 所有按钮可通过键盘 Tab 导航
- [ ] 所有按钮可通过 Gamepad D-pad 导航
- [ ] 按钮文字 >= 18px @ 1080p
- [ ] 文字对比度 >= 4.5:1（荧光冷白 on 隧道黑 ≈ 12.5:1 ✅）
- [ ] 退出确认对话框有明确的"是/否"选项
- [ ] 背景动画可通过设置禁用（motion sensitivity）

---

## Acceptance Criteria

- [ ] 主菜单在游戏启动后 3s 内完全加载
- [ ] 4 个按钮全部可通过鼠标和键盘操作
- [ ] 点击"开始游戏"正确进入游戏场景
- [ ] 点击"退出"弹出确认对话框
- [ ] 背景动画流畅，无卡顿
- [ ] 所有文字在 1080p 下清晰可读
