using RealmBuilders.Core.Models;

namespace RealmBuilders.Core.Rules;

public static class CollaborationBonus
{
    /// <summary>
    /// When a tile scores, find other players' tiles that contributed to the pattern.
    /// Award them ceil(points / 2).
    /// Returns a dictionary of playerIndex -> bonus points.
    /// </summary>
    public static Dictionary<int, int> Calculate(Board board, GridPosition position, int placingPlayerIndex,
        WeatherType weather = WeatherType.ClearSkies, EventState? eventState = null)
    {
        var tile = board.GetTile(position);
        if (tile == null) return new();

        // Use the same weather as the placement so the bonus is half of what the placer actually scored
        int points = ScoringEngine.ScoreTile(board, position, weather, eventState);
        if (points == 0) return new();

        // Find other players' tiles that contributed to the score
        var contributingPlayers = GetContributingPlayers(board, position, placingPlayerIndex, weather);

        int bonus = (int)Math.Ceiling(points / 2.0);
        var bonuses = new Dictionary<int, int>();
        foreach (var playerIndex in contributingPlayers)
        {
            bonuses[playerIndex] = bonus;
        }

        return bonuses;
    }

    private static HashSet<int> GetContributingPlayers(Board board, GridPosition position, int placingPlayerIndex,
        WeatherType weather)
    {
        var tile = board.GetTile(position)!;
        var contributors = new HashSet<int>();

        switch (tile.Type)
        {
            case TileType.Forest:
                // Adjacent forests contribute
                foreach (var neighbor in board.GetNeighbors(position))
                {
                    if (neighbor.Type == TileType.Forest && neighbor.OwnerIndex != placingPlayerIndex)
                        contributors.Add(neighbor.OwnerIndex);
                }
                break;

            case TileType.Village:
                // All adjacent tiles contribute (they provide terrain diversity)
                foreach (var neighbor in board.GetNeighbors(position))
                {
                    if (neighbor.OwnerIndex != placingPlayerIndex)
                        contributors.Add(neighbor.OwnerIndex);
                }
                break;

            case TileType.River:
                // Connected river tiles contribute
                var chain = board.GetConnectedGroup(position, TileType.River);
                foreach (var pos in chain)
                {
                    var riverTile = board.GetTile(pos)!;
                    if (riverTile.OwnerIndex != placingPlayerIndex)
                        contributors.Add(riverTile.OwnerIndex);
                }
                break;

            case TileType.Mountain:
                // No contributors - mountain scores by isolation
                break;

            case TileType.Meadow:
                // The highest-scoring adjacent tile's owner contributes
                int maxScore = 0;
                int? bestOwner = null;
                foreach (var neighbor in board.GetNeighbors(position))
                {
                    if (neighbor.Type == TileType.Ruins) continue;
                    int score = ScoringEngine.ScoreTile(board, neighbor.Position, weather);
                    if (score > maxScore)
                    {
                        maxScore = score;
                        bestOwner = neighbor.OwnerIndex;
                    }
                }
                if (bestOwner.HasValue && bestOwner.Value >= 0 && bestOwner.Value != placingPlayerIndex)
                    contributors.Add(bestOwner.Value);
                break;

            case TileType.Road:
                // Connected road tiles and reachable village owners contribute
                var roads = board.GetConnectedGroup(position, TileType.Road);
                foreach (var roadPos in roads)
                {
                    var roadTile = board.GetTile(roadPos)!;
                    if (roadTile.OwnerIndex != placingPlayerIndex)
                        contributors.Add(roadTile.OwnerIndex);
                }
                foreach (var roadPos in roads)
                {
                    foreach (var neighbor in board.GetNeighbors(roadPos))
                    {
                        if (neighbor.Type == TileType.Village && neighbor.OwnerIndex != placingPlayerIndex)
                            contributors.Add(neighbor.OwnerIndex);
                    }
                }
                break;

            case TileType.FairyRing:
            case TileType.Watchtower:
            case TileType.EnchantedGrove:
            case TileType.Portal:
            case TileType.CrystalCave:
                // All adjacent tile owners contribute
                foreach (var neighbor in board.GetNeighbors(position))
                {
                    if (neighbor.OwnerIndex != placingPlayerIndex)
                        contributors.Add(neighbor.OwnerIndex);
                }
                break;

            case TileType.DragonsLair:
                // No contributors - dragon scores solo
                break;

            case TileType.Ruins:
                // No contributors - ruins score nothing
                break;
        }

        // Ruins have no owner (-1) and can't receive a bonus
        contributors.Remove(-1);
        return contributors;
    }
}
