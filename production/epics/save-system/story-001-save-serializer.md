# Story 001: SaveSerializer

> **Epic**: Save System
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: 2h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-12

## Context

**GDD**: `design/gdd/save-system.md`
**Requirement**: `TR-SAVE-001` (Local JSON save files)

**ADR Governing Implementation**: ADR-0002: Save System
**ADR Decision Summary**: Newtonsoft.Json 序列化，CamelCasePropertyNamesContractResolver，NullValueHandling.Ignore，DefaultValueHandling.Include。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW
**Engine Notes**: com.unity.nuget.newtonsoft-json via UPM。

**Control Manifest Rules (Foundation)**:
- Required: Newtonsoft.Json via `com.unity.nuget.newtonsoft-json` (not JsonUtility)
- Forbidden: never use JsonUtility for save data

---

## Acceptance Criteria

- [x] `SaveSerializer` 静态类实现 Serialize<T> 和 Deserialize<T>
- [x] 使用 CamelCasePropertyNamesContractResolver（JSON key 为 camelCase）
- [x] NullValueHandling.Ignore — null 字段不写入 JSON
- [x] DefaultValueHandling.Include — 默认值字段正常写入
- [x] TryDeserialize<T> 方法 — 反序列化失败返回 false 而非抛异常
- [x] 序列化/反序列化往返测试通过

---

## Implementation Notes

From ADR-0002:

```csharp
private static readonly JsonSerializerSettings _settings = new()
{
    Formatting = Formatting.Indented,
    NullValueHandling = NullValueHandling.Ignore,
    DefaultValueHandling = DefaultValueHandling.Include,
    ContractResolver = new CamelCasePropertyNamesContractResolver()
};
```

---

## Out of Scope

- Story 002: Atomic Write
- Story 003: SaveManager

---

## QA Test Cases

**Test file**: `tests/EditMode/SaveSerializerTests.cs`

- **TC-01**: Serialize → Deserialize 往返
  - Given: 包含所有字段的 SaveData 对象
  - When: Serialize → Deserialize
  - Then: 所有字段值相等

- **TC-02**: NullValueHandling
  - Given: SaveData 包含 null 字段
  - When: Serialize
  - Then: JSON 中不包含该字段

- **TC-03**: TryDeserialize 失败
  - Given: 无效 JSON 字符串
  - When: TryDeserialize
  - Then: 返回 false，data 为 null

- **TC-04**: CamelCase key 验证 — JSON key 为 camelCase
- **TC-05**: DefaultValueHandling — 默认值字段正常写入
- **TC-06**: 空对象序列化 — 所有默认值
- **TC-07**: 嵌套对象序列化 — 递归正确
- **TC-08**: TryDeserialize 空字符串 — 返回 false

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `tests/EditMode/SaveSerializerTests.cs`
**Status**: [x] Created — 10 tests at `Assets/_Project/Tests/EditMode/SaveSerializerTests.cs`

---

## Dependencies

- Depends on: None
- Unlocks: Story 002, 003, 005
