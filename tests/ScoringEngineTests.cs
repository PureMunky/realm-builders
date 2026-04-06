using RealmBuilders.Core.Models;
using RealmBuilders.Core.Rules;
using Xunit;

namespace RealmBuilders.Tests;

public class ScoringEngineTests
{
    [Fact]
    public void Forest_ScoresAdjacentForests()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(1, 0));
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(0, 1));

        // Forest at (0,0) has 2 adjacent forests
        Assert.Equal(2, ScoringEngine.ScoreTile(board, new GridPosition(0, 0)));
    }

    [Fact]
    public void Forest_NoAdjacentForests_ScoresZero()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Village, 0), new GridPosition(1, 0));

        Assert.Equal(0, ScoringEngine.ScoreTile(board, new GridPosition(0, 0)));
    }

    [Fact]
    public void Village_ScoresUniqueAdjacentTypes()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Village, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(1, 0));
        board.PlaceTile(new Tile(TileType.River, 0), new GridPosition(0, 1));
        board.PlaceTile(new Tile(TileType.Mountain, 0), new GridPosition(-1, 0));

        // 3 unique types x 2 = 6
        Assert.Equal(6, ScoringEngine.ScoreTile(board, new GridPosition(0, 0)));
    }

    [Fact]
    public void Village_DuplicateTypes_CountOnce()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Village, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(1, 0));
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(-1, 0));

        // 1 unique type x 2 = 2
        Assert.Equal(2, ScoringEngine.ScoreTile(board, new GridPosition(0, 0)));
    }

    [Fact]
    public void River_ScoresChainLength()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.River, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.River, 0), new GridPosition(1, 0));
        board.PlaceTile(new Tile(TileType.River, 0), new GridPosition(2, 0));

        // Chain of 3
        Assert.Equal(3, ScoringEngine.ScoreTile(board, new GridPosition(0, 0)));
        Assert.Equal(3, ScoringEngine.ScoreTile(board, new GridPosition(1, 0)));
    }

    [Fact]
    public void River_SingleTile_ScoresOne()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.River, 0), new GridPosition(0, 0));
        Assert.Equal(1, ScoringEngine.ScoreTile(board, new GridPosition(0, 0)));
    }

    [Fact]
    public void Mountain_Isolated_ScoresThree()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Mountain, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(1, 0));

        Assert.Equal(3, ScoringEngine.ScoreTile(board, new GridPosition(0, 0)));
    }

    [Fact]
    public void Mountain_AdjacentMountain_ScoresZero()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Mountain, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Mountain, 0), new GridPosition(1, 0));

        Assert.Equal(0, ScoringEngine.ScoreTile(board, new GridPosition(0, 0)));
    }

    [Fact]
    public void Meadow_ScoresOnePlusHighestAdjacentScore()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Meadow, 0), new GridPosition(0, 0));
        // Mountain at (1,0) scores 3 (isolated)
        board.PlaceTile(new Tile(TileType.Mountain, 0), new GridPosition(1, 0));

        // Meadow = 1 + 3 (mountain's score) = 4
        Assert.Equal(4, ScoringEngine.ScoreTile(board, new GridPosition(0, 0)));
    }

    [Fact]
    public void Meadow_NoNeighbors_ScoresOne()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Meadow, 0), new GridPosition(0, 0));
        Assert.Equal(1, ScoringEngine.ScoreTile(board, new GridPosition(0, 0)));
    }

    [Fact]
    public void Road_ScoresTwoPerReachableVillage()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Road, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Road, 0), new GridPosition(1, 0));
        board.PlaceTile(new Tile(TileType.Village, 0), new GridPosition(2, 0));
        board.PlaceTile(new Tile(TileType.Village, 0), new GridPosition(0, 1));

        // 2 villages reachable via road network, score = 2 * 2 = 4
        Assert.Equal(4, ScoringEngine.ScoreTile(board, new GridPosition(0, 0)));
    }

    [Fact]
    public void Road_NoVillages_ScoresZero()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Road, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(1, 0));

        Assert.Equal(0, ScoringEngine.ScoreTile(board, new GridPosition(0, 0)));
    }

    [Fact]
    public void EmptyPosition_ScoresZero()
    {
        var board = new Board();
        Assert.Equal(0, ScoringEngine.ScoreTile(board, new GridPosition(0, 0)));
    }
}
