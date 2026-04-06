using RealmBuilders.Core.Models;

namespace RealmBuilders.Core.Progression;

public static class StarCalculator
{
    /// <summary>
    /// Calculate stars for each player at end of game.
    /// 1st place: 3 stars, 2nd: 2 stars, 3rd/solo: 1 star.
    /// Tied players get the higher award.
    /// </summary>
    public static Dictionary<int, int> CalculateStars(List<Player> players)
    {
        var result = new Dictionary<int, int>();

        if (players.Count == 0) return result;

        // Solo mode: always 1 star for playing
        if (players.Count == 1)
        {
            result[players[0].Index] = 1;
            return result;
        }

        // Rank players by score descending
        var ranked = players.OrderByDescending(p => p.Score).ToList();

        int currentRank = 1;
        for (int i = 0; i < ranked.Count; i++)
        {
            // If tied with previous player, same rank
            if (i > 0 && ranked[i].Score == ranked[i - 1].Score)
            {
                result[ranked[i].Index] = result[ranked[i - 1].Index];
            }
            else
            {
                result[ranked[i].Index] = StarsForRank(currentRank);
            }
            currentRank = i + 2; // Next potential rank
        }

        return result;
    }

    private static int StarsForRank(int rank) => rank switch
    {
        1 => 3,
        2 => 2,
        _ => 1
    };
}
