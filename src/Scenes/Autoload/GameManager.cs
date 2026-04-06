using Godot;
using FileAccess = Godot.FileAccess;
using RealmBuilders.Core.Models;
using RealmBuilders.Core.Persistence;
using RealmBuilders.Core.Progression;

namespace RealmBuilders.Scenes;

public partial class GameManager : Node
{
    public static GameManager Instance { get; private set; } = null!;

    public GameState? CurrentGame { get; private set; }
    public List<PlayerProfile> Profiles { get; private set; } = new();
    public List<string> SelectedPlayerNames { get; set; } = new();

    /// <summary>Last placement result for turn transition display.</summary>
    public PlacementResult? LastPlacementResult { get; set; }
    /// <summary>Name of the player who made the last placement.</summary>
    public string? LastPlacerName { get; set; }
    /// <summary>Type of tile that was last placed.</summary>
    public Core.Models.TileType? LastPlacedTileType { get; set; }

    private const string SavePath = "user://game_save.json";
    private const string ProfilesPath = "user://profiles.json";

    public override void _Ready()
    {
        Instance = this;
        LoadProfiles();
    }

    public void StartNewGame(List<string> playerNames)
    {
        SelectedPlayerNames = playerNames;

        // Collect all unlocked tile IDs across participating players
        var unlockedIds = new List<string>();
        foreach (var name in playerNames)
        {
            var profile = Profiles.Find(p => p.Name == name);
            if (profile != null)
            {
                foreach (var id in profile.UnlockedTileIds)
                {
                    if (!unlockedIds.Contains(id))
                        unlockedIds.Add(id);
                }
            }
        }

        CurrentGame = GameState.NewGame(playerNames, unlockedTileIds: unlockedIds.Count > 0 ? unlockedIds : null);
        AutoSave();
        GetTree().ChangeSceneToFile("res://src/Scenes/TurnTransition/TurnTransition.tscn");
    }

    public PlacementResult PlaceTile(Core.Models.Tile tile, GridPosition position)
    {
        if (CurrentGame == null)
            throw new System.InvalidOperationException("No active game");

        var result = CurrentGame.PlaceTile(tile, position);
        AutoSave();
        return result;
    }

    public void EndTurn()
    {
        if (CurrentGame == null) return;

        if (CurrentGame.IsGameOver)
        {
            GetTree().ChangeSceneToFile("res://src/Scenes/GameEnd/GameEnd.tscn");
        }
        else if (CurrentGame.Players.Count > 1)
        {
            GetTree().ChangeSceneToFile("res://src/Scenes/TurnTransition/TurnTransition.tscn");
        }
        // Single player: stay on game board (no transition needed)
    }

    public void GoToGameBoard()
    {
        GetTree().ChangeSceneToFile("res://src/Scenes/Game/GameBoard.tscn");
    }

    public void GoToMainMenu()
    {
        CurrentGame = null;
        GetTree().ChangeSceneToFile("res://src/Scenes/MainMenu/MainMenu.tscn");
    }

    public bool HasSavedGame()
    {
        return FileAccess.FileExists(SavePath);
    }

    public void ContinueGame()
    {
        if (!HasSavedGame()) return;

        using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Read);
        if (file == null) return;

        var json = file.GetAsText();
        try
        {
            CurrentGame = GameSaveManager.Deserialize(json);
            GoToGameBoard();
        }
        catch
        {
            // Old save format (square grid) — delete and go to menu
            DeleteSave();
        }
    }

    public void DeleteSave()
    {
        if (FileAccess.FileExists(SavePath))
            DirAccess.RemoveAbsolute(SavePath);
    }

    private void AutoSave()
    {
        if (CurrentGame == null) return;

        var json = GameSaveManager.Serialize(CurrentGame);
        using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Write);
        file?.StoreString(json);
    }

    // --- Profile Management ---

    public void LoadProfiles()
    {
        if (!FileAccess.FileExists(ProfilesPath))
        {
            Profiles = new List<PlayerProfile>();
            return;
        }

        using var file = FileAccess.Open(ProfilesPath, FileAccess.ModeFlags.Read);
        if (file == null)
        {
            Profiles = new List<PlayerProfile>();
            return;
        }

        var json = file.GetAsText();
        Profiles = ProfileManager.DeserializeProfiles(json);
    }

    public void SaveProfiles()
    {
        var json = ProfileManager.SerializeProfiles(Profiles);
        using var file = FileAccess.Open(ProfilesPath, FileAccess.ModeFlags.Write);
        file?.StoreString(json);
    }

    public PlayerProfile CreateProfile(string name)
    {
        var profile = new PlayerProfile(name);
        Profiles.Add(profile);
        SaveProfiles();
        return profile;
    }

    public void DeleteProfile(string name)
    {
        Profiles.RemoveAll(p => p.Name == name);
        SaveProfiles();
    }

    public void RenameProfile(string oldName, string newName)
    {
        var profile = Profiles.Find(p => p.Name == oldName);
        if (profile != null)
        {
            profile.Name = newName;
            SaveProfiles();
        }
    }

    public void AwardStars(Dictionary<int, int> starAwards)
    {
        if (CurrentGame == null) return;

        foreach (var (playerIndex, stars) in starAwards)
        {
            var playerName = CurrentGame.Players[playerIndex].Name;
            var profile = Profiles.Find(p => p.Name == playerName);
            if (profile == null) continue;

            bool isWinner = stars == 3;
            if (isWinner)
                profile.RecordWin(stars);
            else
                profile.AwardStars(stars);
        }

        SaveProfiles();
        DeleteSave();
    }
}
