using RealmBuilders.Core.Models;

namespace RealmBuilders.Core.Progression;

/// <summary>A fun end-of-game title. Ties share the award.</summary>
public record GameAward(string Title, string Description, List<int> PlayerIndices, int Value);

public static class GameAwards
{
    /// <summary>
    /// Picks end-of-game awards so more than just the winner gets recognized.
    /// Teamwork awards are only given in multiplayer games, and only when someone actually earned them.
    /// </summary>
    public static List<GameAward> Calculate(IReadOnlyList<Player> players)
    {
        var awards = new List<GameAward>();
        if (players.Count == 0) return awards;

        AddAward(awards, players, p => p.BestTurnPoints,
            "Big Moment", v => $"Best single turn: {v} points");

        if (players.Count > 1)
        {
            AddAward(awards, players, p => p.PointsGiven,
                "Most Generous", v => $"Gave {v} teamwork points to others");
            AddAward(awards, players, p => p.PointsReceived,
                "Best Neighbor", v => $"Earned {v} points from others' builds");
        }

        AddAward(awards, players, p => p.EventPoints,
            "Event Master", v => $"Scored {v} points from realm events");

        return awards;
    }

    private static void AddAward(List<GameAward> awards, IReadOnlyList<Player> players,
        Func<Player, int> stat, string title, Func<int, string> describe)
    {
        int best = players.Max(stat);
        if (best <= 0) return;

        var winners = players.Where(p => stat(p) == best).Select(p => p.Index).ToList();
        awards.Add(new GameAward(title, describe(best), winners, best));
    }
}
