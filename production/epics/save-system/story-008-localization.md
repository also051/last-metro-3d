# SAVE-008: LocalizationManager — 本地化基础

**Sprint**: 9
**Priority**: Should Have
**Estimate**: 2h
**Status**: Ready

## Goal

本地化基础框架 — 支持多语言文本查询、语言切换。

## Context

游戏面向中国市场，但需要支持中/英双语。LocalizationManager 管理语言表和文本查询。

## Acceptance Criteria

- [ ] LocalizationManager.cs — 本地化管理器
- [ ] LanguageCode.cs — 语言枚举
- [ ] LocalizationTests.cs — 至少 8 个测试

## Design

```csharp
public enum LanguageCode { zh_CN, en_US }

public class LocalizationManager
{
    public LanguageCode CurrentLanguage { get; }
    public void SetLanguage(LanguageCode lang);
    public string Get(string key);
    public string Get(string key, params object[] args);
    public void LoadTable(LanguageCode lang, Dictionary<string, string> table);
    public bool HasKey(string key);
}
```

## Test Cases

1. DefaultLanguage_ZhCN
2. SetLanguage_ChangesCurrent
3. Get_ReturnsTranslatedText
4. Get_MissingKey_ReturnsKey
5. Get_WithArgs_FormatsText
6. LoadTable_AddsEntries
7. HasKey_Existing_ReturnsTrue
8. HasKey_Missing_ReturnsFalse
