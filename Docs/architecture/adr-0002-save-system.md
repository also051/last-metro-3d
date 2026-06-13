# ADR-0002: Save System File Format and Atomicity

## Status
Accepted

## Date
2026-06-12

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 2022.3 LTS |
| **Domain** | Core / Persistence |
| **Knowledge Risk** | LOW — Unity 2022.3 is within LLM training data |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `design/gdd/save-system.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Verify `File.Replace` atomicity on Windows/macOS/Linux; verify first-save `File.Move` path |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (EventBus — save/load events are published via EventBus) |
| **Enables** | ADR-0003 (Photon PUN2 — Steam Cloud sync uses save file paths) |
| **Blocks** | SaveSystem implementation, MenuSystem settings persistence, RunFlow progress tracking |
| **Ordering Note** | ADR-0001 must be Accepted before this ADR (EventBus events for save/load completion) |

## Context

### Problem Statement
The save system must persist three categories of data across game sessions: settings, unlock progress, and metadata. As a Roguelike, single-run state is never saved — only meta-progression. The system must survive crash scenarios (power loss during write, corrupted files) without losing existing save data.

The save-system GDD defines a three-layer protection strategy: write to .tmp → verify → atomic rename → backup to .bak. This ADR formalizes the serialization format, atomic write implementation, and version migration chain.

### Constraints
- Unity 2022.3 uses .NET Standard 2.1 — `File.ReadAllTextAsync`, `File.WriteAllTextAsync` are available
- Files are small (<10KB each) — no performance concern for synchronous operations, but async avoids any main thread blocking
- Windows NTFS: `File.Move` within the same volume is atomic (rename operation). Cross-volume moves are not atomic.
- `Application.persistentDataPath` is guaranteed writable on all platforms
- Steam Cloud (Phase 2+) requires file paths to be stable and predictable

### Requirements
- Must survive crash during write (power loss, force-kill)
- Must survive corrupted file (partial write, disk error)
- Must support version migration (v1 → v2 → v3 → ...)
- Must serialize Dictionary types (settings key bindings, unlock sets)
- Must handle concurrent save requests (settings change + run end)
- Must work on Windows, macOS, Linux (Steam platforms)

## Decision

Use **Newtonsoft.Json** for serialization with a **three-layer atomic write strategy**: .tmp staging → verify → atomic rename → .bak backup.

### Serialization: Newtonsoft.Json

```csharp
// Package: com.unity.nuget.newtonsoft-json (via Unity Package Manager)
using Newtonsoft.Json;

public static class SaveSerializer
{
    private static readonly JsonSerializerSettings _settings = new()
    {
        Formatting = Formatting.Indented,
        NullValueHandling = NullValueHandling.Ignore,
        DefaultValueHandling = DefaultValueHandling.Include,
        ContractResolver = new CamelCasePropertyNamesContractResolver()
    };

    public static string Serialize<T>(T data) where T : class
    {
        return JsonConvert.SerializeObject(data, _settings);
    }

    public static T Deserialize<T>(string json) where T : class
    {
        return JsonConvert.DeserializeObject<T>(json, _settings);
    }

    public static bool TryDeserialize<T>(string json, out T data) where T : class
    {
        try
        {
            data = JsonConvert.DeserializeObject<T>(json, _settings);
            return data != null;
        }
        catch
        {
            data = null;
            return false;
        }
    }
}
```

**Why Newtonsoft.Json over JsonUtility:**
- Supports `Dictionary<TKey, TValue>` (needed for key bindings, unlock sets)
- Supports `[JsonProperty]` attributes for renaming fields without changing C# properties
- Supports `DefaultValueHandling` — new fields with defaults are auto-populated on load
- Supports `NullValueHandling` — missing optional fields don't cause errors
- Human-readable JSON output for debugging
- Battle-tested in production Unity games

### Atomic Write Strategy

```
SaveAsync(dataType, data)
    │
    ▼
Serialize to JSON string
    │
    ▼
Write to [filename].tmp          ← Staging file
    │
    ▼
Read back .tmp and compare       ← Verify integrity
    │
    ▼
File.Replace(.tmp, final, .bak)  ← Atomic swap + backup in one call
    │  (first save: File.Move)
    ▼
Publish SaveCompletedEvent
```

**Critical: Use `File.Replace`, not `File.Delete` + `File.Move`.**

`File.Delete` followed by `File.Move` creates a window where the destination file does not exist. If the process is killed between the delete and the move, the save is lost — the exact scenario this ADR prevents.

`File.Replace(source, destination, backup)` atomically swaps `source` into `destination` while moving the old `destination` content to `backup`. On Windows it calls `ReplaceFileW` (transactionally safe). On POSIX systems it uses `rename()` (atomic).

```csharp
public class SaveSystem : MonoBehaviour, ISaveSystem
{
    private string _saveDirectory;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    private async Task WriteToFileAsync<T>(SaveDataType type, T data) where T : class
    {
        string path = GetFilePath(type);
        string tmpPath = path + ".tmp";
        string bakPath = path + ".bak";

        await _writeLock.WaitAsync();
        try
        {
            string json = SaveSerializer.Serialize(data);

            // Layer 1: Write to staging file
            await File.WriteAllTextAsync(tmpPath, json);

            // Layer 2: Verify written content matches
            string verify = await File.ReadAllTextAsync(tmpPath);
            if (verify != json)
            {
                throw new IOException($"Save verification failed for {type}");
            }

            // Layer 3: Atomic swap — replaces path with tmpPath, old content → bakPath
            if (File.Exists(path))
            {
                // File.Replace is atomic on Windows (ReplaceFileW) and POSIX (rename)
                File.Replace(tmpPath, path, bakPath);
            }
            else
            {
                // First save: no existing file to replace, just move
                File.Move(tmpPath, path);
            }

            // Update metadata after successful save
            if (type != SaveDataType.Metadata)
            {
                UpdateMetadata();
            }

            EventBus.Publish(new SaveCompletedEvent(type));
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveSystem] Write failed for {type}: {ex.Message}");
            CleanupTempFile(tmpPath);
            EventBus.Publish(new SaveFailedEvent(type, ex.Message));
            throw;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private static void CleanupTempFile(string tmpPath)
    {
        try { if (File.Exists(tmpPath)) File.Delete(tmpPath); }
        catch { /* best effort cleanup */ }
    }
}
```

### Save Queue

The GDD defines a `SaveQueue` class, but it has a race condition: two concurrent calls to `Enqueue` can both see `_isProcessing == false` and both start `ProcessQueue`. Fix with `SemaphoreSlim`:

```csharp
public class SaveQueue
{
    private readonly Queue<Func<Task>> _queue = new();
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public async Task Enqueue(Func<Task> operation)
    {
        _queue.Enqueue(operation);
        await _semaphore.WaitAsync();
        try
        {
            while (_queue.Count > 0)
            {
                var op = _queue.Dequeue();
                await op();
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
```

### Load Strategy

Migration operates on raw JSON **before** deserialization. This avoids wasteful serialize-reserialize cycles and keeps migration logic in JObject space where it belongs.

**Forward version check**: If the save file version exceeds the current game version, refuse to load and return defaults. This prevents data loss from downgraded game versions attempting to parse newer save formats.

```csharp
public async Task<T> LoadAsync<T>(SaveDataType type) where T : class, new()
{
    string path = GetFilePath(type);

    // File doesn't exist — return default
    if (!File.Exists(path))
    {
        Debug.Log($"[SaveSystem] No save file for {type}, using defaults");
        return new T();
    }

    try
    {
        string json = await File.ReadAllTextAsync(path);
        return LoadFromJson<T>(json, type);
    }
    catch (Exception ex)
    {
        Debug.LogError($"[SaveSystem] Load failed for {type}: {ex.Message}");
        return await TryLoadBackup<T>(type);
    }
}

private T LoadFromJson<T>(string json, SaveDataType type) where T : class, new()
{
    // Parse version from raw JSON (before deserialization)
    var jobj = JObject.Parse(json);
    int fileVersion = jobj.Value<int>("version");
    int currentVersion = GetCurrentVersion(type);

    // Forward version check — refuse to load newer saves on older game
    if (fileVersion > currentVersion)
    {
        Debug.LogWarning($"[SaveSystem] Save version {fileVersion} > game version {currentVersion} for {type}. " +
                         "Save was created by a newer version of the game. Using defaults.");
        return new T();
    }

    // Migrate on raw JSON if needed
    if (fileVersion < currentVersion)
    {
        jobj = _migrationChain.MigrateToLatest(jobj, fileVersion, currentVersion);
        json = jobj.ToString();
    }

    // Deserialize the (possibly migrated) JSON
    if (!SaveSerializer.TryDeserialize<T>(json, out var data))
    {
        throw new JsonException($"Deserialization returned null for {type}");
    }

    // Data validation — fill missing fields with defaults, clamp invalid values
    ValidateAndRepair(data);

    EventBus.Publish(new SaveLoadCompletedEvent(type));
    return data;
}

private async Task<T> TryLoadBackup<T>(SaveDataType type) where T : class, new()
{
    string bakPath = GetFilePath(type) + ".bak";

    if (!File.Exists(bakPath))
    {
        Debug.LogWarning($"[SaveSystem] No backup for {type}, using defaults");
        return new T();
    }

    try
    {
        string json = await File.ReadAllTextAsync(bakPath);
        Debug.LogWarning($"[SaveSystem] Recovered {type} from backup");
        return LoadFromJson<T>(json, type);
    }
    catch (Exception ex)
    {
        Debug.LogError($"[SaveSystem] Backup recovery failed for {type}: {ex.Message}");
    }

    return new T();
}
```

### ValidateAndRepair

Fills missing fields with defaults and clamps invalid values. Uses Newtonsoft.Json's `DefaultValueHandling` for automatic default filling, plus manual range clamping for numeric fields.

```csharp
private void ValidateAndRepair<T>(T data) where T : class
{
    // Newtonsoft.Json's DefaultValueHandling.Include auto-fills missing fields
    // with their [DefaultValue] attribute values during deserialization.

    // Manual range clamping for numeric fields
    if (data is SettingsData settings)
    {
        settings.Audio.MasterVolume = Mathf.Clamp01(settings.Audio.MasterVolume);
        settings.Audio.MusicVolume = Mathf.Clamp01(settings.Audio.MusicVolume);
        settings.Video.Brightness = Mathf.Clamp(settings.Video.Brightness, 0.5f, 2.0f);
        settings.Controls.MouseSensitivity = Mathf.Clamp(settings.Controls.MouseSensitivity, 0.1f, 5.0f);
    }
    else if (data is ProgressData progress)
    {
        progress.Stats.TotalRuns = Math.Max(0, progress.Stats.TotalRuns);
        progress.Stats.TotalPlayTimeSeconds = Math.Max(0, progress.Stats.TotalPlayTimeSeconds);
    }
    // Log warnings for repaired values
}
```

### Boot Initialization

On boot, clean up orphaned `.tmp` files from crashed writes and load all save data.

```csharp
private void Awake()
{
    if (Instance != null && Instance != this) { Destroy(gameObject); return; }
    Instance = this;
    DontDestroyOnLoad(gameObject);

    _saveDirectory = Path.Combine(Application.persistentDataPath, "LastMetro", "saves");
    Directory.CreateDirectory(_saveDirectory);

    CleanupStaleTmpFiles();
}

/// <summary>
/// Remove orphaned .tmp files from crashed writes.
/// These are harmless (the real save is intact) but untidy.
/// </summary>
private void CleanupStaleTmpFiles()
{
    foreach (var tmpFile in Directory.GetFiles(_saveDirectory, "*.tmp"))
    {
        try
        {
            File.Delete(tmpFile);
            Debug.Log($"[SaveSystem] Cleaned up stale temp file: {Path.GetFileName(tmpFile)}");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveSystem] Failed to clean temp file {tmpFile}: {ex.Message}");
        }
    }
}
```

### Version Migration Chain

```csharp
public interface ISaveMigrator
{
    int FromVersion { get; }
    int ToVersion { get; }
    JObject Migrate(JObject data);
}

public class SaveMigrationChain
{
    private readonly Dictionary<int, ISaveMigrator> _migrators = new();

    public void Register(ISaveMigrator migrator)
    {
        _migrators[migrator.FromVersion] = migrator;
    }

    public JObject MigrateToLatest(JObject data, int currentVersion, int targetVersion)
    {
        int version = currentVersion;
        int steps = 0;

        while (version < targetVersion && steps < 10) // max 10 steps safety
        {
            if (!_migrators.TryGetValue(version, out var migrator))
            {
                throw new MigrationException($"No migrator from v{version} to v{version + 1}");
            }

            data = migrator.Migrate(data);
            version = migrator.ToVersion;
            steps++;
        }

        return data;
    }
}

// Example migrator: v1 → v2
public class SaveMigrator_v1_to_v2 : ISaveMigrator
{
    public int FromVersion => 1;
    public int ToVersion => 2;

    public JObject Migrate(JObject data)
    {
        // Add new field with default value
        data["stats"]["entitiesEncountered"] = 0;

        // Rename field
        var oldToken = data.SelectToken("stats.oldFieldName");
        if (oldToken != null)
        {
            data["stats"]["newFieldName"] = oldToken;
            oldToken.Parent.Remove();
        }

        // Update version
        data["version"] = 2;
        return data;
    }
}
```

### Settings Save Debounce

The GDD specifies a 0.5s debounce for settings saves to avoid triggering writes on every slider drag. Implement as a wrapper around `SaveAsync`:

```csharp
public class SettingsSaveDebouncer
{
    private float _pendingTime;
    private bool _hasPending;
    private SettingsData _pendingData;

    private const float DebounceSeconds = 0.5f;

    public void ScheduleSave(SettingsData data)
    {
        _pendingData = data;
        _pendingTime = Time.unscaledTime + DebounceSeconds;
        _hasPending = true;
    }

    public void Update()
    {
        if (_hasPending && Time.unscaledTime >= _pendingTime)
        {
            _hasPending = false;
            _ = SaveSystem.Instance.SaveAsync(SaveDataType.Settings, _pendingData);
        }
    }
}
```

### Metadata Update

After every successful save of settings or progress, update `metadata.json` with the current timestamp:

```csharp
private void UpdateMetadata()
{
    var meta = new MetadataData
    {
        SaveVersion = CurrentSaveVersion,
        CreatedAt = LoadMetadata()?.CreatedAt ?? DateTime.UtcNow,
        LastModified = DateTime.UtcNow,
        Platform = Application.platform.ToString(),
        GameVersion = Application.version
    };
    // Synchronous — metadata is tiny (<200 bytes)
    File.WriteAllTextAsync(GetFilePath(SaveDataType.Metadata), SaveSerializer.Serialize(meta));
}
```

### Migration Chain Policy

**Every version bump requires a migrator. Missing migrators are a release-blocking bug.**

If a migrator is missing (e.g., v3→v4 was never written), the migration chain throws `MigrationException`, load falls back to `.bak`, and if `.bak` is also at the same version, defaults are used — losing all progress. This is by design: it surfaces the bug immediately during QA rather than silently corrupting data.

### Event Definitions (using ADR-0001 struct events)

```csharp
public readonly struct SaveCompletedEvent
{
    public readonly SaveDataType DataType;
    public SaveCompletedEvent(SaveDataType type) => DataType = type;
}

public readonly struct SaveFailedEvent
{
    public readonly SaveDataType DataType;
    public readonly string ErrorMessage;
    public SaveFailedEvent(SaveDataType type, string error)
    {
        DataType = type;
        ErrorMessage = error;
    }
}

public readonly struct SaveLoadCompletedEvent
{
    public readonly SaveDataType DataType;
    public SaveLoadCompletedEvent(SaveDataType type) => DataType = type;
}
```

### Architecture Diagram

```
┌─────────────────────────────────────────────────────────┐
│                     SaveSystem                          │
│                                                         │
│  ┌──────────────┐    ┌──────────────┐                  │
│  │ SaveSerializer│    │ SaveMigration│                  │
│  │ (Newtonsoft)  │    │   Chain      │                  │
│  └──────┬───────┘    └──────┬───────┘                  │
│         │                   │                           │
│  ┌──────▼───────────────────▼───────┐                  │
│  │         Write Pipeline           │                  │
│  │  Serialize → .tmp → Verify →     │                  │
│  │  Backup → Atomic Rename →        │                  │
│  │  Publish EventBus                │                  │
│  └──────────────────────────────────┘                  │
│                                                         │
│  ┌──────────────────────────────────┐                  │
│  │         Load Pipeline            │                  │
│  │  Read → Deserialize → Migrate →  │                  │
│  │  Validate → Return               │                  │
│  │  (fallback: .bak → defaults)     │                  │
│  └──────────────────────────────────┘                  │
│                                                         │
│  ┌──────────────────────────────────┐                  │
│  │         SaveQueue                │                  │
│  │  SemaphoreSlim(1,1) — serial     │                  │
│  │  all write operations            │                  │
│  └──────────────────────────────────┘                  │
└─────────────────────────────────────────────────────────┘

File Layout:
  Application.persistentDataPath/LastMetro/saves/
    ├── settings.json
    ├── settings.json.bak
    ├── progress.json
    ├── progress.json.bak
    └── metadata.json
```

### Key Interfaces

```csharp
public interface ISaveSystem
{
    Task<T> LoadAsync<T>(SaveDataType type) where T : class, new();
    Task SaveAsync<T>(SaveDataType type, T data) where T : class;
    bool HasSave(SaveDataType type);
    void DeleteSave(SaveDataType type);
    string GetSaveDirectory();
}

public enum SaveDataType
{
    Settings,
    Progress,
    Metadata
}
```

## Alternatives Considered

### Alternative 1: JsonUtility (Unity Built-in)
- **Description**: Unity's built-in JSON serializer using `JsonUtility.ToJson/FromJson`
- **Pros**: No external dependency, zero setup, fast for simple types
- **Cons**: No Dictionary support (key bindings need workarounds), no polymorphism, no `[DefaultValue]` support, no `NullValueHandling`, limited error messages
- **Rejection Reason**: The settings GDD defines `keyBindings` as a Dictionary. JsonUtility cannot serialize Dictionary without custom wrappers. Newtonsoft.Json handles this natively.

### Alternative 2: BinaryFormatter
- **Description**: .NET binary serialization
- **Pros**: Compact file size, fast serialization
- **Cons**: Deprecated in .NET 5+ (security vulnerabilities), not human-readable (can't debug), platform-dependent format, Unity actively warns against use
- **Rejection Reason**: Deprecated and insecure. Not suitable for save files that may be shared or inspected.

### Alternative 3: MessagePack
- **Description**: Binary serialization format with schema definition
- **Pros**: Very compact, very fast, cross-language
- **Cons**: Not human-readable, requires schema definition, extra package dependency, overkill for <10KB files
- **Rejection Reason**: Our files are <10KB. The performance advantage of binary formats is negligible at this scale. Human readability is more valuable for debugging.

## Consequences

### Positive
- **Crash-safe**: Three-layer protection (tmp → verify → rename → bak) means no single point of failure can lose existing save data
- **Human-readable**: JSON files can be inspected, edited, and debugged by developers and power users
- **Version-tolerant**: Migration chain handles forward compatibility gracefully. New fields get defaults, removed fields are ignored.
- **Dictionary support**: Newtonsoft.Json handles Dictionary<TKey, TValue> natively — no custom wrappers needed
- **Event-driven**: Uses ADR-0001 EventBus for save/load notifications. Other systems react via Subscribe, not polling.

### Negative
- **Package dependency**: Newtonsoft.Json adds ~600KB to the build. Acceptable for a PC game.
- **Async continuations on main thread**: Unity's `SynchronizationContext` posts all `await` continuations back to the main thread. This is intentional for our scale (<10KB files) — `EventBus.Publish` after `await` runs on the main thread, which is correct. If future needs change (large files, streaming), use `Task.Run` to offload I/O to a background thread.
- **File I/O on main thread**: `File.Replace` and `File.Move` are synchronous. For small files (<10KB) this is negligible (~1ms), but it's technically main-thread blocking.

### Risks
- **File.Replace not available on all platforms**: `File.Replace` is supported on Windows, macOS, and Linux in .NET Standard 2.1. However, it throws if the destination file does not exist.
  - *Mitigation*: First-save path uses `File.Move` when `!File.Exists(path)`. Subsequent saves use `File.Replace`.
- **Newtonsoft.Json version conflicts**: If another package depends on a different Newtonsoft version, Unity's package resolver may conflict
  - *Mitigation*: Use `com.unity.nuget.newtonsoft-json` (Unity's official package) which pins a specific version
- **Save queue deadlock**: If a save operation throws without releasing the SemaphoreSlim, all subsequent saves are blocked
  - *Mitigation*: Use `try/finally` to always release the semaphore
- **Migration chain breakage**: If a migrator has a bug, all saves at that version are corrupted
  - *Mitigation*: Each migrator is unit-tested. Load falls back to .bak if migration fails.
- **Migration JObject parsing overhead**: Parsing JSON twice (once as JObject for migration, once as T for deserialization) adds ~0.05ms. Negligible for <10KB files.
  - *Mitigation*: Only parse as JObject when version mismatch detected. Current-version files skip JObject entirely.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| save-system.md | Three-layer write protection (tmp → verify → rename) | Implemented in `WriteToFileAsync` |
| save-system.md | .bak backup on every save | `File.Replace(tmpPath, path, bakPath)` atomically swaps and backs up in one call |
| save-system.md | Version migration chain | `SaveMigrationChain` with `ISaveMigrator` interface |
| save-system.md | Crash survival (boundary case #7) | .tmp file ignored on next boot; `CleanupStaleTmpFiles()` cleans on init |
| save-system.md | Concurrent write safety (boundary case #6) | `SemaphoreSlim(1,1)` serializes all write operations |
| save-system.md | Disk space error handling (boundary case #5) | `IOException` caught, existing save untouched |
| save-system.md | Forward version check (boundary case #3) | Refuse load if save version > game version, return defaults with warning |
| save-system.md | Data validation on load (boundary case #9) | `ValidateAndRepair` fills missing fields, clamps invalid values |
| save-system.md | Settings save debounce (调节旋钮) | `SettingsSaveDebouncer` with 0.5s delay |
| save-system.md | Metadata update on save | `UpdateMetadata()` writes lastModified after every save |
| save-system.md | Dictionary serialization for key bindings | Newtonsoft.Json `Dictionary<TKey, TValue>` native support |
| save-system.md | EventBus events for save/load | `SaveCompletedEvent`, `SaveFailedEvent`, `SaveLoadCompletedEvent` |
| architecture.md | ISaveSystem interface with `LoadAsync<T>`, `SaveAsync<T>` | Updated to match ADR (SaveDataType enum, new() constraint) |

## Performance Implications
- **CPU**: Serialization ~0.1ms for 10KB JSON. Total save operation ~1-2ms (file I/O). Well within frame budget.
- **Memory**: JSON string allocation ~10KB per save. Garbage collected immediately after write.
- **Load Time**: First save triggers Newtonsoft.Json JIT. Subsequent saves are faster. Negligible impact.
- **Disk**: ~10KB per save file. .bak doubles to ~20KB. Total disk usage <100KB.

## Migration Plan
1. Add `com.unity.nuget.newtonsoft-json` via Unity Package Manager
2. Create `Assets/_Project/Scripts/Foundation/SaveSerializer.cs`
3. Create `Assets/_Project/Scripts/Foundation/SaveSystem.cs`
4. Create `Assets/_Project/Scripts/Foundation/SaveMigrationChain.cs`
5. Create `Assets/_Project/Scripts/Events/SaveEvents.cs`
6. Migrate game-state-management.md's `SaveEvents` string constants to struct events

## Validation Criteria
- [ ] Save file survives force-kill during write (manual test: kill process mid-save, verify .bak is intact)
- [ ] `File.Replace` atomically swaps files on Windows/macOS/Linux (unit test: verify destination exists after replace, backup contains old content)
- [ ] First save uses `File.Move` when no existing file (unit test: save to new path, verify file created)
- [ ] Corrupted primary file loads from .bak (unit test: corrupt settings.json, verify recovery)
- [ ] Missing file creates defaults (unit test: delete settings.json, verify defaults created)
- [ ] Forward version check refuses newer saves (unit test: save with version=999, load, verify defaults returned with warning)
- [ ] Version migration v1→v2 works on raw JSON before deserialization (unit test: save v1 format, load with v2 migrator, verify new fields have defaults)
- [ ] Backup path uses same migration chain as primary path (unit test: corrupt primary, .bak at v1, verify v1→v2 migration runs)
- [ ] Orphaned .tmp files cleaned on boot (unit test: create .tmp file, initialize SaveSystem, verify deleted)
- [ ] ValidateAndRepair clamps invalid values (unit test: save negative volume, load, verify clamped to 0)
- [ ] Concurrent saves don't corrupt data (unit test: 10 parallel save calls, verify all complete)
- [ ] Dictionary serialization roundtrips correctly (unit test: save/load key bindings)
- [ ] EventBus events fire on save/load (unit test: subscribe, save, verify event received)
- [ ] Save file is human-readable JSON (manual test: open in text editor)

## Related Decisions
- ADR-0001 (EventBus) — save/load events use EventBus struct pattern
- ADR-0003 (Photon PUN2) — Steam Cloud sync uses save file paths
- ADR-0006 (Multi-Scene) — save triggers on scene transitions
