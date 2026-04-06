using RealmBuilders.Core.Models;
using RealmBuilders.Core.Progression;
using Xunit;

namespace RealmBuilders.Tests;

public class StarCalculatorTests
{
    [Fact]
    public void SoloPlayer_GetsOneStar()
    {
        var players = new List<Player> { new("Alice", 0) { Score = 50 } };
        var stars = StarCalculator.CalculateStars(players);
        Assert.Equal(1, stars[0]);
    }

    [Fact]
    public void TwoPlayers_WinnerGetsThree_LoserGetsTwo()
    {
        var players = new List<Player>
        {
            new("Alice", 0) { Score = 50 },
            new("Bob", 1) { Score = 30 }
        };
        var stars = StarCalculator.CalculateStars(players);
        Assert.Equal(3, stars[0]);
        Assert.Equal(2, stars[1]);
    }

    [Fact]
    public void ThreePlayers_CorrectStarDistribution()
    {
        var players = new List<Player>
        {
            new("Alice", 0) { Score = 50 },
            new("Bob", 1) { Score = 30 },
            new("Charlie", 2) { Score = 20 }
        };
        var stars = StarCalculator.CalculateStars(players);
        Assert.Equal(3, stars[0]);
        Assert.Equal(2, stars[1]);
        Assert.Equal(1, stars[2]);
    }

    [Fact]
    public void TiedPlayers_GetSameStars()
    {
        var players = new List<Player>
        {
            new("Alice", 0) { Score = 50 },
            new("Bob", 1) { Score = 50 },
            new("Charlie", 2) { Score = 20 }
        };
        var stars = StarCalculator.CalculateStars(players);
        Assert.Equal(3, stars[0]); // tied first
        Assert.Equal(3, stars[1]); // tied first
        Assert.Equal(1, stars[2]); // third
    }

    [Fact]
    public void AllTied_AllGetThreeStars()
    {
        var players = new List<Player>
        {
            new("Alice", 0) { Score = 30 },
            new("Bob", 1) { Score = 30 },
            new("Charlie", 2) { Score = 30 }
        };
        var stars = StarCalculator.CalculateStars(players);
        Assert.Equal(3, stars[0]);
        Assert.Equal(3, stars[1]);
        Assert.Equal(3, stars[2]);
    }

    [Fact]
    public void EmptyPlayerList_ReturnsEmpty()
    {
        var stars = StarCalculator.CalculateStars(new List<Player>());
        Assert.Empty(stars);
    }
}
