# CLAUDE.md — 末班地铁 (Last Metro)

## Project Overview

4人合作恐怖/Roguelike 游戏，基于中国都市地铁传说。玩家在异常站点中生存、解谜、逃离。

## Technology Stack

- **Engine**: Unity 2022.3 LTS
- **Language**: C#
- **Build System**: Unity Build Pipeline
- **Asset Pipeline**: Unity Asset Import Pipeline + Addressables
- **Rendering**: URP (Universal Render Pipeline)
- **Multiplayer**: Photon PUN2 + Photon Voice 2
- **Audio**: FMOD

## Engine Version Reference

@docs/engine-reference/unity/VERSION.md

## Project Structure

```
Assets/_Project/
├── Scripts/
│   ├── Core/          # GameManager, StationManager, RunManager, DifficultyManager
│   ├── Player/        # PlayerController, PlayerInventory, SanitySystem, PlayerInteraction
│   ├── Entities/      # EntityBase, WatcherEntity, MimicEntity, HunterEntity
│   ├── Station/       # StationGenerator, AnomalySystem, RuleSystem, PuzzleBase
│   ├── Network/       # NetworkManager, VoiceChat, PlayerSync
│   ├── Audio/         # AmbientManager, TerrorDirector, ProximityVoice
│   └── UI/            # HUDManager, MenuManager, DialogueUI
├── Prefabs/
├── Art/
├── Audio/
├── Data/ScriptableObjects/
└── Scenes/
```

## Key Design Pillars

1. **悬疑探索** — 异常检测 + 环境叙事
2. **社交紧张** — 语音接近聊天 + 资源争夺
3. **都市怪谈** — 中式场景 + 规则怪谈机制

## Coding Standards

- Follow Unity C# naming conventions (see technical-preferences.md)
- Use ScriptableObjects for data-driven design
- Prefer composition over inheritance for entity behaviors
- All multiplayer code must handle host/client authority properly

## Current Phase

See `production/stage.txt` for current development phase.
