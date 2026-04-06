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

        // Track mountain placement for Hermit's Peak
        if (tile.Type == TileType.Mountain)
            EventState.MountainPlacementTurns[position] = TurnNumber;

        // Score the placement with current weather
        var placementWeather = Weather.CurrentWeather;
        int points = ScoringEngine.ScoreTile(Board, position, placementWeather, EventState);
        var scoreBreakdown = ScoringEngine.GetScoreBreakdown(Board, position, placementWeather, EventState);
        CurrentPlayer.Score += points;

        // Collaboration bonus
        var bonuses = CollaborationBonus.Calculate(Board, position, placingPlayerIndex);
        foreach (var (playerIndex, bonus) in bonuses)
        {
            Players[playerIndex].Score += bonus;
        }

        // Check events
        var triggeredEvents = EventEngine.CheckEvents(Board, position, EventState, TurnNumber, placingPlayerIndex);

        // Apply event score changes and ruins
        foreach (var evt in triggeredEvents)
        {
            foreach (var (playerIndex, scoreChange) in evt.ScoreChanges)
            {
                if (playerIndex >= 0 && playerIndex < Players.Count)
                    Players[playerIndex].Score += scoreChange;
            }
            foreach (var ruinsPos in evt.RuinsCreated)
            {
                var ruinsTile = Board.GetTile(ruinsPos);
                if (ruinsTile != null && !ruinsTile.IsRuins)
                    ruinsTile.ConvertToRuins();
            }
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
            scoreBreakdown, placementWeather);

        // Advance turn
        TurnNumber++;
        CurrentPlayerIndex = (CurrentPlayerIndex + 1) % Players.Count;

        return result;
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
    WeatherType PlacementWeather);
