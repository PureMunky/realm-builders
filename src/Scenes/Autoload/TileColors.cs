using Godot;
using RealmBuilders.Core.Models;

namespace RealmBuilders.Scenes;

public static class TileColors
{
    public static readonly Color Forest = new(0.18f, 0.62f, 0.27f);     // Green
    public static readonly Color Village = new(0.83f, 0.60f, 0.30f);    // Warm tan
    public static readonly Color River = new(0.25f, 0.52f, 0.85f);      // Blue
    public static readonly Color Mountain = new(0.55f, 0.50f, 0.48f);   // Stone gray
    public static readonly Color Meadow = new(0.70f, 0.85f, 0.35f);     // Light green
    public static readonly Color Road = new(0.72f, 0.65f, 0.52f);       // Dusty brown

    // Unlockable tiles
    public static readonly Color FairyRing = new(0.75f, 0.45f, 0.85f);  // Purple
    public static readonly Color Watchtower = new(0.60f, 0.55f, 0.70f); // Slate
    public static readonly Color DragonsLair = new(0.85f, 0.22f, 0.15f);// Crimson
    public static readonly Color CrystalCave = new(0.50f, 0.82f, 0.92f);// Ice blue
    public static readonly Color EnchantedGrove = new(0.30f, 0.78f, 0.55f); // Teal
    public static readonly Color Portal = new(0.55f, 0.30f, 0.90f);     // Deep violet
    public static readonly Color Ruins = new(0.25f, 0.22f, 0.20f);      // Dark gray

    public static readonly Color ValidPlacement = new(0.4f, 0.9f, 0.5f, 0.6f);
    public static readonly Color BestPlacement = new(1f, 0.82f, 0.25f, 0.8f);
    public static readonly Color SelectedHighlight = new(1f, 0.95f, 0.4f, 0.8f);
    public static readonly Color BoardBackground = new(0.15f, 0.12f, 0.18f);

    public static readonly Color[] PlayerColors = new[]
    {
        new Color(0.90f, 0.30f, 0.35f),  // Red-ish
        new Color(0.30f, 0.60f, 0.90f),  // Blue-ish
        new Color(0.95f, 0.75f, 0.20f),  // Gold
        new Color(0.40f, 0.80f, 0.45f),  // Green
    };

    public static Color GetTileColor(TileType type) => type switch
    {
        TileType.Forest => Forest,
        TileType.Village => Village,
        TileType.River => River,
        TileType.Mountain => Mountain,
        TileType.Meadow => Meadow,
        TileType.Road => Road,
        TileType.FairyRing => FairyRing,
        TileType.Watchtower => Watchtower,
        TileType.DragonsLair => DragonsLair,
        TileType.CrystalCave => CrystalCave,
        TileType.EnchantedGrove => EnchantedGrove,
        TileType.Portal => Portal,
        TileType.Ruins => Ruins,
        _ => Colors.White
    };

    public static string GetTileIcon(TileType type) => type switch
    {
        TileType.Forest => "F",
        TileType.Village => "V",
        TileType.River => "~",
        TileType.Mountain => "M",
        TileType.Meadow => "*",
        TileType.Road => "=",
        TileType.FairyRing => "o",
        TileType.Watchtower => "T",
        TileType.DragonsLair => "D",
        TileType.CrystalCave => "C",
        TileType.EnchantedGrove => "E",
        TileType.Portal => "P",
        TileType.Ruins => "X",
        _ => "?"
    };

    public static string GetTileName(TileType type) => type switch
    {
        TileType.Forest => "Forest",
        TileType.Village => "Village",
        TileType.River => "River",
        TileType.Mountain => "Mountain",
        TileType.Meadow => "Meadow",
        TileType.Road => "Road",
        TileType.FairyRing => "Fairy Ring",
        TileType.Watchtower => "Watchtower",
        TileType.DragonsLair => "Dragon's Lair",
        TileType.CrystalCave => "Crystal Cave",
        TileType.EnchantedGrove => "Enchanted Grove",
        TileType.Portal => "Portal",
        TileType.Ruins => "Ruins",
        _ => "Unknown"
    };

    public static string GetScoringHint(TileType type) => type switch
    {
        TileType.Forest => "Forest: +1 per adjacent Forest",
        TileType.Village => "Village: +2 per unique neighbor type",
        TileType.River => "River: points = connected River chain length",
        TileType.Mountain => "Mountain: +3 if no adjacent Mountains",
        TileType.Meadow => "Meadow: +1 + best adjacent tile's score",
        TileType.Road => "Road: +2 per Village connected by Roads",
        TileType.FairyRing => "Fairy Ring: +2 per unique type within 2 tiles",
        TileType.Watchtower => "Watchtower: +1 per tile in line of sight (6 directions)",
        TileType.DragonsLair => "Dragon's Lair: +5 flat. Fill all 6 neighbors to awaken!",
        TileType.CrystalCave => "Crystal Cave: copies best adjacent tile's score",
        TileType.EnchantedGrove => "Enchanted Grove: +2 per adjacent tile",
        TileType.Portal => "Portal: +2 per unique type near self + linked Portals",
        TileType.Ruins => "Ruins: scores nothing",
        _ => ""
    };
}
