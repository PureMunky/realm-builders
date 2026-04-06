namespace RealmBuilders.Core.Progression;

public class PlayerProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "";
    public int TotalStars { get; set; }
    public int GamesPlayed { get; set; }
    public int GamesWon { get; set; }
    public List<string> UnlockedTileIds { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastPlayedAt { get; set; } = DateTime.UtcNow;

    public PlayerProfile() { }

    public PlayerProfile(string name)
    {
        Name = name;
    }

    public void AwardStars(int stars)
    {
        int previousStars = TotalStars;
        TotalStars += stars;
        GamesPlayed++;
        LastPlayedAt = DateTime.UtcNow;

        // Check for new unlocks
        var newUnlocks = DiscoveryTree.GetNewUnlocks(previousStars, TotalStars);
        foreach (var unlock in newUnlocks)
        {
            if (!UnlockedTileIds.Contains(unlock.Id))
                UnlockedTileIds.Add(unlock.Id);
        }
    }

    public void RecordWin(int stars)
    {
        AwardStars(stars);
        GamesWon++;
    }
}
