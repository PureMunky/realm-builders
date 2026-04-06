using RealmBuilders.Core.Models;
using RealmBuilders.Core.Rules;
using Xunit;

namespace RealmBuilders.Tests;

public class CollaborationBonusTests
{
    [Fact]
    public void Forest_OtherPlayersAdjacentForests_GetBonus()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Forest, 1), new GridPosition(0, 0)); // player 1's forest
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(1, 0)); // player 0 places

        // Player 0's forest scores 1 (1 adjacent forest)
        // Player 1 contributed → gets ceil(1/2) = 1
        var bonuses = CollaborationBonus.Calculate(board, new GridPosition(1, 0), 0);
        Assert.Single(bonuses);
        Assert.Equal(1, bonuses[1]);
    }

    [Fact]
    public void Village_OtherPlayersAdjacentTiles_GetBonus()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Village, 0), new GridPosition(0, 0));   // player 0 places village
        board.PlaceTile(new Tile(TileType.Forest, 1), new GridPosition(0, 1));    // player 1 adjacent
        board.PlaceTile(new Tile(TileType.River, 2), new GridPosition(-1, 0));    // player 2 adjacent

        // Village scores 2 unique types x 2 = 4
        // Both players 1 and 2 contributed → each gets ceil(4/2) = 2
        var bonuses = CollaborationBonus.Calculate(board, new GridPosition(0, 0), 0);
        Assert.Equal(2, bonuses.Count);
        Assert.Equal(2, bonuses[1]);
        Assert.Equal(2, bonuses[2]);
    }

    [Fact]
    public void Mountain_NeverGivesBonus()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Forest, 1), new GridPosition(0, 1));
        board.PlaceTile(new Tile(TileType.Mountain, 0), new GridPosition(0, 0));

        // Mountain scores 3 (isolated from other mountains)
        // But mountain scoring is about isolation, no one "contributes"
        var bonuses = CollaborationBonus.Calculate(board, new GridPosition(0, 0), 0);
        Assert.Empty(bonuses);
    }

    [Fact]
    public void River_ChainWithOtherPlayers_GivesBonus()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.River, 1), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.River, 0), new GridPosition(1, 0));

        // River chain of 2, player 1 contributed
        var bonuses = CollaborationBonus.Calculate(board, new GridPosition(1, 0), 0);
        Assert.Single(bonuses);
        Assert.Equal(1, bonuses[1]); // ceil(2/2) = 1
    }

    [Fact]
    public void OwnTiles_DoNotGiveBonus()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(1, 0));

        // Both forests belong to player 0, no collaboration bonus
        var bonuses = CollaborationBonus.Calculate(board, new GridPosition(1, 0), 0);
        Assert.Empty(bonuses);
    }

    [Fact]
    public void ZeroScore_NoBonuses()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Mountain, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Mountain, 1), new GridPosition(1, 0));

        // Mountain adjacent to mountain scores 0
        var bonuses = CollaborationBonus.Calculate(board, new GridPosition(0, 0), 0);
        Assert.Empty(bonuses);
    }

    [Fact]
    public void Road_VillageOwnersAndRoadOwners_GetBonus()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Road, 1), new GridPosition(0, 0));    // player 1's road
        board.PlaceTile(new Tile(TileType.Road, 0), new GridPosition(1, 0));    // player 0 places road
        board.PlaceTile(new Tile(TileType.Village, 2), new GridPosition(2, 0)); // player 2's village

        // Road scores 2 (1 village reachable)
        // Player 1 (road contributor) and player 2 (village) contribute
        var bonuses = CollaborationBonus.Calculate(board, new GridPosition(1, 0), 0);
        Assert.Equal(2, bonuses.Count);
        Assert.Equal(1, bonuses[1]); // ceil(2/2) = 1
        Assert.Equal(1, bonuses[2]);
    }
}
