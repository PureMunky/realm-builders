using Godot;
using RealmBuilders.Core.Models;

namespace RealmBuilders.Scenes;

public partial class ScoreBoard : PanelContainer
{
    private HBoxContainer _hbox = null!;
    private readonly System.Collections.Generic.List<Label> _scoreLabels = new();

    public override void _Ready()
    {
        _hbox = GetNode<HBoxContainer>("HBox");
    }

    public void Setup(System.Collections.Generic.List<Player> players)
    {
        foreach (var child in _hbox.GetChildren())
            child.QueueFree();
        _scoreLabels.Clear();

        foreach (var player in players)
        {
            var label = new Label();
            int colorIndex = player.Index < TileColors.PlayerColors.Length ? player.Index : 0;
            label.AddThemeColorOverride("font_color", TileColors.PlayerColors[colorIndex]);
            _hbox.AddChild(label);
            _scoreLabels.Add(label);
        }

        UpdateScores(players);
    }

    public void UpdateScores(System.Collections.Generic.List<Player> players)
    {
        for (int i = 0; i < players.Count && i < _scoreLabels.Count; i++)
        {
            _scoreLabels[i].Text = $"{players[i].Name}: {players[i].Score}";
        }
    }
}
