namespace RealmBuilders.Core.Models;

public class Player
{
    public string Name { get; set; }
    public int Index { get; init; }
    public int Score { get; set; }
    public List<Tile> Hand { get; set; } = new();

    // --- Game stats (shown in recaps and end-of-game awards) ---

    /// <summary>Collaboration points this player's placements gave to other players.</summary>
    public int PointsGiven { get; set; }

    /// <summary>Collaboration points this player received from other players' placements.</summary>
    public int PointsReceived { get; set; }

    /// <summary>Net points earned from realm events.</summary>
    public int EventPoints { get; set; }

    /// <summary>Most points earned in a single turn (placement + events).</summary>
    public int BestTurnPoints { get; set; }

    /// <summary>Tile type placed on this player's best turn.</summary>
    public TileType? BestTurnTile { get; set; }

    public int TilesPlaced { get; set; }

    /// <summary>
    /// Points other players handed to this player since this player's last turn.
    /// Cleared when this player places a tile. Not persisted.
    /// </summary>
    public List<ScoreGain> GainsSinceLastTurn { get; } = new();

    public Player(string name, int index)
    {
        Name = name;
        Index = index;
    }
}

/// <summary>Points one player received because of another player's turn.</summary>
public record ScoreGain(int FromPlayerIndex, int Points, string Reason);
