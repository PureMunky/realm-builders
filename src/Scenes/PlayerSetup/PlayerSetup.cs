using Godot;
using RealmBuilders.Core.Progression;

namespace RealmBuilders.Scenes;

public partial class PlayerSetup : Control
{
    private int _playerCount = 2;

    private Button _onePlayerBtn = null!;
    private Button _twoPlayersBtn = null!;
    private Button _threePlayersBtn = null!;
    private Button _fourPlayersBtn = null!;
    private VBoxContainer _slotsBox = null!;
    private Button _startBtn = null!;

    // Selected profiles per slot (null = not selected)
    private readonly PlayerProfile?[] _selectedProfiles = new PlayerProfile?[4];
    private readonly Button[] _slotButtons = new Button[4];
    private readonly Label[] _slotInfoLabels = new Label[4];

    // Profile picker overlay
    private PanelContainer _pickerOverlay = null!;
    private VBoxContainer _pickerList = null!;
    private int _pickingForSlot = -1;

    // New profile overlay
    private PanelContainer _newProfileOverlay = null!;
    private LineEdit _newProfileName = null!;

    public override void _Ready()
    {
        _onePlayerBtn = GetNode<Button>("%OnePlayer");
        _twoPlayersBtn = GetNode<Button>("%TwoPlayers");
        _threePlayersBtn = GetNode<Button>("%ThreePlayers");
        _fourPlayersBtn = GetNode<Button>("%FourPlayers");
        _slotsBox = GetNode<VBoxContainer>("%SlotsBox");
        _startBtn = GetNode<Button>("%StartBtn");
        _pickerOverlay = GetNode<PanelContainer>("%PickerOverlay");
        _pickerList = GetNode<VBoxContainer>("%PickerList");
        _newProfileOverlay = GetNode<PanelContainer>("%NewProfileOverlay");
        _newProfileName = GetNode<LineEdit>("%NewProfileName");

        _pickerOverlay.Visible = false;
        _newProfileOverlay.Visible = false;

        BuildSlots();
        UpdateUI();
    }

    private void BuildSlots()
    {
        foreach (var child in _slotsBox.GetChildren())
            child.QueueFree();

        var colors = TileColors.PlayerColors;

        for (int i = 0; i < 4; i++)
        {
            var hbox = new HBoxContainer();
            hbox.SetAnchorsPreset(LayoutPreset.TopWide);
            _slotsBox.AddChild(hbox);

            var label = new Label();
            label.Text = $"P{i + 1}:";
            label.CustomMinimumSize = new Vector2(50, 0);
            if (i < colors.Length)
                label.AddThemeColorOverride("font_color", colors[i]);
            label.AddThemeFontSizeOverride("font_size", 20);
            hbox.AddChild(label);

            var btn = new Button();
            btn.Text = "Select Profile...";
            btn.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            btn.CustomMinimumSize = new Vector2(0, 56);
            int slot = i;
            btn.Pressed += () => OpenPicker(slot);
            hbox.AddChild(btn);
            _slotButtons[i] = btn;

            var info = new Label();
            info.Text = "";
            info.AddThemeFontSizeOverride("font_size", 14);
            info.Modulate = new Color(1, 1, 1, 0.5f);
            _slotsBox.AddChild(info);
            _slotInfoLabels[i] = info;
        }
    }

    private void UpdateUI()
    {
        for (int i = 0; i < 4; i++)
        {
            bool visible = i < _playerCount;
            _slotButtons[i].GetParent<HBoxContainer>().Visible = visible;
            _slotInfoLabels[i].Visible = visible;

            if (_selectedProfiles[i] != null)
            {
                var p = _selectedProfiles[i]!;
                _slotButtons[i].Text = p.Name;
                _slotInfoLabels[i].Text = $"   {p.TotalStars} stars  |  {p.GamesPlayed} games  |  {p.UnlockedTileIds.Count} unlocks";
            }
            else
            {
                _slotButtons[i].Text = "Select Profile...";
                _slotInfoLabels[i].Text = "";
            }

            // Clear profiles for hidden slots
            if (!visible)
                _selectedProfiles[i] = null;
        }

        // Enable start only if all visible slots have profiles
        bool allSelected = true;
        for (int i = 0; i < _playerCount; i++)
        {
            if (_selectedProfiles[i] == null) { allSelected = false; break; }
        }
        _startBtn.Disabled = !allSelected;
    }

    private void OpenPicker(int slot)
    {
        _pickingForSlot = slot;
        _pickerOverlay.Visible = true;

        foreach (var child in _pickerList.GetChildren())
            child.QueueFree();

        // List existing profiles (excluding already-selected ones)
        var selectedNames = new System.Collections.Generic.HashSet<string>();
        for (int i = 0; i < _playerCount; i++)
        {
            if (i != slot && _selectedProfiles[i] != null)
                selectedNames.Add(_selectedProfiles[i]!.Name);
        }

        foreach (var profile in GameManager.Instance.Profiles)
        {
            if (selectedNames.Contains(profile.Name)) continue;

            var btn = new Button();
            btn.Text = $"{profile.Name}  ({profile.TotalStars} stars, {profile.GamesPlayed} games)";
            btn.CustomMinimumSize = new Vector2(0, 52);
            var p = profile;
            btn.Pressed += () => SelectProfile(p);
            _pickerList.AddChild(btn);
        }

        // "Create New" button
        var newBtn = new Button();
        newBtn.Text = "+ Create New Profile";
        newBtn.CustomMinimumSize = new Vector2(0, 52);
        newBtn.Pressed += () =>
        {
            _pickerOverlay.Visible = false;
            _newProfileOverlay.Visible = true;
            _newProfileName.Text = "";
            _newProfileName.GrabFocus();
        };
        _pickerList.AddChild(newBtn);

        // Cancel button
        var cancelBtn = new Button();
        cancelBtn.Text = "Cancel";
        cancelBtn.CustomMinimumSize = new Vector2(0, 44);
        cancelBtn.Pressed += () => _pickerOverlay.Visible = false;
        _pickerList.AddChild(cancelBtn);
    }

    private void SelectProfile(PlayerProfile profile)
    {
        _selectedProfiles[_pickingForSlot] = profile;
        _pickerOverlay.Visible = false;
        UpdateUI();
    }

    private void OnCreateProfileConfirm()
    {
        var name = _newProfileName.Text.Trim();
        if (string.IsNullOrEmpty(name)) return;

        // Check for duplicates
        if (GameManager.Instance.Profiles.Exists(p => p.Name == name))
        {
            _newProfileName.PlaceholderText = "Name already exists!";
            _newProfileName.Text = "";
            return;
        }

        var profile = GameManager.Instance.CreateProfile(name);
        _selectedProfiles[_pickingForSlot] = profile;
        _newProfileOverlay.Visible = false;
        UpdateUI();
    }

    private void OnCreateProfileCancel()
    {
        _newProfileOverlay.Visible = false;
    }

    private void OnPlayerCountChanged(int count)
    {
        _playerCount = count;
        _onePlayerBtn.ButtonPressed = count == 1;
        _twoPlayersBtn.ButtonPressed = count == 2;
        _threePlayersBtn.ButtonPressed = count == 3;
        _fourPlayersBtn.ButtonPressed = count == 4;
        UpdateUI();
    }

    private void OnStartPressed()
    {
        var names = new System.Collections.Generic.List<string>();
        for (int i = 0; i < _playerCount; i++)
        {
            if (_selectedProfiles[i] == null) return;
            names.Add(_selectedProfiles[i]!.Name);
        }

        GameManager.Instance.StartNewGame(names);
    }

    private void OnBackPressed()
    {
        GameManager.Instance.GoToMainMenu();
    }
}
