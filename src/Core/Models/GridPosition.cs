namespace RealmBuilders.Core.Models;

/// <summary>
/// Axial hex coordinates (q, r). X maps to q, Y maps to r.
/// Pointy-top hex layout with 6 neighbors.
/// </summary>
public readonly record struct GridPosition(int X, int Y)
{
    // Axial aliases
    public int Q => X;
    public int R => Y;

    // Six hex directions (axial coordinates, pointy-top)
    public static readonly (int DQ, int DR)[] Directions =
    {
        (1, 0), (-1, 0),   // East, West
        (0, 1), (0, -1),   // Southeast, Northwest
        (1, -1), (-1, 1)   // Northeast, Southwest
    };

    public IEnumerable<GridPosition> Neighbors()
    {
        foreach (var (dq, dr) in Directions)
            yield return new GridPosition(X + dq, Y + dr);
    }
}
