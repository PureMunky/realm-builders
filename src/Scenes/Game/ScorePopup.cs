using Godot;

namespace RealmBuilders.Scenes;

public partial class ScorePopup : Label
{
    public static ScorePopup Create(int points, Color color)
    {
        var popup = new ScorePopup();
        popup.Text = points > 0 ? $"+{points}" : points.ToString();
        popup.HorizontalAlignment = HorizontalAlignment.Center;
        popup.AddThemeColorOverride("font_color", color);
        popup.AddThemeFontSizeOverride("font_size", 28);
        popup.ZIndex = 100;
        return popup;
    }

    public override void _Ready()
    {
        var tween = CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(this, "position:y", Position.Y - 60, 0.8f)
            .SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, "modulate:a", 0.0f, 0.8f)
            .SetDelay(0.3f);
        tween.SetParallel(false);
        tween.TweenCallback(Callable.From(() =>
        {
            if (IsInsideTree()) QueueFree();
        }));
    }
}
