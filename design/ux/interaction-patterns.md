# Interaction Pattern Library

> **Status**: In Design
> **Author**: ux-designer
> **Last Updated**: 2026-06-12
> **Template**: Interaction Pattern Library

---

## Overview

This library catalogs all interaction patterns used across the game's UI screens.
Patterns ensure consistency: the same interaction type behaves the same way everywhere.
Each pattern defines input mapping, feedback, and accessibility requirements.

**Input methods**: Keyboard/Mouse (primary), Gamepad (partial)
**Target platform**: PC (Steam)

---

## Pattern Catalog

| # | Pattern Name | Category | Used In |
|---|-------------|----------|---------|
| 1 | Button Press | Input | All menus, HUD interactions |
| 2 | Hold-to-Interact | Input | Item pickup, door open, puzzle solve |
| 3 | Toggle Switch | Input | Settings ON/OFF options |
| 4 | Radial Menu | Navigation | Item quick-select, emote wheel |
| 5 | Tab Navigation | Navigation | Settings, inventory tabs |
| 6 | Drag and Drop | Input | Inventory management |
| 7 | Hover Tooltip | Data Display | Item details, rule explanations |
| 8 | Progress Bar | Data Display | Loading, hold interaction feedback |
| 9 | Status Indicator | Data Display | Health, sanity, equipment durability |
| 10 | Notification Toast | Feedback | Item pickup, rule discovery, achievement |
| 11 | Modal Dialog | Overlay | Confirm/quit, error messages |
| 12 | Countdown Timer | Data Display | Station transition, run timer |
| 13 | Proximity Prompt | Input | World-space interaction hints |
| 14 | Voice Activity Indicator | Data Display | Proximity voice chat status |

---

## Patterns

### 1. Button Press

**Category**: Input
**Used In**: Main menu, pause menu, settings, lobby, all confirmation dialogs

**Description**: Standard clickable/tappable button with hover, press, and disabled states.

**Specification**:
- **Mouse**: Click to activate
- **Keyboard**: Tab to focus, Enter/Space to activate
- **Gamepad**: D-pad to navigate, A to activate
- **Visual feedback**: Hover → border glow (冷白), Press → scale 0.95, Disabled → 50% opacity
- **Audio feedback**: Hover → UI hover SFX, Press → UI click SFX
- **Accessibility**: Focus indicator must be visible (2px outline, contrast ≥ 7:1)

**When to Use**: Any discrete action trigger (start game, open settings, confirm dialog)
**When NOT to Use**: Continuous input (use hold), selection from list (use list select)

---

### 2. Hold-to-Interact

**Category**: Input
**Used In**: Item pickup, door open, puzzle solve, revive teammate, flashlight charge

**Description**: Player holds input to fill a progress ring/bar. Interaction completes when
the ring fills. Releasing early cancels and resets progress.

**Specification**:
- **Mouse**: Hold left mouse button
- **Keyboard**: Hold E (default, remappable)
- **Gamepad**: Hold X
- **Visual**: Circular progress ring around interaction prompt (world-space) or center-bottom bar (screen-space)
- **Audio**: Looping interaction SFX that pitch-shifts as progress increases
- **Completion**: Flash + SFX on complete, progress ring disappears
- **Cancellation**: Ring fades to 0 over 0.2s on release
- **Accessibility**: Option to switch to toggle mode (press once to start, press again to cancel)

**When to Use**: Any interaction that benefits from tension/delay (picking up items in horror context)
**When NOT to Use**: Menu selections (use Button Press), instant actions (use Button Press)

---

### 3. Toggle Switch

**Category**: Input
**Used In**: Settings menu (ON/OFF options)

**Description**: Binary toggle with clear ON/OFF visual state.

**Specification**:
- **Mouse**: Click to toggle
- **Keyboard**: Left/Right arrows or Enter to toggle when focused
- **Gamepad**: Left/Right D-pad or A to toggle
- **Visual**: Sliding pill indicator, ON = accent color, OFF = dim gray
- **Label**: Always shows current state text (开/关 or ON/OFF)
- **Accessibility**: State announced by screen reader; color-independent (shape + text)

**When to Use**: Binary settings (subtitles on/off, colorblind mode on/off)
**When NOT to Use**: Multi-option settings (use dropdown), numeric values (use slider)

---

### 4. Radial Menu

**Category**: Navigation
**Used In**: Item quick-select, emote wheel

**Description**: Circular menu opened by holding a key, with directional selection.

**Specification**:
- **Open**: Hold Tab (quick-select) or hold V (emote)
- **Mouse**: Move cursor to segment, release to select
- **Gamepad**: Right stick direction, release to select
- **Keyboard**: Number keys 1-4 or arrow keys
- **Visual**: 4-8 segment pie, highlighted segment glows, center shows item name
- **Audio**: Open SFX, navigate SFX per segment, select SFX on release
- **Cancel**: Release without moving to center, or press Escape
- **Accessibility**: Each segment has a number key shortcut for keyboard-only users

**When to Use**: Quick selection from a small set (4-8 items) without leaving gameplay
**When NOT to Use**: Large inventories (use grid), settings (use tab navigation)

---

### 5. Tab Navigation

**Category**: Navigation
**Used In**: Settings menu, inventory screen

**Description**: Horizontal tab bar for switching between content panels.

**Specification**:
- **Mouse**: Click tab label
- **Keyboard**: Q/E or Left/Right to switch tabs
- **Gamepad**: LB/RB shoulder buttons
- **Visual**: Active tab has bottom accent line, inactive tabs dim
- **Content**: Panel swap with 0.15s crossfade
- **Accessibility**: Tab order is logical (left-to-right), focus moves to first element in new panel

**When to Use**: 3-5 mutually exclusive content categories
**When NOT to Use**: 2 options (use toggle), 6+ options (use sidebar or scrollable list)

---

### 6. Drag and Drop

**Category**: Input
**Used In**: Inventory management

**Description**: Click/tap and hold an item, drag to target slot, release to place.

**Specification**:
- **Mouse**: Click and hold item, drag, release on target
- **Gamepad**: A to pick up, D-pad to move cursor, A to place
- **Visual**: Item follows cursor at 90% opacity, original slot shows ghost outline
- **Invalid drop**: Item snaps back to original position with bounce animation
- **Swap**: If target slot occupied, items swap positions
- **Accessibility**: Gamepad alternative (pick/move/place) is always available

**When to Use**: Inventory grid management, equipment slots
**When NOT to Use**: Simple list selection (use click-to-select)

---

### 7. Hover Tooltip

**Category**: Data Display
**Used In**: Item details, rule explanations, entity info, settings descriptions

**Description**: Information panel that appears near cursor on hover/focus.

**Specification**:
- **Mouse**: Hover over item for 0.3s
- **Keyboard/Gamepad**: Focus element, tooltip appears automatically
- **Position**: Follows cursor offset (+16px right, +16px down), clamped to screen bounds
- **Content**: Title, description, stats (if applicable), rarity indicator
- **Dismiss**: Mouse moves away, or focus moves to another element
- **Accessibility**: Tooltip content is readable by screen reader; no hover-only information

**When to Use**: Any element that benefits from additional detail without navigation
**When NOT to Use**: Complex multi-field info (use detail panel), time-critical info (use HUD element)

---

### 8. Progress Bar

**Category**: Data Display
**Used In**: Loading screens, hold-to-interact feedback, sanity threshold indicators

**Description**: Horizontal bar that fills from left to right to indicate progress.

**Specification**:
- **Fill**: Smooth animation, no stepped jumps
- **Color**: Accent color for normal, warning color (黄) when >80%, danger color (红) when >95%
- **Label**: Optional percentage text or time remaining
- **Accessibility**: Color-independent (text label + fill level); screen reader announces percentage

**When to Use**: Linear progress indication (loading, download, hold interaction)
**When NOT to Use**: Non-linear data (use gauge), discrete states (use status indicator)

---

### 9. Status Indicator

**Category**: Data Display
**Used In**: HUD (health, sanity, equipment), team status panel

**Description**: Compact icon-based indicator showing current state of a game value.

**Specification**:
- **Form**: Icon + bar/number, or icon-only with color state
- **Update**: Real-time (60fps for bars, event-driven for icons)
- **States**: Normal (默认色), Warning (黄, pulse at 2Hz), Danger (红, pulse at 4Hz), Critical (红, flash)
- **Animation**: Warning pulse uses opacity oscillation, not position (no layout shift)
- **Accessibility**: All states distinguishable by shape/motion, not color alone

**When to Use**: Always-visible game state (health, sanity, ammo)
**When NOT to Use**: Temporary notifications (use toast), detailed stats (use tooltip)

---

### 10. Notification Toast

**Category**: Feedback
**Used In**: Item pickup, rule discovery, sanity events, teammate status changes

**Description**: Small notification that slides in, displays briefly, then slides out.

**Specification**:
- **Position**: Top-right corner, stacks downward (max 3 visible)
- **Enter**: Slide from right over 0.2s
- **Duration**: 3s default, 5s for critical events
- **Exit**: Fade out over 0.3s
- **Content**: Icon + short text (max 30 characters for CJK)
- **Interaction**: Click to dismiss early; hover to pause timer
- **Accessibility**: Screen reader announces on appear; does not block gameplay input

**When to Use**: Non-critical information that doesn't require player action
**When NOT to Use**: Critical warnings (use modal), action-required prompts (use proximity prompt)

---

### 11. Modal Dialog

**Category**: Overlay
**Used In**: Confirm quit, error messages, disconnection notices

**Description**: Centered dialog that blocks input to background content.

**Specification**:
- **Background**: 60% black overlay
- **Content**: Title, message, 1-2 action buttons
- **Focus**: Trapped within modal (Tab cycles through modal buttons only)
- **Dismiss**: Escape = cancel/back button, Enter = confirm button
- **Animation**: Scale from 0.9 → 1.0 over 0.15s
- **Accessibility**: Focus trap; screen reader announces title and message; background content marked inert

**When to Use**: Destructive actions (quit, delete), error recovery, required acknowledgement
**When NOT to Use**: Informational messages (use toast), complex forms (use full screen panel)

---

### 12. Countdown Timer

**Category**: Data Display
**Used In**: Station transition countdown, run timer, anomaly window timers

**Description**: Large numeric display showing remaining time, with urgency states.

**Specification**:
- **Format**: MM:SS or SS.d (sub-second when <10s)
- **Position**: Top-center for station transitions, top-right for run timer
- **Urgency states**: Normal (>30s), Warning (<30s, 黄), Critical (<10s, 红, pulse)
- **Audio**: Tick sound in last 10s, accelerating in last 5s
- **Accessibility**: Screen reader announces time at 30s, 10s, 5s, 4, 3, 2, 1

**When to Use**: Any time-limited game event
**When NOT to Use**: Non-time-critical progress (use progress bar)

---

### 13. Proximity Prompt

**Category**: Input
**Used In**: World-space interactions (doors, items, puzzles, teammates)

**Description**: 3D prompt that appears near an interactable object when player is in range.

**Specification**:
- **Trigger**: Player enters interaction radius (defined per object type)
- **Visual**: World-space Canvas with interaction icon + key hint (e.g., "E 开门")
- **Position**: Above or beside the interactable object, billboarded toward camera
- **Range tiers**: Close (icon bright, key hint visible) → Far (icon dim, no key hint)
- **Dismiss**: Player leaves radius or interaction completes
- **Accessibility**: Key hint always shows current binding (respects remapping)

**When to Use**: Any world-space interaction
**When NOT to Use**: Menu interactions (use button press), HUD interactions (use HUD element)

---

### 14. Voice Activity Indicator

**Category**: Data Display
**Used In**: HUD (team status panel), lobby

**Description**: Small icon showing which teammate is currently speaking.

**Specification**:
- **Visual**: Player portrait/icon with animated border (pulsing when speaking)
- **Position**: Next to teammate status indicator in HUD
- **States**: Silent (no border), Speaking (accent border, pulse 4Hz), Muted (dim, strikethrough mic icon)
- **Audio**: No additional audio (voice chat itself is the audio)
- **Accessibility**: Visual indicator supplements audio for hearing-impaired players

**When to Use**: Any multiplayer voice chat context
**When NOT to Use**: Single player, text-only chat

---

## Gaps & Patterns Needed

| Gap | Needed For | Priority |
|-----|-----------|----------|
| Rule reading UI pattern | Rule Reading UI screen (GDD #29) | High — MVP |
| Signage world-space pattern | Signage UI screen (GDD #30) | Medium |
| Inventory grid pattern | Inventory System (GDD #10) | High — MVP |
| Lobby player list pattern | Lobby System (GDD #6) | Medium |

---

## Open Questions

1. Should the radial menu support more than 8 segments for future item expansion?
2. Drag-and-drop: should there be a "quick transfer" shortcut (e.g., Shift+Click) for keyboard users?
3. Proximity prompts: should they occlude through walls or only appear when line-of-sight exists?
