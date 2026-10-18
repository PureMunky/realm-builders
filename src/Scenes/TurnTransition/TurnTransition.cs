using Godot;
using RealmBuilders.Core.Models;
using RealmBuilders.Core.Rules;

namespace RealmBuilders.Scenes;

public partial class TurnTransition : Control
{
    private Label _passLabel = null!;
    private Label _scoreLabel = null!;
    private Label _tapPrompt = null!;
    private Label _recapTitle = null!;
    private Label _tilePlacedLabel = null!;
    private Label _breakdownLabel = null!;
    private Label _weatherEffectLabel = null!;
    private Label _totalLabel = null!;
    private Label _collabLabel = null!;
    private Label _eventLabel = null!;
    private Label _bonusLabel = null!;
    private Label _weatherLabel = null!;
    private Label _standingLabel = null!;
    private Label _finalRoundLabel = null!;
    private Control _weatherOverlay = null!;

    public override void _Ready()
    {
        _passLabel = GetNode<Label>("%PassLabel");
        _scoreLabel = GetNode<Label>("%ScoreLabel");
        _tapPrompt = GetNode<Label>("%TapPrompt");
        _recapTitle = GetNode<Label>("%RecapTitle");
        _tilePlacedLabel = GetNode<Label>("%TilePlacedLabel");
        _breakdownLabel = GetNode<Label>("%BreakdownLabel");
        _weatherEffectLabel = GetNode<Label>("%WeatherEffectLabel");
        _totalLabel = GetNode<Label>("%TotalLabel");
        _collabLabel = GetNode<Label>("%CollabLabel");
        _eventLabel = GetNode<Label>("%EventLabel");
        _bonusLabel = GetNode<Label>("%BonusLabel");
        _weatherLabel = GetNode<Label>("%WeatherLabel");
        _weatherOverlay = GetNode<Control>("%WeatherOverlay");
        _standingLabel = GetNode<Label>("%StandingLabel");
        _finalRoundLabel = GetNode<Label>("%FinalRoundLabel");

        var game = GameManager.Instance.CurrentGame;
        if (game == null)
        {
            GameManager.Instance.GoToMainMenu();
            return;
        }

        var player = game.CurrentPlayer;
        var color = player.Index < TileColors.PlayerColors.Length
            ? TileColors.PlayerColors[player.Index]
            : Colors.White;

        // --- Previous player's recap ---
        var lastResult = GameManager.Instance.LastPlacementResult;

        if (lastResult != null && lastResult.PlacerIndex < game.Players.Count)
        {
            var lastPlacer = game.Players[lastResult.PlacerIndex].Name;
            _recapTitle.Text = $"{lastPlacer}'s Turn Recap";

            // Tile placed with colored name
            var tileColor = TileColors.GetTileColor(lastResult.PlacedType);
            _tilePlacedLabel.Text = $"Placed: {TileColors.GetTileName(lastResult.PlacedType)}";
            _tilePlacedLabel.AddThemeColorOverride("font_color", tileColor);

            // Score breakdown - base scoring lines
            var baseLines = new System.Collections.Generic.List<string>();
            var weatherLines = new System.Collections.Generic.List<string>();

            foreach (var item in lastResult.ScoreBreakdown)
            {
                string pointStr = item.Points >= 0 ? $"+{item.Points}" : $"{item.Points}";
                string line = $"  {item.Description}  {pointStr}";
                if (item.IsWeatherEffect)
                    weatherLines.Add(line);
                else
                    baseLines.Add(line);
            }

            _breakdownLabel.Text = baseLines.Count > 0 ? string.Join("\n", baseLines) : "";

            // Weather effects on scoring
            if (weatherLines.Count > 0)
            {
                string weatherName = GameEventInfo.GetWeatherName(lastResult.PlacementWeather);
                _weatherEffectLabel.Text = $"{weatherName} effects:\n{string.Join("\n", weatherLines)}";
            }
            else
            {
                _weatherEffectLabel.Text = "";
            }

            // Total
            _totalLabel.Text = $"Total: +{lastResult.Points}";
            _totalLabel.AddThemeColorOverride("font_color", new Color(1f, 1f, 1f));

            // Collaboration bonuses
            if (lastResult.CollaborationBonuses.Count > 0)
            {
                var collabLines = new System.Collections.Generic.List<string>();
                foreach (var (playerIndex, bonus) in lastResult.CollaborationBonuses)
                {
                    if (playerIndex >= 0 && playerIndex < game.Players.Count)
                        collabLines.Add($"  +{bonus} to {game.Players[playerIndex].Name}");
                }
                _collabLabel.Text = collabLines.Count > 0
                    ? $"Teamwork bonus (built on their tiles):\n{string.Join("\n", collabLines)}"
                    : "";
            }
            else
            {
                _collabLabel.Text = "";
            }

            // Triggered events
            if (lastResult.TriggeredEvents.Count > 0)
            {
                var eventLines = new System.Collections.Generic.List<string>();
                foreach (var evt in lastResult.TriggeredEvents)
                    eventLines.Add($"  {GameEventInfo.GetName(evt.Type)}");
                _eventLabel.Text = $"Events triggered:\n{string.Join("\n", eventLines)}";
            }
            else
            {
                _eventLabel.Text = "";
            }
        }
        else
        {
            _recapTitle.Text = "";
            _tilePlacedLabel.Text = "";
            _breakdownLabel.Text = "";
            _weatherEffectLabel.Text = "";
            _totalLabel.Text = "";
            _collabLabel.Text = "";
            _eventLabel.Text = "";
        }

        // --- Current player info ---
        _passLabel.Text = $"Pass to {player.Name}!";
        _passLabel.AddThemeColorOverride("font_color", color);

        _scoreLabel.Text = $"{player.Name} has {player.Score} points";

        // Points other players gave this player since their last turn
        _bonusLabel.Text = DescribeGains(game, player);
        _standingLabel.Text = DescribeStanding(game, player);

        if (game.IsFinalRound)
        {
            _finalRoundLabel.Text = $"Final round! Only {game.TilesRemaining} tiles left to play.";
            _finalRoundLabel.Visible = true;
        }
        else
        {
            _finalRoundLabel.Visible = false;
        }

        // --- Weather forecast ---
        var currentWeather = GameEventInfo.GetWeatherName(game.Weather.CurrentWeather);
        var nextWeather = GameEventInfo.GetWeatherName(game.Weather.NextWeather);
        int turnsLeft = game.Weather.TurnsUntilChange(game.TurnNumber);
        string when = turnsLeft == 1 ? "after this turn" : $"in {turnsLeft} turns";
        _weatherLabel.Text = $"Weather: {currentWeather} - {GameEventInfo.GetWeatherEffect(game.Weather.CurrentWeather)}\nNext: {nextWeather} {when}";

        _tapPrompt.Modulate = new Color(1, 1, 1, 0.6f);

        // --- Weather visual overlay ---
        BuildWeatherOverlay(game.Weather.CurrentWeather);
    }

    private static string DescribeGains(GameState game, Player player)
    {
        if (player.GainsSinceLastTurn.Count == 0) return "";

        int total = player.GainsSinceLastTurn.Sum(g => g.Points);
        var lines = player.GainsSinceLastTurn
            .GroupBy(g => (g.FromPlayerIndex, g.Reason))
            .Select(g =>
            {
                var from = game.Players[g.Key.FromPlayerIndex].Name;
                int pts = g.Sum(x => x.Points);
                // Teamwork comes from another player's build; events just happened on their turn
                return g.Key.Reason == "Teamwork"
                    ? $"  +{pts} teamwork from {from}"
                    : $"  +{pts} {g.Key.Reason} (on {from}'s turn)";
            });
        return $"While you waited, you gained +{total}!\n{string.Join("\n", lines)}";
    }

    private static string DescribeStanding(GameState game, Player player)
    {
        if (game.Players.Count < 2) return "";

        var leader = game.Players.OrderByDescending(p => p.Score).First();
        int best = leader.Score;
        int bestOther = game.Players.Where(p => p != player).Max(p => p.Score);

        if (player.Score > bestOther)
            return $"You're in the lead by {player.Score - bestOther}!";
        if (player.Score == best)
            return best == 0 ? "Everyone is tied - let's build!" : "You're tied for the lead!";
        return $"{best - player.Score} behind {leader.Name} - you can catch up!";
    }

    private void BuildWeatherOverlay(WeatherType weather)
    {
        // Clear any existing overlay children
        foreach (var child in _weatherOverlay.GetChildren())
            child.QueueFree();

        switch (weather)
        {
            case WeatherType.ClearSkies:
                AddSunshineOverlay();
                break;
            case WeatherType.Rain:
                AddRainOverlay();
                break;
            case WeatherType.Fog:
                AddFogOverlay();
                break;
            case WeatherType.Storm:
                AddStormOverlay();
                break;
            case WeatherType.EnchantedWind:
                AddEnchantedWindOverlay();
                break;
        }
    }

    private void AddSunshineOverlay()
    {
        // Warm golden gradient at top
        var sunGlow = new ColorRect();
        sunGlow.SetAnchorsPreset(LayoutPreset.TopWide);
        sunGlow.CustomMinimumSize = new Vector2(0, 200);
        sunGlow.Color = new Color(1.0f, 0.9f, 0.4f, 0.08f);
        sunGlow.MouseFilter = MouseFilterEnum.Ignore;
        _weatherOverlay.AddChild(sunGlow);

        // Sun circle in top-right
        var sun = new ColorRect();
        sun.CustomMinimumSize = new Vector2(80, 80);
        sun.Position = new Vector2(GetViewportRect().Size.X - 120, 40);
        sun.Color = new Color(1.0f, 0.92f, 0.3f, 0.15f);
        sun.MouseFilter = MouseFilterEnum.Ignore;
        _weatherOverlay.AddChild(sun);

        // Subtle warm tint on entire screen
        var warmTint = new ColorRect();
        warmTint.SetAnchorsPreset(LayoutPreset.FullRect);
        warmTint.Color = new Color(1.0f, 0.95f, 0.7f, 0.04f);
        warmTint.MouseFilter = MouseFilterEnum.Ignore;
        _weatherOverlay.AddChild(warmTint);
    }

    private void AddRainOverlay()
    {
        // Dark blue-ish tint
        var tint = new ColorRect();
        tint.SetAnchorsPreset(LayoutPreset.FullRect);
        tint.Color = new Color(0.3f, 0.4f, 0.6f, 0.08f);
        tint.MouseFilter = MouseFilterEnum.Ignore;
        _weatherOverlay.AddChild(tint);

        // Rain streaks - several thin semi-transparent lines
        var rng = new RandomNumberGenerator();
        rng.Seed = 42; // Deterministic for consistent look
        for (int i = 0; i < 40; i++)
        {
            var streak = new ColorRect();
            float x = rng.RandfRange(0, GetViewportRect().Size.X);
            float y = rng.RandfRange(0, GetViewportRect().Size.Y);
            streak.Position = new Vector2(x, y);
            streak.CustomMinimumSize = new Vector2(2, rng.RandfRange(20, 50));
            streak.Rotation = 0.15f; // Slight angle
            streak.Color = new Color(0.5f, 0.6f, 0.85f, rng.RandfRange(0.08f, 0.2f));
            streak.MouseFilter = MouseFilterEnum.Ignore;
            _weatherOverlay.AddChild(streak);
        }
    }

    private void AddFogOverlay()
    {
        // Multiple translucent cloud bands across the screen
        var rng = new RandomNumberGenerator();
        rng.Seed = 99;
        for (int i = 0; i < 6; i++)
        {
            var cloud = new ColorRect();
            float y = rng.RandfRange(0, GetViewportRect().Size.Y);
            cloud.Position = new Vector2(-20, y);
            float width = GetViewportRect().Size.X + 40;
            float height = rng.RandfRange(60, 140);
            cloud.CustomMinimumSize = new Vector2(width, height);
            cloud.Color = new Color(0.7f, 0.72f, 0.78f, rng.RandfRange(0.04f, 0.1f));
            cloud.MouseFilter = MouseFilterEnum.Ignore;
            _weatherOverlay.AddChild(cloud);
        }

        // Overall misty tint
        var tint = new ColorRect();
        tint.SetAnchorsPreset(LayoutPreset.FullRect);
        tint.Color = new Color(0.6f, 0.65f, 0.72f, 0.06f);
        tint.MouseFilter = MouseFilterEnum.Ignore;
        _weatherOverlay.AddChild(tint);
    }

    private void AddStormOverlay()
    {
        // Dark dramatic tint
        var tint = new ColorRect();
        tint.SetAnchorsPreset(LayoutPreset.FullRect);
        tint.Color = new Color(0.15f, 0.1f, 0.2f, 0.12f);
        tint.MouseFilter = MouseFilterEnum.Ignore;
        _weatherOverlay.AddChild(tint);

        // Lightning bolt shapes - bright flashes
        var rng = new RandomNumberGenerator();
        rng.Seed = 77;
        for (int i = 0; i < 3; i++)
        {
            var bolt = new ColorRect();
            float x = rng.RandfRange(50, GetViewportRect().Size.X - 50);
            bolt.Position = new Vector2(x, rng.RandfRange(0, 100));
            bolt.CustomMinimumSize = new Vector2(3, rng.RandfRange(80, 200));
            bolt.Rotation = rng.RandfRange(-0.3f, 0.3f);
            bolt.Color = new Color(0.85f, 0.8f, 1.0f, rng.RandfRange(0.06f, 0.15f));
            bolt.MouseFilter = MouseFilterEnum.Ignore;
            _weatherOverlay.AddChild(bolt);
        }

        // Dark storm clouds at top
        for (int i = 0; i < 4; i++)
        {
            var cloud = new ColorRect();
            cloud.Position = new Vector2(rng.RandfRange(-30, GetViewportRect().Size.X * 0.7f), rng.RandfRange(-20, 60));
            cloud.CustomMinimumSize = new Vector2(rng.RandfRange(150, 300), rng.RandfRange(40, 80));
            cloud.Color = new Color(0.2f, 0.15f, 0.25f, rng.RandfRange(0.08f, 0.15f));
            cloud.MouseFilter = MouseFilterEnum.Ignore;
            _weatherOverlay.AddChild(cloud);
        }
    }

    private void AddEnchantedWindOverlay()
    {
        // Magical sparkle particles - small bright dots
        var rng = new RandomNumberGenerator();
        rng.Seed = 55;
        for (int i = 0; i < 25; i++)
        {
            var sparkle = new ColorRect();
            float x = rng.RandfRange(0, GetViewportRect().Size.X);
            float y = rng.RandfRange(0, GetViewportRect().Size.Y);
            sparkle.Position = new Vector2(x, y);
            float size = rng.RandfRange(2, 5);
            sparkle.CustomMinimumSize = new Vector2(size, size);
            sparkle.Color = new Color(
                rng.RandfRange(0.6f, 1.0f),
                rng.RandfRange(0.7f, 1.0f),
                rng.RandfRange(0.8f, 1.0f),
                rng.RandfRange(0.1f, 0.25f));
            sparkle.MouseFilter = MouseFilterEnum.Ignore;
            _weatherOverlay.AddChild(sparkle);
        }

        // Subtle magical tint
        var tint = new ColorRect();
        tint.SetAnchorsPreset(LayoutPreset.FullRect);
        tint.Color = new Color(0.5f, 0.7f, 0.9f, 0.04f);
        tint.MouseFilter = MouseFilterEnum.Ignore;
        _weatherOverlay.AddChild(tint);

        // Wind streaks - diagonal lines
        for (int i = 0; i < 8; i++)
        {
            var streak = new ColorRect();
            float x = rng.RandfRange(0, GetViewportRect().Size.X);
            float y = rng.RandfRange(0, GetViewportRect().Size.Y);
            streak.Position = new Vector2(x, y);
            streak.CustomMinimumSize = new Vector2(rng.RandfRange(40, 100), 1);
            streak.Rotation = -0.4f;
            streak.Color = new Color(0.7f, 0.85f, 1.0f, rng.RandfRange(0.06f, 0.12f));
            streak.MouseFilter = MouseFilterEnum.Ignore;
            _weatherOverlay.AddChild(streak);
        }
    }

    private void OnTapAnywhere()
    {
        GameManager.Instance.GoToGameBoard();
    }
}
