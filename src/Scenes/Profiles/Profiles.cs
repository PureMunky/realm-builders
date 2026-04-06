using Godot;
using RealmBuilders.Core.Progression;

namespace RealmBuilders.Scenes;

public partial class Profiles : Control
{
    private VBoxContainer _profileList = null!;
    private VBoxContainer _detailBox = null!;
    private Label _detailTitle = null!;
    private VBoxContainer _treeBox = null!;

    // Rename overlay
    private PanelContainer _renameOverlay = null!;
    private LineEdit _renameInput = null!;

    // Delete confirmation overlay
    private PanelContainer _deleteOverlay = null!;
    private Label _deleteLabel = null!;

    // Create overlay
    private PanelContainer _createOverlay = null!;
    private LineEdit _createInput = null!;

    private PlayerProfile? _activeProfile;

    public override void _Ready()
    {
        _profileList = GetNode<VBoxContainer>("%ProfileList");
        _detailBox = GetNode<VBoxContainer>("%DetailBox");
        _detailTitle = GetNode<Label>("%DetailTitle");
        _treeBox = GetNode<VBoxContainer>("%TreeBox");
        _renameOverlay = GetNode<PanelContainer>("%RenameOverlay");
        _renameInput = GetNode<LineEdit>("%RenameInput");
        _deleteOverlay = GetNode<PanelContainer>("%DeleteOverlay");
        _deleteLabel = GetNode<Label>("%DeleteLabel");
        _createOverlay = GetNode<PanelContainer>("%CreateOverlay");
        _createInput = GetNode<LineEdit>("%CreateInput");

        _detailBox.Visible = false;
        _renameOverlay.Visible = false;
        _deleteOverlay.Visible = false;
        _createOverlay.Visible = false;
        ShowProfileList();
    }

    private void ShowProfileList()
    {
        foreach (var child in _profileList.GetChildren())
            child.QueueFree();

        var profiles = GameManager.Instance.Profiles;
        if (profiles.Count == 0)
        {
            var empty = new Label();
            empty.Text = "No profiles yet.\nCreate one to get started!";
            empty.HorizontalAlignment = HorizontalAlignment.Center;
            empty.Modulate = new Color(1, 1, 1, 0.5f);
            _profileList.AddChild(empty);
        }
        else
        {
            foreach (var profile in profiles)
            {
                var btn = new Button();
                btn.Text = $"{profile.Name}  |  {profile.TotalStars} \u2605  |  {profile.GamesPlayed} games";
                btn.CustomMinimumSize = new Vector2(0, 56);
                btn.Pressed += () => ShowProfileDetail(profile);
                _profileList.AddChild(btn);
            }
        }

        // Create New Profile button at the bottom
        var createBtn = new Button();
        createBtn.Text = "+ Create New Profile";
        createBtn.CustomMinimumSize = new Vector2(0, 52);
        createBtn.Pressed += OnCreatePressed;
        _profileList.AddChild(createBtn);
    }

    private void ShowProfileDetail(PlayerProfile profile)
    {
        _activeProfile = profile;
        _detailBox.Visible = true;
        _detailTitle.Text = profile.Name;

        foreach (var child in _treeBox.GetChildren())
            child.QueueFree();

        // Stats
        var statsLabel = new Label();
        statsLabel.Text = $"Stars: {profile.TotalStars}  |  Games: {profile.GamesPlayed}  |  Wins: {profile.GamesWon}";
        statsLabel.HorizontalAlignment = HorizontalAlignment.Center;
        statsLabel.AddThemeFontSizeOverride("font_size", 18);
        _treeBox.AddChild(statsLabel);

        // Action buttons (rename / delete)
        var actionBox = new HBoxContainer();
        actionBox.Alignment = BoxContainer.AlignmentMode.Center;
        actionBox.AddThemeConstantOverride("separation", 16);
        _treeBox.AddChild(actionBox);

        var renameBtn = new Button();
        renameBtn.Text = "Rename";
        renameBtn.CustomMinimumSize = new Vector2(120, 44);
        renameBtn.Pressed += () =>
        {
            _renameInput.Text = profile.Name;
            _renameOverlay.Visible = true;
            _renameInput.GrabFocus();
        };
        actionBox.AddChild(renameBtn);

        var deleteBtn = new Button();
        deleteBtn.Text = "Delete";
        deleteBtn.CustomMinimumSize = new Vector2(120, 44);
        deleteBtn.Pressed += () =>
        {
            _deleteLabel.Text = $"Delete \"{profile.Name}\"?\nThis cannot be undone.";
            _deleteOverlay.Visible = true;
        };
        actionBox.AddChild(deleteBtn);

        var spacer = new Control();
        spacer.CustomMinimumSize = new Vector2(0, 8);
        _treeBox.AddChild(spacer);

        // Discovery Tree
        var treeTitle = new Label();
        treeTitle.Text = "Discovery Tree";
        treeTitle.HorizontalAlignment = HorizontalAlignment.Center;
        treeTitle.AddThemeFontSizeOverride("font_size", 22);
        _treeBox.AddChild(treeTitle);

        foreach (var tier in DiscoveryTree.Tiers)
        {
            bool tierUnlocked = profile.TotalStars >= tier.StarsRequired;

            var tierLabel = new Label();
            tierLabel.Text = tierUnlocked
                ? $"\u2014 Tier {tier.Tier} ({tier.StarsRequired} \u2605) \u2014 Unlocked!"
                : $"\u2014 Tier {tier.Tier} ({tier.StarsRequired} \u2605) \u2014 {tier.StarsRequired - profile.TotalStars} more needed";
            tierLabel.HorizontalAlignment = HorizontalAlignment.Center;
            tierLabel.AddThemeFontSizeOverride("font_size", 18);
            tierLabel.AddThemeColorOverride("font_color",
                tierUnlocked ? new Color(0.4f, 0.9f, 0.5f) : new Color(0.6f, 0.6f, 0.6f));
            _treeBox.AddChild(tierLabel);

            foreach (var tile in tier.Tiles)
            {
                bool tileUnlocked = profile.UnlockedTileIds.Contains(tile.Id);
                var tileColor = TileColors.GetTileColor(tile.TileType);

                var nameLabel = new Label();
                nameLabel.Text = tileUnlocked ? $"  {TileColors.GetTileIcon(tile.TileType)}  {tile.Name}" : $"  ?  {tile.Name}";
                nameLabel.AddThemeFontSizeOverride("font_size", 20);
                nameLabel.AddThemeColorOverride("font_color", tileUnlocked ? tileColor : new Color(0.4f, 0.4f, 0.4f));
                _treeBox.AddChild(nameLabel);

                var descLabel = new Label();
                descLabel.Text = tileUnlocked ? $"      {tile.Description}" : "      Locked";
                descLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                descLabel.AddThemeFontSizeOverride("font_size", 14);
                descLabel.Modulate = new Color(1, 1, 1, tileUnlocked ? 0.7f : 0.35f);
                _treeBox.AddChild(descLabel);
            }

            var tierSpacer = new Control();
            tierSpacer.CustomMinimumSize = new Vector2(0, 8);
            _treeBox.AddChild(tierSpacer);
        }
    }

    // --- Create Profile ---

    private void OnCreatePressed()
    {
        _createInput.Text = "";
        _createInput.PlaceholderText = "Enter name...";
        _createOverlay.Visible = true;
        _createInput.GrabFocus();
    }

    private void OnCreateConfirm()
    {
        var name = _createInput.Text.Trim();
        if (string.IsNullOrEmpty(name)) return;

        if (GameManager.Instance.Profiles.Exists(p => p.Name == name))
        {
            _createInput.PlaceholderText = "Name already exists!";
            _createInput.Text = "";
            return;
        }

        GameManager.Instance.CreateProfile(name);
        _createOverlay.Visible = false;
        ShowProfileList();
    }

    private void OnCreateCancel()
    {
        _createOverlay.Visible = false;
    }

    // --- Rename Profile ---

    private void OnRenameConfirm()
    {
        if (_activeProfile == null) return;
        var newName = _renameInput.Text.Trim();
        if (string.IsNullOrEmpty(newName)) return;

        if (newName != _activeProfile.Name && GameManager.Instance.Profiles.Exists(p => p.Name == newName))
        {
            _renameInput.PlaceholderText = "Name already exists!";
            _renameInput.Text = "";
            return;
        }

        GameManager.Instance.RenameProfile(_activeProfile.Name, newName);
        _renameOverlay.Visible = false;
        ShowProfileList();
        ShowProfileDetail(_activeProfile);
    }

    private void OnRenameCancel()
    {
        _renameOverlay.Visible = false;
    }

    // --- Delete Profile ---

    private void OnDeleteConfirm()
    {
        if (_activeProfile == null) return;
        GameManager.Instance.DeleteProfile(_activeProfile.Name);
        _deleteOverlay.Visible = false;
        _detailBox.Visible = false;
        _activeProfile = null;
        ShowProfileList();
    }

    private void OnDeleteCancel()
    {
        _deleteOverlay.Visible = false;
    }

    // --- Navigation ---

    private void OnBackPressed()
    {
        if (_renameOverlay.Visible)
        {
            _renameOverlay.Visible = false;
        }
        else if (_deleteOverlay.Visible)
        {
            _deleteOverlay.Visible = false;
        }
        else if (_createOverlay.Visible)
        {
            _createOverlay.Visible = false;
        }
        else if (_detailBox.Visible)
        {
            _detailBox.Visible = false;
        }
        else
        {
            GameManager.Instance.GoToMainMenu();
        }
    }
}
