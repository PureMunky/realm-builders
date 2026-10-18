using RealmBuilders.Core.Models;
using RealmBuilders.Core.Persistence;
using RealmBuilders.Core.Progression;
using RealmBuilders.Core.Rules;
using Xunit;

namespace RealmBuilders.Tests;

/// <summary>
/// Tests for the features that explain what's happening to players:
/// placement previews, per-player stats, and end-of-game awards.
/// </summary>
public class EngagementTests
{
    private static readonly List<string> AllUnlocks =
        DiscoveryTree.Tiers.SelectMany(t => t.Tiles).Select(t => t.Id).ToList();

    // --- Placement preview ---

    [Theory]
    [InlineData(1, 2)]
    [InlineData(7, 3)]
    [InlineData(42, 4)]
    public void Preview_MatchesActualPlacement_ForWholeGame(int seed, int playerCount)
    {
        var names = Enumerable.Range(1, playerCount).Select(i => $"P{i}").ToList();
        var state = GameState.NewGame(names, seed: seed, unlockedTileIds: AllUnlocks);
        var rng = new Random(seed);

        while (!state.IsGameOver)
        {
            var hand = state.CurrentPlayer.Hand;
            var tile = hand[rng.Next(hand.Count)];
            var placements = state.Board.GetValidPlacements().ToList();
            var pos = placements[rng.Next(placements.Count)];
            int placer = state.CurrentPlayerIndex;

            var preview = state.PreviewPlacement(tile.Type, pos);
            var result = state.PlaceTile(tile, pos);

            Assert.Equal(result.Points, preview.Points);
            Assert.Equal(result.CollaborationBonuses, preview.CollaborationBonuses);
            Assert.Equal(
                result.TriggeredEvents.Where(e => e.Type != GameEventType.HermitsPeak).Select(e => e.Type),
                preview.TriggeredEvents.Select(e => e.Type));
            Assert.Equal(placer, result.PlacerIndex);
            Assert.Equal(pos, result.Position);
            Assert.Equal(tile.Type, result.PlacedType);
        }
    }

    [Fact]
    public void Preview_DoesNotChangeGameState()
    {
        var state = GameState.NewGame(new List<string> { "Alice", "Bob" }, seed: 3);
        for (int i = 0; i < 10; i++)
            state.PlaceTile(state.CurrentPlayer.Hand[0], state.Board.GetValidPlacements().First());

        var before = GameSaveManager.Serialize(state);

        foreach (var pos in state.Board.GetValidPlacements().ToList())
            foreach (var tile in state.CurrentPlayer.Hand)
                state.PreviewPlacement(tile.Type, pos);

        Assert.Equal(before, GameSaveManager.Serialize(state));
    }

    [Fact]
    public void Preview_InvalidPosition_Throws()
    {
        var state = GameState.NewGame(new List<string> { "Alice" }, seed: 1);
        state.PlaceTile(state.CurrentPlayer.Hand[0], new GridPosition(0, 0));

        Assert.Throws<InvalidOperationException>(() =>
            state.PreviewPlacement(TileType.Forest, new GridPosition(0, 0)));
        Assert.Throws<InvalidOperationException>(() =>
            state.PreviewPlacement(TileType.Forest, new GridPosition(5, 5)));
    }

    [Fact]
    public void Preview_ReportsEventItWouldTrigger()
    {
        // Village surrounded by 5 different types — the 6th neighbor triggers a Festival
        var state = GameState.NewGame(new List<string> { "Alice", "Bob" }, seed: 1);
        var center = new GridPosition(0, 0);
        state.Board.PlaceTile(new Tile(TileType.Village, 0), center);
        var types = new[] { TileType.Forest, TileType.River, TileType.Mountain, TileType.Meadow };
        var neighbors = center.Neighbors().ToList();
        for (int i = 0; i < types.Length; i++)
            state.Board.PlaceTile(new Tile(types[i], 1), neighbors[i]);

        var preview = state.PreviewPlacement(TileType.Road, neighbors[4]);

        Assert.Contains(preview.TriggeredEvents, e => e.Type == GameEventType.Festival);
        Assert.False(state.EventState.HasFired(GameEventType.Festival, center));
    }

    // --- Collaboration bonus fixes ---

    [Fact]
    public void Collaboration_IgnoresOwnerlessRuins()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Forest, 1), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Village, 0), new GridPosition(1, 0));
        board.PlaceTile(new Tile(TileType.River, 1), new GridPosition(2, 0));
        board.GetTile(new GridPosition(0, 0))!.ConvertToRuins();

        var bonuses = CollaborationBonus.Calculate(board, new GridPosition(1, 0), 0);

        Assert.DoesNotContain(-1, bonuses.Keys);
        Assert.Contains(1, bonuses.Keys);
    }

    [Fact]
    public void Collaboration_UsesPlacementWeather()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Forest, 1), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(1, 0));

        // Clear: forest scores 1 → partner gets 1. Rain: forest scores 0 → no bonus.
        Assert.Equal(1, CollaborationBonus.Calculate(board, new GridPosition(1, 0), 0)[1]);
        Assert.Empty(CollaborationBonus.Calculate(board, new GridPosition(1, 0), 0, WeatherType.Rain));
    }

    // --- Stats ---

    [Fact]
    public void Stats_TrackGivingReceivingAndBestTurn()
    {
        var state = GameState.NewGame(new List<string> { "Alice", "Bob", "Cara" }, seed: 11, unlockedTileIds: AllUnlocks);
        var rng = new Random(11);
        int maxTurnFor0 = 0;

        while (!state.IsGameOver)
        {
            var hand = state.CurrentPlayer.Hand;
            var placements = state.Board.GetValidPlacements().ToList();
            int placer = state.CurrentPlayerIndex;
            var result = state.PlaceTile(hand[rng.Next(hand.Count)], placements[rng.Next(placements.Count)]);

            Assert.Empty(state.Players[placer].GainsSinceLastTurn
                .Where(g => g.FromPlayerIndex == placer));
            if (placer == 0)
            {
                int own = result.Points + result.TriggeredEvents
                    .Sum(e => e.ScoreChanges.TryGetValue(0, out var p) ? p : 0);
                maxTurnFor0 = Math.Max(maxTurnFor0, own);
            }
        }

        Assert.Equal(state.Players.Sum(p => p.PointsGiven), state.Players.Sum(p => p.PointsReceived));
        Assert.Equal(state.TotalTeamworkPoints, state.Players.Sum(p => p.PointsGiven));
        Assert.Equal(maxTurnFor0, state.Players[0].BestTurnPoints);
        Assert.Equal(60 + AllUnlocks.Count * 3, state.Players.Sum(p => p.TilesPlaced));
    }

    [Fact]
    public void GainsSinceLastTurn_CollectsFromOthersAndClearsOnOwnTurn()
    {
        var state = GameState.NewGame(new List<string> { "Alice", "Bob" }, seed: 1);
        var alice = state.Players[0];
        var bob = state.Players[1];

        alice.Hand[0] = new Tile(TileType.Forest, 0);
        state.PlaceTile(alice.Hand[0], new GridPosition(0, 0));

        bob.Hand[0] = new Tile(TileType.Forest, 1);
        state.PlaceTile(bob.Hand[0], new GridPosition(1, 0));

        var gain = Assert.Single(alice.GainsSinceLastTurn);
        Assert.Equal(1, gain.FromPlayerIndex);
        Assert.True(gain.Points > 0);

        state.PlaceTile(alice.Hand[0], state.Board.GetValidPlacements().First());
        Assert.Empty(alice.GainsSinceLastTurn);
    }

    [Fact]
    public void TilesRemaining_CountsDownOnePerTurn_AndFinalRoundFlagged()
    {
        var state = GameState.NewGame(new List<string> { "Alice", "Bob" }, seed: 5);
        int expected = state.TilesRemaining;
        Assert.Equal(60, expected);

        bool sawFinalRound = false;
        while (!state.IsGameOver)
        {
            Assert.Equal(state.TilePool.IsEmpty, state.IsFinalRound);
            sawFinalRound |= state.IsFinalRound;
            state.PlaceTile(state.CurrentPlayer.Hand[0], state.Board.GetValidPlacements().First());
            Assert.Equal(--expected, state.TilesRemaining);
        }

        Assert.True(sawFinalRound);
        Assert.False(state.IsFinalRound);
    }

    [Fact]
    public void TurnsUntilWeatherChange_CountsDownToChange()
    {
        var state = GameState.NewGame(new List<string> { "Alice" }, seed: 2);
        Assert.Equal(4, state.Weather.TurnsUntilChange(state.TurnNumber));

        for (int i = 0; i < 3; i++)
        {
            var result = state.PlaceTile(state.CurrentPlayer.Hand[0], state.Board.GetValidPlacements().First());
            Assert.False(result.WeatherChanged);
        }

        Assert.Equal(1, state.Weather.TurnsUntilChange(state.TurnNumber));
        var changing = state.PlaceTile(state.CurrentPlayer.Hand[0], state.Board.GetValidPlacements().First());
        Assert.True(changing.WeatherChanged);
        Assert.Equal(4, state.Weather.TurnsUntilChange(state.TurnNumber));
    }

    [Fact]
    public void StatsAndLastPlacement_RoundTripThroughSave()
    {
        var state = GameState.NewGame(new List<string> { "Alice", "Bob" }, seed: 9);
        for (int i = 0; i < 12; i++)
            state.PlaceTile(state.CurrentPlayer.Hand[0], state.Board.GetValidPlacements().First());

        var restored = GameSaveManager.Deserialize(GameSaveManager.Serialize(state));

        Assert.Equal(state.LastPlacedPosition, restored.LastPlacedPosition);
        Assert.Equal(state.LastPlacerIndex, restored.LastPlacerIndex);
        for (int i = 0; i < state.Players.Count; i++)
        {
            Assert.Equal(state.Players[i].PointsGiven, restored.Players[i].PointsGiven);
            Assert.Equal(state.Players[i].PointsReceived, restored.Players[i].PointsReceived);
            Assert.Equal(state.Players[i].EventPoints, restored.Players[i].EventPoints);
            Assert.Equal(state.Players[i].BestTurnPoints, restored.Players[i].BestTurnPoints);
            Assert.Equal(state.Players[i].BestTurnTile, restored.Players[i].BestTurnTile);
            Assert.Equal(state.Players[i].TilesPlaced, restored.Players[i].TilesPlaced);
        }
    }

    [Fact]
    public void OldSaveWithoutStats_LoadsWithDefaults()
    {
        var state = GameState.NewGame(new List<string> { "Alice", "Bob" }, seed: 9);
        var json = GameSaveManager.Serialize(state)
            .Replace("\"version\": 4", "\"version\": 3")
            .Replace("\"lastPlacerIndex\": -1,", "");

        var restored = GameSaveManager.Deserialize(json);

        Assert.Null(restored.LastPlacedPosition);
        Assert.Equal(-1, restored.LastPlacerIndex);
        Assert.All(restored.Players, p => Assert.Equal(0, p.PointsGiven));
    }

    // --- Awards ---

    [Fact]
    public void Awards_RecognizeEachCategoryAndShareTies()
    {
        var players = new List<Player>
        {
            new("Alice", 0) { BestTurnPoints = 9, PointsGiven = 4, PointsReceived = 1 },
            new("Bob", 1) { BestTurnPoints = 9, PointsGiven = 1, PointsReceived = 6, EventPoints = 8 },
        };

        var awards = GameAwards.Calculate(players);

        Assert.Equal(new[] { 0, 1 }, awards.Single(a => a.Title == "Big Moment").PlayerIndices);
        Assert.Equal(new[] { 0 }, awards.Single(a => a.Title == "Most Generous").PlayerIndices);
        Assert.Equal(new[] { 1 }, awards.Single(a => a.Title == "Best Neighbor").PlayerIndices);
        Assert.Equal(new[] { 1 }, awards.Single(a => a.Title == "Event Master").PlayerIndices);
    }

    [Fact]
    public void Awards_SkipEmptyCategoriesAndTeamworkInSolo()
    {
        var solo = new List<Player> { new("Alice", 0) { BestTurnPoints = 5, PointsGiven = 3 } };

        var awards = GameAwards.Calculate(solo);

        Assert.Equal(new[] { "Big Moment" }, awards.Select(a => a.Title));
        Assert.Empty(GameAwards.Calculate(new List<Player> { new("A", 0), new("B", 1) }));
    }
}
