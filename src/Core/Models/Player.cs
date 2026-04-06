namespace RealmBuilders.Core.Models;

public class Player
{
    public string Name { get; set; }
    public int Index { get; init; }
    public int Score { get; set; }
    public List<Tile> Hand { get; set; } = new();

    public Player(string name, int index)
    {
        Name = name;
        Index = index;
    }
}
