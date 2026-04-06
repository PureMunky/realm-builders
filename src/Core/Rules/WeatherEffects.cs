using RealmBuilders.Core.Models;

namespace RealmBuilders.Core.Rules;

public static class WeatherEffects
{
    /// <summary>
    /// When rain has been consecutive for 2+ cycles, Rivers of length >= 5
    /// flood one adjacent tile into Ruins.
    /// </summary>
    public static List<GridPosition> CheckRainFlooding(Board board)
    {
        var flooded = new List<GridPosition>();
        var processedGroups = new HashSet<GridPosition>();

        foreach (var (pos, tile) in board.Tiles)
        {
            if (tile.Type != TileType.River) continue;
            if (processedGroups.Contains(pos)) continue;

            var group = board.GetConnectedGroup(pos, TileType.River);
            foreach (var gp in group) processedGroups.Add(gp);

            if (group.Count < 5) continue;

            // Find one adjacent non-river tile to flood
            GridPosition? target = null;
            foreach (var riverPos in group)
            {
                foreach (var neighbor in board.GetNeighbors(riverPos))
                {
                    if (neighbor.Type != TileType.River && neighbor.Type != TileType.Ruins)
                    {
                        target = neighbor.Position;
                        break;
                    }
                }
                if (target.HasValue) break;
            }

            if (target.HasValue)
            {
                var targetTile = board.GetTile(target.Value);
                targetTile?.ConvertToRuins();
                flooded.Add(target.Value);
            }
        }

        return flooded;
    }
}
