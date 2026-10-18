using RealmBuilders.Core.Rules;

namespace RealmBuilders.Core.Models;

public class GameState
{
    public Board Board { get; set; } = new();
    public List<Player> Players { get; set; } = new();
    public int CurrentPlayerIndex { get; set; }
    public TilePool TilePool { get; set; } = new();
    public bool IsGameOver => TilePool.IsEmpty && Players.All(p => p.Hand.Count == 0);
    public int TurnNumber { get; set; }
    public WeatherState Weather { get; set; } = new();
    public EventState EventState { get; set; } = new();

    /// <summary>Where the most recent tile was placed (null before the first placement).</summary>
    public GridPosition? LastPlacedPosition { get; set; }
    /// <summary>Index of the player who placed the most recent tile (-1 before the first placement).</summary>
    public int LastPlacerIndex { get; set; } = -1;

    /// <summary>Tiles still to be played (draw pool plus every hand) — one per remaining turn.</summary>
    public int TilesRemaining => TilePool.Remaining + Players.Sum(p => p.Hand.Count);

    /// <summary>The draw pool is empty; players are playing out the tiles left in their hands.</summary>
    public bool IsFinalRound => TilePool.IsEmpty && !IsGameOver;

    /// <summary>Total collaboration points shared between players this game.</summary>
    public int TotalTeamworkPoints => Players.Sum(p => p.PointsReceived);

    private Random _random = new();

    public Player CurrentPlayer => Players[CurrentPlayerIndex];

    public static GameState NewGame(List<string> playerNames, int? seed = null, List<string>? unlockedTileIds = null)
    {
        var state = new GameState();
        var random = seed.HasValue ? new Random(seed.Value) : new Random();
        state._random = random;

        for (int i = 0; i < playerNames.Count; i++)
            state.Players.Add(new Player(playerNames[i], i));

        state.TilePool = TilePool.CreateStandard(random, unlockedTileIds);

        // Deal 3 tiles to each player
        foreach (var player in state.Players)
        {
            for (int i = 0; i < 3; i++)
            {
                var tile = state.TilePool.Draw(player.Index);
                if (tile != null)
                    player.Hand.Add(tile);
            }
        }

        state.CurrentPlayerIndex = 0;
        state.TurnNumber = 1;
        state.Weather.Initialize(random);
        return state;
    }

    public PlacementResult PlaceTile(Tile tile, GridPosition position)
    {
        if (!CurrentPlayer.Hand.Contains(tile))
            throw new InvalidOperationException("Tile is not in current player's hand");
        if (!Board.CanPlace(position))
            throw new InvalidOperationException("Invalid placement position");

        int placingPlayerIndex = CurrentPlayerIndex;
        Board.PlaceTile(tile, position);
        CurrentPlayer.Hand.Remove(tile);
        CurrentPlayer.GainsSinceLastTurn.Clear();
        CurrentPlayer.TilesPlaced++;
        LastPlacedPosition = position;
        LastPlacerIndex = placingPlayerIndex;

        // Track mountain placement for Hermit's Peak
        if (tile.Type == TileType.Mountain)
            EventState.MountainPlacementTurns[position] = TurnNumber;

        // Score the placement with current weather
        var placementWeather = Weather.CurrentWeather;
        int points = ScoringEngine.ScoreTile(Board, position, placementWeather, EventState);
        var scoreBreakdown = ScoringEngine.GetScoreBreakdown(Board, position, placementWeather, EventState);
        CurrentPlayer.Score += points;

        int turnTotal = points;

        // Collaboration bonus
        var bonuses = CollaborationBonus.Calculate(Board, position, placingPlayerIndex, placementWeather, EventState);
        foreach (var (playerIndex, bonus) in bonuses)
        {
            Players[playerIndex].Score += bonus;
            Players[playerIndex].PointsReceived += bonus;
            Players[playerIndex].GainsSinceLastTurn.Add(new ScoreGain(placingPlayerIndex, bonus, "Teamwork"));
            CurrentPlayer.PointsGiven += bonus;
        }

        // Check events
        var triggeredEvents = EventEngine.CheckEvents(Board, position, EventState, TurnNumber, placingPlayerIndex);

        // Apply event score changes and ruins
        foreach (var evt in triggeredEvents)
        {
            foreach (var (playerIndex, scoreChange) in evt.ScoreChanges)
            {
                if (playerIndex < 0 || playerIndex >= Players.Count) continue;
                Players[playerIndex].Score += scoreChange;
                Players[playerIndex].EventPoints += scoreChange;
                if (playerIndex == placingPlayerIndex)
                    turnTotal += scoreChange;
                else if (scoreChange > 0)
                    Players[playerIndex].GainsSinceLastTurn.Add(
                        new ScoreGain(placingPlayerIndex, scoreChange, GameEventInfo.GetName(evt.Type)));
            }
            foreach (var ruinsPos in evt.RuinsCreated)
            {
                var ruinsTile = Board.GetTile(ruinsPos);
                if (ruinsTile != null && !ruinsTile.IsRuins)
                    ruinsTile.ConvertToRuins();
            }
        }

        if (turnTotal > CurrentPlayer.BestTurnPoints)
        {
            CurrentPlayer.BestTurnPoints = turnTotal;
            CurrentPlayer.BestTurnTile = tile.Type;
        }

        // Draw replacement
        var newTile = TilePool.Draw(CurrentPlayer.Index);
        if (newTile != null)
            CurrentPlayer.Hand.Add(newTile);

        // Advance weather
        var previousWeather = Weather.CurrentWeather;
        bool weatherChanged = Weather.AdvanceTurn(TurnNumber + 1, _random);

        // Check rain flooding
        var floodedPositions = new List<GridPosition>();
        if (weatherChanged && Weather.ShouldFlood)
        {
            floodedPositions = WeatherEffects.CheckRainFlooding(Board);
        }

        var result = new PlacementResult(
            points, bonuses,
            Weather.CurrentWeather, Weather.NextWeather,
            weatherChanged, triggeredEvents, floodedPositions,
            scoreBreakdown, placementWeather,
            placingPlayerIndex, position, tile.Type);

        // Advance turn
        TurnNumber++;
        CurrentPlayerIndex = (CurrentPlayerIndex + 1) % Players.Count;

        return result;
    }

    /// <summary>
    /// Predicts what the current player would score by placing a tile of the given type at a position,
    /// without changing the game. Uses the same rules as <see cref="PlaceTile"/>.
    /// </summary>
    public PlacementPreview PreviewPlacement(TileType type, GridPosition position)
    {
        if (!Board.CanPlace(position))
            throw new InvalidOperationException("Invalid placement position");

        var weather = Weather.CurrentWeather;
        var events = EventState.Clone();
        if (type == TileType.Mountain)
            events.MountainPlacementTurns[position] = TurnNumber;

        Board.PlaceTile(new Tile(type, CurrentPlayerIndex), position);
        try
        {
            int points = ScoringEngine.ScoreTile(Board, position, weather, events);
            var breakdown = ScoringEngine.GetScoreBreakdown(Board, position, weather, events);
            var bonuses = CollaborationBonus.Calculate(Board, position, CurrentPlayerIndex, weather, events);
            // Hermit's Peak depends on elapsed turns, not on where this tile goes, so leave it out
            var triggered = EventEngine.CheckEvents(Board, position, events, TurnNumber, CurrentPlayerIndex)
                .Where(e => e.Type != GameEventType.HermitsPeak)
                .ToList();
            return new PlacementPreview(points, breakdown, bonuses, triggered);
        }
        finally
        {
            Board.RemoveTile(position);
        }
    }

    /// <summary>Set the random instance (used when restoring from save).</summary>
    public void SetRandom(Random random) => _random = random;
}

public record PlacementResult(
    int Points,
    Dictionary<int, int> CollaborationBonuses,
    WeatherType CurrentWeather,
    WeatherType NextWeather,
    bool WeatherChanged,
    List<GameEvent> TriggeredEvents,
    List<GridPosition> FloodedPositions,
    List<Rules.ScoreLineItem> ScoreBreakdown,
    WeatherType PlacementWeather,
    int PlacerIndex,
    GridPosition Position,
    TileType PlacedType);

/// <summary>What a placement would score, computed without changing the game.</summary>
public record PlacementPreview(
    int Points,
    List<Rules.ScoreLineItem> ScoreBreakdown,
    Dictionary<int, int> CollaborationBonuses,
    List<GameEvent> TriggeredEvents)
{
    /// <summary>Own points plus own share of any events this placement would trigger.</summary>
    public int OwnPoints(int placerIndex) =>
        Points + TriggeredEvents.Sum(e => e.ScoreChanges.TryGetValue(placerIndex, out var p) ? p : 0);

    public int TeamworkPoints => CollaborationBonuses.Values.Sum();
}
