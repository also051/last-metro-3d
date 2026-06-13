# Story 005: Save Data Classes

> **Epic**: Save System
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Config/Data
> **Estimate**: 2h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-12

## Context

**GDD**: `design/gdd/save-system.md`
**Requirement**: `TR-SAVE-001` (Local JSON save files)

**ADR Governing Implementation**: ADR-0002: Save System
**ADR Decision Summary**: 存档数据类使用 [JsonProperty] 属性，DefaultValueHandling.Include。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

**Control Manifest Rules (Foundation)**:
- Required: all tuning data in ScriptableObjects with default values

---

## Acceptance Criteria

- [x] `SaveData` 主存档类定义（version, settings, progression）
- [x] `SettingsData` 类（音量、图形、语言、keyBindings Dictionary）
- [x] `ProgressionData` 类（解锁、统计、成就）
- [x] 所有字段有默认值（DefaultValueHandling）
- [x] `[JsonProperty]` 属性用于字段重命名（保持向前兼容）
- [x] SaveConstants 类（CurrentVersion, file paths）

---

## Implementation Notes

```csharp
[Serializable]
public class SaveData
{
    [JsonProperty("version")]
    public int Version { get; set; } = SaveConstants.CurrentVersion;

    [JsonProperty("settings")]
    public SettingsData Settings { get; set; } = new();

    [JsonProperty("progression")]
    public ProgressionData Progression { get; set; } = new();
}

[Serializable]
public class SettingsData
{
    [JsonProperty("masterVolume")]
    public float MasterVolume { get; set; } = 1.0f;

    [JsonProperty("keyBindings")]
    public Dictionary<string, string> KeyBindings { get; set; } = new();
}
```

---

## Out of Scope

- Story 004: Version Migration

---

## QA Test Cases

**Test file**: `tests/EditMode/SaveDataTests.cs`

- **TC-01**: 默认值验证
  - Given: new SaveData()
  - When: Serialize
  - Then: JSON 包含所有字段（无 null 缺失）

- **TC-02**: Dictionary 序列化
  - Given: SettingsData.KeyBindings 包含 5 个键值对
  - When: Serialize → Deserialize
  - Then: Dictionary 内容一致

- **TC-03**: 所有数据类可编译 — 无 CS 错误
- **TC-04**: 字段类型正确 — 按 GDD schema 验证

---

## Test Evidence

**Story Type**: Config/Data
**Required evidence**: 编译通过 + 序列化验证
**Status**: [x] Created — 12 tests at `Assets/_Project/Tests/EditMode/SaveDataTests.cs`

---

## Dependencies

- Depends on: Story 001 (SaveSerializer)
- Unlocks: Story 004, 006
