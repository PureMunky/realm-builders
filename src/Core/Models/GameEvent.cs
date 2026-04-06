namespace RealmBuilders.Core.Models;

public record GameEvent(
    GameEventType Type,
    GridPosition TriggerPosition,
    Dictionary<int, int> ScoreChanges,
    List<GridPosition> RuinsCreated,
    List<GridPosition> AffectedPositions
);
