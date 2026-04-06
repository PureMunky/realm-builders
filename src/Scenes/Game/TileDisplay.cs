using Godot;
using RealmBuilders.Core.Models;

namespace RealmBuilders.Scenes;

public partial class TileDisplay : Control
{
    private Polygon2D _selectionBorder = null!;
    private Polygon2D _background = null!;
    private Label _icon = null!;
    private TextureRect _tileArt = null!;
    private Polygon2D _ownerIndicator = null!;

    private TileType _tileType;
    private int _ownerIndex = -1;

    private static readonly System.Collections.Generic.Dictionary<TileType, Texture2D?> _textureCache = new();

    public override void _Ready()
    {
        _selectionBorder = GetNode<Polygon2D>("SelectionBorder");
        _background = GetNode<Polygon2D>("Background");
        _icon = GetNode<Label>("Icon");
        _tileArt = GetNode<TextureRect>("TileArt");
        _ownerIndicator = GetNode<Polygon2D>("OwnerIndicator");

        Resized += UpdateHexGeometry;
        UpdateHexGeometry();
    }

    private void UpdateHexGeometry()
    {
        float hexSize = Size.Y / 2f; // half the height = hex "size" (center to vertex)
        var fullHex = MakeHexPoints(hexSize, Size / 2);
        var innerHex = MakeHexPoints(hexSize * 0.92f, Size / 2);
        var borderHex = MakeHexPoints(hexSize * 0.98f, Size / 2);

        _selectionBorder.Polygon = borderHex;
        _background.Polygon = innerHex;

        // Owner indicator: bottom wedge of the hex
        var ownerPoly = MakeHexBottomStrip(hexSize, Size / 2, 0.2f);
        _ownerIndicator.Polygon = ownerPoly;

        // Position tile art centered
        float artSize = hexSize * 1.5f;
        _tileArt.Position = Size / 2 - new Vector2(artSize / 2, artSize / 2);
        _tileArt.Size = new Vector2(artSize, artSize);
    }

    public void Setup(TileType type, int ownerIndex, TileType? originalType = null)
    {
        _tileType = type;
        _ownerIndex = ownerIndex;

        if (_background == null) _Ready();

        bool isRuins = type == TileType.Ruins && originalType.HasValue;

        // For ruins, try to show darkened version of original tile art
        var displayType = isRuins ? originalType!.Value : type;
        var texture = GetTileTexture(displayType);
        if (texture != null)
        {
            _tileArt.Texture = texture;
            _tileArt.Visible = true;
            _icon.Visible = false;
            _tileArt.Modulate = isRuins ? new Color(0.3f, 0.3f, 0.3f, 0.7f) : Colors.White;
        }
        else
        {
            _tileArt.Visible = false;
            _icon.Visible = true;
            _icon.Text = isRuins ? "X" : TileColors.GetTileIcon(type);
        }

        var bgColor = isRuins
            ? TileColors.GetTileColor(originalType!.Value).Darkened(0.7f)
            : TileColors.GetTileColor(type);
        _background.Color = bgColor;

        if (!isRuins && ownerIndex >= 0 && ownerIndex < TileColors.PlayerColors.Length)
        {
            _ownerIndicator.Color = TileColors.PlayerColors[ownerIndex];
            _ownerIndicator.Visible = true;
        }
        else
        {
            _ownerIndicator.Visible = false;
        }
    }

    private static Texture2D? GetTileTexture(TileType type)
    {
        if (_textureCache.TryGetValue(type, out var cached))
            return cached;

        Texture2D? tex = null;
        try
        {
            var name = type.ToString().ToLower();
            var path = $"res://assets/tiles/{name}.png";
            if (ResourceLoader.Exists(path))
                tex = GD.Load<Texture2D>(path);
        }
        catch { /* fall back to colored hex */ }

        _textureCache[type] = tex;
        return tex;
    }

    public void SetHighlight(bool highlighted)
    {
        if (_selectionBorder == null) return;
        _selectionBorder.Visible = highlighted;
    }

    /// <summary>Pointy-top hex vertices centered at given center.</summary>
    private static Vector2[] MakeHexPoints(float size, Vector2 center)
    {
        var points = new Vector2[6];
        for (int i = 0; i < 6; i++)
        {
            float angle = Mathf.DegToRad(60 * i - 30);
            points[i] = center + new Vector2(size * Mathf.Cos(angle), size * Mathf.Sin(angle));
        }
        return points;
    }

    /// <summary>Bottom strip of hex for owner indicator, flush with the background edge.</summary>
    private static Vector2[] MakeHexBottomStrip(float size, Vector2 center, float fraction)
    {
        // Pointy-top vertices: 0=top-right, 1=bottom-right, 2=bottom, 3=bottom-left, 4=top-left, 5=top
        var hex = MakeHexPoints(size * 0.92f, center); // match background hex size
        return new[]
        {
            hex[1],                          // outer bottom-right
            hex[2],                          // outer bottom point
            hex[3],                          // outer bottom-left
            hex[3].Lerp(center, fraction),   // inner bottom-left
            hex[2].Lerp(center, fraction),   // inner bottom point
            hex[1].Lerp(center, fraction),   // inner bottom-right
        };
    }
}
