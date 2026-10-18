namespace RealmBuilders.Core.Models;

public class WeatherState
{
    public WeatherType CurrentWeather { get; set; } = WeatherType.ClearSkies;
    public WeatherType NextWeather { get; set; }
    public int TurnAtLastChange { get; set; } = 1;
    public int ConsecutiveRainCount { get; set; }

    private const int TurnsPerWeatherCycle = 4;

    // Weighted pool: Clear 30%, Rain 25%, Fog 20%, Storm 15%, Enchanted Wind 10%
    private static readonly (WeatherType Type, int Weight)[] WeightedPool =
    {
        (WeatherType.ClearSkies, 30),
        (WeatherType.Rain, 25),
        (WeatherType.Fog, 20),
        (WeatherType.Storm, 15),
        (WeatherType.EnchantedWind, 10)
    };

    public void Initialize(Random random)
    {
        CurrentWeather = WeatherType.ClearSkies;
        NextWeather = PickRandom(random);
        TurnAtLastChange = 1;
        ConsecutiveRainCount = 0;
    }

    /// <summary>
    /// Advances weather based on current turn. Returns true if weather changed this turn.
    /// </summary>
    public bool AdvanceTurn(int currentTurn, Random random)
    {
        if (currentTurn - TurnAtLastChange < TurnsPerWeatherCycle)
            return false;

        var previousWeather = CurrentWeather;
        CurrentWeather = NextWeather;
        NextWeather = PickRandom(random);
        TurnAtLastChange = currentTurn;

        if (CurrentWeather == WeatherType.Rain)
            ConsecutiveRainCount++;
        else
            ConsecutiveRainCount = 0;

        return true;
    }

    /// <summary>Turns left before the weather changes, counted from the given turn.</summary>
    public int TurnsUntilChange(int currentTurn) =>
        Math.Max(1, TurnAtLastChange + TurnsPerWeatherCycle - currentTurn);

    public bool ShouldFlood => CurrentWeather == WeatherType.Rain && ConsecutiveRainCount >= 2;

    public static WeatherType PickRandom(Random random)
    {
        int totalWeight = 0;
        foreach (var (_, weight) in WeightedPool)
            totalWeight += weight;

        int roll = random.Next(totalWeight);
        int cumulative = 0;
        foreach (var (type, weight) in WeightedPool)
        {
            cumulative += weight;
            if (roll < cumulative)
                return type;
        }
        return WeatherType.ClearSkies;
    }
}
