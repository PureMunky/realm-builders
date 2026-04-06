using RealmBuilders.Core.Models;

namespace RealmBuilders.Core.Rules;

public static class EventEngine
{
    public static List<GameEvent> CheckEvents(Board board, GridPosition placedPosition,
        EventState state, int currentTurn, int placingPlayerIndex)
    {
        var events = new List<GameEvent>();

        CheckRoyalProcession(board, placedPosition, state, placingPlayerIndex, events);
        CheckDragonAwakens(board, placedPosition, state, events);
        CheckFestival(board, placedPosition, state, events);
        CheckFairyCircleComplete(board, placedPosition, state, events);
        CheckWatchtowerNetwork(board, state, events);
        CheckPortalConvergence(board, state, placingPlayerIndex, events);
        CheckCrystalResonance(board, placedPosition, state, events);
        CheckHermitsPeak(board, state, currentTurn, events);

        return events;
    }

    /// <summary>5+ connected Roads with 3+ different Villages adjacent to the chain.</summary>
    private static void CheckRoyalProcession(Board board, GridPosition pos, EventState state,
        int placingPlayerIndex, List<GameEvent> events)
    {
        var tile = board.GetTile(pos);
        if (tile == null) return;

        // Check all road groups that might have been affected
        var roadPositions = new HashSet<GridPosition>();
        if (tile.Type == TileType.Road)
            roadPositions.Add(pos);
        foreach (var neighbor in board.GetNeighbors(pos))
            if (neighbor.Type == TileType.Road)
                roadPositions.Add(neighbor.Position);

        foreach (var roadPos in roadPositions)
        {
            var roadGroup = board.GetConnectedGroup(roadPos, TileType.Road);
            if (roadGroup.Count < 5) continue;

            // Use the first road position as the event key
            var eventKey = roadGroup.OrderBy(p => p.X).ThenBy(p => p.Y).First();
            if (state.HasFired(GameEventType.RoyalProcession, eventKey)) continue;

            // Find all villages adjacent to any road in the group
            var villages = new HashSet<GridPosition>();
            foreach (var rp in roadGroup)
            {
                foreach (var neighbor in board.GetNeighbors(rp))
                    if (neighbor.Type == TileType.Village)
                        villages.Add(neighbor.Position);
            }

            if (villages.Count < 3) continue;

            // Trigger! +3 to each village owner, +5 to triggering player
            var scoreChanges = new Dictionary<int, int>();
            var affected = new List<GridPosition>(roadGroup);
            foreach (var vPos in villages)
            {
                affected.Add(vPos);
                var vTile = board.GetTile(vPos)!;
                if (!scoreChanges.ContainsKey(vTile.OwnerIndex))
                    scoreChanges[vTile.OwnerIndex] = 0;
                scoreChanges[vTile.OwnerIndex] += 3;
            }

            if (!scoreChanges.ContainsKey(placingPlayerIndex))
                scoreChanges[placingPlayerIndex] = 0;
            scoreChanges[placingPlayerIndex] += 5;

            state.MarkFired(GameEventType.RoyalProcession, eventKey);
            events.Add(new GameEvent(GameEventType.RoyalProcession, eventKey, scoreChanges,
                new List<GridPosition>(), affected));
        }
    }

    /// <summary>Dragon's Lair with all 6 adjacent hexes filled.</summary>
    private static void CheckDragonAwakens(Board board, GridPosition pos, EventState state,
        List<GameEvent> events)
    {
        // Check dragon lairs near the placed tile
        var dragonPositions = new List<GridPosition>();
        var placedTile = board.GetTile(pos);
        if (placedTile?.Type == TileType.DragonsLair) dragonPositions.Add(pos);
        foreach (var neighbor in board.GetNeighbors(pos))
            if (neighbor.Type == TileType.DragonsLair)
                dragonPositions.Add(neighbor.Position);

        foreach (var dragonPos in dragonPositions)
        {
            if (state.HasFired(GameEventType.DragonAwakens, dragonPos)) continue;

            var neighbors = board.GetNeighbors(dragonPos).ToList();
            if (neighbors.Count < 6) continue;

            // Find lowest-scoring adjacent tile
            GridPosition? weakestPos = null;
            int weakestScore = int.MaxValue;
            foreach (var n in neighbors)
            {
                if (n.Type == TileType.Ruins) continue;
                int score = ScoringEngine.ScoreTile(board, n.Position);
                if (score < weakestScore)
                {
                    weakestScore = score;
                    weakestPos = n.Position;
                }
            }

            var scoreChanges = new Dictionary<int, int>();
            var dragonTile = board.GetTile(dragonPos)!;
            scoreChanges[dragonTile.OwnerIndex] = 8;

            var ruinsCreated = new List<GridPosition>();
            if (weakestPos.HasValue)
                ruinsCreated.Add(weakestPos.Value);

            var affected = new List<GridPosition> { dragonPos };
            affected.AddRange(neighbors.Select(n => n.Position));

            state.MarkFired(GameEventType.DragonAwakens, dragonPos);
            events.Add(new GameEvent(GameEventType.DragonAwakens, dragonPos, scoreChanges,
                ruinsCreated, affected));
        }
    }

    /// <summary>Village adjacent to 5+ unique tile types.</summary>
    private static void CheckFestival(Board board, GridPosition pos, EventState state,
        List<GameEvent> events)
    {
        var villagePositions = new List<GridPosition>();
        var placedTile = board.GetTile(pos);
        if (placedTile?.Type == TileType.Village) villagePositions.Add(pos);
        foreach (var neighbor in board.GetNeighbors(pos))
            if (neighbor.Type == TileType.Village)
                villagePositions.Add(neighbor.Position);

        foreach (var vPos in villagePositions)
        {
            if (state.HasFired(GameEventType.Festival, vPos)) continue;

            var neighbors = board.GetNeighbors(vPos).ToList();
            var uniqueTypes = neighbors
                .Select(n => n.Type)
                .Where(t => t != TileType.Ruins)
                .Distinct()
                .Count();

            if (uniqueTypes < 5) continue;

            // Village scores triple (add 2x on top of already scored)
            var villageTile = board.GetTile(vPos)!;
            int villageScore = ScoringEngine.ScoreTile(board, vPos);
            var scoreChanges = new Dictionary<int, int>();
            scoreChanges[villageTile.OwnerIndex] = villageScore * 2; // 2x more (already got 1x)

            // Adjacent tile owners get +2
            foreach (var n in neighbors)
            {
                if (n.OwnerIndex < 0) continue;
                if (!scoreChanges.ContainsKey(n.OwnerIndex))
                    scoreChanges[n.OwnerIndex] = 0;
                scoreChanges[n.OwnerIndex] += 2;
            }

            var affected = new List<GridPosition> { vPos };
            affected.AddRange(neighbors.Select(n => n.Position));

            state.MarkFired(GameEventType.Festival, vPos);
            events.Add(new GameEvent(GameEventType.Festival, vPos, scoreChanges,
                new List<GridPosition>(), affected));
        }
    }

    /// <summary>Fairy Ring with all 6 adjacent tiles being 6 different types.</summary>
    private static void CheckFairyCircleComplete(Board board, GridPosition pos, EventState state,
        List<GameEvent> events)
    {
        var fairyPositions = new List<GridPosition>();
        var placedTile = board.GetTile(pos);
        if (placedTile?.Type == TileType.FairyRing) fairyPositions.Add(pos);
        foreach (var neighbor in board.GetNeighbors(pos))
            if (neighbor.Type == TileType.FairyRing)
                fairyPositions.Add(neighbor.Position);

        foreach (var fPos in fairyPositions)
        {
            if (state.HasFired(GameEventType.FairyCircleComplete, fPos)) continue;

            var neighbors = board.GetNeighbors(fPos).ToList();
            if (neighbors.Count < 6) continue;

            var types = neighbors
                .Select(n => n.Type)
                .Where(t => t != TileType.Ruins)
                .Distinct()
                .ToList();

            if (types.Count < 6) continue;

            // 3x rescore for fairy ring
            var fairyTile = board.GetTile(fPos)!;
            int fairyScore = ScoringEngine.ScoreTile(board, fPos);
            var scoreChanges = new Dictionary<int, int>();
            scoreChanges[fairyTile.OwnerIndex] = fairyScore * 2; // 2x more (already got 1x)

            // Adjacent tiles +1
            foreach (var n in neighbors)
            {
                if (n.OwnerIndex < 0) continue;
                if (!scoreChanges.ContainsKey(n.OwnerIndex))
                    scoreChanges[n.OwnerIndex] = 0;
                scoreChanges[n.OwnerIndex] += 1;
            }

            var affected = new List<GridPosition> { fPos };
            affected.AddRange(neighbors.Select(n => n.Position));

            state.MarkFired(GameEventType.FairyCircleComplete, fPos);
            events.Add(new GameEvent(GameEventType.FairyCircleComplete, fPos, scoreChanges,
                new List<GridPosition>(), affected));
        }
    }

    /// <summary>2 Watchtowers that can see each other with 3+ tiles between them in a line.</summary>
    private static void CheckWatchtowerNetwork(Board board, EventState state, List<GameEvent> events)
    {
        var watchtowers = board.Tiles
            .Where(kvp => kvp.Value.Type == TileType.Watchtower)
            .Select(kvp => kvp.Key)
            .ToList();

        for (int i = 0; i < watchtowers.Count; i++)
        {
            for (int j = i + 1; j < watchtowers.Count; j++)
            {
                var a = watchtowers[i];
                var b = watchtowers[j];

                // Use canonical key (smaller position first)
                var eventKey = a.X < b.X || (a.X == b.X && a.Y < b.Y) ? a : b;
                if (state.HasFired(GameEventType.WatchtowerNetwork, eventKey)) continue;

                if (!AreInLineWithTilesBetween(board, a, b, 3)) continue;

                var scoreChanges = new Dictionary<int, int>();
                var tileA = board.GetTile(a)!;
                var tileB = board.GetTile(b)!;

                if (!scoreChanges.ContainsKey(tileA.OwnerIndex))
                    scoreChanges[tileA.OwnerIndex] = 0;
                scoreChanges[tileA.OwnerIndex] += 5;

                if (!scoreChanges.ContainsKey(tileB.OwnerIndex))
                    scoreChanges[tileB.OwnerIndex] = 0;
                scoreChanges[tileB.OwnerIndex] += 5;

                state.FogImmuneWatchtowers.Add(a);
                state.FogImmuneWatchtowers.Add(b);

                state.MarkFired(GameEventType.WatchtowerNetwork, eventKey);
                events.Add(new GameEvent(GameEventType.WatchtowerNetwork, eventKey, scoreChanges,
                    new List<GridPosition>(), new List<GridPosition> { a, b }));
            }
        }
    }

    private static bool AreInLineWithTilesBetween(Board board, GridPosition a, GridPosition b, int minBetween)
    {
        foreach (var (dq, dr) in GridPosition.Directions)
        {
            int tilesBetween = 0;
            for (int dist = 1; dist <= 15; dist++)
            {
                var pos = new GridPosition(a.X + dq * dist, a.Y + dr * dist);
                if (pos.Equals(b))
                    return tilesBetween >= minBetween;

                if (board.GetTile(pos) != null)
                    tilesBetween++;
                else
                    break; // line of sight broken
            }
        }
        return false;
    }

    /// <summary>3 Portals all on the board.</summary>
    private static void CheckPortalConvergence(Board board, EventState state,
        int placingPlayerIndex, List<GameEvent> events)
    {
        var portals = board.Tiles
            .Where(kvp => kvp.Value.Type == TileType.Portal)
            .Select(kvp => kvp.Key)
            .OrderBy(p => p.X).ThenBy(p => p.Y)
            .ToList();

        if (portals.Count < 3) return;

        var eventKey = portals[0];
        if (state.HasFired(GameEventType.PortalConvergence, eventKey)) return;

        // All portals rescore, treating each other's neighbors as their own
        var scoreChanges = new Dictionary<int, int>();
        var allNeighborTypes = new HashSet<TileType>();
        foreach (var portalPos in portals)
        {
            foreach (var neighbor in board.GetNeighbors(portalPos))
                if (neighbor.Type != TileType.Portal && neighbor.Type != TileType.Ruins)
                    allNeighborTypes.Add(neighbor.Type);
        }

        int convergenceScore = 2 * allNeighborTypes.Count;
        foreach (var portalPos in portals)
        {
            var portalTile = board.GetTile(portalPos)!;
            if (!scoreChanges.ContainsKey(portalTile.OwnerIndex))
                scoreChanges[portalTile.OwnerIndex] = 0;
            scoreChanges[portalTile.OwnerIndex] += convergenceScore;
        }

        state.MarkFired(GameEventType.PortalConvergence, eventKey);
        events.Add(new GameEvent(GameEventType.PortalConvergence, eventKey, scoreChanges,
            new List<GridPosition>(), portals));
    }

    /// <summary>Crystal Cave adjacent to 3+ tiles that each scored 4+.</summary>
    private static void CheckCrystalResonance(Board board, GridPosition pos, EventState state,
        List<GameEvent> events)
    {
        var crystalPositions = new List<GridPosition>();
        var placedTile = board.GetTile(pos);
        if (placedTile?.Type == TileType.CrystalCave) crystalPositions.Add(pos);
        foreach (var neighbor in board.GetNeighbors(pos))
            if (neighbor.Type == TileType.CrystalCave)
                crystalPositions.Add(neighbor.Position);

        foreach (var cPos in crystalPositions)
        {
            if (state.HasFired(GameEventType.CrystalResonance, cPos)) continue;

            var neighbors = board.GetNeighbors(cPos).ToList();
            int highScoreCount = 0;
            int totalAdjacentScore = 0;

            foreach (var n in neighbors)
            {
                int score = ScoringEngine.ScoreTile(board, n.Position);
                if (score >= 4) highScoreCount++;
                totalAdjacentScore += score;
            }

            if (highScoreCount < 3) continue;

            // Rescore as sum of all adjacent scores
            var crystalTile = board.GetTile(cPos)!;
            int currentScore = ScoringEngine.ScoreTile(board, cPos);
            int bonus = totalAdjacentScore - currentScore; // additional points beyond normal

            var scoreChanges = new Dictionary<int, int>();
            if (bonus > 0)
                scoreChanges[crystalTile.OwnerIndex] = bonus;

            var affected = new List<GridPosition> { cPos };
            affected.AddRange(neighbors.Select(n => n.Position));

            state.MarkFired(GameEventType.CrystalResonance, cPos);
            events.Add(new GameEvent(GameEventType.CrystalResonance, cPos, scoreChanges,
                new List<GridPosition>(), affected));
        }
    }

    /// <summary>Mountain isolated (no adjacent Mountains) for 8+ turns.</summary>
    private static void CheckHermitsPeak(Board board, EventState state, int currentTurn,
        List<GameEvent> events)
    {
        foreach (var (pos, placedTurn) in state.MountainPlacementTurns)
        {
            if (state.PermanentHermitPeaks.Contains(pos)) continue;
            if (state.HasFired(GameEventType.HermitsPeak, pos)) continue;
            if (currentTurn - placedTurn < 8) continue;

            // Check if still isolated (no adjacent mountains)
            var tile = board.GetTile(pos);
            if (tile == null || tile.Type != TileType.Mountain) continue;

            bool hasAdjacentMountain = board.GetNeighbors(pos).Any(n => n.Type == TileType.Mountain);
            if (hasAdjacentMountain) continue;

            state.PermanentHermitPeaks.Add(pos);

            var scoreChanges = new Dictionary<int, int>();
            // Award the difference: 7 - 3 = 4 bonus points
            scoreChanges[tile.OwnerIndex] = 4;

            state.MarkFired(GameEventType.HermitsPeak, pos);
            events.Add(new GameEvent(GameEventType.HermitsPeak, pos, scoreChanges,
                new List<GridPosition>(), new List<GridPosition> { pos }));
        }
    }
}
