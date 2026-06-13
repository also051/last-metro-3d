# Technical Preferences — 末班地铁 (Last Metro)

## Engine & Language

- **Engine**: Unity 2022.3 LTS
- **Language**: C#
- **Rendering Pipeline**: URP (Universal Render Pipeline)
- **Target Platform**: PC (Steam)

## Naming Conventions (Unity C#)

- **Classes**: PascalCase (e.g., `PlayerController`)
- **Public fields/properties**: PascalCase (e.g., `MoveSpeed`)
- **Private fields**: _camelCase (e.g., `_moveSpeed`)
- **Methods**: PascalCase (e.g., `TakeDamage()`)
- **Files**: PascalCase matching class (e.g., `PlayerController.cs`)
- **Constants**: PascalCase or UPPER_SNAKE_CASE
- **Namespaces**: PascalCase (e.g., `LastMetro.Player`)

## Input & Platform

- **Target Platforms**: PC (Steam)
- **Input Methods**: Keyboard/Mouse
- **Primary Input**: Keyboard/Mouse
- **Gamepad Support**: Partial (recommended for accessibility)
- **Touch Support**: None
- **Platform Notes**: 恐怖游戏，鼠标视角控制为核心输入

## Performance Budgets

- **Target FPS**: 60fps (推荐配置), 30fps (最低配置)
- **Frame Budget**: 16.6ms (60fps)
- **最低配置**: i5-8400 / GTX 1060 6GB / 8GB RAM / 1080p 30fps
- **推荐配置**: i5-12400 / RTX 3060 / 16GB RAM / 1080p 60fps

## Testing

- **Framework**: Unity Test Framework (NUnit-based)
- **Test Mode**: Edit Mode tests for logic, Play Mode tests for integration

## Engine Specialists

- **Primary**: unity-specialist
- **Language/Code Specialist**: unity-specialist (C# review — primary covers it)
- **Shader Specialist**: unity-shader-specialist (Shader Graph, HLSL, URP/HDRP materials)
- **UI Specialist**: unity-ui-specialist (UI Toolkit UXML/USS, UGUI Canvas, runtime UI)
- **Additional Specialists**: unity-dots-specialist (ECS, Jobs system, Burst compiler), unity-addressables-specialist (asset loading, memory management, content catalogs)
- **Routing Notes**: Invoke primary for architecture and general C# code review. Invoke DOTS specialist for any ECS/Jobs/Burst code. Invoke shader specialist for rendering and visual effects. Invoke UI specialist for all interface implementation. Invoke Addressables specialist for asset management systems.

### File Extension Routing

| File Extension / Type | Specialist to Spawn |
|-----------------------|---------------------|
| Game code (.cs files) | unity-specialist |
| Shader / material files (.shader, .shadergraph, .mat) | unity-shader-specialist |
| UI / screen files (.uxml, .uss, Canvas prefabs) | unity-ui-specialist |
| Scene / prefab / level files (.unity, .prefab) | unity-specialist |
| Native extension / plugin files (.dll, native plugins) | unity-specialist |
| General architecture review | unity-specialist |

## Forbidden Patterns

[TO BE CONFIGURED]

## Allowed Libraries

- Photon PUN2 (multiplayer)
- Photon Voice 2 (voice chat)
- FMOD (audio engine)
