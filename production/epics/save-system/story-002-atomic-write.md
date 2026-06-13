# Story 002: Atomic Write Strategy

> **Epic**: Save System
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: 3h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-12

## Context

**GDD**: `design/gdd/save-system.md`
**Requirement**: `TR-SAVE-002` (Atomic write — crash safety)

**ADR Governing Implementation**: ADR-0002: Save System
**ADR Decision Summary**: 三层原子写入：.tmp → verify → File.Replace → .bak。使用 File.Replace 而非 File.Delete + File.Move。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW
**Engine Notes**: File.Replace 在 Windows 调用 ReplaceFileW（事务安全），POSIX 使用 rename()（原子）。

**Control Manifest Rules (Foundation)**:
- Required: three-layer atomic write: `.tmp` → verify → `File.Replace` → `.bak`
- Forbidden: never use `File.WriteAllText` directly (use atomic pattern)
- Forbidden: never use File.Delete + File.Move (存在丢失窗口)

---

## Acceptance Criteria

- [x] 写入先到 .tmp 暂存文件
- [x] 写入后读回 .tmp 并与原始 JSON 比较（verify）
- [x] 使用 `File.Replace(.tmp, final, .bak)` 原子交换
- [x] 首次保存（无现有文件）使用 `File.Move`
- [x] .bak 备份文件始终保留上一次保存内容
- [x] 崩溃恢复测试：模拟中断后 .bak 文件可恢复

---

## Implementation Notes

From ADR-0002:

```csharp
string path = GetFilePath(type);
string tmpPath = path + ".tmp";
string bakPath = path + ".bak";

// Layer 1: Write to staging
await File.WriteAllTextAsync(tmpPath, json);

// Layer 2: Verify
string verify = await File.ReadAllTextAsync(tmpPath);
if (verify != json) throw new SaveVerificationException();

// Layer 3: Atomic swap
if (File.Exists(path))
    File.Replace(tmpPath, path, bakPath);
else
    File.Move(tmpPath, path);
```

---

## Out of Scope

- Story 001: SaveSerializer
- Story 003: SaveManager

---

## QA Test Cases

**Test file**: `tests/EditMode/AtomicWriteTests.cs`

- **TC-01**: 正常写入流程
  - Given: 有效 JSON 数据
  - When: WriteToFileAsync
  - Then: 最终文件存在，内容正确，.bak 存在

- **TC-02**: Verify 失败
  - Given: 模拟磁盘写入不完整（verify 不匹配）
  - When: WriteToFileAsync
  - Then: 抛出 SaveVerificationException，原文件不变

- **TC-03**: File.Replace 原子性
  - Given: 已有存档文件
  - When: 写入新数据
  - Then: .bak 包含旧数据，最终文件包含新数据

- **TC-04**: 首次保存（无现有文件）— 使用 File.Move
- **TC-05**: .bak 始终保留上一次保存内容
- **TC-06**: GDD #1: 损坏 .tmp — verify 捕获，原文件完好
- **TC-07**: GDD #5: 磁盘空间不足 — IOException 捕获
- **TC-08**: GDD #7: 中断写入 — .tmp 存在但正式文件未动

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `tests/EditMode/AtomicWriteTests.cs`
**Status**: [x] Created — 13 tests at `Assets/_Project/Tests/EditMode/AtomicWriteTests.cs`

---

## Dependencies

- Depends on: Story 001 (SaveSerializer)
- Unlocks: Story 003
