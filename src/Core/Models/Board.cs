namespace RealmBuilders.Core.Models;

public class Board
{
    private readonly Dictionary<GridPosition, Tile> _tiles = new();

    public IReadOnlyDictionary<GridPosition, Tile> Tiles => _tiles;
    public int TileCount => _tiles.Count;

    public bool CanPlace(GridPosition position)
    {
        if (_tiles.ContainsKey(position))
            return false;

        // First tile can go anywhere
        if (_tiles.Count == 0)
            return true;

        // Must be adjacent to at least one existing tile
        return position.Neighbors().Any(_tiles.ContainsKey);
    }

    public void PlaceTile(Tile tile, GridPosition position)
    {
        if (!CanPlace(position))
            throw new InvalidOperationException($"Cannot place tile at ({position.X}, {position.Y})");

        tile.Position = position;
        _tiles[position] = tile;
    }

    /// <summary>Removes a tile. Used to undo temporary placements when previewing a move.</summary>
    public bool RemoveTile(GridPosition position) => _tiles.Remove(position);

    public Tile? GetTile(GridPosition position)
    {
        return _tiles.TryGetValue(position, out var tile) ? tile : null;
    }

    public IEnumerable<Tile> GetNeighbors(GridPosition position)
    {
        foreach (var neighbor in position.Neighbors())
        {
            if (_tiles.TryGetValue(neighbor, out var tile))
                yield return tile;
        }
    }

    public IEnumerable<GridPosition> GetValidPlacements()
    {
        if (_tiles.Count == 0)
        {
            yield return new GridPosition(0, 0);
            yield break;
        }

        var candidates = new HashSet<GridPosition>();
        foreach (var pos in _tiles.Keys)
        {
            foreach (var neighbor in pos.Neighbors())
            {
                if (!_tiles.ContainsKey(neighbor))
                    candidates.Add(neighbor);
            }
        }

        foreach (var pos in candidates)
            yield return pos;
    }

    /// <summary>
    /// Finds all tiles of a given type connected to the starting position via tiles of the same type.
    /// </summary>
    public List<GridPosition> GetConnectedGroup(GridPosition start, TileType type)
    {
        var visited = new HashSet<GridPosition>();
        var queue = new Queue<GridPosition>();

        if (_tiles.TryGetValue(start, out var startTile) && startTile.Type == type)
        {
            queue.Enqueue(start);
            visited.Add(start);
        }

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var neighbor in current.Neighbors())
            {
                if (visited.Contains(neighbor)) continue;
                if (_tiles.TryGetValue(neighbor, out var tile) && tile.Type == type)
                {
                    visited.Add(neighbor);
                    queue.Enqueue(neighbor);
                }
            }
        }

        return visited.ToList();
    }
}
