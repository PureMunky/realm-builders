# Realm Builders — Scoring Rules Reference

## How Scoring Works
When you place a tile, it scores based on its type and the tiles around it. Points are awarded immediately. At the end of the game, bonus points are awarded for largest contiguous regions.

## Base Tile Scoring

### Forest
**+1 per adjacent forest tile**

Place a forest next to other forests and the cluster grows in value. A forest surrounded by 4 other forests scores 4 points.

```
  [F]
[F][F*][F]    ← F* scores 4 (4 adjacent forests)
  [F]
```

### Village
**+2 per unique terrain type adjacent to it**

Villages thrive on diversity. A village next to a forest, a river, and a mountain scores 6 (3 unique types × 2).

```
  [M]
[R][V*][F]    ← V* scores 6 (3 unique types: Mountain, River, Forest)
  [ ]
```

### River
**+1 per connected river tile (chain length)**

Rivers score based on the total length of the connected river chain, not just immediate neighbors. A river tile that extends a chain of 5 scores 5.

```
[R][R][R][R][R*]    ← R* scores 5 (chain of 5 including itself? TBD: does it count itself?)
```

*Note: Need to decide if the placed tile counts in its own chain length or just connected neighbors.*

### Mountain
**+3 if no adjacent mountain, +0 if any adjacent mountain**

Mountains are lonely peaks. They score well in isolation but cancel out when clustered.

```
[ ][M*][ ]    ← M* scores 3 (no adjacent mountains)
[ ][ ][ ]

[ ][M*][ ]    ← M* scores 0 (adjacent mountain)
[ ][M][ ]
```

### Meadow
**+1, plus doubles the score of the highest-scoring adjacent tile**

Meadows amplify their neighbors. The +1 is guaranteed, and they boost the best neighbor.

```
  [F]
[F][W*][F]    ← W* (meadow) scores 1 + doubles best adjacent
  [ ]           The adjacent forests each scored based on their neighbors
```

*Open question: Does the meadow double the adjacent tile's current score, or does it retroactively double what that tile scored when it was placed? Current design: it doubles what the adjacent tile WOULD score if placed now (recalculated).*

### Road
**+2 per village reachable via connected road tiles**

Roads are pathways between villages. Follow the chain of connected road tiles — for each village at the end of or adjacent to the road chain, score +2.

```
[V][R][R][R*][V]    ← R* scores 4 (connects to 2 villages)
```

## Collaboration Bonus

When you place a tile and score N points, **other players whose tiles contributed to the scoring pattern receive ceil(N/2) bonus points**.

"Contributing to the pattern" means:
- **Forest**: other players' forest tiles that are adjacent to yours
- **Village**: other players' tiles of different terrain types adjacent to your village
- **River**: other players' river tiles in the connected chain
- **Mountain**: no collaboration (scoring is about absence of neighbors)
- **Meadow**: the owner of the tile being doubled gets bonus points
- **Road**: owners of connected road tiles and connected villages

### Example
Player 1 places a Forest. It's adjacent to 3 forests: 2 placed by Player 2, 1 placed by Player 1.
- Player 1 scores 3 points (3 adjacent forests)
- Player 2 gets ceil(3/2) = 2 bonus points (their tiles contributed)

## End-of-Game Bonus
At the end of the game, each player scores bonus points for the **largest contiguous group** of each terrain type that they own (placed). Exact bonus TBD — likely +1 per tile in the group.

## Unlockable Tile Scoring (Tier 1-3)

| Tile | Scoring Rule |
|---|---|
| **Fairy Ring** (Tier 1) | +1, and all collaboration bonuses from adjacent tiles are doubled |
| **Watchtower** (Tier 1) | +1 per tile in the same row OR column (whichever is more), including other players' tiles |
| **Dragon's Lair** (Tier 2) | +5, but every adjacent tile loses 1 point from its owner's score |
| **Crystal Cave** (Tier 2) | Scores using the same rule as any one adjacent tile (player chooses which) |
| **Enchanted Grove** (Tier 3) | +2, and all forest tiles within 2 spaces score double for the rest of the game |
| **Portal** (Tier 3) | +1 per tile adjacent to ANY other Portal on the board (as if they were neighbors) |

## Balance Notes
- Target: collaboration bonus = 15-30% of a player's total score
- Mountains intentionally anti-collaborative (no bonus possible) to create variety
- Dragon's Lair is the only tile that can reduce scores — high risk/reward
- Crystal Cave requires understanding other tiles' rules — natural complexity ramp
