using System.Text.Json;
using RealmBuilders.Core.Models;
using RealmBuilders.Core.Rules;

namespace RealmBuilders.Core.Persistence;

public static class GameSaveManager
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string Serialize(GameState state)
    {
        var data = new GameSaveData
        {
            CurrentPlayerIndex = state.CurrentPlayerIndex,
            TurnNumber = state.TurnNumber,
            RemainingPool = state.TilePool.GetRemainingTypes(),

            // Weather
            CurrentWeather = state.Weather.CurrentWeather,
            NextWeather = state.Weather.NextWeather,
            TurnAtLastWeatherChange = state.Weather.TurnAtLastChange,
            ConsecutiveRainCount = state.Weather.ConsecutiveRainCount,

            LastPlacedPosition = state.LastPlacedPosition is { } last ? new[] { last.X, last.Y } : null,
            LastPlacerIndex = state.LastPlacerIndex
        };

        // Board tiles
        foreach (var (pos, tile) in state.Board.Tiles)
        {
            data.BoardTiles.Add(new TileSaveData
            {
                Type = tile.Type,
                OwnerIndex = tile.OwnerIndex,
                X = pos.X,
                Y = pos.Y,
                OriginalType = tile.OriginalType
            });
        }

        // Players
        foreach (var player in state.Players)
        {
            var playerData = new PlayerSaveData
            {
                Name = player.Name,
                Index = player.Index,
                Score = player.Score,
                PointsGiven = player.PointsGiven,
                PointsReceived = player.PointsReceived,
                EventPoints = player.EventPoints,
                BestTurnPoints = player.BestTurnPoints,
                BestTurnTile = player.BestTurnTile,
                TilesPlaced = player.TilesPlaced
            };
            foreach (var tile in player.Hand)
            {
                playerData.Hand.Add(new TileHandData
                {
                    Type = tile.Type,
                    OwnerIndex = tile.OwnerIndex
                });
            }
            data.Players.Add(playerData);
        }

        // Event state
        foreach (var (pos, turn) in state.EventState.MountainPlacementTurns)
        {
            data.MountainPlacements.Add(new MountainTrackData { X = pos.X, Y = pos.Y, Turn = turn });
        }

        foreach (var pos in state.EventState.PermanentHermitPeaks)
            data.PermanentHermitPeaks.Add(new[] { pos.X, pos.Y });

        foreach (var pos in state.EventState.FogImmuneWatchtowers)
            data.FogImmuneWatchtowers.Add(new[] { pos.X, pos.Y });

        foreach (var (eventType, positions) in state.EventState.FiredEventPositions)
        {
            data.FiredEventPositions[eventType.ToString()] =
                positions.Select(p => new[] { p.X, p.Y }).ToList();
        }

        return JsonSerializer.Serialize(data, JsonOptions);
    }

    public static GameState Deserialize(string json)
    {
        var data = JsonSerializer.Deserialize<GameSaveData>(json, JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize game save");

        // Reject saves from incompatible grid format (version 0/1 = square, 2+ = hex)
        if (data.Version < 2)
            throw new InvalidOperationException("Save is from an older grid format and cannot be loaded");

        var state = new GameState
        {
            CurrentPlayerIndex = data.CurrentPlayerIndex,
            TurnNumber = data.TurnNumber,
            TilePool = TilePool.FromSaved(data.RemainingPool)
        };

        // Players
        foreach (var playerData in data.Players)
        {
            var player = new Player(playerData.Name, playerData.Index)
            {
                Score = playerData.Score,
                PointsGiven = playerData.PointsGiven,
                PointsReceived = playerData.PointsReceived,
                EventPoints = playerData.EventPoints,
                BestTurnPoints = playerData.BestTurnPoints,
                BestTurnTile = playerData.BestTurnTile,
                TilesPlaced = playerData.TilesPlaced
            };
            foreach (var tileData in playerData.Hand)
            {
                player.Hand.Add(new Tile(tileData.Type, tileData.OwnerIndex));
            }
            state.Players.Add(player);
        }

        // Board tiles
        foreach (var tileData in data.BoardTiles)
        {
            var tile = new Tile(tileData.Type, tileData.OwnerIndex);
            if (tileData.OriginalType.HasValue)
                tile.OriginalType = tileData.OriginalType.Value;
            var pos = new GridPosition(tileData.X, tileData.Y);
            state.Board.PlaceTile(tile, pos);
        }

        // Weather (v3+, defaults for v2)
        if (data.Version >= 3)
        {
            state.Weather = new WeatherState
            {
                CurrentWeather = data.CurrentWeather,
                NextWeather = data.NextWeather,
                TurnAtLastChange = data.TurnAtLastWeatherChange,
                ConsecutiveRainCount = data.ConsecutiveRainCount
            };

            // Event state
            foreach (var mt in data.MountainPlacements)
                state.EventState.MountainPlacementTurns[new GridPosition(mt.X, mt.Y)] = mt.Turn;

            foreach (var pos in data.PermanentHermitPeaks)
                state.EventState.PermanentHermitPeaks.Add(new GridPosition(pos[0], pos[1]));

            foreach (var pos in data.FogImmuneWatchtowers)
                state.EventState.FogImmuneWatchtowers.Add(new GridPosition(pos[0], pos[1]));

            foreach (var (key, positions) in data.FiredEventPositions)
            {
                if (Enum.TryParse<GameEventType>(key, out var eventType))
                {
                    state.EventState.FiredEventPositions[eventType] =
                        positions.Select(p => new GridPosition(p[0], p[1])).ToHashSet();
                }
            }
        }
        else
        {
            // v2 save: initialize weather fresh
            state.Weather.Initialize(new Random());
        }

        if (data.LastPlacedPosition is { Length: 2 } lastPos)
            state.LastPlacedPosition = new GridPosition(lastPos[0], lastPos[1]);
        state.LastPlacerIndex = data.LastPlacerIndex;

        state.SetRandom(new Random());
        return state;
    }
}
