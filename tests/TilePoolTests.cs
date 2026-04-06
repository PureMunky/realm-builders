using RealmBuilders.Core.Models;
using RealmBuilders.Core.Rules;
using Xunit;

namespace RealmBuilders.Tests;

public class TilePoolTests
{
    [Fact]
    public void StandardPool_Has60Tiles()
    {
        var pool = TilePool.CreateStandard(new Random(42));
        Assert.Equal(60, pool.Remaining);
    }

    [Fact]
    public void Draw_ReducesCount()
    {
        var pool = TilePool.CreateStandard(new Random(42));
        pool.Draw(0);
        Assert.Equal(59, pool.Remaining);
    }

    [Fact]
    public void Draw_ReturnsTile_WithCorrectOwner()
    {
        var pool = TilePool.CreateStandard(new Random(42));
        var tile = pool.Draw(2);
        Assert.NotNull(tile);
        Assert.Equal(2, tile!.OwnerIndex);
    }

    [Fact]
    public void Draw_WhenEmpty_ReturnsNull()
    {
        var pool = TilePool.CreateStandard(new Random(42));
        for (int i = 0; i < 60; i++)
            pool.Draw(0);

        Assert.True(pool.IsEmpty);
        Assert.Null(pool.Draw(0));
    }

    [Fact]
    public void StandardPool_ContainsAllTypes()
    {
        var pool = TilePool.CreateStandard(new Random(42));
        var types = new HashSet<TileType>();
        while (!pool.IsEmpty)
        {
            var tile = pool.Draw(0);
            if (tile != null) types.Add(tile.Type);
        }

        Assert.Contains(TileType.Forest, types);
        Assert.Contains(TileType.Village, types);
        Assert.Contains(TileType.River, types);
        Assert.Contains(TileType.Mountain, types);
        Assert.Contains(TileType.Meadow, types);
        Assert.Contains(TileType.Road, types);
    }

    [Fact]
    public void StandardPool_HasCorrectDistribution()
    {
        var pool = TilePool.CreateStandard(new Random(42));
        var counts = new Dictionary<TileType, int>();
        while (!pool.IsEmpty)
        {
            var tile = pool.Draw(0)!;
            counts.TryGetValue(tile.Type, out int count);
            counts[tile.Type] = count + 1;
        }

        Assert.Equal(12, counts[TileType.Forest]);
        Assert.Equal(10, counts[TileType.Village]);
        Assert.Equal(10, counts[TileType.River]);
        Assert.Equal(8, counts[TileType.Mountain]);
        Assert.Equal(10, counts[TileType.Meadow]);
        Assert.Equal(10, counts[TileType.Road]);
    }

    [Fact]
    public void FromSaved_RestoresPool()
    {
        var pool = TilePool.CreateStandard(new Random(42));
        pool.Draw(0); // remove one
        var remaining = pool.GetRemainingTypes();

        var restored = TilePool.FromSaved(remaining);
        Assert.Equal(59, restored.Remaining);
    }

    [Fact]
    public void DifferentSeeds_ProduceDifferentOrder()
    {
        var pool1 = TilePool.CreateStandard(new Random(1));
        var pool2 = TilePool.CreateStandard(new Random(2));

        var tiles1 = new List<TileType>();
        var tiles2 = new List<TileType>();
        for (int i = 0; i < 10; i++)
        {
            tiles1.Add(pool1.Draw(0)!.Type);
            tiles2.Add(pool2.Draw(0)!.Type);
        }

        // Very unlikely to be identical with different seeds
        Assert.False(tiles1.SequenceEqual(tiles2));
    }
}
