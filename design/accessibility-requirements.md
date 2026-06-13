# Accessibility Requirements — 末班地铁 (Last Metro)

> **Tier**: Standard (WCAG-AA baseline with game-specific extensions)
> **Last Updated**: 2026-06-12
> **Source**: Art Bible §色盲安全, Menu System GDD §无障碍设置, Entity Visuals GDD

---

## Accessibility Tier

**Standard** — the game targets WCAG-AA compliance for UI elements, with game-specific
extensions for horror genre considerations. Full AAA compliance is not targeted due
to the genre's intentional use of disorientation and visual distress as design tools.

---

## Visual Accessibility

### Color Blindness

| Requirement | Implementation | Source |
|-------------|---------------|--------|
| Red/green indicators must have shape + icon + sound backup | Exit signs use arrow shape, not just color | Art Bible §色盲安全 |
| Color blind mode: UI palette adjustment only, not world space | Settings menu: 关闭/红色盲/绿色盲/蓝色盲 | Menu System GDD §无障碍设置 |
| Entity high-contrast mode | Watcher outline → bright red stroke, eye glow brightness ×2 | Entity Visuals GDD |
| Station color temperature uses hue rotation, not saturation-only | Per-station identity uses warm/cool hue shift | Art Bible §色彩系统 |

### Contrast

| Element | Minimum Ratio | Target Ratio |
|---------|--------------|--------------|
| Body text (Chinese) | 4.5:1 (WCAG AA) | 12.5:1 (荧光冷白 on 隧道黑) |
| Critical information (health, warnings) | 7:1 (WCAG AAA) | — |
| UI chrome / decorative | No minimum | — |

### Text Sizing

| Element | Minimum Size | Notes |
|---------|-------------|-------|
| Body text (Chinese) | 16px @ 1080p | Chinese characters need larger minimum than Latin |
| UI labels | 14px @ 1080p | — |
| Critical warnings | 24px @ 1080p | Must be readable under stress |

---

## Motion & Visual Effects

| Requirement | Implementation | Source |
|-------------|---------------|--------|
| Chromatic aberration toggle | Settings: ON/OFF (default ON) | Post-Processing GDD Q4 |
| Screen shake intensity slider | Settings: 0-100% (default 100%) | — |
| Reduced motion mode | Disables: camera sway, lens distortion, VHS scan lines | Post-Processing GDD |
| Flash/strobe warning | Pre-game disclaimer + option to reduce flash intensity | — |
| Motion sickness option | Disable chromatic aberration + lens distortion + camera bob | Post-Processing GDD Q4 |

> **Horror genre note**: The game intentionally uses visual distress (sanity system
> visual degradation, post-processing collapse state). The "reduced motion" mode
> reduces but does not eliminate these effects — some horror atmosphere is preserved.
> Players are warned at purchase and on first launch.

---

## Input Accessibility

| Requirement | Implementation |
|-------------|---------------|
| Full keyboard remapping | Settings menu: rebind any key |
| Gamepad support | Partial (recommended for accessibility) |
| No rapid-mash requirements | All QTE-style interactions use hold, not mash |
| Interact hold vs toggle | Option: hold-to-interact or toggle-to-interact |

---

## Audio Accessibility

| Requirement | Implementation | Source |
|-------------|---------------|--------|
| Subtitles for all dialogue | Subtitle system with speaker identification | Voice Proximity Chat GDD |
| Subtitle size options | Settings: 小/中/大 (default 中) | — |
| Visual sound indicators | Directional audio cue icons for critical sounds | — |
| Voice-to-text (optional) | Phase 2+ implementation for hearing-impaired players | Voice Proximity Chat GDD Q3 |
| Master volume + category volumes | FMOD bus hierarchy: Master/Music/SFX/Voice/Ambient/Terror/UI | Audio Management GDD |

---

## Cognitive Accessibility

| Requirement | Implementation |
|-------------|---------------|
| Tutorial can be replayed | Menu option: 重玩教程 |
| Rule system documentation | In-game readable items explain rule mechanics |
| Objective reminder | HUD: current station objective text |
| Difficulty options | DDA system (ADR-0009) provides ±15% auto-adjustment |

---

## Settings Menu Structure

Accessibility settings live in a dedicated section of the settings menu:

```
Settings
├── Audio
│   ├── Master Volume
│   ├── Music / SFX / Voice / Ambient / Terror / UI
│   └── Subtitle Size [小/中/大]
├── Video
│   ├── Chromatic Aberration [ON/OFF]
│   ├── Screen Shake [0-100%]
│   ├── Reduced Motion [ON/OFF]
│   └── Flash Intensity [0-100%]
├── Accessibility
│   ├── Color Blind Mode [关闭/红色盲/绿色盲/蓝色盲]
│   ├── High Contrast UI [ON/OFF]
│   ├── High Contrast Entities [ON/OFF]
│   └── Interact Mode [Hold/Toggle]
└── Controls
    ├── Keyboard Remapping
    └── Gamepad Layout
```

---

## Testing Checklist

- [ ] Color blind modes tested with all 3 types (red/green/blue)
- [ ] All text readable at minimum size on 1080p
- [ ] Contrast ratios verified with accessibility checker tool
- [ ] Reduced motion mode disables all flagged effects
- [ ] Subtitles display correctly for all dialogue lines
- [ ] Full keyboard-only navigation path through all menus
- [ ] Gamepad navigation reaches all interactive elements

---

## Open Questions

1. Should the game display an epilepsy warning on first launch? (Recommended for horror genre)
2. Voice-to-text implementation timeline — Phase 2 or later?
3. Should sanity system visual effects have a separate intensity slider, or are they covered by "Reduced Motion"?
