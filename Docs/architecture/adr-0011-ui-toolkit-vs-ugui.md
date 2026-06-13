# ADR-0011: UI Toolkit vs UGUI for HUD

## Status
Accepted

## Date
2026-06-12

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 2022.3 LTS |
| **Domain** | UI / Presentation |
| **Knowledge Risk** | LOW — both UI Toolkit and UGUI are well-documented |
| **References ConsultED** | `design/gdd/player-hud.md`, `design/gdd/menu-system.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Profile UI Toolkit runtime performance at 60fps with 4-player HUD; compare with UGUI equivalent |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | None — presentation layer decision |
| **Enables** | PlayerHUD, TeamStatusPanel, MenuSystem, RuleReadingUI, SignageUI |
| **Blocks** | All UI implementation |
| **Ordering Note** | Must be decided before any UI implementation starts |

## Context

末班地铁 needs two categories of UI:
1. **Menus** (main menu, pause menu, settings, lobby) — standard 2D UI, no performance pressure
2. **In-game HUD** (sanity bar, inventory slots, countdown, interaction prompt, team status) — rendered every frame at 60fps, must be lightweight

Unity offers two UI systems:
- **UI Toolkit** — USS/UXML-based, modern, designed for editor tools and complex UI. Uses retained mode with visual tree.
- **UGUI** — Canvas-based, legacy but battle-tested. Uses immediate mode for updates, CanvasRenderer for rendering.

---

## Decision: UI Toolkit for Menus, UGUI for In-Game HUD

**Menus** use UI Toolkit:
- Main menu, pause menu, settings, lobby UI
- USS styling matches web-like design patterns
- UXML provides clean declarative layout
- No 60fps pressure — menus are static between interactions

**In-game HUD** uses UGUI:
- Sanity bar, inventory slots, countdown timer, interaction prompt, team status panel
- Canvas (Screen Space - Overlay) for guaranteed visibility
- Direct `Image.fillAmount` / `TextMeshProUGUI.text` updates — no layout recalculation
- Proven 60fps performance in Unity 2022.3

**SignageUI** (world-space rule text) uses UGUI:
- World Space Canvas attached to station signage objects
- Must render in 3D space with correct perspective
- UGUI World Space Canvas is well-supported; UI Toolkit World Space is experimental in 2022.3

---

## Rationale

| Factor | UI Toolkit | UGUI | Winner for HUD |
|--------|-----------|------|----------------|
| 60fps runtime performance | Requires careful optimization (avoid layout thrashing) | Direct property updates, no layout recalc | UGUI |
| World Space rendering | Experimental in 2022.3 | Mature World Space Canvas | UGUI |
| Declarative layout | UXML is clean | Prefab-based, less clean | UI Toolkit |
| Styling | USS (CSS-like) | Manual per-component | UI Toolkit |
| Data binding | Runtime binding available | Manual | UI Toolkit |
| Learning curve | Higher (new paradigm) | Lower (established) | UGUI |

**Key performance concern**: UI Toolkit's retained mode recalculates layout when any element changes. For HUD elements that update every frame (sanity bar, countdown), this causes unnecessary layout passes. UGUI's CanvasRenderer batches changes and only redraws dirty elements.

---

## Implementation Pattern

### Menus (UI Toolkit)

```
Assets/_Project/UI/
├── Menus/
│   ├── MainMenu.uxml
│   ├── PauseMenu.uxml
│   ├── SettingsPanel.uxml
│   ├── LobbyPanel.uxml
│   └── Styles/
│       ├── Common.uss
│       ├── MainMenu.uss
│       └── PauseMenu.uss
```

### HUD (UGUI)

```
Assets/_Project/UI/
├── HUD/
│   ├── PlayerHUD.prefab          (Canvas, Screen Space - Overlay)
│   ├── SanityBar.prefab          (Image with fill)
│   ├── InventorySlot.prefab      (Image + TextMeshPro)
│   ├── CountdownTimer.prefab     (TextMeshPro)
│   ├── InteractionPrompt.prefab  (TextMeshPro + icon)
│   └── TeamStatusPanel.prefab    (Horizontal layout, 3 teammate slots)
```

### Signage (UGUI World Space)

```
Assets/_Project/UI/
├── Signage/
│   ├── RuleSignage.prefab        (Canvas, World Space)
│   └── RuleText.prefab           (TextMeshPro, world-space font)
```

---

## Consequences

### Positive
- HUD performance is guaranteed — UGUI is proven at 60fps
- Menus benefit from UI Toolkit's cleaner layout and styling
- World Space signage works reliably with UGUI
- Team can use familiar UGUI patterns for HUD (faster iteration)

### Negative
- Two UI systems to maintain (UI Toolkit + UGUI)
- Team needs knowledge of both systems
- UI Toolkit skills don't transfer to HUD work

### Risks
| Risk | Severity | Likelihood | Mitigation |
|------|----------|------------|------------|
| Two UI systems increase maintenance | Low | Certain | Clear separation: menus = UI Toolkit, HUD = UGUI |
| UI Toolkit HUD performance is acceptable | Low | Low (UGUI chosen for HUD) | N/A — UGUI is the safe choice |

---

## Implementation Requirements

1. UGUI Canvas setup for HUD (Screen Space - Overlay)
2. UI Toolkit PanelSettings for menus
3. World Space Canvas for station signage
4. HUDManager — manages UGUI HUD element updates
5. MenuManager — manages UI Toolkit menu screens

## References

- `design/gdd/player-hud.md` — HUD element definitions
- `design/gdd/menu-system.md` — Menu flow and screens
