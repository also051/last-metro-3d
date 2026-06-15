# 全局设计审查日志 — 2026-06-15

## 审查信息

| 字段 | 值 |
|------|------|
| 审查日期 | 2026-06-15 |
| 审查范围 | 34 个 GDD 文件（Layer 0-3） |
| 审查深度 | full（含专项代理） |
| 首次审查 | 是 |
| 判定 | **APPROVED**（修订后） |

---

## 总览

| 层级 | 文件数 | APPROVED | NEEDS REVISION | MAJOR REVISION |
|------|--------|----------|----------------|----------------|
| Layer 0 — Foundation | 5 | 5 | 0 | 0 |
| Layer 1 — Core | 9 | 2 | 7 | 0 |
| Layer 2 — Feature | 16 | 12 | 2 | 1 |
| Layer 3 — Presentation | 5 | 4 | 1 | 0 |
| **合计** | **35** | **23** | **10** | **1** |

修订后：34 个 GDD 全部 APPROVED。

---

## 阻塞问题及修复记录

| # | 文件 | 问题 | 修复 |
|---|------|------|------|
| 1 | game-state-management.md | 缺少 Lobby 状态 | 添加 `Lobby` 到 GameState 枚举 |
| 2 | player-state.md | 坠落伤害 clamp 未声明 | 改为 `D_fall = clamp(D_fall_raw, 0, 50)` 显式声明 |
| 3 | player-state.md | 4人倒地是否立即 Game Over 未明确 | 明确：等待 30 秒计时器，不立即触发 |
| 4 | interaction-system.md | 优先级权重描述"60%/30%/10%"与乘法公式不符 | 改为"类型权重通过乘法影响距离因子" |
| 5 | inventory-system.md | Worked Example 剩余空间计算错误 | 澄清仅同类未满槽位+空槽位计入 |
| 6 | anomaly-switching.md | 假异常时间窗口不保证在真异常前 | 改为 `T_false = Random.Range(min×0.3, T_trigger×0.8)` |
| 7 | multiplayer-network.md | 实体数量上限 (10) 与游戏设计 (3种) 不一致 | 改为 0-5（与实体系统对齐） |
| 8 | rule-horror.md | 缺少动作-规则匹配的具体实现规范 | 添加 `PlayerAction`/`ActionType` 枚举 + 完整匹配逻辑 |
| 9 | rule-horror.md | 渐进惩罚公式 Worked Example 歧义 | 添加展开计算 + 公式说明 |
| 10 | sanity-system.md | ProximityBonus 适用范围不明 | 添加适用范围映射表（7 种触发条件） |
| 11 | sanity-system.md | SanityMultiplier 是否影响恢复未明确 | 明确：仅影响下降，恢复为固定值 |
| 12 | puzzle-system.md | 电路谜题缺少具体规则 | 添加详细规则 + PipeShape 枚举 + 完成判定 |
| 13 | puzzle-system.md | 符号匹配缺少具体规则 | 添加详细规则 + 部分正确反馈机制 |
| 14 | puzzle-system.md | 暴力破解公式变量未定义 | 添加变量定义表 + Worked Example |
| 15 | rule-reading-ui.md | 公式 `T_fade = T_base / Time.timeScale` 除零 | 改为 `T_fade = T_base`（使用 unscaledDeltaTime） |

---

## 跨系统一致性发现

| 问题 | 涉及文件 | 状态 |
|------|---------|------|
| 接口不匹配：`SetOverrideMode` vs `SetVoiceMode` | resource-system ↔ voice-proximity-chat | 建议修改（不阻塞） |
| 行为约束缺失：Transition 期间理智冻结 | run-flow ↔ sanity-system | 建议修改（不阻塞） |
| 难度修正重复定义 | flashlight ↔ difficulty-manager | 建议修改（不阻塞） |
| 层级标注不一致 | entity-visuals vs systems-index | 已修正（systems-index 更新） |
| systems-index 依赖映射粗粒度 | 全部 Layer 3 文件 | 建议后续更新 |
| 语音距离参数差异 | game-concept ↔ voice-proximity-chat | 建议以 GDD 为准 |

---

## 建议修改（非阻塞，共 94 条）

详见各层级审查报告。主要类别：

1. **公式/示例精确化** — 边界值说明、变量定义补充
2. **跨系统接口对齐** — 接口命名、依赖声明一致性
3. **格式统一** — 验收标准编号、章节命名规范
4. **开放问题决策** — 部分开放问题建议明确倾向

---

## 范围信号分布

| 范围 | 数量 |
|------|------|
| S | 9 |
| M | 18 |
| L | 5 |
| XL | 0 |

---

---

## 深度一致性审查（第二轮）

### 审查信息

| 字段 | 值 |
|------|------|
| 审查日期 | 2026-06-15 |
| 审查维度 | 接口契约 + 数值参数 + 设计支柱对齐 |
| 发现问题总数 | 24 |
| 已修复 | 24 |
| 遗留 | 0 |

### 接口契约一致性（16 个问题）

| # | 严重度 | 问题 | 涉及文件 | 修复 |
|---|--------|------|---------|------|
| 1 | 严重 | SetOverrideMode vs SetVoiceMode 方法名不匹配 | resource-system ↔ voice-proximity-chat | 语音系统添加 SetOverrideMode + VoiceOverrideMode 枚举 |
| 2 | 中等 | 依赖声明单向性 | resource-system ↔ voice-proximity-chat | 语音系统添加资源系统为上游依赖 |
| 3 | 严重 | Transition 期间理智冻结机制缺失 | run-flow ↔ sanity-system | 理智系统添加 FreezeSanityDrain/ResumeSanityDrain |
| 4 | 严重 | SanityCollapsed/PlayerCaptured 事件未定义 | run-flow ↔ sanity/entity | 添加 SanityEvents.Collapsed + EntityEvents.PlayerCaptured |
| 5 | 中等 | GetResourceScarcity() 方法未定义 | resource-system → terror-director | IResourceSystem 接口添加方法 |
| 6 | 严重 | GetLowestSanityInTeam() 方法未定义 | sanity-system → terror-director | ISanitySystem 接口添加方法 |
| 7 | 中等 | SanityChangeReason 枚举未定义 | sanity-system | 添加枚举（11 个值） |
| 8 | 中等 | ResourceEvents.BatteryUsed 事件未定义 | resource-system → flashlight | ResourceEvents 添加事件 |
| 9 | 低 | ISanityRestorer 接口重复 | resource-system | 删除，统一用 ISanitySystem |
| 10 | 严重 | VoiceOverrideMode 枚举未定义 | voice-proximity-chat | 添加枚举（None/WalkieTalkie/Emergency） |
| 11 | 低 | 实体↔理智双向依赖未声明 | entity ↔ sanity | 双方互相添加上游依赖 |
| 12 | 严重 | GetClosestEntityNormalizedDistance() 未定义 | entity-system → terror-director | IEntitySystem 接口添加方法 |
| 13 | 低 | 后处理接口引用缺失 | flashlight | 添加 RegisterSource 调用签名 |
| 14 | 中等 | GetCurrentState 参数不一致 | anomaly-switching | 添加无参重载 |
| 15 | 低 | 难度标签 Normal vs Medium 不统一 | flashlight | 统一为 Medium，删除独立表 |
| 16 | 严重 | SanityEvents 事件常量未定义 | sanity-system → terror-director/voice | 添加 SanityEvents 静态类 |

### 数值参数一致性（8 个问题）

| # | 严重度 | 问题 | 涉及文件 | 修复 |
|---|--------|------|---------|------|
| 1 | 高 | DamageMultiplier/DownedTimeMultiplier 未定义 | player-state ↔ difficulty-manager | DifficultyConfig 添加字段 + 五站配置值 |
| 2 | 中等 | 手电筒独立难度表重复 | flashlight ↔ difficulty-manager | 删除独立表，引用 DifficultyConfig |
| 3 | 中等 | 资源生成点数量修正重复 | resource-system ↔ difficulty-manager | 添加注释说明单一来源 |
| 4 | 中等 | 难度管理器缺少玩家状态下游依赖 | difficulty-manager | 添加玩家状态为下游依赖 |
| 5 | 中等 | 噪音阈值 0.5 vs 0.7 混淆 | voice ↔ entity | 统一为 0.7（追猎者阈值） |
| 6 | 低 | 恐怖导演 AvgSanity 命名有误导性 | terror-director | 改为 MinSanity |
| 7 | 低 | 异常检测 vs 注视检测距离缺设计理由 | anomaly-detection | 添加设计理由注释 |
| 8 | 低 | 冲刺脚步声未关联追猎者感知 | player-controller | 添加显式关联注释 |

### 设计支柱对齐

| 维度 | 结果 |
|------|------|
| 三支柱全覆盖 | 6 个系统 |
| 双支柱对齐 | 15 个系统 |
| 单支柱对齐 | 7 个系统 |
| 纯基础设施 | 6 个系统 |
| **与支柱冲突** | **0** |

---

## 审查代理

- Layer 0: game-designer
- Layer 1: game-designer
- Layer 2: game-designer
- Layer 3: game-designer
- 一致性审查: systems-designer × 2, game-designer × 1, gsd-code-fixer × 5
