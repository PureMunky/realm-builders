using RealmBuilders.Core.Models;

namespace RealmBuilders.Core.Progression;

public class DiscoveryTree
{
    public static readonly List<UnlockTier> Tiers = new()
    {
        new UnlockTier(1, 3, new List<UnlockableTile>
        {
            new("fairy_ring", "Fairy Ring", "Scores 2 for each unique tile type in a 2-tile radius", TileType.FairyRing),
            new("watchtower", "Watchtower", "Scores 1 per tile visible in all 6 directions until blocked", TileType.Watchtower)
        }),
        new UnlockTier(2, 8, new List<UnlockableTile>
        {
            new("dragons_lair", "Dragon's Lair", "Scores 5 but destroys all adjacent meadows", TileType.DragonsLair),
            new("crystal_cave", "Crystal Cave", "Copies the scoring rule of the highest-scoring adjacent tile", TileType.CrystalCave)
        }),
        new UnlockTier(3, 15, new List<UnlockableTile>
        {
            new("enchanted_grove", "Enchanted Grove", "All adjacent tiles score double for the rest of the game", TileType.EnchantedGrove),
            new("portal", "Portal", "Links to another portal on the board; both score as if adjacent to each other's neighbors", TileType.Portal)
        })
    };

    public static List<UnlockableTile> GetUnlocksForStarCount(int totalStars)
    {
        var unlocked = new List<UnlockableTile>();
        foreach (var tier in Tiers)
        {
            if (totalStars >= tier.StarsRequired)
                unlocked.AddRange(tier.Tiles);
        }
        return unlocked;
    }

    public static List<UnlockableTile> GetNewUnlocks(int previousStars, int newTotalStars)
    {
        var previousUnlocks = GetUnlocksForStarCount(previousStars).Select(t => t.Id).ToHashSet();
        return GetUnlocksForStarCount(newTotalStars)
            .Where(t => !previousUnlocks.Contains(t.Id))
            .ToList();
    }
}

public record UnlockTier(int Tier, int StarsRequired, List<UnlockableTile> Tiles);

public record UnlockableTile(string Id, string Name, string Description, TileType TileType);
