# Edit Mode Tests

Unit tests that run without entering Play Mode.

## Use For

- Pure logic: formulas, calculations, state machines
- Data validation: ScriptableObject field checks, save/load serialization
- EventBus: subscribe/publish ordering, struct constraint verification
- Rule system: condition evaluation, effect application
- Difficulty modifiers: DDA calculation, smoothing

## Do NOT Use For

- MonoBehaviour lifecycle (use PlayMode)
- Physics interactions (use PlayMode)
- Coroutine-based systems (use PlayMode)
- Network sync (use PlayMode)

## Assembly Definition

Create `EditModeTests.asmdef` in Unity Editor:
- Name: `EditModeTests`
- References: `Assembly-CSharp`
- Platforms: Editor only
