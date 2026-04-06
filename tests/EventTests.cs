using RealmBuilders.Core.Models;
using RealmBuilders.Core.Rules;
using Xunit;

namespace RealmBuilders.Tests;

public class EventTests
{
    [Fact]
    public void DragonAwakens_AllSixNeighborsFilled()
    {
        var board = new Board();
        var state = new EventState();

        board.PlaceTile(new Tile(TileType.DragonsLair, 0), new GridPosition(0, 0));
        // Fill all 6 neighbors
        var neighbors = new GridPosition(0, 0).Neighbors().ToList();
        for (int i = 0; i < 6; i++)
            board.PlaceTile(new Tile(TileType.Forest, 1), neighbors[i]);

        var events = EventEngine.CheckEvents(board, neighbors[5], state, 10, 1);
        var dragon = events.Find(e => e.Type == GameEventType.DragonAwakens);

        Assert.NotNull(dragon);
        Assert.Single(dragon!.RuinsCreated);
        Assert.True(dragon.ScoreChanges.ContainsKey(0)); // dragon owner gets bonus
    }

    [Fact]
    public void DragonAwakens_DoesNotFireWithFiveNeighbors()
    {
        var board = new Board();
        var state = new EventState();

        board.PlaceTile(new Tile(TileType.DragonsLair, 0), new GridPosition(0, 0));
        var neighbors = new GridPosition(0, 0).Neighbors().ToList();
        for (int i = 0; i < 5; i++)
            board.PlaceTile(new Tile(TileType.Forest, 1), neighbors[i]);

        var events = EventEngine.CheckEvents(board, neighbors[4], state, 10, 1);
        Assert.DoesNotContain(events, e => e.Type == GameEventType.DragonAwakens);
    }

    [Fact]
    public void Festival_VillageWith5UniqueTypes()
    {
        var board = new Board();
        var state = new EventState();

        board.PlaceTile(new Tile(TileType.Village, 0), new GridPosition(0, 0));
        var neighbors = new GridPosition(0, 0).Neighbors().ToList();
        board.PlaceTile(new Tile(TileType.Forest, 1), neighbors[0]);
        board.PlaceTile(new Tile(TileType.River, 1), neighbors[1]);
        board.PlaceTile(new Tile(TileType.Mountain, 1), neighbors[2]);
        board.PlaceTile(new Tile(TileType.Meadow, 1), neighbors[3]);
        board.PlaceTile(new Tile(TileType.Road, 1), neighbors[4]);

        var events = EventEngine.CheckEvents(board, neighbors[4], state, 10, 1);
        var festival = events.Find(e => e.Type == GameEventType.Festival);

        Assert.NotNull(festival);
        Assert.True(festival!.ScoreChanges[0] > 0); // village owner tripled
    }

    [Fact]
    public void Festival_DoesNotFireWithFourTypes()
    {
        var board = new Board();
        var state = new EventState();

        board.PlaceTile(new Tile(TileType.Village, 0), new GridPosition(0, 0));
        var neighbors = new GridPosition(0, 0).Neighbors().ToList();
        board.PlaceTile(new Tile(TileType.Forest, 1), neighbors[0]);
        board.PlaceTile(new Tile(TileType.River, 1), neighbors[1]);
        board.PlaceTile(new Tile(TileType.Mountain, 1), neighbors[2]);
        board.PlaceTile(new Tile(TileType.Forest, 1), neighbors[3]); // duplicate type

        var events = EventEngine.CheckEvents(board, neighbors[3], state, 10, 1);
        Assert.DoesNotContain(events, e => e.Type == GameEventType.Festival);
    }

    [Fact]
    public void RoyalProcession_5RoadsWith3Villages()
    {
        var board = new Board();
        var state = new EventState();

        // Build a road chain of 5
        for (int i = 0; i < 5; i++)
            board.PlaceTile(new Tile(TileType.Road, 0), new GridPosition(i, 0));

        // Place 3 villages adjacent to different parts of the road
        board.PlaceTile(new Tile(TileType.Village, 1), new GridPosition(0, 1));
        board.PlaceTile(new Tile(TileType.Village, 1), new GridPosition(2, -1));
        board.PlaceTile(new Tile(TileType.Village, 1), new GridPosition(4, -1));

        var events = EventEngine.CheckEvents(board, new GridPosition(4, -1), state, 10, 1);
        var procession = events.Find(e => e.Type == GameEventType.RoyalProcession);

        Assert.NotNull(procession);
        Assert.True(procession!.ScoreChanges.ContainsKey(1)); // village owners get bonus
    }

    [Fact]
    public void FairyCircle_SixDifferentTypes()
    {
        var board = new Board();
        var state = new EventState();

        board.PlaceTile(new Tile(TileType.FairyRing, 0), new GridPosition(0, 0));
        var neighbors = new GridPosition(0, 0).Neighbors().ToList();
        board.PlaceTile(new Tile(TileType.Forest, 1), neighbors[0]);
        board.PlaceTile(new Tile(TileType.Village, 1), neighbors[1]);
        board.PlaceTile(new Tile(TileType.River, 1), neighbors[2]);
        board.PlaceTile(new Tile(TileType.Mountain, 1), neighbors[3]);
        board.PlaceTile(new Tile(TileType.Meadow, 1), neighbors[4]);
        board.PlaceTile(new Tile(TileType.Road, 1), neighbors[5]);

        var events = EventEngine.CheckEvents(board, neighbors[5], state, 10, 1);
        var circle = events.Find(e => e.Type == GameEventType.FairyCircleComplete);

        Assert.NotNull(circle);
    }

    [Fact]
    public void HermitsPeak_After8Turns()
    {
        var board = new Board();
        var state = new EventState();
        var mountainPos = new GridPosition(0, 0);

        board.PlaceTile(new Tile(TileType.Mountain, 0), mountainPos);
        state.MountainPlacementTurns[mountainPos] = 1;

        // At turn 8, shouldn't trigger yet (only 7 turns passed)
        var events8 = EventEngine.CheckEvents(board, mountainPos, state, 8, 0);
        Assert.DoesNotContain(events8, e => e.Type == GameEventType.HermitsPeak);

        // At turn 9 (8 turns passed), should trigger
        var events9 = EventEngine.CheckEvents(board, mountainPos, state, 9, 0);
        var hermit = events9.Find(e => e.Type == GameEventType.HermitsPeak);

        Assert.NotNull(hermit);
        Assert.True(state.PermanentHermitPeaks.Contains(mountainPos));
        Assert.Equal(4, hermit!.ScoreChanges[0]); // 7 - 3 = 4 bonus
    }

    [Fact]
    public void HermitsPeak_DoesNotFireIfAdjacentMountain()
    {
        var board = new Board();
        var state = new EventState();

        board.PlaceTile(new Tile(TileType.Mountain, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Mountain, 0), new GridPosition(1, 0));
        state.MountainPlacementTurns[new GridPosition(0, 0)] = 1;

        var events = EventEngine.CheckEvents(board, new GridPosition(0, 0), state, 20, 0);
        Assert.DoesNotContain(events, e => e.Type == GameEventType.HermitsPeak);
    }

    [Fact]
    public void Events_DoNotReTrigger()
    {
        var board = new Board();
        var state = new EventState();

        board.PlaceTile(new Tile(TileType.DragonsLair, 0), new GridPosition(0, 0));
        var neighbors = new GridPosition(0, 0).Neighbors().ToList();
        for (int i = 0; i < 6; i++)
            board.PlaceTile(new Tile(TileType.Forest, 1), neighbors[i]);

        var events1 = EventEngine.CheckEvents(board, neighbors[5], state, 10, 1);
        Assert.Contains(events1, e => e.Type == GameEventType.DragonAwakens);

        // Check again — should not fire again
        var events2 = EventEngine.CheckEvents(board, neighbors[0], state, 11, 1);
        Assert.DoesNotContain(events2, e => e.Type == GameEventType.DragonAwakens);
    }

    [Fact]
    public void PortalConvergence_ThreePortals()
    {
        var board = new Board();
        var state = new EventState();

        board.PlaceTile(new Tile(TileType.Portal, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Forest, 1), new GridPosition(1, 0));
        board.PlaceTile(new Tile(TileType.Portal, 0), new GridPosition(2, 0));
        board.PlaceTile(new Tile(TileType.Village, 1), new GridPosition(3, 0));
        board.PlaceTile(new Tile(TileType.Portal, 0), new GridPosition(4, 0));

        var events = EventEngine.CheckEvents(board, new GridPosition(4, 0), state, 10, 0);
        var convergence = events.Find(e => e.Type == GameEventType.PortalConvergence);

        Assert.NotNull(convergence);
    }

    [Fact]
    public void WatchtowerNetwork_LineOfSightWith3Between()
    {
        var board = new Board();
        var state = new EventState();

        board.PlaceTile(new Tile(TileType.Watchtower, 0), new GridPosition(0, 0));
        // 3 tiles between
        board.PlaceTile(new Tile(TileType.Forest, 1), new GridPosition(1, 0));
        board.PlaceTile(new Tile(TileType.Forest, 1), new GridPosition(2, 0));
        board.PlaceTile(new Tile(TileType.Forest, 1), new GridPosition(3, 0));
        board.PlaceTile(new Tile(TileType.Watchtower, 0), new GridPosition(4, 0));

        var events = EventEngine.CheckEvents(board, new GridPosition(4, 0), state, 10, 0);
        var network = events.Find(e => e.Type == GameEventType.WatchtowerNetwork);

        Assert.NotNull(network);
        Assert.Contains(new GridPosition(0, 0), state.FogImmuneWatchtowers);
        Assert.Contains(new GridPosition(4, 0), state.FogImmuneWatchtowers);
    }

    [Fact]
    public void WatchtowerNetwork_DoesNotFireWithOnlyTwoBetween()
    {
        var board = new Board();
        var state = new EventState();

        // Only 2 tiles between watchtowers (need 3+)
        board.PlaceTile(new Tile(TileType.Watchtower, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Forest, 1), new GridPosition(1, 0));
        board.PlaceTile(new Tile(TileType.Forest, 1), new GridPosition(2, 0));
        board.PlaceTile(new Tile(TileType.Watchtower, 0), new GridPosition(3, 0));

        var events = EventEngine.CheckEvents(board, new GridPosition(3, 0), state, 10, 0);
        Assert.DoesNotContain(events, e => e.Type == GameEventType.WatchtowerNetwork);
    }

    [Fact]
    public void FogImmuneWatchtower_IgnoresFogCap()
    {
        var board = new Board();
        var eventState = new EventState();

        board.PlaceTile(new Tile(TileType.Watchtower, 0), new GridPosition(0, 0));
        for (int i = 1; i <= 5; i++)
            board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(i, 0));

        eventState.FogImmuneWatchtowers.Add(new GridPosition(0, 0));

        int fogScore = ScoringEngine.ScoreTile(board, new GridPosition(0, 0), WeatherType.Fog, eventState);
        Assert.Equal(5, fogScore); // not capped at 2
    }

    [Fact]
    public void HermitsPeak_PermanentlyScores7()
    {
        var board = new Board();
        var eventState = new EventState();
        eventState.PermanentHermitPeaks.Add(new GridPosition(0, 0));

        board.PlaceTile(new Tile(TileType.Mountain, 0), new GridPosition(0, 0));

        int score = ScoringEngine.ScoreTile(board, new GridPosition(0, 0), WeatherType.ClearSkies, eventState);
        Assert.Equal(7, score);
    }
}
