# Realm Builders — Implementation Plan

## Context
Building an offline Android pass-and-play tile-laying game for 1-3 players. Target use case: family playing in Disney queues. Must be easy to learn (10-year-old friendly), pausable, and have persistent progression across games. Developing on Linux, targeting Android.

## Tech Stack
- **Engine**: Godot 4.4 with C# (.NET 8 already installed, Godot needs to be installed)
- **Language**: C# (user's strongest language)
- **Target**: Android export (Godot handles this via export templates)
- **Architecture**: Clean separation of game logic (testable C#) from rendering (Godot scenes)

## Project Structure
```
offline-game/
├── project.godot                  # Godot project file
├── game.sln                       # C# solution
├── src/
│   ├── Core/                      # Pure C# game logic (no Godot dependency)
│   │   ├── Models/
│   │   │   ├── Tile.cs            # Tile type, owner, position
│   │   │   ├── TileType.cs        # Enum + scoring rules per type
│   │   │   ├── Board.cs           # Grid state, tile placement, adjacency queries
│   │   │   ├── Player.cs          # Name, score, hand, unlocks
│   │   │   └── GameState.cs       # Full game state (board, players, turn, tile pool)
│   │   ├── Rules/
│   │   │   ├── ScoringEngine.cs   # Calculate points for a placement
│   │   │   ├── CollaborationBonus.cs  # Half-points logic for other players
│   │   │   └── TilePool.cs        # Draw pile generation and management
│   │   ├── Progression/
│   │   │   ├── PlayerProfile.cs   # Persistent profile (stars, unlocks)
│   │   │   ├── DiscoveryTree.cs   # Unlock tree definition and state
│   │   │   └── StarCalculator.cs  # End-of-game star awards (1-3)
│   │   └── Persistence/
│   │       ├── GameSaveManager.cs # Save/load game state (JSON)
│   │       └── ProfileManager.cs  # Save/load player profiles (JSON)
│   ├── Scenes/                    # Godot scene scripts
│   │   ├── MainMenu/
│   │   │   ├── MainMenu.tscn      # Title screen
│   │   │   └── MainMenu.cs
│   │   ├── PlayerSetup/
│   │   │   ├── PlayerSetup.tscn   # Select 1-3 players, pick profiles
│   │   │   └── PlayerSetup.cs
│   │   ├── Game/
│   │   │   ├── GameBoard.tscn     # The main game scene
│   │   │   ├── GameBoard.cs       # Board rendering, camera, input
│   │   │   ├── TileDisplay.tscn   # Individual tile visual
│   │   │   ├── TileDisplay.cs
│   │   │   ├── HandPanel.tscn     # Current player's 3-tile hand
│   │   │   ├── HandPanel.cs
│   │   │   ├── ScoreBoard.tscn    # Running scores
│   │   │   └── ScoreBoard.cs
│   │   ├── TurnTransition/
│   │   │   ├── TurnTransition.tscn  # "Pass to Player 2!" screen
│   │   │   └── TurnTransition.cs
│   │   └── GameEnd/
│   │       ├── GameEnd.tscn       # Results, stars earned, unlocks
│   │       └── GameEnd.cs
│   └── Resources/
│       ├── Themes/                # Color palettes, tile visuals
│       └── Audio/                 # Sound effects (later)
├── tests/
│   ├── RealmBuilders.Tests.csproj
│   ├── ScoringEngineTests.cs      # Unit tests for scoring rules
│   ├── CollaborationBonusTests.cs # Balance validation tests
│   ├── BoardTests.cs              # Adjacency, placement validation
│   ├── TilePoolTests.cs           # Draw mechanics
│   ├── StarCalculatorTests.cs     # Progression math
│   └── BalanceSimulation.cs       # Simulate many games to check collaboration bonus fairness
└── docs/
    └── GAME_DESIGN.md             # Living design doc (the decisions we've made)
```

## Implementation Phases

### Phase 1: Foundation (Core Logic + Tests)
**Goal**: Playable game logic with no UI. Fully testable.

1. **Set up Godot project with C#**
   - Install Godot 4.4 Mono/.NET export (headless for now)
   - Create project.godot and .sln
   - Set up test project with xUnit

2. **Tile and Board model**
   - `TileType` enum: Forest, Village, River, Mountain, Meadow, Road
   - `Tile` class: type, owner (player index), grid position
   - `Board` class: dictionary-based sparse grid (Vector2I → Tile), adjacency helpers
   - Tests: placement validation, neighbor queries

3. **Scoring engine**
   - Each tile type has a scoring function that takes (board, position) → points
   - Forest: count adjacent forests
   - Village: count unique adjacent terrain types × 2
   - River: count connected river chain length
   - Mountain: 3 if no adjacent mountains, else 0
   - Meadow: 1 + doubles highest adjacent tile's score
   - Road: 2 × number of villages reachable via connected roads
   - Tests: each scoring rule in isolation and in combination

4. **Collaboration bonus**
   - When a tile scores, find other players' tiles that contributed to the pattern
   - Award them ceil(points / 2)
   - Tests: multi-player scenarios, edge cases, balance simulation

5. **Game state and turn flow**
   - `GameState`: manages turn order, tile pool, hands, scores
   - Draw 3 initial tiles per player
   - Turn: select tile from hand → place → score → draw replacement → next player
   - Game end when pool empty
   - Tests: full game simulation

6. **Save/Load**
   - Serialize GameState to JSON
   - Serialize PlayerProfile to JSON
   - Save to Godot's `user://` directory (maps to app-private storage on Android)

### Phase 2: Basic UI (Playable on Screen)
**Goal**: Tap-to-play game with placeholder visuals.

1. **Game board scene**
   - TileMap or Node2D-based grid rendering
   - Camera2D with pinch-to-zoom and pan
   - Tap empty cell → show valid placement indicator
   - Tap valid cell → place selected tile, animate snap

2. **Hand panel**
   - 3 tiles shown at bottom of screen
   - Tap to select, selected tile highlighted
   - After placement, new tile slides in

3. **Turn transition**
   - Full-screen overlay: "Pass to [Player Name]!"
   - Tap to reveal (hides previous player's hand)
   - Brief, not annoying

4. **Score display**
   - Persistent scoreboard at top
   - Point popup animation when scoring (+3! floats up)

5. **Main menu + player setup**
   - New Game / Continue / Profiles
   - Select 1-3 players, assign or create profiles
   - 1-player mode: just solo scoring (no AI opponent for MVP)

### Phase 3: Progression System
**Goal**: Stars and unlockable tiles.

1. **Star calculator**
   - 1st place: 3 stars, 2nd: 2 stars, 3rd/solo: 1 star
   - Stars accumulate on player profile

2. **Discovery tree**
   - Tier 1 (3 stars): Fairy Ring, Watchtower
   - Tier 2 (8 stars): Dragon's Lair, Crystal Cave
   - Tier 3 (15 stars): Enchanted Grove, Portal
   - UI: visual tree with locked/unlocked states

3. **Unlockable tile integration**
   - Player's unlocked tiles get mixed into their portion of the draw pool
   - Scoring rules for each special tile

### Phase 4: Polish
**Goal**: Feels good to play.

1. Tile placement animations (smooth slide/snap)
2. Score popup particles
3. Haptic feedback on placement
4. Sound effects (tile place, score, turn transition)
5. Storybook-style tile art (replace geometric placeholders)
6. Tutorial/first-game guided experience

## Key Architecture Decisions

### Pure C# Core (no Godot dependency)
The `src/Core/` directory has ZERO Godot references. This means:
- All game logic is testable with standard xUnit (no Godot test runner needed)
- Balance simulations can run thousands of games in seconds
- If we ever switch engines, the core logic ports cleanly
- Godot scenes only handle rendering and input, calling into Core

### Sparse Grid (Dictionary, not 2D Array)
The board expands infinitely. Using `Dictionary<Vector2I, Tile>` (or a custom `GridPosition` struct in Core) means:
- No bounds to manage
- Memory proportional to placed tiles only
- Easy adjacency: just check the 4 neighbors

### Square Grid (not Hex)
Simpler for a first game. 4 neighbors (up/down/left/right) keeps scoring rules intuitive. Can revisit hex later if desired.

### JSON Persistence
Simple, human-readable, debuggable. `System.Text.Json` in Core, saved via Godot's `FileAccess` to `user://` on the Godot side.

## Verification Plan
1. **Unit tests**: `dotnet test` on the tests project — covers all scoring, bonus, turn flow, save/load
2. **Balance simulation**: Run 10,000 simulated games, check collaboration bonus distribution (should be 15-30% of total points)
3. **Manual play-test**: Run in Godot editor on desktop, then export to Android and test on device
4. **Save/resume**: Start game, force-close app, reopen — game state should restore exactly

## Open Questions
- Grid: square (4 neighbors) vs hex (6 neighbors)? Starting with square for simplicity.
- 1-player mode: solo score challenge for MVP. AI opponent is a later feature.
- Android minimum version: API 24 (Android 7.0) — Godot 4 default

## Next Steps
1. Install Godot 4.4 .NET version
2. Scaffold the project structure
3. Implement Phase 1 (Core logic + tests)
