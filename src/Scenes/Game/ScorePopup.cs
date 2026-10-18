using Godot;

namespace RealmBuilders.Scenes;

public partial class ScorePopup : Label
{
    public static ScorePopup Create(string text, Color color, int fontSize = 28)
    {
        var popup = new ScorePopup();
        popup.Text = text;
        popup.HorizontalAlignment = HorizontalAlignment.Center;
        popup.AddThemeColorOverride("font_color", color);
        popup.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.9f));
        popup.AddThemeConstantOverride("outline_size", 8);
        popup.AddThemeFontSizeOverride("font_size", fontSize);
        popup.MouseFilter = MouseFilterEnum.Ignore;
        popup.ZIndex = 100;
        return popup;
    }

    public override void _Ready()
    {
        var tween = CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(this, "position:y", Position.Y - 70, 1.4f)
            .SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, "modulate:a", 0.0f, 0.6f)
            .SetDelay(0.9f);
        tween.SetParallel(false);
        tween.TweenCallback(Callable.From(() =>
        {
            if (IsInsideTree()) QueueFree();
        }));
    }
}
