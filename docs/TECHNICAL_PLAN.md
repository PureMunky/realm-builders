# Realm Builders — Technical Implementation Plan

## Tech Stack
- **Engine**: Godot 4.4 with C# (.NET 8)
- **Language**: C#
- **Platform**: Developing on Linux, targeting Android
- **Testing**: xUnit
- **Serialization**: System.Text.Json

## Project Structure
```
offline-game/
├── project.godot
├── RealmBuilders.sln
├── src/
│   ├── Core/                      # Pure C# — no Godot dependency
│   │   ├── Models/
│   │   │   ├── GridPosition.cs    # (X, Y) struct
│   │   │   ├── TileType.cs        # Enum for tile types
│   │   │   ├── Tile.cs            # Type, owner, position
│   │   │   ├── Board.cs           # Sparse grid + adjacency
│   │   │   ├── Player.cs          # Name, score, hand, unlocks
│   │   │   └── GameState.cs       # Full game state
│   │   ├── Rules/
│   │   │   ├── ScoringEngine.cs   # Points calculation per tile type
│   │   │   ├── CollaborationBonus.cs
│   │   │   └── TilePool.cs        # Draw pile management
│   │   ├── Progression/
│   │   │   ├── PlayerProfile.cs
│   │   │   ├── DiscoveryTree.cs
│   │   │   └── StarCalculator.cs
│   │   └── Persistence/
│   │       ├── GameSaveManager.cs
│   │       └── ProfileManager.cs
│   ├── Scenes/                    # Godot scenes + scripts
│   │   ├── MainMenu/
│   │   ├── PlayerSetup/
│   │   ├── Game/
│   │   ├── TurnTransition/
│   │   └── GameEnd/
│   └── Resources/
│       ├── Themes/
│       └── Audio/
├── tests/
│   ├── RealmBuilders.Tests.csproj
│   ├── BoardTests.cs
│   ├── ScoringEngineTests.cs
│   ├── CollaborationBonusTests.cs
│   ├── TilePoolTests.cs
│   ├── StarCalculatorTests.cs
│   └── BalanceSimulation.cs
└── docs/
    ├── GAME_DESIGN.md
    └── TECHNICAL_PLAN.md
```

## Implementation Phases

### Phase 1: Foundation (Core Logic + Tests) — No UI
1. Scaffold C# solution (Core class library + xUnit test project)
2. Implement models: GridPosition, TileType, Tile, Board
3. Implement ScoringEngine with all 6 base tile scoring rules
4. Implement CollaborationBonus with balance simulation tests
5. Implement GameState, TilePool, Player, turn flow
6. Implement PlayerProfile, StarCalculator, DiscoveryTree
7. Implement JSON save/load for GameState and PlayerProfile

### Phase 2: Basic UI (Playable on Screen)
1. Game board rendering (Node2D grid, Camera2D with zoom/pan)
2. Hand panel (3 tiles at bottom, tap to select)
3. Turn transition overlay ("Pass to Player Name!")
4. Score display with point popups
5. Main menu and player setup screens

### Phase 3: Progression UI
1. End-of-game star awards screen
2. Discovery tree visual UI
3. Unlockable tile integration into draw pool

### Phase 4: Polish
1. Animations (tile placement, scoring)
2. Haptic feedback
3. Sound effects
4. Upgraded art (storybook style)
5. Tutorial / first-game experience

## Key Architecture Decisions

### Pure C# Core
- `src/Core/` has zero Godot references
- All game logic testable with xUnit
- Godot scenes only handle rendering + input
- Enables balance simulation (run 10,000 games programmatically)

### Sparse Grid
- `Dictionary<GridPosition, Tile>` — no fixed bounds
- Memory proportional to placed tiles only
- GridPosition is a simple struct with X, Y ints

### Square Grid
- 4 neighbors (cardinal directions)
- Simpler scoring rules than hex
- Can revisit hex later

### JSON Persistence
- `System.Text.Json` in Core (engine-agnostic)
- Godot side handles file I/O to `user://` (app-private on Android)

## Verification
1. `dotnet test` — unit tests for all scoring, bonus, flow, save/load
2. Balance simulation — 10,000 games, collaboration bonus should be 15-30% of total points
3. Manual playtest in Godot editor on desktop
4. Android export and on-device testing
5. Save/resume: start game, force-close, reopen — state restores exactly
