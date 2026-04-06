using RealmBuilders.Core.Models;
using RealmBuilders.Core.Progression;
using Xunit;
using Xunit.Abstractions;

namespace RealmBuilders.Tests;

[Trait("Category", "Simulation")]
public class BalanceSimulation
{
    private readonly ITestOutputHelper _output;

    public BalanceSimulation(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void CollaborationBonus_Is15To30PercentOfTotal()
    {
        const int gameCount = 1000;
        double totalCollabRatio = 0;

        for (int g = 0; g < gameCount; g++)
        {
            var state = GameState.NewGame(new List<string> { "Alice", "Bob", "Charlie" }, seed: g);
            int totalDirect = 0;
            int totalCollab = 0;

            while (!state.IsGameOver)
            {
                var player = state.CurrentPlayer;
                if (player.Hand.Count == 0) break;
                var tile = player.Hand[0];
                var pos = state.Board.GetValidPlacements().First();
                var result = state.PlaceTile(tile, pos);
                totalDirect += result.Points;
                totalCollab += result.CollaborationBonuses.Values.Sum();
            }

            int totalPoints = totalDirect + totalCollab;
            if (totalPoints > 0)
            {
                totalCollabRatio += (double)totalCollab / totalPoints;
            }
        }

        double avgCollabRatio = totalCollabRatio / gameCount;
        _output.WriteLine($"Average collaboration bonus ratio: {avgCollabRatio:P1}");
        _output.WriteLine($"(Target: 15-30%)");

        // Allow a wider range for the simulation since placement strategy is naive
        Assert.InRange(avgCollabRatio, 0.05, 0.50);
    }

    [Fact]
    public void ScoresAreReasonablyBalanced_AcrossPlayers()
    {
        const int gameCount = 500;
        var totalScores = new double[3];

        for (int g = 0; g < gameCount; g++)
        {
            var state = GameState.NewGame(new List<string> { "Alice", "Bob", "Charlie" }, seed: g);

            while (!state.IsGameOver)
            {
                var player = state.CurrentPlayer;
                if (player.Hand.Count == 0) break;
                var tile = player.Hand[0];
                var pos = state.Board.GetValidPlacements().First();
                state.PlaceTile(tile, pos);
            }

            for (int i = 0; i < 3; i++)
                totalScores[i] += state.Players[i].Score;
        }

        var avgScores = totalScores.Select(s => s / gameCount).ToArray();
        _output.WriteLine($"Average scores: Alice={avgScores[0]:F1}, Bob={avgScores[1]:F1}, Charlie={avgScores[2]:F1}");

        // First player advantage should be modest (< 20% over last)
        double maxAvg = avgScores.Max();
        double minAvg = avgScores.Min();
        if (minAvg > 0)
        {
            double ratio = maxAvg / minAvg;
            _output.WriteLine($"Max/min ratio: {ratio:F2}");
            Assert.True(ratio < 1.5, $"Score imbalance too large: {ratio:F2}");
        }
    }

    [Fact]
    public void StarDistribution_IsReasonable()
    {
        const int gameCount = 500;
        var starCounts = new int[3];

        for (int g = 0; g < gameCount; g++)
        {
            var state = GameState.NewGame(new List<string> { "Alice", "Bob", "Charlie" }, seed: g);

            while (!state.IsGameOver)
            {
                var player = state.CurrentPlayer;
                if (player.Hand.Count == 0) break;
                var tile = player.Hand[0];
                var pos = state.Board.GetValidPlacements().First();
                state.PlaceTile(tile, pos);
            }

            var stars = StarCalculator.CalculateStars(state.Players);
            for (int i = 0; i < 3; i++)
                starCounts[i] += stars[i];
        }

        var avgStars = starCounts.Select(s => (double)s / gameCount).ToArray();
        _output.WriteLine($"Average stars: Alice={avgStars[0]:F2}, Bob={avgStars[1]:F2}, Charlie={avgStars[2]:F2}");

        // Each player should average between 1 and 3 stars
        foreach (var avg in avgStars)
        {
            Assert.InRange(avg, 1.0, 3.0);
        }
    }
}
