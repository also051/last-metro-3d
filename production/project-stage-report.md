# Project Stage Analysis — 末班地铁 (Last Metro)

**Date**: 2026-06-11
**Stage**: Concept
**Stage Confidence**: PASS — 明确检测

---

## 完整度概览

| 维度 | 完整度 | 状态 |
|------|--------|------|
| 设计文档 | 15% | 1 个 GDD（完整），无系统索引、无叙事文档、无关卡设计 |
| 源代码 | 0% | 无实际游戏代码（仅有 Unity 模板文件） |
| 架构文档 | 0% | 无 ADR、无架构概览 |
| 生产管理 | 10% | 仅有 stage.txt 和 review-mode.txt |
| 原型 | 0% | 无原型目录 |
| 测试 | 0% | 无测试文件 |
| 场景 | 0% | 仅有 Unity 默认 SampleScene |

---

## 已有资产

### 设计文档
- `design/gdd/game-concept.md` — 完整的游戏概念文档（GDD_LastMetro.md）
  - ✅ 电梯演讲
  - ✅ 三大设计支柱
  - ✅ 核心叙事和背景设定
  - ✅ 核心玩法循环
  - ✅ 核心机制详解（异常检测、规则怪谈、实体系统、理智系统、资源系统）
  - ✅ 站点设计（6种站点类型、模块化结构）
  - ✅ 技术架构（Unity 目录结构、系统架构图）
  - ✅ 美术风格和音频设计
  - ✅ 开发路线图（4阶段）
  - ✅ 商业模式和竞品分析

### 引擎配置
- `CLAUDE.md` — Unity 2022.3 LTS + C# + URP
- `.claude/docs/technical-preferences.md` — 命名规范、输入设置、专家路由
- `docs/engine-reference/unity/VERSION.md` — 版本锁定

### 生产管理
- `production/stage.txt` — 当前阶段：Concept
- `production/review-mode.txt` — 审查模式：full

---

## 关键差距

### 1. 无系统索引（高优先级）
GDD 描述了多个核心机制，但没有分解为独立的系统文档：
- 异常检测系统
- 规则怪谈系统
- 实体系统（注视者、模仿者、追猎者）
- 理智系统
- 资源系统
- 语音接近聊天系统
- 站点生成系统
- 谜题系统

**需要**：运行 `/map-systems` 建立系统依赖关系和开发优先级。

### 2. 无美术规范（高优先级）
GDD 有美术方向描述（写实基底 + 恐怖氛围 + 都市现代），但缺少：
- 正式的 Art Bible
- 色彩规范
- 材质标准
- UI 视觉规范
- 实体视觉设计

**需要**：运行 `/art-bible` 定义视觉规范。

### 3. 无架构文档（中优先级）
GDD 有技术方案，但没有正式的 ADR：
- 为什么选 Photon PUN2 而不是 Mirror/Netcode？
- 为什么选 FMOD 而不是 Wwise？
- 程序化生成的具体实现策略？
- 实体 AI 的架构选型？

**需要**：运行 `/create-architecture` 产生架构蓝图和 ADR 列表。

### 4. 无详细系统 GDD（中优先级）
每个核心系统需要独立的详细 GDD：
- 机制公式和数值设计
- 边界情况和异常处理
- 与其他系统的交互接口
- 测试用例

**需要**：运行 `/design-system` 为每个系统写详细 GDD。

### 5. 无实际代码（低优先级 — 设计先行）
项目是全新 Unity 模板，没有任何游戏逻辑代码。
**需要**：完成设计和架构后再开始编码。

---

## 建议的下一步

按优先级排序：

1. **`/map-systems`** — 把 GDD 分解为独立系统，建立依赖关系和开发优先级
2. **`/art-bible`** — 正式化视觉规范
3. **`/design-system [第一个系统]`** — 为优先级最高的系统写详细 GDD
4. **`/create-architecture`** — 产生架构蓝图和 ADR 列表
5. **`/architecture-review`** — 验证架构覆盖度
6. **`/gate-check`** — 验证是否准备好进入下一阶段

---

## 阶段流转路径

```
Concept → Systems Design → Technical Setup → Pre-Production → Production → Polish → Release
   ↑ 当前位置
```

从 Concept 到 Systems Design 的门禁条件：
- ✅ 游戏概念文档存在
- ❌ 系统索引不存在
- ❌ 美术规范不存在

**结论**：运行 `/map-systems` 和 `/art-bible` 后可进入 Systems Design 阶段。
