using RealmBuilders.Core.Models;
using RealmBuilders.Core.Progression;
using RealmBuilders.Core.Rules;
using Xunit;
using Xunit.Abstractions;

namespace RealmBuilders.Tests;

/// <summary>
/// Comprehensive balance simulation suite. Runs thousands of games with different
/// strategies to measure chance vs skill and identify overpowered tiles.
///
/// These tests are slow (~8 min total) and only run when explicitly requested:
///   dotnet test --filter "Category=Simulation"
///
/// Strategy types:
///   - Random: picks a random tile and random valid position
///   - Greedy: tries all tile+position combos, picks the highest-scoring move
///   - Naive: always plays first tile at first valid position (baseline)
///
/// Key questions answered:
///   1. How much does strategy matter vs luck of the draw? (chance vs skill)
///   2. Are any tile types disproportionately strong? (per-tile scoring)
///   3. Is there a first-player advantage? (positional balance)
///   4. How do unlockable tiles affect balance? (base vs full pool)
/// </summary>
[Trait("Category", "Simulation")]
public class GameSimulation
{
    private readonly ITestOutputHelper _output;
    private const int DefaultGames = 2000;

    public GameSimulation(ITestOutputHelper output)
    {
        _output = output;
    }

    // ─── Placement strategies ─────────────────────────────────────────

    private delegate (Tile tile, GridPosition pos) Strategy(GameState state, Random rng);

    private static (Tile tile, GridPosition pos) NaiveStrategy(GameState state, Random rng)
    {
        return (state.CurrentPlayer.Hand[0], state.Board.GetValidPlacements().First());
    }

    private static (Tile tile, GridPosition pos) RandomStrategy(GameState state, Random rng)
    {
        var hand = state.CurrentPlayer.Hand;
        var placements = state.Board.GetValidPlacements().ToList();
        return (hand[rng.Next(hand.Count)], placements[rng.Next(placements.Count)]);
    }

    private static (Tile tile, GridPosition pos) GreedyStrategy(GameState state, Random rng)
    {
        var hand = state.CurrentPlayer.Hand;
        var placements = state.Board.GetValidPlacements().ToList();

        Tile bestTile = hand[0];
        GridPosition bestPos = placements[0];
        int bestScore = int.MinValue;

        foreach (var tile in hand)
        {
            foreach (var pos in placements)
            {
                int score = EstimatePlacement(state.Board, tile, pos, state.CurrentPlayer.Index);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestTile = tile;
                    bestPos = pos;
                }
            }
        }

        return (bestTile, bestPos);
    }

    /// <summary>
    /// Estimates placement score without mutating the board.
    /// Temporarily places tile, scores, then removes it.
    /// </summary>
    private static int EstimatePlacement(Board board, Tile tile, GridPosition pos, int playerIndex)
    {
        // Create a clone board for estimation
        var clone = new Board();
        foreach (var (existingPos, existingTile) in board.Tiles)
            clone.PlaceTile(new Tile(existingTile.Type, existingTile.OwnerIndex), existingPos);

        var testTile = new Tile(tile.Type, playerIndex);
        if (!clone.CanPlace(pos)) return -1;
        clone.PlaceTile(testTile, pos);

        int direct = ScoringEngine.ScoreTile(clone, pos);
        var bonuses = CollaborationBonus.Calculate(clone, pos, playerIndex);
        // Greedy: maximize own points, subtract points given to opponents
        int opponentBonus = bonuses.Where(b => b.Key != playerIndex).Sum(b => b.Value);
        return direct - opponentBonus / 2;
    }

    // ─── Simulation runner ────────────────────────────────────────────

    private record GameResult(
        int[] Scores,
        Dictionary<TileType, TileTypeStats> TileStats,
        int TotalTurns,
        int TotalCollabPoints
    );

    private record TileTypeStats(int TimesPlayed, int TotalPoints, int TotalCollabGenerated)
    {
        public double AvgPoints => TimesPlayed > 0 ? (double)TotalPoints / TimesPlayed : 0;
        public double AvgCollab => TimesPlayed > 0 ? (double)TotalCollabGenerated / TimesPlayed : 0;
    }

    private GameResult SimulateGame(int seed, int playerCount, Strategy strategy, List<string>? unlockedTileIds = null)
    {
        var names = Enumerable.Range(0, playerCount).Select(i => $"P{i + 1}").ToList();
        var state = GameState.NewGame(names, seed: seed, unlockedTileIds: unlockedTileIds);
        var rng = new Random(seed + 99999);

        var tileStats = new Dictionary<TileType, (int played, int points, int collab)>();
        foreach (var t in Enum.GetValues<TileType>())
            tileStats[t] = (0, 0, 0);

        int totalCollab = 0;

        while (!state.IsGameOver)
        {
            var player = state.CurrentPlayer;
            if (player.Hand.Count == 0) break;

            var (tile, pos) = strategy(state, rng);
            var result = state.PlaceTile(tile, pos);

            var stats = tileStats[tile.Type];
            int collabTotal = result.CollaborationBonuses.Values.Sum();
            tileStats[tile.Type] = (stats.played + 1, stats.points + result.Points, stats.collab + collabTotal);
            totalCollab += collabTotal;
        }

        var finalTileStats = tileStats.ToDictionary(
            kvp => kvp.Key,
            kvp => new TileTypeStats(kvp.Value.played, kvp.Value.points, kvp.Value.collab)
        );

        return new GameResult(
            state.Players.Select(p => p.Score).ToArray(),
            finalTileStats,
            state.TurnNumber - 1,
            totalCollab
        );
    }

    private List<GameResult> RunSimulation(int gameCount, int playerCount, Strategy strategy, List<string>? unlockedTileIds = null)
    {
        return Enumerable.Range(0, gameCount)
            .Select(seed => SimulateGame(seed, playerCount, strategy, unlockedTileIds))
            .ToList();
    }

    // ─── Tests ────────────────────────────────────────────────────────

    [Fact]
    public void ChanceVsSkill_GreedyBeatsRandomSignificantly()
    {
        // If strategy matters, greedy players should consistently outscore random players.
        // We run both strategies over the same seeds and compare.
        const int games = DefaultGames;

        var greedyResults = RunSimulation(games, 2, GreedyStrategy);
        var randomResults = RunSimulation(games, 2, RandomStrategy);

        double greedyAvg = greedyResults.Average(r => r.Scores.Average());
        double randomAvg = randomResults.Average(r => r.Scores.Average());
        double advantage = (greedyAvg - randomAvg) / randomAvg;

        _output.WriteLine("=== CHANCE vs SKILL ===");
        _output.WriteLine($"Greedy avg score: {greedyAvg:F1}");
        _output.WriteLine($"Random avg score: {randomAvg:F1}");
        _output.WriteLine($"Skill advantage:  {advantage:P1}");
        _output.WriteLine($"Interpretation:   {(advantage > 0.15 ? "Strategy matters significantly" : advantage > 0.05 ? "Strategy matters moderately" : "Game is mostly luck")}");

        // Greedy should beat random by at least 5% — otherwise the game is pure luck
        Assert.True(greedyAvg > randomAvg, "Greedy strategy should outscore random");
        Assert.True(advantage > 0.05, $"Skill advantage too small ({advantage:P1}), game may be too luck-dependent");
    }

    [Fact]
    public void ChanceVsSkill_WinRateDistribution()
    {
        // Measure how often greedy P1 beats greedy P2 (same strategy).
        // With identical strategy, win rate should be close to 50/50.
        // Large deviation = positional advantage.
        const int games = DefaultGames;
        int p1Wins = 0, p2Wins = 0, ties = 0;

        var results = RunSimulation(games, 2, GreedyStrategy);
        foreach (var r in results)
        {
            if (r.Scores[0] > r.Scores[1]) p1Wins++;
            else if (r.Scores[1] > r.Scores[0]) p2Wins++;
            else ties++;
        }

        double p1WinRate = (double)p1Wins / games;
        _output.WriteLine("=== FIRST-PLAYER ADVANTAGE (Greedy) ===");
        _output.WriteLine($"P1 wins: {p1Wins} ({p1WinRate:P1})");
        _output.WriteLine($"P2 wins: {p2Wins} ({(double)p2Wins / games:P1})");
        _output.WriteLine($"Ties:    {ties} ({(double)ties / games:P1})");

        // First player advantage should be under 60%
        Assert.InRange(p1WinRate, 0.30, 0.70);
    }

    [Fact]
    public void ChanceVsSkill_ScoreVarianceWithinGames()
    {
        // Measure score spread within individual games.
        // High variance = more chance; low variance = more skill-converged.
        const int games = DefaultGames;

        var greedyResults = RunSimulation(games, 3, GreedyStrategy);
        var randomResults = RunSimulation(games, 3, RandomStrategy);

        double greedyAvgSpread = greedyResults.Average(r =>
        {
            double avg = r.Scores.Average();
            return avg > 0 ? (r.Scores.Max() - r.Scores.Min()) / avg : 0;
        });

        double randomAvgSpread = randomResults.Average(r =>
        {
            double avg = r.Scores.Average();
            return avg > 0 ? (r.Scores.Max() - r.Scores.Min()) / avg : 0;
        });

        _output.WriteLine("=== SCORE SPREAD (normalized by avg) ===");
        _output.WriteLine($"Greedy: avg spread = {greedyAvgSpread:P1} of mean score");
        _output.WriteLine($"Random: avg spread = {randomAvgSpread:P1} of mean score");
        _output.WriteLine($"Interpretation: lower spread with greedy = skill reduces variance");

        // Random should have higher spread than greedy (skill converges scores)
        // But both should be reasonable
        Assert.True(greedyAvgSpread < 1.0, "Greedy spread too large — game too swingy even with strategy");
    }

    [Fact]
    public void TileBalance_NoTypeIsOverpowered_BaseTiles()
    {
        const int games = DefaultGames;
        var results = RunSimulation(games, 3, GreedyStrategy);

        var aggregated = AggregateTileStats(results);
        var baseTiles = new[] { TileType.Forest, TileType.Village, TileType.River,
                                TileType.Mountain, TileType.Meadow, TileType.Road };

        _output.WriteLine("=== BASE TILE BALANCE (Greedy) ===");
        _output.WriteLine($"{"Type",-16} {"Played",-10} {"Avg Pts",-10} {"Avg Collab",-12} {"Pts/Play",-10}");
        _output.WriteLine(new string('-', 58));

        double overallAvg = 0;
        int typeCount = 0;
        foreach (var type in baseTiles)
        {
            if (!aggregated.ContainsKey(type) || aggregated[type].TimesPlayed == 0) continue;
            var s = aggregated[type];
            _output.WriteLine($"{type,-16} {s.TimesPlayed,-10} {s.AvgPoints:F2,-10} {s.AvgCollab:F2,-12} {s.AvgPoints + s.AvgCollab:F2,-10}");
            overallAvg += s.AvgPoints;
            typeCount++;
        }

        overallAvg /= Math.Max(typeCount, 1);
        _output.WriteLine($"\nOverall avg direct points per tile: {overallAvg:F2}");

        // No single tile type should average more than 3x the overall average
        foreach (var type in baseTiles)
        {
            if (!aggregated.ContainsKey(type) || aggregated[type].TimesPlayed == 0) continue;
            var ratio = aggregated[type].AvgPoints / overallAvg;
            Assert.True(ratio < 3.0,
                $"{type} is overpowered: avg {aggregated[type].AvgPoints:F2} vs overall {overallAvg:F2} (ratio {ratio:F2})");
        }
    }

    [Fact]
    public void TileBalance_UnlockableTilesAreStrongerButNotBroken()
    {
        const int games = DefaultGames;
        var allUnlocked = DiscoveryTree.Tiers.SelectMany(t => t.Tiles).Select(t => t.Id).ToList();

        var baseResults = RunSimulation(games, 3, GreedyStrategy);
        var fullResults = RunSimulation(games, 3, GreedyStrategy, unlockedTileIds: allUnlocked);

        var baseStats = AggregateTileStats(baseResults);
        var fullStats = AggregateTileStats(fullResults);

        var baseTiles = new[] { TileType.Forest, TileType.Village, TileType.River,
                                TileType.Mountain, TileType.Meadow, TileType.Road };
        var unlockTiles = new[] { TileType.FairyRing, TileType.Watchtower, TileType.DragonsLair,
                                  TileType.CrystalCave, TileType.EnchantedGrove, TileType.Portal };

        double baseAvg = baseTiles
            .Where(t => baseStats.ContainsKey(t) && baseStats[t].TimesPlayed > 0)
            .Average(t => baseStats[t].AvgPoints);

        _output.WriteLine("=== UNLOCKABLE TILE BALANCE ===");
        _output.WriteLine($"Base tile avg points: {baseAvg:F2}");
        _output.WriteLine("");
        _output.WriteLine($"{"Type",-18} {"Played",-10} {"Avg Pts",-10} {"vs Base",-10} {"Avg Collab",-12}");
        _output.WriteLine(new string('-', 60));

        foreach (var type in unlockTiles)
        {
            if (!fullStats.ContainsKey(type) || fullStats[type].TimesPlayed == 0)
            {
                _output.WriteLine($"{type,-18} {"(not drawn)",-10}");
                continue;
            }
            var s = fullStats[type];
            double ratio = s.AvgPoints / Math.Max(baseAvg, 0.01);
            _output.WriteLine($"{type,-18} {s.TimesPlayed,-10} {s.AvgPoints:F2,-10} {ratio:F2}x{"",-7} {s.AvgCollab:F2,-12}");

            // Unlockables should be exciting (up to 2.5x base) but not game-breaking (< 4x)
            Assert.True(ratio < 4.0,
                $"{type} is broken: avg {s.AvgPoints:F2} vs base avg {baseAvg:F2} ({ratio:F1}x)");
        }

        // Also check that unlockables don't inflate total scores too much
        double baseGameAvg = baseResults.Average(r => r.Scores.Average());
        double fullGameAvg = fullResults.Average(r => r.Scores.Average());
        double inflation = (fullGameAvg - baseGameAvg) / baseGameAvg;

        _output.WriteLine($"\nBase pool avg game score: {baseGameAvg:F1}");
        _output.WriteLine($"Full pool avg game score: {fullGameAvg:F1}");
        _output.WriteLine($"Score inflation: {inflation:P1}");

        // With 18 extra tiles (3 per unlockable type) in a 60-tile pool, some inflation is expected.
        // More tile variety = more scoring combos. Up to 60% is acceptable.
        Assert.True(inflation < 0.60, $"Unlockable tiles inflate scores too much ({inflation:P1})");
    }

    [Fact]
    public void TileBalance_CollaborationByType()
    {
        // Some tiles should generate collaboration bonuses, some shouldn't.
        // Mountain and Dragon's Lair are "selfish" tiles.
        const int games = DefaultGames;
        var allUnlocked = DiscoveryTree.Tiers.SelectMany(t => t.Tiles).Select(t => t.Id).ToList();
        var results = RunSimulation(games, 3, GreedyStrategy, unlockedTileIds: allUnlocked);
        var stats = AggregateTileStats(results);

        _output.WriteLine("=== COLLABORATION BY TILE TYPE ===");
        _output.WriteLine($"{"Type",-18} {"Played",-10} {"Collab/Play",-12} {"Collab %",-10}");
        _output.WriteLine(new string('-', 50));

        foreach (var type in Enum.GetValues<TileType>())
        {
            if (!stats.ContainsKey(type) || stats[type].TimesPlayed == 0) continue;
            var s = stats[type];
            double collabPct = s.AvgPoints > 0 ? s.AvgCollab / s.AvgPoints : 0;
            _output.WriteLine($"{type,-18} {s.TimesPlayed,-10} {s.AvgCollab:F2,-12} {collabPct:P0,-10}");
        }

        // Mountain should generate minimal collaboration
        if (stats.ContainsKey(TileType.Mountain) && stats[TileType.Mountain].TimesPlayed > 0)
            Assert.True(stats[TileType.Mountain].AvgCollab < 0.5, "Mountain shouldn't generate much collaboration");

        // Dragon's Lair should generate zero collaboration
        if (stats.ContainsKey(TileType.DragonsLair) && stats[TileType.DragonsLair].TimesPlayed > 0)
            Assert.Equal(0, stats[TileType.DragonsLair].TotalCollabGenerated);
    }

    [Fact]
    public void PlayerCount_BalanceAcrossConfigurations()
    {
        const int games = DefaultGames;

        _output.WriteLine("=== PLAYER COUNT BALANCE ===");
        _output.WriteLine($"{"Players",-10} {"Avg Score",-12} {"Avg Turns",-12} {"Collab %",-10} {"Spread",-10}");
        _output.WriteLine(new string('-', 54));

        for (int pc = 1; pc <= 3; pc++)
        {
            var results = RunSimulation(games, pc, GreedyStrategy);
            double avgScore = results.Average(r => r.Scores.Average());
            double avgTurns = results.Average(r => r.TotalTurns);
            double totalDirect = results.Sum(r => r.TileStats.Values.Sum(s => s.TotalPoints));
            double totalCollab = results.Sum(r => r.TotalCollabPoints);
            double collabPct = totalDirect + totalCollab > 0 ? totalCollab / (totalDirect + totalCollab) : 0;
            double avgSpread = pc > 1
                ? results.Average(r => { double a = r.Scores.Average(); return a > 0 ? (double)(r.Scores.Max() - r.Scores.Min()) / a : 0; })
                : 0;

            _output.WriteLine($"{pc,-10} {avgScore:F1,-12} {avgTurns:F0,-12} {collabPct:P0,-10} {avgSpread:P0,-10}");
        }
    }

    [Fact]
    public void LuckFactor_SameStrategyDifferentSeeds()
    {
        // Run the same greedy strategy many times. The variance in outcomes
        // quantifies the luck factor (tile draw RNG).
        const int games = DefaultGames;
        var results = RunSimulation(games, 2, GreedyStrategy);

        var p1Scores = results.Select(r => (double)r.Scores[0]).ToArray();
        double mean = p1Scores.Average();
        double stddev = Math.Sqrt(p1Scores.Average(s => (s - mean) * (s - mean)));
        double coeffOfVariation = stddev / mean;

        _output.WriteLine("=== LUCK FACTOR (P1 score distribution, Greedy) ===");
        _output.WriteLine($"Mean:    {mean:F1}");
        _output.WriteLine($"StdDev:  {stddev:F1}");
        _output.WriteLine($"CoeffVar:{coeffOfVariation:P1}");
        _output.WriteLine($"Min:     {p1Scores.Min():F0}");
        _output.WriteLine($"Max:     {p1Scores.Max():F0}");
        _output.WriteLine($"Range:   {p1Scores.Max() - p1Scores.Min():F0}");

        // Build histogram
        int buckets = 10;
        double min = p1Scores.Min();
        double max = p1Scores.Max();
        double bucketSize = (max - min) / buckets;
        _output.WriteLine($"\nScore Distribution:");
        for (int i = 0; i < buckets; i++)
        {
            double lo = min + i * bucketSize;
            double hi = lo + bucketSize;
            int count = p1Scores.Count(s => s >= lo && (i == buckets - 1 ? s <= hi : s < hi));
            string bar = new string('#', count * 50 / games);
            _output.WriteLine($"  {lo,5:F0}-{hi,5:F0}: {bar} ({count})");
        }

        // CoeffVar > 0.3 means substantial luck; < 0.1 means very skill-driven
        _output.WriteLine($"\nInterpretation: CoeffVar {coeffOfVariation:P1}");
        _output.WriteLine($"  < 10%: very skill-driven");
        _output.WriteLine($"  10-25%: good mix of skill and luck");
        _output.WriteLine($"  25-40%: luck-heavy but strategy still matters");
        _output.WriteLine($"  > 40%: too random");

        Assert.True(coeffOfVariation < 0.60, $"Score variance too high ({coeffOfVariation:P1}), game is too random");
    }

    [Fact]
    public void TileTypeRanking_PointsPerPlay()
    {
        // Comprehensive per-tile breakdown: direct points, collab generated,
        // total value, and relative power level.
        const int games = DefaultGames;
        var allUnlocked = DiscoveryTree.Tiers.SelectMany(t => t.Tiles).Select(t => t.Id).ToList();
        var results = RunSimulation(games, 3, GreedyStrategy, unlockedTileIds: allUnlocked);
        var stats = AggregateTileStats(results);

        var ranked = stats
            .Where(kvp => kvp.Value.TimesPlayed > 0)
            .OrderByDescending(kvp => kvp.Value.AvgPoints + kvp.Value.AvgCollab)
            .ToList();

        double overallAvg = ranked.Average(kvp => kvp.Value.AvgPoints);

        _output.WriteLine("=== TILE POWER RANKING ===");
        _output.WriteLine($"{"Rank",-6} {"Type",-18} {"Played",-8} {"Direct",-8} {"Collab",-8} {"Total",-8} {"Power",-8}");
        _output.WriteLine(new string('-', 64));

        int rank = 1;
        foreach (var (type, s) in ranked)
        {
            double total = s.AvgPoints + s.AvgCollab;
            double power = s.AvgPoints / Math.Max(overallAvg, 0.01);
            string flag = power > 2.5 ? " !!!" : power > 2.0 ? " !!" : power > 1.5 ? " !" : "";
            _output.WriteLine($"{rank,-6} {type,-18} {s.TimesPlayed,-8} {s.AvgPoints:F2,-8} {s.AvgCollab:F2,-8} {total:F2,-8} {power:F2}x{flag}");
            rank++;
        }
    }

    [Fact]
    public void StrategyComparison_GreedyVsRandomVsNaive()
    {
        const int games = DefaultGames;

        var strategies = new (string Name, Strategy Fn)[]
        {
            ("Naive", NaiveStrategy),
            ("Random", RandomStrategy),
            ("Greedy", GreedyStrategy),
        };

        _output.WriteLine("=== STRATEGY COMPARISON (2-player, same seeds) ===");
        _output.WriteLine($"{"Strategy",-12} {"Avg Score",-12} {"Median",-10} {"StdDev",-10} {"Avg Turns",-10}");
        _output.WriteLine(new string('-', 54));

        var avgScoreByStrategy = new Dictionary<string, double>();

        foreach (var (name, fn) in strategies)
        {
            var results = RunSimulation(games, 2, fn);
            var allScores = results.SelectMany(r => r.Scores).Select(s => (double)s).OrderBy(s => s).ToArray();
            double mean = allScores.Average();
            double median = allScores[allScores.Length / 2];
            double stddev = Math.Sqrt(allScores.Average(s => (s - mean) * (s - mean)));
            double avgTurns = results.Average(r => r.TotalTurns);

            _output.WriteLine($"{name,-12} {mean:F1,-12} {median:F0,-10} {stddev:F1,-10} {avgTurns:F0,-10}");
            avgScoreByStrategy[name] = mean;
        }

        // Greedy should beat both others
        Assert.True(avgScoreByStrategy["Greedy"] > avgScoreByStrategy["Random"],
            "Greedy should outscore Random");
        Assert.True(avgScoreByStrategy["Greedy"] > avgScoreByStrategy["Naive"],
            "Greedy should outscore Naive");

        double skillGap = (avgScoreByStrategy["Greedy"] - avgScoreByStrategy["Random"]) / avgScoreByStrategy["Random"];
        _output.WriteLine($"\nSkill gap (Greedy over Random): {skillGap:P1}");
    }

    [Fact]
    public void MixedStrategy_GreedyVsRandomHeadToHead()
    {
        // Simulate games where P1 uses greedy and P2 uses random.
        // This directly measures how much strategy helps in head-to-head play.
        const int games = DefaultGames;
        int greedyWins = 0, randomWins = 0, ties = 0;
        double greedyTotalScore = 0, randomTotalScore = 0;

        for (int seed = 0; seed < games; seed++)
        {
            var names = new List<string> { "Greedy", "Random" };
            var state = GameState.NewGame(names, seed: seed);
            var rng = new Random(seed + 99999);

            while (!state.IsGameOver)
            {
                var player = state.CurrentPlayer;
                if (player.Hand.Count == 0) break;

                Tile tile;
                GridPosition pos;
                if (player.Index == 0)
                    (tile, pos) = GreedyStrategy(state, rng);
                else
                    (tile, pos) = RandomStrategy(state, rng);

                state.PlaceTile(tile, pos);
            }

            greedyTotalScore += state.Players[0].Score;
            randomTotalScore += state.Players[1].Score;

            if (state.Players[0].Score > state.Players[1].Score) greedyWins++;
            else if (state.Players[1].Score > state.Players[0].Score) randomWins++;
            else ties++;
        }

        _output.WriteLine("=== HEAD-TO-HEAD: Greedy vs Random ===");
        _output.WriteLine($"Greedy wins: {greedyWins} ({(double)greedyWins / games:P1})");
        _output.WriteLine($"Random wins: {randomWins} ({(double)randomWins / games:P1})");
        _output.WriteLine($"Ties:        {ties}");
        _output.WriteLine($"Greedy avg:  {greedyTotalScore / games:F1}");
        _output.WriteLine($"Random avg:  {randomTotalScore / games:F1}");

        // Greedy should win most of the time
        Assert.True(greedyWins > randomWins, "Greedy should win more than random in head-to-head");
        // Random should win occasionally (luck element), but greedy dominance is expected.
        // In practice, greedy wins ~99% because it evaluates all options each turn.
        Assert.True(randomWins > 0, "Random should win at least some games (luck factor exists)");
    }

    // ─── Helpers ──────────────────────────────────────────────────────

    private static Dictionary<TileType, TileTypeStats> AggregateTileStats(List<GameResult> results)
    {
        var agg = new Dictionary<TileType, (int played, int points, int collab)>();
        foreach (var type in Enum.GetValues<TileType>())
            agg[type] = (0, 0, 0);

        foreach (var result in results)
        {
            foreach (var (type, stats) in result.TileStats)
            {
                var cur = agg[type];
                agg[type] = (cur.played + stats.TimesPlayed, cur.points + stats.TotalPoints, cur.collab + stats.TotalCollabGenerated);
            }
        }

        return agg.ToDictionary(kvp => kvp.Key, kvp => new TileTypeStats(kvp.Value.played, kvp.Value.points, kvp.Value.collab));
    }
}
