using RealmBuilders.Core.Models;

namespace RealmBuilders.Core.Rules;

public static class ScoringEngine
{
    [ThreadStatic]
    private static HashSet<GridPosition>? _scoringInProgress;

    private static readonly HashSet<TileType> UnlockableTiles = new()
    {
        TileType.FairyRing, TileType.Watchtower, TileType.DragonsLair,
        TileType.CrystalCave, TileType.EnchantedGrove, TileType.Portal
    };

    public static int ScoreTile(Board board, GridPosition position, WeatherType weather = WeatherType.ClearSkies,
        EventState? eventState = null)
    {
        var tile = board.GetTile(position);
        if (tile == null) return 0;

        // Guard against infinite recursion (Meadow scoring adjacent Meadow)
        _scoringInProgress ??= new HashSet<GridPosition>();
        if (!_scoringInProgress.Add(position))
            return 0;

        try
        {
            int score = tile.Type switch
            {
                TileType.Forest => ScoreForest(board, position, weather),
                TileType.Village => ScoreVillage(board, position),
                TileType.River => ScoreRiver(board, position, weather),
                TileType.Mountain => ScoreMountain(board, position, weather, eventState),
                TileType.Meadow => ScoreMeadow(board, position, weather),
                TileType.Road => ScoreRoad(board, position, weather),
                TileType.FairyRing => ScoreFairyRing(board, position, weather),
                TileType.Watchtower => ScoreWatchtower(board, position, weather, eventState),
                TileType.DragonsLair => ScoreDragonsLair(board, position, weather),
                TileType.CrystalCave => ScoreCrystalCave(board, position, weather),
                TileType.EnchantedGrove => ScoreEnchantedGrove(board, position),
                TileType.Portal => ScorePortal(board, position, weather),
                TileType.Ruins => 0,
                _ => 0
            };

            // Enchanted Wind: all unlockable tiles get +1
            if (weather == WeatherType.EnchantedWind && UnlockableTiles.Contains(tile.Type))
                score += 1;

            return Math.Max(0, score);
        }
        finally
        {
            _scoringInProgress.Remove(position);
        }
    }

    /// <summary>Returns a human-readable breakdown of how a tile's score was calculated.</summary>
    public static List<ScoreLineItem> GetScoreBreakdown(Board board, GridPosition position, WeatherType weather,
        EventState? eventState = null)
    {
        var items = new List<ScoreLineItem>();
        var tile = board.GetTile(position);
        if (tile == null) return items;

        switch (tile.Type)
        {
            case TileType.Forest:
            {
                int forestNeighbors = board.GetNeighbors(position).Count(n => n.Type == TileType.Forest);
                items.Add(new ScoreLineItem($"{forestNeighbors} adjacent Forest(s)", forestNeighbors));
                if (weather == WeatherType.Rain)
                    items.Add(new ScoreLineItem("Rain penalty", -1, true));
                break;
            }
            case TileType.Village:
            {
                var uniqueTypes = board.GetNeighbors(position)
                    .Select(n => n.Type).Where(t => t != TileType.Ruins).Distinct().ToList();
                items.Add(new ScoreLineItem($"{uniqueTypes.Count} unique neighbor type(s) x2", uniqueTypes.Count * 2));
                break;
            }
            case TileType.River:
            {
                int groupSize = board.GetConnectedGroup(position, TileType.River).Count;
                if (weather == WeatherType.Rain)
                {
                    items.Add(new ScoreLineItem($"River chain of {groupSize}", groupSize));
                    items.Add(new ScoreLineItem("Rain doubles rivers", groupSize, true));
                }
                else
                    items.Add(new ScoreLineItem($"River chain of {groupSize}", groupSize));
                break;
            }
            case TileType.Mountain:
            {
                if (eventState?.PermanentHermitPeaks.Contains(position) == true)
                {
                    items.Add(new ScoreLineItem("Hermit's Peak (permanent)", 7));
                }
                else
                {
                    bool hasAdj = board.GetNeighbors(position).Any(n => n.Type == TileType.Mountain);
                    items.Add(new ScoreLineItem(hasAdj ? "Adjacent to Mountain (no bonus)" : "Isolated Mountain", hasAdj ? 0 : 3));
                    if (weather == WeatherType.Storm)
                        items.Add(new ScoreLineItem("Storm empowers mountains", +2, true));
                }
                break;
            }
            case TileType.Meadow:
            {
                int maxAdj = 0;
                string bestName = "";
                foreach (var neighbor in board.GetNeighbors(position))
                {
                    if (neighbor.Type == TileType.Ruins) continue;
                    int ns = ScoreTile(board, neighbor.Position, weather);
                    if (ns > maxAdj) { maxAdj = ns; bestName = neighbor.Type.ToString(); }
                }
                items.Add(new ScoreLineItem("Base meadow", 1));
                if (maxAdj > 0)
                    items.Add(new ScoreLineItem($"Best neighbor ({bestName}: {maxAdj}pts)", maxAdj));
                break;
            }
            case TileType.Road:
            {
                var connectedRoads = board.GetConnectedGroup(position, TileType.Road);
                bool stormed = weather == WeatherType.Storm && connectedRoads.Count > 2;
                if (stormed)
                    connectedRoads = connectedRoads
                        .OrderBy(p => Math.Abs(p.X - position.X) + Math.Abs(p.Y - position.Y))
                        .Take(2).ToList();
                var villages = new HashSet<GridPosition>();
                foreach (var rp in connectedRoads)
                    foreach (var n in board.GetNeighbors(rp))
                        if (n.Type == TileType.Village) villages.Add(n.Position);
                items.Add(new ScoreLineItem($"{villages.Count} reachable Village(s) x2", villages.Count * 2));
                if (stormed)
                    items.Add(new ScoreLineItem("Storm limits road range", 0, true));
                break;
            }
            case TileType.FairyRing:
            {
                var types = new HashSet<TileType>();
                foreach (var neighbor in position.Neighbors())
                {
                    var t = board.GetTile(neighbor);
                    if (t != null && t.Type != TileType.Ruins) types.Add(t.Type);
                    if (weather == WeatherType.Fog) continue;
                    foreach (var n2 in neighbor.Neighbors())
                    {
                        if (n2.Equals(position)) continue;
                        var t2 = board.GetTile(n2);
                        if (t2 != null && t2.Type != TileType.Ruins) types.Add(t2.Type);
                    }
                }
                items.Add(new ScoreLineItem($"{types.Count} unique type(s) in range x2", types.Count * 2));
                if (weather == WeatherType.Fog)
                    items.Add(new ScoreLineItem("Fog limits to 1-tile range", 0, true));
                break;
            }
            case TileType.Watchtower:
            {
                bool isFogImmune = eventState?.FogImmuneWatchtowers.Contains(position) == true;
                int maxRange = (weather == WeatherType.Fog && !isFogImmune) ? 2 : 10;
                int count = 0;
                foreach (var (dq, dr) in GridPosition.Directions)
                    for (int dist = 1; dist <= maxRange; dist++)
                    {
                        var pos = new GridPosition(position.X + dq * dist, position.Y + dr * dist);
                        if (board.GetTile(pos) != null) count++; else break;
                    }
                items.Add(new ScoreLineItem($"{count} tile(s) in line of sight", count));
                if (weather == WeatherType.Fog && !isFogImmune)
                    items.Add(new ScoreLineItem("Fog caps range to 2", 0, true));
                break;
            }
            case TileType.DragonsLair:
            {
                items.Add(new ScoreLineItem("Dragon's Lair base", 5));
                if (weather == WeatherType.Storm)
                    items.Add(new ScoreLineItem("Storm empowers dragon", +2, true));
                break;
            }
            case TileType.CrystalCave:
            {
                int maxScore = ScoreTile(board, position, weather, eventState);
                // Remove enchanted wind bonus if applicable to show raw copy value
                if (weather == WeatherType.EnchantedWind && UnlockableTiles.Contains(TileType.CrystalCave))
                    maxScore -= 1;
                items.Add(new ScoreLineItem($"Copies best neighbor ({maxScore}pts)", maxScore));
                if (weather == WeatherType.EnchantedWind)
                    items.Add(new ScoreLineItem("Enchanted Wind extends range", 0, true));
                break;
            }
            case TileType.EnchantedGrove:
            {
                int count = board.GetNeighbors(position).Count();
                items.Add(new ScoreLineItem($"{count} adjacent tile(s) x2", count * 2));
                break;
            }
            case TileType.Portal:
            {
                int totalScore = ScoreTile(board, position, weather, eventState);
                if (weather == WeatherType.EnchantedWind && UnlockableTiles.Contains(TileType.Portal))
                    totalScore -= 1;
                int typeCount = totalScore / 2;
                items.Add(new ScoreLineItem($"{typeCount} unique type(s) across portals x2", totalScore));
                if (weather == WeatherType.Fog)
                    items.Add(new ScoreLineItem("Fog blocks remote portals", 0, true));
                break;
            }
            case TileType.Ruins:
                items.Add(new ScoreLineItem("Ruins score nothing", 0));
                break;
        }

        if (weather == WeatherType.EnchantedWind && UnlockableTiles.Contains(tile.Type))
            items.Add(new ScoreLineItem("Enchanted Wind bonus", +1, true));

        return items;
    }

    private static int ScoreForest(Board board, GridPosition position, WeatherType weather)
    {
        int score = board.GetNeighbors(position).Count(n => n.Type == TileType.Forest);
        if (weather == WeatherType.Rain) score -= 1;
        return score;
    }

    private static int ScoreVillage(Board board, GridPosition position)
    {
        var uniqueTypes = board.GetNeighbors(position)
            .Select(n => n.Type)
            .Where(t => t != TileType.Ruins)
            .Distinct()
            .Count();
        return uniqueTypes * 2;
    }

    private static int ScoreRiver(Board board, GridPosition position, WeatherType weather)
    {
        int groupSize = board.GetConnectedGroup(position, TileType.River).Count;
        if (weather == WeatherType.Rain) return groupSize * 2;
        return groupSize;
    }

    private static int ScoreMountain(Board board, GridPosition position, WeatherType weather,
        EventState? eventState)
    {
        // Hermit's Peak: permanently scores 7
        if (eventState?.PermanentHermitPeaks.Contains(position) == true)
            return 7;

        bool hasAdjacentMountain = board.GetNeighbors(position).Any(n => n.Type == TileType.Mountain);
        int score = hasAdjacentMountain ? 0 : 3;
        if (weather == WeatherType.Storm) score += 2;
        return score;
    }

    private static int ScoreMeadow(Board board, GridPosition position, WeatherType weather)
    {
        // Drought would disable meadow amplification, but we don't have drought currently
        int maxAdjacentScore = 0;
        foreach (var neighbor in board.GetNeighbors(position))
        {
            if (neighbor.Type == TileType.Ruins) continue;
            int neighborScore = ScoreTile(board, neighbor.Position, weather);
            maxAdjacentScore = Math.Max(maxAdjacentScore, neighborScore);
        }
        return 1 + maxAdjacentScore;
    }

    private static int ScoreRoad(Board board, GridPosition position, WeatherType weather)
    {
        var connectedRoads = board.GetConnectedGroup(position, TileType.Road);

        // Storm: cap connected road group to 2 tiles for scoring purposes
        if (weather == WeatherType.Storm && connectedRoads.Count > 2)
        {
            // Only consider the 2 closest road tiles to the placed position
            connectedRoads = connectedRoads
                .OrderBy(p => Math.Abs(p.X - position.X) + Math.Abs(p.Y - position.Y))
                .Take(2)
                .ToList();
        }

        var reachableVillages = new HashSet<GridPosition>();
        foreach (var roadPos in connectedRoads)
        {
            foreach (var neighbor in board.GetNeighbors(roadPos))
            {
                if (neighbor.Type == TileType.Village)
                    reachableVillages.Add(neighbor.Position);
            }
        }

        return 2 * reachableVillages.Count;
    }

    private static int ScoreFairyRing(Board board, GridPosition position, WeatherType weather)
    {
        var types = new HashSet<TileType>();
        foreach (var neighbor in position.Neighbors())
        {
            var tile = board.GetTile(neighbor);
            if (tile != null && tile.Type != TileType.Ruins) types.Add(tile.Type);

            // Fog: skip 2nd ring
            if (weather == WeatherType.Fog) continue;

            foreach (var n2 in neighbor.Neighbors())
            {
                if (n2.Equals(position)) continue;
                var tile2 = board.GetTile(n2);
                if (tile2 != null && tile2.Type != TileType.Ruins) types.Add(tile2.Type);
            }
        }
        return 2 * types.Count;
    }

    private static int ScoreWatchtower(Board board, GridPosition position, WeatherType weather,
        EventState? eventState)
    {
        bool isFogImmune = eventState?.FogImmuneWatchtowers.Contains(position) == true;
        int maxRange = (weather == WeatherType.Fog && !isFogImmune) ? 2 : 10;

        int count = 0;
        foreach (var (dq, dr) in GridPosition.Directions)
        {
            for (int dist = 1; dist <= maxRange; dist++)
            {
                var pos = new GridPosition(position.X + dq * dist, position.Y + dr * dist);
                if (board.GetTile(pos) != null)
                    count++;
                else
                    break;
            }
        }
        return count;
    }

    private static int ScoreDragonsLair(Board board, GridPosition position, WeatherType weather)
    {
        int score = 5;
        if (weather == WeatherType.Storm) score += 2;
        return score;
    }

    private static int ScoreCrystalCave(Board board, GridPosition position, WeatherType weather)
    {
        int maxScore = 0;

        if (weather == WeatherType.EnchantedWind)
        {
            // Enchanted Wind: look within 2-tile radius
            var seen = new HashSet<GridPosition> { position };
            foreach (var neighbor in position.Neighbors())
            {
                if (seen.Add(neighbor))
                {
                    var tile = board.GetTile(neighbor);
                    if (tile != null && tile.Type != TileType.CrystalCave)
                    {
                        int score = ScoreTile(board, neighbor, weather);
                        maxScore = Math.Max(maxScore, score);
                    }
                }
                foreach (var n2 in neighbor.Neighbors())
                {
                    if (seen.Add(n2))
                    {
                        var tile2 = board.GetTile(n2);
                        if (tile2 != null && tile2.Type != TileType.CrystalCave)
                        {
                            int score = ScoreTile(board, n2, weather);
                            maxScore = Math.Max(maxScore, score);
                        }
                    }
                }
            }
        }
        else
        {
            foreach (var neighbor in board.GetNeighbors(position))
            {
                int score = ScoreTile(board, neighbor.Position, weather);
                maxScore = Math.Max(maxScore, score);
            }
        }

        return maxScore;
    }

    private static int ScoreEnchantedGrove(Board board, GridPosition position)
    {
        return 2 * board.GetNeighbors(position).Count();
    }

    private static int ScorePortal(Board board, GridPosition position, WeatherType weather)
    {
        var otherPortals = board.Tiles
            .Where(kvp => kvp.Value.Type == TileType.Portal && !kvp.Key.Equals(position))
            .Select(kvp => kvp.Key)
            .ToList();

        var allNeighborTypes = new HashSet<TileType>();
        foreach (var neighbor in board.GetNeighbors(position))
            if (neighbor.Type != TileType.Ruins)
                allNeighborTypes.Add(neighbor.Type);

        // Fog: only see adjacent portals (skip remote ones)
        if (weather != WeatherType.Fog)
        {
            foreach (var portalPos in otherPortals)
            {
                foreach (var neighbor in board.GetNeighbors(portalPos))
                    if (neighbor.Type != TileType.Portal && neighbor.Type != TileType.Ruins)
                        allNeighborTypes.Add(neighbor.Type);
            }
        }

        return 2 * allNeighborTypes.Count;
    }
}

/// <summary>A single line in a score breakdown.</summary>
public record ScoreLineItem(string Description, int Points, bool IsWeatherEffect = false);
