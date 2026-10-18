using RealmBuilders.Core.Models;

namespace RealmBuilders.Core.Persistence;

/// <summary>
/// Flat serializable representation of GameState for JSON persistence.
/// </summary>
public class GameSaveData
{
    /// <summary>Save format version. 1 = square grid, 2 = hex grid, 3 = weather/events, 4 = player stats.</summary>
    public int Version { get; set; } = 4;
    public List<TileSaveData> BoardTiles { get; set; } = new();
    public List<PlayerSaveData> Players { get; set; } = new();
    public int CurrentPlayerIndex { get; set; }
    public List<TileType> RemainingPool { get; set; } = new();
    public int TurnNumber { get; set; }

    // Weather state
    public WeatherType CurrentWeather { get; set; }
    public WeatherType NextWeather { get; set; }
    public int TurnAtLastWeatherChange { get; set; } = 1;
    public int ConsecutiveRainCount { get; set; }

    // Event state
    public List<MountainTrackData> MountainPlacements { get; set; } = new();
    public List<int[]> PermanentHermitPeaks { get; set; } = new();
    public List<int[]> FogImmuneWatchtowers { get; set; } = new();
    public Dictionary<string, List<int[]>> FiredEventPositions { get; set; } = new();

    // Last placement (v4+)
    public int[]? LastPlacedPosition { get; set; }
    public int LastPlacerIndex { get; set; } = -1;
}

public class TileSaveData
{
    public TileType Type { get; set; }
    public int OwnerIndex { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public TileType? OriginalType { get; set; }
}

public class PlayerSaveData
{
    public string Name { get; set; } = "";
    public int Index { get; set; }
    public int Score { get; set; }
    public List<TileHandData> Hand { get; set; } = new();

    // Stats (v4+; default to 0 for older saves)
    public int PointsGiven { get; set; }
    public int PointsReceived { get; set; }
    public int EventPoints { get; set; }
    public int BestTurnPoints { get; set; }
    public TileType? BestTurnTile { get; set; }
    public int TilesPlaced { get; set; }
}

public class TileHandData
{
    public TileType Type { get; set; }
    public int OwnerIndex { get; set; }
}

public class MountainTrackData
{
    public int X { get; set; }
    public int Y { get; set; }
    public int Turn { get; set; }
}
