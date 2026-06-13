# Smoke Test: Critical Paths

**Purpose**: Run these checks in under 15 minutes before any QA hand-off.
**Run via**: `/smoke-check` (which reads this file)
**Update**: Add new entries when new core systems are implemented.

## Core Stability (always run)

1. Game launches to main menu without crash
2. New game / session can be started from the main menu
3. Main menu responds to all inputs without freezing

## Core Mechanic (update per sprint)

<!-- Add the primary mechanic for each sprint here as it is implemented -->
4. [Player can move and camera follows correctly — update when PlayerController implemented]
5. [EventBus delivers events between systems — update when EventBus implemented]

## Data Integrity

6. Save game completes without error (once save system is implemented)
7. Load game restores correct state (once save system is implemented)

## Performance

8. No visible frame rate drops on target hardware (60fps target)
9. No memory growth over 5 minutes of play (once core loop is implemented)

## Multiplayer (once PUN2 integrated)

10. Host can create a room and clients can join
11. Player state syncs correctly between host and client
