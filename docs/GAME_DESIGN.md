# Realm Builders — Game Design Document

> Working title. Name will change — do not hardcode anywhere.

## Overview
An offline Android pass-and-play tile-laying game for 1-3 players on a single phone. Designed for families to play in theme park queues (specifically Disney). Must be instantly pausable, easy to learn for a 10-year-old, and have enough depth to stay interesting for adults over repeated plays.

## Core Experience Goals
- **Learn in one turn**: Place a tile, score points. That's it.
- **Depth over time**: Unlockable tiles and collaboration strategy create layers
- **Interruptible**: Pause mid-turn, resume exactly where you left off
- **Family-friendly**: Competitive but cooperative — helping others helps you
- **Session flexible**: A single game takes ~10-15 minutes, but progression spans a whole day or trip

## Theme & Tone
- Magical fantasy land — towns, forests, mountains, rivers, magical places, creatures
- Whimsical, storybook aesthetic — soft colors, clean vector art
- Disney-queue-appropriate tone: lighthearted, charming, not dark or intense
- Start with clean geometric shapes as placeholders, upgrade to illustrated art later

## Players
- 1-3 players on a single device (pass-and-play)
- Each player has a persistent profile that carries across games
- 1-player mode: solo scoring challenge (no AI opponent for MVP)

---

## Core Mechanics

### The Turn (3 seconds to learn)
1. You have a **hand of 3 tiles**
2. **Pick one** and place it adjacent to any existing tile on the board
3. **Score points** based on what you created or extended
4. **Draw a replacement** tile from the pool
5. **Pass the phone** to the next player

### The Board
- Starts with a single "Crossroads" tile in the center
- **Expands infinitely** as tiles are placed (no fixed boundary)
- **Square grid** with 4 neighbors (up/down/left/right)
- Camera auto-zooms to fit all tiles, pinch-to-zoom and pan for detail

### Base Tile Types (6)

| Tile | Scoring Rule |
|---|---|
| **Forest** | +1 per adjacent forest tile (clusters score big) |
| **Village** | +2 per unique terrain type adjacent to it |
| **River** | +1 per connected river tile (chain length) |
| **Mountain** | +3, but only if no other mountain is adjacent (lonely peaks) |
| **Meadow** | +1, plus doubles the score of one adjacent tile |
| **Road** | +2 for each village it connects to via connected road tiles |

### Tile Pool Size
- 2 players: 40 tiles
- 3 players: 55 tiles
- Game ends when the tile pool is empty

### Final Bonus
At game end, bonus points for largest contiguous region per terrain type.

---

## Collaboration Bonus

This is the key mechanic that makes the game feel cooperative despite being competitive.

**Rule**: When you place a tile and score points, any other player whose tiles are part of the scoring pattern receives **half the points** (rounded up).

**Examples**:
- You place a Forest next to 3 other Forests. You score 3 points. If Player 2 placed 2 of those adjacent Forests, Player 2 gets ceil(3/2) = 2 bonus points.
- You place a Road that connects two Villages. You score 4 points. If Player 3 placed one of those Villages, Player 3 gets ceil(4/2) = 2 bonus points.

**Strategic tension**: 
- Building on others' work scores well for both of you
- Starting your own isolated cluster scores only for you but might pay off bigger later
- The 50% ratio needs playtesting — build balance tests to validate

**Balance target**: Collaboration bonus should account for roughly 15-30% of total points in a typical game. If it's much higher, players have no reason to compete. If much lower, the mechanic is irrelevant.

---

## Making the Game Legible & Social

Players should always know *why* they scored and *what just happened*, and the table should feel like a shared story rather than four people taking turns alone.

### Before you place: score preview
- Selecting a hand tile labels every open spot with the points it would earn you right now (current weather included).
- Spots that would also pay a teammate show `+N team`; spots that would trigger a realm event show `EVENT!`.
- The best spot(s) are highlighted gold.
- Tapping a spot shows a ghost tile and a plain-language breakdown; tapping the same spot again places it. Dragging to pan never places a tile.
- With nothing selected, tapping any placed tile explains who built it and what it's worth.
- Previews use `GameState.PreviewPlacement`, which runs the real scoring/collaboration/event rules and then undoes the placement, so the preview always matches the result (covered by tests).

### After you place
- Score popups name who got what (`+3`, `+2 Bob`), and the scoreboard flashes changed scores, underlines whose turn it is, and marks the leader with a star.
- The tile just placed keeps a pulsing outline in the placer's color so the next player can see what changed.
- The hand dims after placing; the "Done - Pass to {name}" button ends the turn.

### Pass-the-phone screen
- Recap of the previous turn (breakdown, weather effects, teamwork, events).
- "While you waited, you gained +N" lists every teamwork bonus and event payout from other players since your last turn.
- Your standing: in the lead, tied, or how far behind the leader.
- "Final round!" warning once the draw pile is empty, plus a weather forecast with the turns until it changes.

### End of game
- Headline names the winner (or a tie), and the shared teamwork total is celebrated.
- Awards so more than the winner gets recognized (ties share): **Big Moment** (best single turn), **Most Generous** (most teamwork points given), **Best Neighbor** (most received), **Event Master** (most event points). Teamwork awards appear only in multiplayer.

---

## Progression System: "The Chronicle"

### Stars
- Earned at the end of each game based on placement
- 1st place: 3 stars
- 2nd place: 2 stars
- 3rd place / solo: 1 star
- Stars accumulate on the player's persistent profile

### Discovery Tree (Unlockable Tiles)
Stars unlock new tile types organized in tiers. **Unlocks are per-player** — each player builds their own collection independently.

| Tier | Stars Required | Tile | Effect |
|---|---|---|---|
| 1 | 3 | **Fairy Ring** | Doubles collaboration bonuses for all adjacent tiles |
| 1 | 3 | **Watchtower** | +1 for every tile in line-of-sight (same row or column) |
| 2 | 8 | **Dragon's Lair** | +5, but -1 to all adjacent tiles (risky play) |
| 2 | 8 | **Crystal Cave** | Copies the scoring rule of any one adjacent tile |
| 3 | 15 | **Enchanted Grove** | All forests within 2 tiles score double |
| 3 | 15 | **Portal** | Scores as if adjacent to another Portal anywhere on the board |

### How Unlocks Work in Games
- Each player's unlocked tiles get mixed into their portion of the draw pool
- When you draw, you might get a base tile or one of your unlocked specials
- This means two players might have different tile options based on their progression
- First game of a trip: just 6 basic tile types, super simple
- By mid-day: players have different specials, games get more varied
- Next trip: unlocks carry over, you start with a richer experience

---

## Persistence & Save System

### Mid-Game Save
- Game auto-saves after every turn
- Force-close and reopen: game state restores exactly
- "Continue" option on main menu

### Player Profiles
- Name, total stars, unlocked tiles, games played, games won
- Stored as JSON in app-private storage
- Multiple profiles supported (family members)

---

## Game Flow (Screen by Screen)

1. **Main Menu**: New Game / Continue / Profiles
2. **Player Setup**: Select 1-3 players, assign existing profiles or create new ones
3. **Game Board**: The main play area with hand panel, scoreboard, and the expanding tile grid
4. **Turn Transition**: Full-screen "Pass to [Player Name]!" overlay between turns (tap to continue, hides previous player's hand)
5. **Game End**: Final scores, stars earned, any new unlocks revealed

---

## Technical Architecture

### Pure C# Core
All game logic lives in a pure C# library with **no game engine dependency**:
- Models: Tile, Board, Player, GameState
- Rules: ScoringEngine, CollaborationBonus, TilePool
- Progression: PlayerProfile, DiscoveryTree, StarCalculator
- Persistence: JSON serialization for save/load

This means:
- All logic is testable with standard xUnit
- Balance simulations can run thousands of games in seconds
- Engine-agnostic: if we ever switch from Godot, core logic ports cleanly

### Engine: Godot 4.4 with C#
- Godot handles rendering, input, audio, and Android export
- Scene scripts call into the pure C# core
- Developing on Linux, targeting Android
- .NET 8 runtime

### Data Storage
- `System.Text.Json` for serialization
- Godot's `user://` directory for file storage (maps to app-private storage on Android)

### Grid Implementation
- Sparse dictionary: `Dictionary<GridPosition, Tile>` 
- `GridPosition` is a simple (X, Y) struct
- No bounds — board grows as tiles are placed
- Adjacency: check 4 cardinal neighbors

---

## Open Questions
- Square grid vs hex grid? Starting square for simplicity. Hex looks prettier but doubles rule complexity.
- 1-player AI opponent? Not for MVP. Solo mode is score-challenge only.
- Android minimum version: API 24 (Android 7.0) per Godot 4 defaults.
- Exact collaboration bonus percentage — 50% is starting point, needs simulation testing.
- Meadow "doubles adjacent tile" — which one if multiple? Highest scoring? Player's choice?

---

## Design Principles
1. **Simplicity first**: If a 10-year-old can't learn it by watching one turn, it's too complex
2. **Depth through emergence**: Simple rules that combine in interesting ways
3. **Respect the player's time**: Quick to start, quick to pause, quick to resume
4. **Collaboration feels good**: Helping others should feel like a smart strategic move, not charity
5. **Progression is content, not power**: Unlocks make games more varied, not strictly easier to win
