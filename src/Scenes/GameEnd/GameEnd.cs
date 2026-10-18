using Godot;
using RealmBuilders.Core.Progression;

namespace RealmBuilders.Scenes;

public partial class GameEnd : Control
{
    private Label _title = null!;
    private VBoxContainer _rankingsBox = null!;
    private Label _teamworkLabel = null!;
    private Label _awardsTitle = null!;
    private VBoxContainer _awardsBox = null!;
    private Label _unlocksTitle = null!;
    private VBoxContainer _unlocksBox = null!;

    public override void _Ready()
    {
        _title = GetNode<Label>("%Title");
        _rankingsBox = GetNode<VBoxContainer>("%RankingsBox");
        _teamworkLabel = GetNode<Label>("%TeamworkLabel");
        _awardsTitle = GetNode<Label>("%AwardsTitle");
        _awardsBox = GetNode<VBoxContainer>("%AwardsBox");
        _unlocksTitle = GetNode<Label>("%UnlocksTitle");
        _unlocksBox = GetNode<VBoxContainer>("%UnlocksBox");

        var game = GameManager.Instance.CurrentGame;
        if (game == null)
        {
            GameManager.Instance.GoToMainMenu();
            return;
        }

        // Calculate stars
        var starAwards = StarCalculator.CalculateStars(game.Players);

        // Capture previous star counts BEFORE awarding
        var previousStarCounts = new Dictionary<string, int>();
        foreach (var player in game.Players)
        {
            var profile = GameManager.Instance.Profiles.Find(p => p.Name == player.Name);
            previousStarCounts[player.Name] = profile?.TotalStars ?? 0;
        }

        // Award stars (updates profiles, saves, deletes game save)
        GameManager.Instance.AwardStars(starAwards);

        // Display rankings sorted by score
        var ranked = game.Players.OrderByDescending(p => p.Score).ToList();
        _title.Text = TitleFor(ranked);
        int displayRank = 1;
        for (int i = 0; i < ranked.Count; i++)
        {
            if (i > 0 && ranked[i].Score != ranked[i - 1].Score)
                displayRank = i + 1;

            var player = ranked[i];
            var stars = starAwards[player.Index];
            var color = player.Index < TileColors.PlayerColors.Length
                ? TileColors.PlayerColors[player.Index]
                : Colors.White;

            var starText = new string('\u2605', stars);
            var label = new Label();
            label.Text = $"#{displayRank}  {player.Name} \u2014 {player.Score} pts  {starText}";
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.AddThemeColorOverride("font_color", color);
            label.AddThemeFontSizeOverride("font_size", displayRank == 1 ? 24 : 18);
            _rankingsBox.AddChild(label);
        }

        if (game.Players.Count > 1 && game.TotalTeamworkPoints > 0)
            _teamworkLabel.Text = $"Together you shared {game.TotalTeamworkPoints} teamwork points!";
        else
            _teamworkLabel.Visible = false;

        ShowAwards(game);

        // Check for new unlocks across all players
        var allNewUnlocks = new List<UnlockableTile>();
        foreach (var player in game.Players)
        {
            var profile = GameManager.Instance.Profiles.Find(p => p.Name == player.Name);
            if (profile == null) continue;

            var previousStars = previousStarCounts[player.Name];
            var newUnlocks = DiscoveryTree.GetNewUnlocks(previousStars, profile.TotalStars);
            foreach (var unlock in newUnlocks)
            {
                if (!allNewUnlocks.Any(u => u.Id == unlock.Id))
                    allNewUnlocks.Add(unlock);
            }
        }

        // Display unlocks if any
        if (allNewUnlocks.Count > 0)
        {
            _unlocksTitle.Visible = true;
            foreach (var unlock in allNewUnlocks)
            {
                var nameLabel = new Label();
                nameLabel.Text = $"\u2728 {unlock.Name}";
                nameLabel.HorizontalAlignment = HorizontalAlignment.Center;
                _unlocksBox.AddChild(nameLabel);

                var descLabel = new Label();
                descLabel.Text = unlock.Description;
                descLabel.HorizontalAlignment = HorizontalAlignment.Center;
                descLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                descLabel.Modulate = new Color(1, 1, 1, 0.6f);
                descLabel.AddThemeFontSizeOverride("font_size", 12);
                _unlocksBox.AddChild(descLabel);
            }
        }
    }

    private static string TitleFor(List<Core.Models.Player> ranked)
    {
        if (ranked.Count == 1)
            return $"Final score: {ranked[0].Score}!";
        if (ranked[0].Score == ranked[1].Score)
            return "It's a tie!";
        return $"{ranked[0].Name} wins!";
    }

    private void ShowAwards(Core.Models.GameState game)
    {
        var awards = GameAwards.Calculate(game.Players);
        _awardsTitle.Visible = awards.Count > 0;

        foreach (var award in awards)
        {
            var names = string.Join(" & ", award.PlayerIndices.Select(i => game.Players[i].Name));
            var color = award.PlayerIndices.Count == 1 && award.PlayerIndices[0] < TileColors.PlayerColors.Length
                ? TileColors.PlayerColors[award.PlayerIndices[0]]
                : Colors.White;

            var nameLabel = new Label();
            nameLabel.Text = $"{award.Title}: {names}";
            nameLabel.HorizontalAlignment = HorizontalAlignment.Center;
            nameLabel.AddThemeColorOverride("font_color", color);
            _awardsBox.AddChild(nameLabel);

            var descLabel = new Label();
            descLabel.Text = award.Description;
            descLabel.HorizontalAlignment = HorizontalAlignment.Center;
            descLabel.Modulate = new Color(1, 1, 1, 0.6f);
            descLabel.AddThemeFontSizeOverride("font_size", 13);
            _awardsBox.AddChild(descLabel);
        }
    }

    private void OnPlayAgainPressed()
    {
        GetTree().ChangeSceneToFile("res://src/Scenes/PlayerSetup/PlayerSetup.tscn");
    }

    private void OnMainMenuPressed()
    {
        GameManager.Instance.GoToMainMenu();
    }
}
