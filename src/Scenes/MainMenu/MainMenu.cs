using Godot;

namespace RealmBuilders.Scenes;

public partial class MainMenu : Control
{
    private Button _continueBtn = null!;

    public override void _Ready()
    {
        _continueBtn = GetNode<Button>("%ContinueBtn");
        _continueBtn.Disabled = !GameManager.Instance.HasSavedGame();
    }

    private void OnNewGamePressed()
    {
        GetTree().ChangeSceneToFile("res://src/Scenes/PlayerSetup/PlayerSetup.tscn");
    }

    private void OnContinuePressed()
    {
        GameManager.Instance.ContinueGame();
    }

    private void OnProfilesPressed()
    {
        GetTree().ChangeSceneToFile("res://src/Scenes/Profiles/Profiles.tscn");
    }
}
