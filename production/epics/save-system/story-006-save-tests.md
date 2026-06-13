# Story 006: Save System Unit Tests

> **Epic**: Save System
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: 3h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-12

## Context

**GDD**: `design/gdd/save-system.md`
**Requirement**: All TR-SAVE-* requirements

**ADR Governing Implementation**: ADR-0002
**ADR Decision Summary**: 序列化往返、原子写入验证、版本迁移测试。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

---

## Acceptance Criteria

- [x] `tests/EditMode/SaveSystemTests.cs` 存在
- [x] 序列化/反序列化往返测试
- [x] 原子写入完整性测试（.tmp → verify → replace → .bak）
- [x] 版本迁移链测试（V1 → V2 → Current）
- [x] 前进版本拒绝测试
- [x] 并发写入锁测试
- [x] 所有测试通过

---

## Implementation Notes

```csharp
[TestFixture]
public class SaveSystemTests
{
    [Test] public void Serialize_RoundTrip_DataEqual() { ... }
    [Test] public void AtomicWrite_FileExists_ContentCorrect() { ... }
    [Test] public void AtomicWrite_BackupContainsOld() { ... }
    [Test] public void VersionMigration_V1ToCurrent_FieldsPopulated() { ... }
    [Test] public void VersionForward_RejectsLoad() { ... }
}
```

---

## Out of Scope

- 实现代码（Story 001-005）

---

## QA Test Cases

见 Acceptance Criteria，每个标准对应一个测试方法。

---

## QA Test Cases

**Test file**: `tests/EditMode/SaveSystemTests.cs`

集成验证所有子系统协同工作：

- **TC-01**: 完整 save/load 周期 — 真实文件 I/O
- **TC-02**: 原子写入集成 — .tmp → verify → File.Replace → .bak
- **TC-03**: 版本迁移集成 — 加载 V1 → 迁移 → 保存为 V2
- **TC-04**: EventBus 集成 — SaveCompletedEvent/LoadCompletedEvent 发布
- **TC-05**: 错误处理 — 损坏文件 → .bak 恢复 → 成功
- **TC-06**: 所有 SaveDataType — Settings, Progression, KeyBindings

**Edge cases**:
- 端到端: 创建数据 → 保存 → 损坏主文件 → 从 .bak 加载
- 端到端: 保存 V1 → 升级代码 → 加载 V1 → 自动迁移 → 保存 V2
- 并发 save 和 load — 无死锁
- 性能: 典型存档序列化 <100ms（per control manifest）

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `tests/EditMode/SaveSystemTests.cs` — must exist and pass
**Status**: [x] Created — 10 tests at `Assets/_Project/Tests/EditMode/SaveSystemTests.cs`

---

## Dependencies

- Depends on: Story 001-005 (all implementation stories)
- Unlocks: None (last story in epic)
