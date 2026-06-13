# Sprint 1 — 2026-06-12 to 2026-06-25

## Sprint Goal

建立 Foundation 层核心基础设施 — EventBus 通信机制 + SaveSystem 存档系统

## Capacity

- Total days: 10
- Buffer (20%): 2 days reserved for unplanned work
- Available: 8 days

## Tasks

### Must Have (Critical Path)

| ID | Task | Agent/Owner | Est. Days | Dependencies | Acceptance Criteria |
|----|------|-------------|-----------|-------------|-------------------|
| EB-001 | EventBus Core | unity-specialist | 1d | None | Subscribe/Publish/ClearAll 实现，where T : struct |
| EB-002 | AutoUnsubscriber | unity-specialist | 0.5d | EB-001 | MonoBehaviour 销毁时自动 Unsubscribe |
| EB-003 | Thread Safety + Domain Reload | unity-specialist | 0.5d | EB-001 | EnsureMainThread + SubsystemRegistration |
| EB-004 | Event Struct Definitions | unity-specialist | 0.5d | EB-001 | 8 个核心事件 struct 定义 |
| EB-005 | EventBus Unit Tests | unity-specialist | 1d | EB-001-004 | 9 个验证标准全部通过 |

**Must Have subtotal**: 3.5 days

### Should Have

| ID | Task | Agent/Owner | Est. Days | Dependencies | Acceptance Criteria |
|----|------|-------------|-----------|-------------|-------------------|
| SV-001 | SaveSerializer | unity-specialist | 0.5d | None | Newtonsoft.Json 封装，round-trip 测试 |
| SV-002 | Atomic Write | unity-specialist | 1d | SV-001 | .tmp → verify → File.Replace → .bak |
| SV-003 | SaveManager | unity-specialist | 1d | SV-001, SV-002 | ISaveSystem 接口，async read/write |
| SV-005 | Save Data Classes | unity-specialist | 0.5d | SV-001 | SaveData/SettingsData/ProgressionData |
| SV-004 | Version Migration | unity-specialist | 1d | SV-003 | JObject 迁移链，前进版本拒绝 |
| SV-006 | Save System Tests | unity-specialist | 1d | SV-001-005 | 序列化往返、原子写入、迁移测试 |

**Should Have subtotal**: 5 days

### Nice to Have

| ID | Task | Agent/Owner | Est. Days | Dependencies | Acceptance Criteria |
|----|------|-------------|-----------|-------------|-------------------|
| STATION | StationData ScriptableObject | unity-specialist | 1d | None | StationData SO 定义 + 1 个示例 |

## Carryover from Previous Sprint

None (first sprint)

## Risks

| Risk | Probability | Impact | Mitigation |
|------|------------|--------|------------|
| Newtonsoft.Json UPM 安装问题 | Low | Medium | 备选: 手动 DLL 导入 |
| File.Replace 在 Unity Editor 行为差异 | Low | Low | 使用临时目录测试 |
| EventBus 性能未达预期 | Low | Medium | Profiler 验证，cached snapshot 已优化 |

## Dependencies on External Factors

- Unity 2022.3 LTS 已安装
- com.unity.nuget.newtonsoft-json UPM 包可用

## Definition of Done for this Sprint

- [ ] All Must Have tasks completed
- [ ] All tasks pass acceptance criteria
- [ ] QA plan exists (`production/qa/qa-plan-sprint-1.md`)
- [ ] All Logic/Integration stories have passing unit/integration tests
- [ ] Smoke check passed (`/smoke-check sprint`)
- [ ] No S1 or S2 bugs in delivered features
- [ ] Code reviewed and merged
