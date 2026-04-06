using RealmBuilders.Core.Models;
using RealmBuilders.Core.Progression;

namespace RealmBuilders.Core.Rules;

public class TilePool
{
    private readonly List<TileType> _pool = new();
    private Random _random;

    public int Remaining => _pool.Count;
    public bool IsEmpty => _pool.Count == 0;

    public TilePool()
    {
        _random = new Random();
    }

    public static TilePool CreateStandard(Random? random = null, List<string>? unlockedTileIds = null)
    {
        var pool = new TilePool
        {
            _random = random ?? new Random()
        };

        // Standard distribution: balanced mix of 60 tiles
        // Forest x12, Village x10, River x10, Mountain x8, Meadow x10, Road x10
        pool.AddTiles(TileType.Forest, 12);
        pool.AddTiles(TileType.Village, 10);
        pool.AddTiles(TileType.River, 10);
        pool.AddTiles(TileType.Mountain, 8);
        pool.AddTiles(TileType.Meadow, 10);
        pool.AddTiles(TileType.Road, 10);

        // Add unlocked special tiles (3 copies each)
        if (unlockedTileIds != null)
        {
            var allUnlockable = DiscoveryTree.Tiers.SelectMany(t => t.Tiles);
            foreach (var unlockable in allUnlockable)
            {
                if (unlockedTileIds.Contains(unlockable.Id))
                    pool.AddTiles(unlockable.TileType, 3);
            }
        }

        pool.Shuffle();
        return pool;
    }

    private void AddTiles(TileType type, int count)
    {
        for (int i = 0; i < count; i++)
            _pool.Add(type);
    }

    private void Shuffle()
    {
        for (int i = _pool.Count - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (_pool[i], _pool[j]) = (_pool[j], _pool[i]);
        }
    }

    public Tile? Draw(int ownerIndex)
    {
        if (_pool.Count == 0) return null;

        var type = _pool[^1];
        _pool.RemoveAt(_pool.Count - 1);
        return new Tile(type, ownerIndex);
    }

    public TileType? Peek()
    {
        return _pool.Count > 0 ? _pool[^1] : null;
    }

    /// <summary>Used for save/load - get the remaining pool contents.</summary>
    public List<TileType> GetRemainingTypes() => new(_pool);

    /// <summary>Used for save/load - restore pool from saved state.</summary>
    public static TilePool FromSaved(List<TileType> types)
    {
        var pool = new TilePool();
        pool._pool.AddRange(types);
        return pool;
    }
}
