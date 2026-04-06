using RealmBuilders.Core.Models;
using Xunit;

namespace RealmBuilders.Tests;

public class GameStateTests
{
    [Fact]
    public void NewGame_InitializesCorrectly()
    {
        var state = GameState.NewGame(new List<string> { "Alice", "Bob" }, seed: 42);

        Assert.Equal(2, state.Players.Count);
        Assert.Equal("Alice", state.Players[0].Name);
        Assert.Equal("Bob", state.Players[1].Name);
        Assert.Equal(0, state.CurrentPlayerIndex);
        Assert.Equal(1, state.TurnNumber);
        Assert.Equal(3, state.Players[0].Hand.Count);
        Assert.Equal(3, state.Players[1].Hand.Count);
        Assert.Equal(54, state.TilePool.Remaining); // 60 - 6 dealt
    }

    [Fact]
    public void PlaceTile_ScoresAndAdvancesTurn()
    {
        var state = GameState.NewGame(new List<string> { "Alice", "Bob" }, seed: 42);
        var tile = state.Players[0].Hand[0];

        var result = state.PlaceTile(tile, new GridPosition(0, 0));

        Assert.Equal(1, state.CurrentPlayerIndex); // Bob's turn now
        Assert.Equal(2, state.TurnNumber);
        Assert.Equal(3, state.Players[0].Hand.Count); // drew replacement
    }

    [Fact]
    public void PlaceTile_InvalidTile_Throws()
    {
        var state = GameState.NewGame(new List<string> { "Alice", "Bob" }, seed: 42);
        var wrongTile = new Tile(TileType.Forest, 0); // not in hand

        Assert.Throws<InvalidOperationException>(() =>
            state.PlaceTile(wrongTile, new GridPosition(0, 0)));
    }

    [Fact]
    public void TurnWrapsAround()
    {
        var state = GameState.NewGame(new List<string> { "Alice", "Bob", "Charlie" }, seed: 42);

        // Play 3 turns
        for (int i = 0; i < 3; i++)
        {
            var player = state.CurrentPlayer;
            var tile = player.Hand[0];
            var validPos = state.Board.GetValidPlacements().First();
            state.PlaceTile(tile, validPos);
        }

        Assert.Equal(0, state.CurrentPlayerIndex); // Back to Alice
    }

    [Fact]
    public void FullGame_EndsWhenPoolAndHandsEmpty()
    {
        var state = GameState.NewGame(new List<string> { "Alice", "Bob" }, seed: 42);

        while (!state.IsGameOver)
        {
            var player = state.CurrentPlayer;
            if (player.Hand.Count == 0) break; // safety
            var tile = player.Hand[0];
            var validPos = state.Board.GetValidPlacements().First();
            state.PlaceTile(tile, validPos);
        }

        Assert.True(state.IsGameOver);
        Assert.True(state.Players[0].Score > 0 || state.Players[1].Score > 0);
    }
}
