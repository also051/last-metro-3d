# Play Mode Tests

Integration tests that run in a real game scene with full Unity lifecycle.

## Use For

- Cross-system interactions (EventBus + GameState + PlayerState)
- Scene loading/unloading (Addressables integration)
- Network sync (PUN2 property sync, RPC delivery)
- Physics interactions (CharacterController collision, NavMeshAgent pathing)
- Coroutine-based systems (async loading, timed effects)
- Audio integration (FMOD parameter changes)

## Do NOT Use For

- Pure formulas (use EditMode — faster)
- Data validation (use EditMode — no scene needed)

## Assembly Definition

Create `PlayModeTests.asmdef` in Unity Editor:
- Name: `PlayModeTests`
- References: `Assembly-CSharp`
- Platforms: Editor + Player
