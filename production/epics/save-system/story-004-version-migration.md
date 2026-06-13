# Story 004: Version Migration

> **Epic**: Save System
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: 3h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-12

## Context

**GDD**: `design/gdd/save-system.md`
**Requirement**: `TR-SAVE-003` (Version migration chain)

**ADR Governing Implementation**: ADR-0002: Save System
**ADR Decision Summary**: JObject 级别迁移，在反序列化前执行。版本迁移链处理向前兼容。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

**Control Manifest Rules (Foundation)**:
- Required: version migration chain via JObject-level migration
- Required: forward version check prevents data loss from downgraded clients

---

## Acceptance Criteria

- [x] 存档文件包含 `version` 字段（int）
- [x] 读取时检查 version，若低于当前版本则执行迁移链
- [x] 迁移在 JObject 级别执行（不反序列化为强类型）
- [x] 每个迁移步骤为独立方法（MigrateV1ToV2, MigrateV2ToV3...）
- [x] 向前版本检查：若存档 version > 当前版本，拒绝加载并警告
- [x] 迁移后重新写入升级后的存档

---

## Implementation Notes

From ADR-0002:

```csharp
public static JObject MigrateToLatest(JObject saveData)
{
    int version = saveData["version"]?.Value<int>() ?? 1;
    int currentVersion = SaveConstants.CurrentVersion;

    if (version > currentVersion)
        throw new SaveVersionException($"Save version {version} > current {currentVersion}");

    while (version < currentVersion)
    {
        saveData = version switch
        {
            1 => MigrateV1ToV2(saveData),
            2 => MigrateV2ToV3(saveData),
            _ => saveData
        };
        version++;
    }
    return saveData;
}
```

---

## Out of Scope

- Story 005: Save Data Classes

---

## QA Test Cases

**Test file**: `tests/EditMode/SaveMigrationTests.cs`

- **TC-01**: V1 → V2 迁移
  - Given: version=1 的存档 JSON
  - When: MigrateToLatest
  - Then: version=2，新字段有默认值

- **TC-02**: 向前版本拒绝
  - Given: version=999 的存档
  - When: LoadAsync
  - Then: 抛出 SaveVersionException 或返回 null

- **TC-03**: 已是最新版本
  - Given: version=CurrentVersion 的存档
  - When: MigrateToLatest
  - Then: 无变化，直接返回

- **TC-04**: 迁移在 JObject 级别执行（不反序列化为强类型）
- **TC-05**: 多步迁移 V1 → V2 → V3 — 顺序执行
- **TC-06**: GDD #3: version > current — 拒绝加载并警告
- **TC-07**: GDD #4: version < current — 执行迁移链

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `tests/EditMode/SaveMigrationTests.cs`
**Status**: [x] Created — 9 tests at `Assets/_Project/Tests/EditMode/SaveMigrationTests.cs`

---

## Dependencies

- Depends on: Story 003 (SaveManager)
- Unlocks: Story 006
