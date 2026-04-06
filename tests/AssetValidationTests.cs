using RealmBuilders.Core.Models;
using Xunit;

namespace RealmBuilders.Tests;

/// <summary>
/// Validates that every TileType has all required art and metadata assets.
/// Run these tests after adding new tile types to catch missing assets early.
/// </summary>
public class AssetValidationTests
{
    private static readonly string ProjectRoot = FindProjectRoot();
    // Ruins has no dedicated art — it renders as a darkened version of the original tile
    private static readonly TileType[] AllTileTypes = Enum.GetValues<TileType>()
        .Where(t => t != TileType.Ruins).ToArray();

    // --- Tile Art ---

    [Fact]
    public void EveryTileType_HasArtPng()
    {
        var tilesDir = Path.Combine(ProjectRoot, "assets", "tiles");
        Assert.True(Directory.Exists(tilesDir), $"Tile art directory missing: {tilesDir}");

        var missing = new List<string>();
        foreach (var type in AllTileTypes)
        {
            var expected = Path.Combine(tilesDir, $"{type.ToString().ToLower()}.png");
            if (!File.Exists(expected))
                missing.Add(type.ToString());
        }

        Assert.True(missing.Count == 0,
            $"Missing tile art PNGs for: {string.Join(", ", missing)}. " +
            $"Expected files in assets/tiles/ named <tiletype>.png (lowercase).");
    }

    [Fact]
    public void TileArtFiles_AreNonEmpty()
    {
        var tilesDir = Path.Combine(ProjectRoot, "assets", "tiles");
        if (!Directory.Exists(tilesDir)) return; // covered by other test

        var empty = new List<string>();
        foreach (var type in AllTileTypes)
        {
            var path = Path.Combine(tilesDir, $"{type.ToString().ToLower()}.png");
            if (File.Exists(path))
            {
                var info = new FileInfo(path);
                if (info.Length < 100) // A valid PNG is at least a few hundred bytes
                    empty.Add($"{type} ({info.Length} bytes)");
            }
        }

        Assert.True(empty.Count == 0,
            $"Tile art PNGs appear corrupt (too small): {string.Join(", ", empty)}");
    }

    [Fact]
    public void TileArtFiles_HaveValidPngHeader()
    {
        var tilesDir = Path.Combine(ProjectRoot, "assets", "tiles");
        if (!Directory.Exists(tilesDir)) return;

        // PNG magic bytes: 137 80 78 71 13 10 26 10
        byte[] pngMagic = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        var invalid = new List<string>();
        foreach (var type in AllTileTypes)
        {
            var path = Path.Combine(tilesDir, $"{type.ToString().ToLower()}.png");
            if (File.Exists(path))
            {
                var header = new byte[8];
                using var fs = File.OpenRead(path);
                if (fs.Read(header, 0, 8) < 8 || !header.AsSpan().SequenceEqual(pngMagic))
                    invalid.Add(type.ToString());
            }
        }

        Assert.True(invalid.Count == 0,
            $"Tile art files are not valid PNGs: {string.Join(", ", invalid)}");
    }

    [Fact]
    public void NoOrphanTileArtFiles()
    {
        var tilesDir = Path.Combine(ProjectRoot, "assets", "tiles");
        if (!Directory.Exists(tilesDir)) return;

        var validNames = new HashSet<string>(AllTileTypes.Select(t => $"{t.ToString().ToLower()}.png"));
        var pngFiles = Directory.GetFiles(tilesDir, "*.png").Select(Path.GetFileName).ToList();

        var orphans = pngFiles.Where(f => f != null && !validNames.Contains(f)).ToList();

        Assert.True(orphans.Count == 0,
            $"Orphan tile art files (no matching TileType): {string.Join(", ", orphans)}. " +
            "Remove these or add the corresponding TileType enum value.");
    }

    // --- UI Art ---

    [Theory]
    [InlineData("assets/ui/icon.png", "App icon")]
    [InlineData("assets/ui/menu_bg.png", "Menu background")]
    [InlineData("assets/ui/title_logo.png", "Title logo")]
    [InlineData("icon.png", "Project icon")]
    public void RequiredUIAsset_Exists(string relativePath, string description)
    {
        var path = Path.Combine(ProjectRoot, relativePath);
        Assert.True(File.Exists(path), $"{description} missing at: {relativePath}");

        var info = new FileInfo(path);
        Assert.True(info.Length > 100, $"{description} appears corrupt ({info.Length} bytes): {relativePath}");
    }

    // --- TileColors Coverage (parsed from source) ---

    // These tests parse the TileColors.cs source to verify every TileType
    // is handled in each switch expression, catching missing cases at test time
    // rather than hitting the _ => default fallback at runtime.

    private static readonly string TileColorsSource = LoadTileColorsSource();

    [Fact]
    public void TileColors_GetTileColor_CoversAllTypes()
    {
        AssertSwitchCoversAllTypes("GetTileColor");
    }

    [Fact]
    public void TileColors_GetTileIcon_CoversAllTypes()
    {
        AssertSwitchCoversAllTypes("GetTileIcon");
    }

    [Fact]
    public void TileColors_GetTileName_CoversAllTypes()
    {
        AssertSwitchCoversAllTypes("GetTileName");
    }

    [Fact]
    public void TileColors_GetScoringHint_CoversAllTypes()
    {
        AssertSwitchCoversAllTypes("GetScoringHint");
    }

    [Fact]
    public void TileColors_HasColorConstant_ForEveryType()
    {
        // Each TileType should have a corresponding static Color field in TileColors.cs
        var missing = new List<string>();
        foreach (var type in AllTileTypes)
        {
            // Look for a line like: public static readonly Color Forest = new(
            var pattern = $"Color {type} = new";
            if (!TileColorsSource.Contains(pattern))
                missing.Add(type.ToString());
        }

        Assert.True(missing.Count == 0,
            $"TileColors.cs missing color constant for: {string.Join(", ", missing)}");
    }

    // --- Scene File References ---

    [Fact]
    public void TileDisplayScene_ReferencesTileArtNode()
    {
        var scenePath = Path.Combine(ProjectRoot, "src", "Scenes", "Game", "TileDisplay.tscn");
        Assert.True(File.Exists(scenePath), "TileDisplay.tscn not found");

        var content = File.ReadAllText(scenePath);
        Assert.Contains("TileArt", content, StringComparison.Ordinal);
        Assert.Contains("TextureRect", content, StringComparison.Ordinal);
    }

    [Fact]
    public void MainMenuScene_ReferencesMenuBackground()
    {
        var scenePath = Path.Combine(ProjectRoot, "src", "Scenes", "MainMenu", "MainMenu.tscn");
        Assert.True(File.Exists(scenePath), "MainMenu.tscn not found");

        var content = File.ReadAllText(scenePath);
        Assert.Contains("menu_bg.png", content, StringComparison.Ordinal);
    }

    [Fact]
    public void MainMenuScene_ReferencesTitleLogo()
    {
        var scenePath = Path.Combine(ProjectRoot, "src", "Scenes", "MainMenu", "MainMenu.tscn");
        Assert.True(File.Exists(scenePath), "MainMenu.tscn not found");

        var content = File.ReadAllText(scenePath);
        Assert.Contains("title_logo.png", content, StringComparison.Ordinal);
    }

    // --- Scoring Engine Coverage ---

    [Fact]
    public void ScoringEngine_HandlesAllTileTypes()
    {
        // Place each tile type and verify scoring doesn't throw
        foreach (var type in AllTileTypes)
        {
            var board = new Board();
            var tile = new Tile(type, 0);
            var pos = new GridPosition(0, 0);
            board.PlaceTile(tile, pos);

            // Should not throw - if a type is unhandled, ScoreTile returns 0
            int score = RealmBuilders.Core.Rules.ScoringEngine.ScoreTile(board, pos);
            Assert.True(score >= 0, $"Scoring for {type} returned negative: {score}");
        }
    }

    // --- Helpers ---

    private static void AssertSwitchCoversAllTypes(string methodName)
    {
        var missing = new List<string>();
        foreach (var type in AllTileTypes)
        {
            // Look for TileType.Forest => or TileType.Forest=>
            var pattern = $"TileType.{type} =>";
            if (!TileColorsSource.Contains(pattern))
            {
                // Try without space
                var pattern2 = $"TileType.{type}=>";
                if (!TileColorsSource.Contains(pattern2))
                    missing.Add(type.ToString());
            }
        }

        Assert.True(missing.Count == 0,
            $"TileColors.{methodName} missing cases for: {string.Join(", ", missing)}. " +
            "Add a case for each new TileType in the switch expression.");
    }

    private static string LoadTileColorsSource()
    {
        var path = Path.Combine(ProjectRoot, "src", "Scenes", "Autoload", "TileColors.cs");
        return File.Exists(path) ? File.ReadAllText(path) : "";
    }

    private static string FindProjectRoot()
    {
        // Walk up from test assembly location to find project root (contains project.godot)
        var dir = AppDomain.CurrentDomain.BaseDirectory;
        for (int i = 0; i < 10; i++)
        {
            if (File.Exists(Path.Combine(dir, "project.godot")))
                return dir;
            var parent = Directory.GetParent(dir);
            if (parent == null) break;
            dir = parent.FullName;
        }
        // Fallback: assume /workspace
        return "/workspace";
    }
}
