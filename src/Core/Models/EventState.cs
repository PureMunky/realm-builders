namespace RealmBuilders.Core.Models;

public class EventState
{
    /// <summary>Tracks when each Mountain was placed (position -> turn number).</summary>
    public Dictionary<GridPosition, int> MountainPlacementTurns { get; set; } = new();

    /// <summary>Mountains that have already triggered Hermit's Peak.</summary>
    public HashSet<GridPosition> PermanentHermitPeaks { get; set; } = new();

    /// <summary>Watchtowers that permanently ignore Fog weather.</summary>
    public HashSet<GridPosition> FogImmuneWatchtowers { get; set; } = new();

    /// <summary>Tracks which events have fired at which positions to prevent re-triggers.</summary>
    public Dictionary<GameEventType, HashSet<GridPosition>> FiredEventPositions { get; set; } = new();

    public bool HasFired(GameEventType type, GridPosition position)
    {
        return FiredEventPositions.TryGetValue(type, out var positions) && positions.Contains(position);
    }

    public void MarkFired(GameEventType type, GridPosition position)
    {
        if (!FiredEventPositions.ContainsKey(type))
            FiredEventPositions[type] = new HashSet<GridPosition>();
        FiredEventPositions[type].Add(position);
    }
}
