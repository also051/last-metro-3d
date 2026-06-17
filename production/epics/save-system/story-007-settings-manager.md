# SAVE-007: SettingsManager — 游戏设置管理

**Sprint**: 9
**Priority**: Must Have
**Estimate**: 2h
**Status**: Ready

## Goal

集中管理游戏设置（音量、画质、输入、语言），支持序列化和持久化。

## Context

SettingsManager 整合 AudioVolumeSettings、画质设置、输入绑定等，通过 ISaveAdapter 持久化。

## Acceptance Criteria

- [ ] GameSettings.cs — 设置数据结构
- [ ] SettingsManager.cs — 设置管理器
- [ ] SettingsTests.cs — 至少 10 个测试

## Design

```csharp
[Serializable]
public class GameSettings
{
    public AudioVolumeSettings Audio;
    public int QualityLevel;
    public float MouseSensitivity;
    public string Language;
    public bool VSync;
    public int TargetFPS;
}

public class SettingsManager
{
    public GameSettings Current { get; }
    public event Action<GameSettings> OnSettingsChanged;

    public void Apply(GameSettings settings);
    public void ResetToDefaults();
    public void Save();
    public void Load();
}
```

## Test Cases

1. DefaultSettings_HasReasonableValues
2. Apply_UpdatesCurrent
3. Apply_PublishesEvent
4. ResetToDefaults_RestoresDefaults
5. Save_CallsSaveAdapter
6. Load_LoadsFromAdapter
7. SetQuality_UpdatesLevel
8. SetLanguage_UpdatesLanguage
9. SetMouseSensitivity_ClampsRange
10. Apply_Null_DoesNotCrash
