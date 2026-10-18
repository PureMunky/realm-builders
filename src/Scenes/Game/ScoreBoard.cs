using Godot;
using RealmBuilders.Core.Models;

namespace RealmBuilders.Scenes;

public partial class ScoreBoard : PanelContainer
{
    private HBoxContainer _hbox = null!;
    private readonly System.Collections.Generic.List<Label> _scoreLabels = new();
    private readonly System.Collections.Generic.List<PanelContainer> _slots = new();
    private readonly System.Collections.Generic.List<int> _lastScores = new();

    public override void _Ready()
    {
        _hbox = GetNode<HBoxContainer>("HBox");
    }

    public void Setup(System.Collections.Generic.List<Player> players)
    {
        foreach (var child in _hbox.GetChildren())
            child.QueueFree();
        _scoreLabels.Clear();
        _slots.Clear();
        _lastScores.Clear();

        foreach (var player in players)
        {
            var slot = new PanelContainer();
            slot.MouseFilter = MouseFilterEnum.Ignore;
            _hbox.AddChild(slot);
            _slots.Add(slot);

            var label = new Label();
            int colorIndex = player.Index < TileColors.PlayerColors.Length ? player.Index : 0;
            label.AddThemeColorOverride("font_color", TileColors.PlayerColors[colorIndex]);
            label.AddThemeFontSizeOverride("font_size", 18);
            slot.AddChild(label);
            _scoreLabels.Add(label);
            _lastScores.Add(player.Score);
        }

        UpdateScores(players);
    }

    /// <summary>Underlines whose turn it is, in their color.</summary>
    public void SetCurrentPlayer(int playerIndex)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            var style = new StyleBoxFlat();
            style.ContentMarginLeft = 8;
            style.ContentMarginRight = 8;
            style.ContentMarginTop = 2;
            style.ContentMarginBottom = 2;
            if (i == playerIndex)
            {
                var color = i < TileColors.PlayerColors.Length ? TileColors.PlayerColors[i] : Colors.White;
                style.BgColor = color with { A = 0.18f };
                style.BorderColor = color;
                style.BorderWidthBottom = 4;
                style.SetCornerRadiusAll(6);
            }
            else
            {
                style.BgColor = Colors.Transparent;
            }
            _slots[i].AddThemeStyleboxOverride("panel", style);
        }
    }

    public void UpdateScores(System.Collections.Generic.List<Player> players)
    {
        int top = players.Count > 0 ? players.Max(p => p.Score) : 0;
        bool showLeader = players.Count > 1 && top > 0;

        for (int i = 0; i < players.Count && i < _scoreLabels.Count; i++)
        {
            string crown = showLeader && players[i].Score == top ? " ★" : "";
            _scoreLabels[i].Text = $"{players[i].Name}: {players[i].Score}{crown}";

            // Flash the score when it goes up so everyone notices who gained points
            if (players[i].Score > _lastScores[i])
            {
                _scoreLabels[i].Modulate = new Color(2f, 2f, 2f);
                var tween = _scoreLabels[i].CreateTween();
                tween.TweenProperty(_scoreLabels[i], "modulate", Colors.White, 0.8f);
            }
            _lastScores[i] = players[i].Score;
        }
    }
}
