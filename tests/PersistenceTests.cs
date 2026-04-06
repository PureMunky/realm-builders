using RealmBuilders.Core.Models;
using RealmBuilders.Core.Persistence;
using RealmBuilders.Core.Progression;
using Xunit;

namespace RealmBuilders.Tests;

public class PersistenceTests
{
    [Fact]
    public void GameState_RoundTrips()
    {
        var state = GameState.NewGame(new List<string> { "Alice", "Bob" }, seed: 42);

        // Play a few turns
        for (int i = 0; i < 5; i++)
        {
            var player = state.CurrentPlayer;
            var tile = player.Hand[0];
            var pos = state.Board.GetValidPlacements().First();
            state.PlaceTile(tile, pos);
        }

        var json = GameSaveManager.Serialize(state);
        var restored = GameSaveManager.Deserialize(json);

        Assert.Equal(state.Players.Count, restored.Players.Count);
        Assert.Equal(state.CurrentPlayerIndex, restored.CurrentPlayerIndex);
        Assert.Equal(state.TurnNumber, restored.TurnNumber);
        Assert.Equal(state.TilePool.Remaining, restored.TilePool.Remaining);
        Assert.Equal(state.Board.TileCount, restored.Board.TileCount);

        for (int i = 0; i < state.Players.Count; i++)
        {
            Assert.Equal(state.Players[i].Name, restored.Players[i].Name);
            Assert.Equal(state.Players[i].Score, restored.Players[i].Score);
            Assert.Equal(state.Players[i].Hand.Count, restored.Players[i].Hand.Count);
        }
    }

    [Fact]
    public void PlayerProfile_RoundTrips()
    {
        var profile = new PlayerProfile("Alice")
        {
            TotalStars = 10,
            GamesPlayed = 5,
            GamesWon = 3,
            UnlockedTileIds = new List<string> { "fairy_ring", "watchtower" }
        };

        var json = ProfileManager.SerializeProfile(profile);
        var restored = ProfileManager.DeserializeProfile(json);

        Assert.NotNull(restored);
        Assert.Equal("Alice", restored!.Name);
        Assert.Equal(10, restored.TotalStars);
        Assert.Equal(5, restored.GamesPlayed);
        Assert.Equal(3, restored.GamesWon);
        Assert.Equal(2, restored.UnlockedTileIds.Count);
    }

    [Fact]
    public void ProfileList_RoundTrips()
    {
        var profiles = new List<PlayerProfile>
        {
            new("Alice") { TotalStars = 5 },
            new("Bob") { TotalStars = 12 }
        };

        var json = ProfileManager.SerializeProfiles(profiles);
        var restored = ProfileManager.DeserializeProfiles(json);

        Assert.Equal(2, restored.Count);
        Assert.Equal("Alice", restored[0].Name);
        Assert.Equal("Bob", restored[1].Name);
    }
}
