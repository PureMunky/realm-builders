using RealmBuilders.Core.Models;
using RealmBuilders.Core.Rules;
using Xunit;

namespace RealmBuilders.Tests;

public class WeatherTests
{
    [Fact]
    public void Weather_StartsOnClearSkies()
    {
        var state = GameState.NewGame(new List<string> { "Alice" }, seed: 42);
        Assert.Equal(WeatherType.ClearSkies, state.Weather.CurrentWeather);
    }

    [Fact]
    public void Weather_DoesNotChangeBeforeFourTurns()
    {
        var weather = new WeatherState();
        var random = new Random(1);
        weather.Initialize(random);

        Assert.False(weather.AdvanceTurn(2, random));
        Assert.False(weather.AdvanceTurn(3, random));
        Assert.False(weather.AdvanceTurn(4, random));
        Assert.Equal(WeatherType.ClearSkies, weather.CurrentWeather);
    }

    [Fact]
    public void Weather_ChangesAtFourTurns()
    {
        var weather = new WeatherState();
        var random = new Random(1);
        weather.Initialize(random);
        var nextWeather = weather.NextWeather;

        bool changed = weather.AdvanceTurn(5, random);
        Assert.True(changed);
        Assert.Equal(nextWeather, weather.CurrentWeather);
    }

    [Fact]
    public void Weather_ForecastBecomesCurrentOnChange()
    {
        var weather = new WeatherState();
        // Use a seed that gives a non-ClearSkies forecast so we can verify the rotation
        weather.CurrentWeather = WeatherType.ClearSkies;
        weather.NextWeather = WeatherType.Storm;
        weather.TurnAtLastChange = 1;

        var random = new Random(42);
        weather.AdvanceTurn(5, random);
        Assert.Equal(WeatherType.Storm, weather.CurrentWeather);
    }

    [Fact]
    public void WeightedPick_ProducesAllWeatherTypes()
    {
        var random = new Random(42);
        var seen = new HashSet<WeatherType>();
        for (int i = 0; i < 1000; i++)
            seen.Add(WeatherState.PickRandom(random));

        foreach (var type in Enum.GetValues<WeatherType>())
            Assert.Contains(type, seen);
    }

    [Fact]
    public void Rain_IncreasesRiverScore()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.River, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.River, 0), new GridPosition(1, 0));
        board.PlaceTile(new Tile(TileType.River, 0), new GridPosition(2, 0));

        int normalScore = ScoringEngine.ScoreTile(board, new GridPosition(1, 0));
        int rainScore = ScoringEngine.ScoreTile(board, new GridPosition(1, 0), WeatherType.Rain);

        Assert.Equal(3, normalScore); // chain of 3
        Assert.Equal(6, rainScore);   // doubled in rain
    }

    [Fact]
    public void Rain_DecreasesForestScore()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(0, 0));
        board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(1, 0));

        int normalScore = ScoringEngine.ScoreTile(board, new GridPosition(0, 0));
        int rainScore = ScoringEngine.ScoreTile(board, new GridPosition(0, 0), WeatherType.Rain);

        Assert.Equal(1, normalScore);
        Assert.Equal(0, rainScore); // -1 but clamped to 0
    }

    [Fact]
    public void Fog_CapsWatchtowerRange()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Watchtower, 0), new GridPosition(0, 0));
        // Place 5 tiles in a line to the east
        for (int i = 1; i <= 5; i++)
            board.PlaceTile(new Tile(TileType.Forest, 0), new GridPosition(i, 0));

        int normalScore = ScoringEngine.ScoreTile(board, new GridPosition(0, 0));
        int fogScore = ScoringEngine.ScoreTile(board, new GridPosition(0, 0), WeatherType.Fog);

        Assert.Equal(5, normalScore); // sees all 5
        Assert.Equal(2, fogScore);    // capped at 2
    }

    [Fact]
    public void Storm_BoostsMountainScore()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Mountain, 0), new GridPosition(0, 0));

        int normalScore = ScoringEngine.ScoreTile(board, new GridPosition(0, 0));
        int stormScore = ScoringEngine.ScoreTile(board, new GridPosition(0, 0), WeatherType.Storm);

        Assert.Equal(3, normalScore);
        Assert.Equal(5, stormScore); // +2 in storm
    }

    [Fact]
    public void Storm_BoostsDragonsLairScore()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.DragonsLair, 0), new GridPosition(0, 0));

        int normalScore = ScoringEngine.ScoreTile(board, new GridPosition(0, 0));
        int stormScore = ScoringEngine.ScoreTile(board, new GridPosition(0, 0), WeatherType.Storm);

        Assert.Equal(5, normalScore);
        Assert.Equal(7, stormScore); // +2 in storm
    }

    [Fact]
    public void EnchantedWind_BoostsUnlockableTiles()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.DragonsLair, 0), new GridPosition(0, 0));

        int normalScore = ScoringEngine.ScoreTile(board, new GridPosition(0, 0));
        int windScore = ScoringEngine.ScoreTile(board, new GridPosition(0, 0), WeatherType.EnchantedWind);

        Assert.Equal(5, normalScore);
        Assert.Equal(6, windScore); // +1 for unlockable
    }

    [Fact]
    public void Ruins_ScoresZero()
    {
        var board = new Board();
        var tile = new Tile(TileType.Forest, 0);
        board.PlaceTile(tile, new GridPosition(0, 0));
        tile.ConvertToRuins();

        int score = ScoringEngine.ScoreTile(board, new GridPosition(0, 0));
        Assert.Equal(0, score);
        Assert.Equal(TileType.Forest, tile.OriginalType);
    }

    [Fact]
    public void Ruins_DoesNotCountAsTypeForVillage()
    {
        var board = new Board();
        board.PlaceTile(new Tile(TileType.Village, 0), new GridPosition(0, 0));
        var ruinsTile = new Tile(TileType.Forest, 1);
        board.PlaceTile(ruinsTile, new GridPosition(1, 0));
        ruinsTile.ConvertToRuins();
        board.PlaceTile(new Tile(TileType.River, 1), new GridPosition(-1, 0));

        // Village should only see River (not Ruins)
        int score = ScoringEngine.ScoreTile(board, new GridPosition(0, 0));
        Assert.Equal(2, score); // 1 unique type * 2
    }

    [Fact]
    public void ConsecutiveRain_TracksCorrectly()
    {
        var weather = new WeatherState();
        weather.CurrentWeather = WeatherType.Rain;
        weather.NextWeather = WeatherType.Rain;
        weather.ConsecutiveRainCount = 1;
        weather.TurnAtLastChange = 1;

        var random = new Random(42);
        weather.AdvanceTurn(5, random);

        Assert.Equal(2, weather.ConsecutiveRainCount);
        Assert.True(weather.ShouldFlood);
    }

    [Fact]
    public void RainFlooding_ConvertsAdjacentTileToRuins()
    {
        var board = new Board();
        // Build a river chain of 5
        for (int i = 0; i < 5; i++)
            board.PlaceTile(new Tile(TileType.River, 0), new GridPosition(i, 0));
        // Place a forest adjacent to the chain
        board.PlaceTile(new Tile(TileType.Forest, 1), new GridPosition(0, 1));

        var flooded = WeatherEffects.CheckRainFlooding(board);
        Assert.Single(flooded);

        var floodedTile = board.GetTile(flooded[0]);
        Assert.NotNull(floodedTile);
        Assert.True(floodedTile!.IsRuins);
    }
}
