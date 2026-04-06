using RealmBuilders.Core.Models;
using Xunit;

namespace RealmBuilders.Tests;

public class BoardTests
{
    [Fact]
    public void FirstTile_CanBePlacedAnywhere()
    {
        var board = new Board();
        Assert.True(board.CanPlace(new GridPosition(0, 0)));
        Assert.True(board.CanPlace(new GridPosition(5, 5)));
    }

    [Fact]
    public void SecondTile_MustBeAdjacentToExisting()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(0, 0));

        // All 6 hex neighbors of (0,0) in axial coords
        Assert.True(board.CanPlace(new GridPosition(1, 0)));   // East
        Assert.True(board.CanPlace(new GridPosition(-1, 0)));  // West
        Assert.True(board.CanPlace(new GridPosition(0, 1)));   // Southeast
        Assert.True(board.CanPlace(new GridPosition(0, -1)));  // Northwest
        Assert.True(board.CanPlace(new GridPosition(1, -1)));  // Northeast
        Assert.True(board.CanPlace(new GridPosition(-1, 1)));  // Southwest

        Assert.False(board.CanPlace(new GridPosition(2, 0)));  // too far
        Assert.False(board.CanPlace(new GridPosition(1, 1)));  // not a hex neighbor
    }

    [Fact]
    public void CannotPlaceOnOccupiedCell()
    {
        var board = new Board();
        var pos = new GridPosition(0, 0);
        board.PlaceTile(new Tile(TileType.Forest, 0), pos);
        Assert.False(board.CanPlace(pos));
    }

    [Fact]
    public void PlaceTile_ThrowsOnInvalidPosition()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(0, 0));
        Assert.Throws<InvalidOperationException>(() =>
            board.PlaceTile(new Tile(TileType.Village, 0), new GridPosition(5, 5)));
    }

    [Fact]
    public void GetNeighbors_ReturnsCorrectTiles()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Village, 1), new GridPosition(1, 0));
        board.PlaceTile(new Tile(TileType.River, 0), new GridPosition(0, 1));

        var neighbors = board.GetNeighbors(new GridPosition(0, 0)).ToList();
        Assert.Equal(2, neighbors.Count);
        Assert.Contains(neighbors, n => n.Type == TileType.Village);
        Assert.Contains(neighbors, n => n.Type == TileType.River);
    }

    [Fact]
    public void GetConnectedGroup_FindsChain()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.River, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.River, 0), new GridPosition(1, 0));
        board.PlaceTile(new Tile(TileType.River, 0), new GridPosition(2, 0));
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(3, 0)); // breaks chain

        var group = board.GetConnectedGroup(new GridPosition(0, 0), TileType.River);
        Assert.Equal(3, group.Count);
    }

    [Fact]
    public void GetValidPlacements_EmptyBoard_ReturnsOrigin()
    {
        var board = new Board();
        var placements = board.GetValidPlacements().ToList();
        Assert.Single(placements);
        Assert.Equal(new GridPosition(0, 0), placements[0]);
    }

    [Fact]
    public void GetValidPlacements_ReturnsAllAdjacentEmpty()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(0, 0));
        var placements = board.GetValidPlacements().ToList();
        Assert.Equal(6, placements.Count); // 6 hex neighbors
    }

    [Fact]
    public void HexNeighbors_AreCorrect()
    {
        var pos = new GridPosition(3, 2);
        var neighbors = pos.Neighbors().ToList();
        Assert.Equal(6, neighbors.Count);
        Assert.Contains(new GridPosition(4, 2), neighbors);   // East
        Assert.Contains(new GridPosition(2, 2), neighbors);   // West
        Assert.Contains(new GridPosition(3, 3), neighbors);   // Southeast
        Assert.Contains(new GridPosition(3, 1), neighbors);   // Northwest
        Assert.Contains(new GridPosition(4, 1), neighbors);   // Northeast
        Assert.Contains(new GridPosition(2, 3), neighbors);   // Southwest
    }
}
