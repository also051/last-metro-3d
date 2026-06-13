# Test Infrastructure

**Engine**: Unity 2022.3 LTS
**Test Framework**: Unity Test Framework (NUnit-based, included by default)
**CI**: `.github/workflows/tests.yml`
**Setup date**: 2026-06-12

## Directory Layout

```
tests/
  EditMode/       # Unit tests — pure logic, formulas, state machines (no Play Mode)
  PlayMode/       # Integration tests — cross-system, physics, coroutines
  smoke/          # Critical path test list for /smoke-check gate
  evidence/       # Screenshot logs and manual test sign-off records
```

## Running Tests

1. Open Unity Editor
2. Window → General → Test Runner
3. Select **EditMode** tab for unit tests, **PlayMode** tab for integration tests
4. Click "Run All" to execute

Or via CLI (for CI):
```bash
Unity -batchmode -nographics -projectPath "." -runTests -testPlatform EditMode -testResults results.xml
Unity -batchmode -nographics -projectPath "." -runTests -testPlatform PlayMode -testResults results.xml
```

## Test Naming

- **Files**: `[SystemName]Tests.cs`
- **Methods**: `[MethodUnderTest]_[Scenario]_[Expected]()`
- **Example**: `EventBusTests.cs` → `Subscribe_ValidEvent_ReceivesCallback()`

## Assembly Definitions Required

Each test directory needs an `.asmdef` file:

| Directory | Assembly Name | References |
|-----------|--------------|------------|
| `tests/EditMode/` | `EditModeTests` | `Assembly-CSharp` |
| `tests/PlayMode/` | `PlayModeTests` | `Assembly-CSharp` |

> **Note**: Create these `.asmdef` files inside Unity Editor — they must reference
> the project's main assembly. Do not create them manually outside Unity.

## Story Type → Test Evidence

| Story Type | Required Evidence | Location |
|---|---|---|
| Logic | Automated unit test — must pass | `tests/EditMode/` |
| Integration | Integration test OR playtest doc | `tests/PlayMode/` |
| Visual/Feel | Screenshot + lead sign-off | `tests/evidence/` |
| UI | Manual walkthrough OR interaction test | `tests/evidence/` |
| Config/Data | Smoke check pass | `production/qa/smoke-*.md` |

## CI

Tests run automatically on every push to `main` and on every pull request.
A failed test suite blocks merging.

**Setup required**: Add `UNITY_LICENSE` secret to GitHub repository settings
before the first CI run. See [game-ci docs](https://game.ci/docs/github/activation)
for license activation instructions.
