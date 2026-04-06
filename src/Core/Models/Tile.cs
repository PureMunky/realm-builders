namespace RealmBuilders.Core.Models;

public class Tile
{
    public TileType Type { get; set; }
    public int OwnerIndex { get; set; }
    public GridPosition Position { get; set; }
    public TileType? OriginalType { get; set; }

    public bool IsRuins => Type == TileType.Ruins;

    public Tile(TileType type, int ownerIndex)
    {
        Type = type;
        OwnerIndex = ownerIndex;
    }

    public void ConvertToRuins()
    {
        OriginalType = Type;
        Type = TileType.Ruins;
        OwnerIndex = -1;
    }
}
