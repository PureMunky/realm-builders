using Godot;
using RealmBuilders.Core.Models;

namespace RealmBuilders.Scenes;

public partial class HandPanel : PanelContainer
{
    [Signal]
    public delegate void TileSelectedEventHandler(int handIndex);

    private HBoxContainer _hbox = null!;
    private Label _playerLabel = null!;
    private PackedScene _tileDisplayScene = null!;

    private int _selectedIndex = -1;
    private bool _locked;
    private readonly System.Collections.Generic.List<TileDisplay> _tileDisplays = new();

    public int SelectedIndex => _selectedIndex;
    public Core.Models.Tile? SelectedTile { get; private set; }

    public override void _Ready()
    {
        _hbox = GetNode<HBoxContainer>("HBox");
        _playerLabel = GetNode<Label>("PlayerLabel");
        _tileDisplayScene = GD.Load<PackedScene>("res://src/Scenes/Game/TileDisplay.tscn");
    }

    public void ShowHand(Player player)
    {
        // Clear previous tiles
        foreach (var child in _hbox.GetChildren())
            child.QueueFree();
        _tileDisplays.Clear();
        _selectedIndex = -1;
        SelectedTile = null;
        SetLocked(false);

        _playerLabel.Text = $"{player.Name}'s tiles";

        int colorIndex = player.Index < TileColors.PlayerColors.Length ? player.Index : 0;
        _playerLabel.AddThemeColorOverride("font_color", TileColors.PlayerColors[colorIndex]);

        for (int i = 0; i < player.Hand.Count; i++)
        {
            var tile = player.Hand[i];
            var display = _tileDisplayScene.Instantiate<TileDisplay>();
            display.CustomMinimumSize = new Vector2(140, 140);
            _hbox.AddChild(display);
            display.Setup(tile.Type, tile.OwnerIndex);

            int index = i; // capture for lambda
            display.GuiInput += (inputEvent) => OnTileInput(inputEvent, index);
            _tileDisplays.Add(display);
        }
    }

    private void OnTileInput(InputEvent inputEvent, int index)
    {
        if (_locked) return;
        if (inputEvent is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            SelectTile(index);
        }
    }

    /// <summary>Dims the hand and ignores taps (used after a tile has been placed this turn).</summary>
    public void SetLocked(bool locked)
    {
        _locked = locked;
        _hbox.Modulate = locked ? new Color(1, 1, 1, 0.35f) : Colors.White;
    }

    private void SelectTile(int index)
    {
        if (index == _selectedIndex)
        {
            ClearSelection();
            EmitSignal(SignalName.TileSelected, -1);
            return;
        }

        // Deselect previous
        if (_selectedIndex >= 0 && _selectedIndex < _tileDisplays.Count)
            _tileDisplays[_selectedIndex].SetHighlight(false);

        _selectedIndex = index;
        _tileDisplays[index].SetHighlight(true);

        // Haptic feedback
        try { Input.VibrateHandheld(15); } catch { /* no permission */ }

        // Get the actual tile from game state
        var game = GameManager.Instance.CurrentGame;
        if (game != null && index < game.CurrentPlayer.Hand.Count)
        {
            SelectedTile = game.CurrentPlayer.Hand[index];
        }

        EmitSignal(SignalName.TileSelected, index);
    }

    public void ClearSelection()
    {
        if (_selectedIndex >= 0 && _selectedIndex < _tileDisplays.Count)
            _tileDisplays[_selectedIndex].SetHighlight(false);
        _selectedIndex = -1;
        SelectedTile = null;
    }
}
