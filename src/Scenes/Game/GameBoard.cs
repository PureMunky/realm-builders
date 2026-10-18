using Godot;
using RealmBuilders.Core.Models;

namespace RealmBuilders.Scenes;

public partial class GameBoard : Control
{
    private const int CellSize = 80;
    // Hex geometry: pointy-top hexagon
    private static readonly float HexWidth = CellSize * Mathf.Sqrt(3);
    private static readonly float HexHeight = CellSize * 2f;
    private const float MinZoom = 0.3f;
    private const float MaxZoom = 2.0f;

    private Camera2D _camera = null!;
    private Node2D _tileContainer = null!;
    private Node2D _placementContainer = null!;
    private Node2D _popupLayer = null!;
    private HandPanel _handPanel = null!;
    private ScoreBoard _scoreBoard = null!;
    private Label _tileHint = null!;
    private Label _weatherLabel = null!;
    private Label _turnInfoLabel = null!;
    private PackedScene _tileDisplayScene = null!;
    private Button _confirmBtn = null!;

    // Event overlay
    private PanelContainer _eventOverlay = null!;
    private Label _eventTitle = null!;
    private Label _eventDesc = null!;
    private Label _eventScores = null!;
    private bool _showingEvent;
    private readonly System.Collections.Generic.Queue<GameEvent> _pendingEvents = new();
    private PlacementResult? _pendingResult;

    // Camera dragging
    private bool _isDragging;
    private bool _hasDragged;
    private Vector2 _dragStart;
    private const float DragThreshold = 25f;

    // Pinch zoom
    private readonly System.Collections.Generic.Dictionary<int, Vector2> _touches = new();
    private float _initialPinchDistance;
    private Vector2 _initialZoom;

    // Tutorial
    private PanelContainer _tutorialOverlay = null!;
    private Label _tutorialLabel = null!;
    private int _tutorialStep;
    private bool _showingTutorial;

    // Placement preview: tap a spot once to preview, tap it again to place
    private readonly System.Collections.Generic.Dictionary<GridPosition, PlacementPreview> _previews = new();
    private GridPosition? _previewPos;

    // After a tile is placed, input is locked until the player ends their turn
    private bool _turnLocked;

    private const string PickTileHint = "Pick a tile from your hand to see what each spot is worth";

    public override void _Ready()
    {
        _camera = GetNode<Camera2D>("%Camera2D");
        _tileContainer = GetNode<Node2D>("%TileContainer");
        _placementContainer = GetNode<Node2D>("%PlacementContainer");
        _popupLayer = GetNode<Node2D>("%PopupLayer");
        _handPanel = GetNode<HandPanel>("%HandPanel");
        _scoreBoard = GetNode<ScoreBoard>("%ScoreBoard");
        _tileHint = GetNode<Label>("%TileHint");
        _weatherLabel = GetNode<Label>("%WeatherLabel");
        _turnInfoLabel = GetNode<Label>("%TurnInfoLabel");
        _tileDisplayScene = GD.Load<PackedScene>("res://src/Scenes/Game/TileDisplay.tscn");

        // Event overlay
        _eventOverlay = GetNode<PanelContainer>("%EventOverlay");
        _eventTitle = GetNode<Label>("%EventTitle");
        _eventDesc = GetNode<Label>("%EventDesc");
        _eventScores = GetNode<Label>("%EventScores");

        _confirmBtn = GetNode<Button>("%ConfirmBtn");

        var game = GameManager.Instance.CurrentGame;
        if (game == null)
        {
            GameManager.Instance.GoToMainMenu();
            return;
        }

        _tutorialOverlay = GetNode<PanelContainer>("%TutorialOverlay");
        _tutorialLabel = GetNode<Label>("%TutorialLabel");

        _scoreBoard.Setup(game.Players);
        _scoreBoard.SetCurrentPlayer(game.CurrentPlayerIndex);
        _handPanel.ShowHand(game.CurrentPlayer);
        _tileHint.Text = PickTileHint;
        RenderBoard();
        ShowValidPlacements();
        CenterCamera();
        UpdateWeatherDisplay(game);

        // Show tutorial on first turn of a new game
        if (game.TurnNumber == 1 && game.Board.TileCount == 0)
            ShowTutorial();
    }

    private void OnEventTapDismiss()
    {
        if (_showingEvent)
            DismissEvent();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_showingTutorial)
        {
            if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                AdvanceTutorial();
            return;
        }
        HandleBoardInput(@event);
        HandleCameraInput(@event);
    }

    // --- Weather Display ---

    private void UpdateWeatherDisplay(GameState game)
    {
        var current = GameEventInfo.GetWeatherName(game.Weather.CurrentWeather);
        var next = GameEventInfo.GetWeatherName(game.Weather.NextWeather);
        var effect = GameEventInfo.GetWeatherEffect(game.Weather.CurrentWeather);
        int turnsLeft = game.Weather.TurnsUntilChange(game.TurnNumber);
        string when = turnsLeft == 1 ? "after this turn" : $"in {turnsLeft} turns";

        _weatherLabel.Text = $"{current}: {effect}\nNext: {next} {when}";

        if (game.IsGameOver)
            _turnInfoLabel.Text = "Last tile placed!";
        else if (game.IsFinalRound)
            _turnInfoLabel.Text = $"Final round!\n{game.TilesRemaining} tiles left";
        else
            _turnInfoLabel.Text = $"Turn {game.TurnNumber}\n{game.TilesRemaining} tiles left";
        _turnInfoLabel.AddThemeColorOverride("font_color", game.IsFinalRound || game.IsGameOver
            ? new Color(1f, 0.84f, 0.31f)
            : new Color(0.85f, 0.85f, 0.75f, 0.9f));
    }

    // --- Event Display ---

    private void ShowEventPopup(GameEvent evt, GameState game)
    {
        _showingEvent = true;
        _eventOverlay.Visible = true;

        _eventTitle.Text = GameEventInfo.GetName(evt.Type);
        _eventDesc.Text = GameEventInfo.GetDescription(evt.Type);

        // Build score summary
        var scoreLines = new System.Collections.Generic.List<string>();
        foreach (var (playerIndex, points) in evt.ScoreChanges)
        {
            if (playerIndex >= 0 && playerIndex < game.Players.Count && points != 0)
            {
                string sign = points > 0 ? "+" : "";
                scoreLines.Add($"{game.Players[playerIndex].Name}: {sign}{points}");
            }
        }
        if (evt.RuinsCreated.Count > 0)
            scoreLines.Add($"{evt.RuinsCreated.Count} tile(s) turned to ruins!");
        if (evt.Type == GameEventType.WatchtowerNetwork)
            scoreLines.Add("These watchtowers now ignore fog!");

        _eventScores.Text = string.Join("\n", scoreLines);

        // Play event sound
        PlayEventSound();
    }

    private void DismissEvent()
    {
        _showingEvent = false;
        _eventOverlay.Visible = false;

        // Show next pending event, or end turn
        if (_pendingEvents.Count > 0)
        {
            var game = GameManager.Instance.CurrentGame;
            if (game != null)
                ShowEventPopup(_pendingEvents.Dequeue(), game);
        }
        else
        {
            // Re-render board to show any ruins changes
            if (_pendingResult != null && (_pendingResult.FloodedPositions.Count > 0 ||
                _pendingResult.TriggeredEvents.Any(e => e.RuinsCreated.Count > 0)))
            {
                RenderBoard();
            }

            // Show confirm button instead of ending turn immediately
            if (_exiting || !IsInsideTree()) return;
            ShowConfirmButton();
        }
    }

    private void ShowConfirmButton()
    {
        var game = GameManager.Instance.CurrentGame;
        if (game == null) return;

        if (game.IsGameOver)
            _confirmBtn.Text = "See Final Scores";
        else if (game.Players.Count > 1)
            _confirmBtn.Text = $"Done - Pass to {game.CurrentPlayer.Name}";
        else
            _confirmBtn.Text = "Next Turn";
        _confirmBtn.Visible = true;
    }

    private void OnConfirmTurn()
    {
        _confirmBtn.Visible = false;
        var game = GameManager.Instance.CurrentGame;

        // Solo games stay on this scene, so reset it for the next turn
        if (game != null && game.Players.Count == 1 && !game.IsGameOver)
        {
            _turnLocked = false;
            _handPanel.ShowHand(game.CurrentPlayer);
            _tileHint.Text = PickTileHint;
            ShowValidPlacements();
            return;
        }

        GameManager.Instance.EndTurn();
    }

    private void PlayEventSound()
    {
        try
        {
            var player = new AudioStreamPlayer();
            AddChild(player);
            // Play a distinctive chord for events
            player.Stream = GenerateTone(660, 0.2f);
            player.VolumeDb = -8;
            player.Play();
            player.Finished += player.QueueFree;

            // Second note after a short delay
            var timer = GetTree().CreateTimer(0.15f);
            timer.Timeout += () =>
            {
                if (_exiting || !IsInsideTree()) return;
                var p2 = new AudioStreamPlayer();
                AddChild(p2);
                p2.Stream = GenerateTone(880, 0.3f);
                p2.VolumeDb = -8;
                p2.Play();
                p2.Finished += p2.QueueFree;
            };
        }
        catch { /* audio not available */ }
    }

    // --- Camera: Pan & Zoom ---

    private void HandleCameraInput(InputEvent @event)
    {
        // Mouse/touch drag for panning
        if (@event is InputEventMouseButton mouseBtn)
        {
            if (mouseBtn.ButtonIndex == MouseButton.Left)
            {
                if (mouseBtn.Pressed)
                {
                    _isDragging = true;
                    _hasDragged = false;
                    _dragStart = mouseBtn.Position;
                }
                else
                {
                    _isDragging = false;
                }
            }
            // Mouse wheel zoom
            else if (mouseBtn.ButtonIndex == MouseButton.WheelUp)
            {
                Zoom(1.1f);
            }
            else if (mouseBtn.ButtonIndex == MouseButton.WheelDown)
            {
                Zoom(0.9f);
            }
        }
        else if (@event is InputEventMouseMotion mouseMotion && _isDragging)
        {
            if (!_hasDragged && mouseMotion.Position.DistanceTo(_dragStart) > DragThreshold)
                _hasDragged = true;
            if (_hasDragged)
                _camera.Position -= mouseMotion.Relative / _camera.Zoom;
        }
        // Touch input for pinch-to-zoom
        else if (@event is InputEventScreenTouch screenTouch)
        {
            if (screenTouch.Pressed)
                _touches[screenTouch.Index] = screenTouch.Position;
            else
                _touches.Remove(screenTouch.Index);

            if (_touches.Count == 2)
            {
                var positions = new System.Collections.Generic.List<Vector2>(_touches.Values);
                _initialPinchDistance = positions[0].DistanceTo(positions[1]);
                _initialZoom = _camera.Zoom;
            }
        }
        else if (@event is InputEventScreenDrag screenDrag)
        {
            _touches[screenDrag.Index] = screenDrag.Position;

            if (_touches.Count == 2)
            {
                var positions = new System.Collections.Generic.List<Vector2>(_touches.Values);
                float currentDistance = positions[0].DistanceTo(positions[1]);
                if (_initialPinchDistance > 0)
                {
                    float factor = currentDistance / _initialPinchDistance;
                    var newZoom = _initialZoom * factor;
                    _camera.Zoom = newZoom.Clamp(new Vector2(MinZoom, MinZoom), new Vector2(MaxZoom, MaxZoom));
                }
            }
            else if (_touches.Count == 1)
            {
                // Single finger drag = pan
                _camera.Position -= screenDrag.Relative / _camera.Zoom;
            }
        }
    }

    private void Zoom(float factor)
    {
        var newZoom = _camera.Zoom * factor;
        _camera.Zoom = newZoom.Clamp(new Vector2(MinZoom, MinZoom), new Vector2(MaxZoom, MaxZoom));
    }

    private void CenterCamera()
    {
        var game = GameManager.Instance.CurrentGame;
        if (game == null || game.Board.TileCount == 0)
        {
            _camera.Position = Vector2.Zero;
            return;
        }

        // Calculate bounds of all hex tile centers
        float minX = float.MaxValue, minY = float.MaxValue;
        float maxX = float.MinValue, maxY = float.MinValue;
        foreach (var pos in game.Board.Tiles.Keys)
        {
            var screen = GridToScreen(pos);
            minX = Mathf.Min(minX, screen.X - HexWidth / 2);
            minY = Mathf.Min(minY, screen.Y - HexHeight / 2);
            maxX = Mathf.Max(maxX, screen.X + HexWidth / 2);
            maxY = Mathf.Max(maxY, screen.Y + HexHeight / 2);
        }

        _camera.Position = new Vector2((minX + maxX) / 2, (minY + maxY) / 2);
    }

    // --- Board Rendering ---

    private void RenderBoard()
    {
        // Clear existing
        foreach (var child in _tileContainer.GetChildren())
            child.QueueFree();

        var game = GameManager.Instance.CurrentGame;
        if (game == null) return;

        foreach (var (pos, tile) in game.Board.Tiles)
        {
            var display = _tileDisplayScene.Instantiate<TileDisplay>();
            display.Size = new Vector2(HexWidth, HexHeight);
            _tileContainer.AddChild(display);
            var screenPos = GridToScreen(pos);
            // Position the Control so its center aligns with the hex center
            display.Position = screenPos - new Vector2(HexWidth / 2, HexHeight / 2);
            display.Setup(tile.Type, tile.OwnerIndex, tile.OriginalType);
        }

        AddLastPlacedMarker(game);
    }

    /// <summary>Pulsing outline around the most recent tile so the next player can see what changed.</summary>
    private void AddLastPlacedMarker(GameState game)
    {
        if (game.LastPlacedPosition is not { } lastPos || game.Board.GetTile(lastPos) == null)
            return;

        var marker = new Line2D();
        var points = HexPolygon(CellSize * 0.95f);
        marker.Points = points.Append(points[0]).ToArray();
        marker.Width = 6f;
        marker.DefaultColor = PlayerColor(game.LastPlacerIndex);
        marker.JointMode = Line2D.LineJointMode.Round;
        marker.Position = GridToScreen(lastPos);
        marker.ZIndex = 5;
        _tileContainer.AddChild(marker);

        var tween = marker.CreateTween().SetLoops();
        tween.TweenProperty(marker, "modulate:a", 0.35f, 0.6f).SetTrans(Tween.TransitionType.Sine);
        tween.TweenProperty(marker, "modulate:a", 1.0f, 0.6f).SetTrans(Tween.TransitionType.Sine);
    }

    private static Color PlayerColor(int playerIndex) =>
        playerIndex >= 0 && playerIndex < TileColors.PlayerColors.Length
            ? TileColors.PlayerColors[playerIndex]
            : Colors.White;

    private void ShowValidPlacements()
    {
        foreach (var child in _placementContainer.GetChildren())
            child.QueueFree();
        _previews.Clear();

        var game = GameManager.Instance.CurrentGame;
        if (game == null || _turnLocked) return;

        var hexPoints = HexPolygon(CellSize * 0.92f); // slightly smaller for gap
        var selected = _handPanel.SelectedTile;
        var placements = game.Board.GetValidPlacements().ToList();

        // Without a selected tile, just outline where tiles can go
        if (selected == null)
        {
            foreach (var pos in placements)
            {
                var outline = new Polygon2D();
                outline.Polygon = hexPoints;
                outline.Color = TileColors.ValidPlacement with { A = 0.18f };
                outline.Position = GridToScreen(pos);
                _placementContainer.AddChild(outline);
            }
            return;
        }

        foreach (var pos in placements)
            _previews[pos] = game.PreviewPlacement(selected.Type, pos);

        int placer = game.CurrentPlayerIndex;
        int best = _previews.Values.Max(p => p.OwnPoints(placer));

        foreach (var (pos, preview) in _previews)
        {
            int own = preview.OwnPoints(placer);
            bool isBest = own == best && best > 0;
            bool isPreviewed = _previewPos == pos;

            var indicator = new Polygon2D();
            indicator.Polygon = hexPoints;
            indicator.Color = isBest ? TileColors.BestPlacement : TileColors.ValidPlacement;
            if (own == 0 && !isBest) indicator.Color = indicator.Color with { A = 0.3f };
            indicator.Position = GridToScreen(pos);
            _placementContainer.AddChild(indicator);

            if (isPreviewed) continue; // ghost tile + hint explain this spot

            var lines = $"+{own}";
            if (preview.TeamworkPoints > 0) lines += $"\n+{preview.TeamworkPoints} team";
            if (preview.TriggeredEvents.Count > 0) lines += "\nEVENT!";

            var label = new Label();
            label.Text = lines;
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.Size = new Vector2(HexWidth, HexHeight * 0.7f);
            label.Position = GridToScreen(pos) - label.Size / 2;
            label.AddThemeFontSizeOverride("font_size", own >= 10 ? 26 : 30);
            label.AddThemeColorOverride("font_color", Colors.White);
            label.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.85f));
            label.AddThemeConstantOverride("outline_size", 8);
            label.MouseFilter = Control.MouseFilterEnum.Ignore;
            _placementContainer.AddChild(label);
        }

        if (_previewPos is { } ghostPos && _previews.ContainsKey(ghostPos))
            AddGhostTile(selected, ghostPos);
    }

    private void AddGhostTile(Core.Models.Tile tile, GridPosition pos)
    {
        var ghost = _tileDisplayScene.Instantiate<TileDisplay>();
        ghost.Size = new Vector2(HexWidth, HexHeight);
        ghost.MouseFilter = Control.MouseFilterEnum.Ignore;
        _placementContainer.AddChild(ghost);
        ghost.Position = GridToScreen(pos) - new Vector2(HexWidth / 2, HexHeight / 2);
        ghost.PivotOffset = new Vector2(HexWidth / 2, HexHeight / 2);
        ghost.Setup(tile.Type, tile.OwnerIndex);
        ghost.Modulate = new Color(1, 1, 1, 0.8f);

        var tween = ghost.CreateTween().SetLoops();
        tween.TweenProperty(ghost, "scale", new Vector2(1.06f, 1.06f), 0.45f).SetTrans(Tween.TransitionType.Sine);
        tween.TweenProperty(ghost, "scale", Vector2.One, 0.45f).SetTrans(Tween.TransitionType.Sine);
    }

    /// <summary>Explains what placing the selected tile at the previewed spot would do.</summary>
    private string DescribePreview(GameState game, Core.Models.Tile tile, PlacementPreview preview)
    {
        int own = preview.OwnPoints(game.CurrentPlayerIndex);
        var parts = new System.Collections.Generic.List<string>();
        foreach (var item in preview.ScoreBreakdown)
        {
            if (item.Points == 0 && !item.IsWeatherEffect) continue;
            string sign = item.Points >= 0 ? "+" : "";
            parts.Add($"{item.Description} {sign}{item.Points}");
        }

        var text = $"{TileColors.GetTileName(tile.Type)} here: +{own} for you";
        if (parts.Count > 0)
            text += $"  ({string.Join(", ", parts)})";

        foreach (var (playerIndex, bonus) in preview.CollaborationBonuses)
            text += $"\nTeamwork: {game.Players[playerIndex].Name} also gets +{bonus}";
        foreach (var evt in preview.TriggeredEvents)
            text += $"\nTriggers {GameEventInfo.GetName(evt.Type)}!";

        return text + "\nTap again to place it";
    }

    /// <summary>Explains an already-placed tile when tapped with nothing selected.</summary>
    private static string DescribePlacedTile(GameState game, Core.Models.Tile tile)
    {
        if (tile.IsRuins)
        {
            var was = tile.OriginalType.HasValue ? $"Was a {TileColors.GetTileName(tile.OriginalType.Value)}. " : "";
            return $"Ruins: {was}Ruins score nothing and count as no terrain.";
        }

        string owner = tile.OwnerIndex >= 0 && tile.OwnerIndex < game.Players.Count
            ? game.Players[tile.OwnerIndex].Name
            : "nobody";
        int worth = Core.Rules.ScoringEngine.ScoreTile(game.Board, tile.Position, game.Weather.CurrentWeather, game.EventState);
        return $"{TileColors.GetTileName(tile.Type)} built by {owner} - worth {worth} if placed now\n{TileColors.GetScoringHint(tile.Type)}";
    }

    // --- Tile Placement Input ---

    private void HandleBoardInput(InputEvent @event)
    {
        // Act on release so dragging to pan the board never places a tile by accident
        if (@event is not InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left })
            return;
        if (_hasDragged || _turnLocked || _showingEvent || _touches.Count > 1) return;

        // Convert click position to grid coordinates
        var game = GameManager.Instance.CurrentGame;
        if (game == null) return;

        // Get click position in the SubViewport's coordinate space
        var boardViewport = GetNode<SubViewportContainer>("BoardViewport");
        var localPos = boardViewport.GetLocalMousePosition();

        // Transform through camera
        var worldPos = _camera.Position + (localPos - boardViewport.Size / 2) / _camera.Zoom;
        var gridPos = ScreenToGrid(worldPos);

        var tile = _handPanel.SelectedTile;
        if (tile == null)
        {
            // Nothing selected: tapping a placed tile explains it
            var placed = game.Board.GetTile(gridPos);
            _tileHint.Text = placed != null ? DescribePlacedTile(game, placed) : PickTileHint;
            return;
        }

        if (!_previews.TryGetValue(gridPos, out var preview))
        {
            if (_previewPos != null)
            {
                _previewPos = null;
                _tileHint.Text = TileColors.GetScoringHint(tile.Type);
                ShowValidPlacements();
            }
            return;
        }

        // First tap previews the spot; second tap on the same spot places the tile
        if (_previewPos != gridPos)
        {
            _previewPos = gridPos;
            _tileHint.Text = DescribePreview(game, tile, preview);
            try { Input.VibrateHandheld(10); } catch { /* no permission */ }
            PlayPlaceSound(this);
            ShowValidPlacements();
            return;
        }

        PlaceSelectedTile(game, tile, gridPos);
    }

    private void PlaceSelectedTile(GameState game, Core.Models.Tile tile, GridPosition gridPos)
    {
        _previewPos = null;
        _turnLocked = true;
        var result = GameManager.Instance.PlaceTile(tile, gridPos);
        GameManager.Instance.LastPlacementResult = result;

        // Haptic feedback
        try { Input.VibrateHandheld(30); } catch { /* no permission */ }

        // Update UI immediately (before animation)
        _scoreBoard.UpdateScores(game.Players);
        _handPanel.ClearSelection();
        _handPanel.SetLocked(true);
        _tileHint.Text = DescribeResult(game, result);
        RenderBoard();
        ShowValidPlacements();
        UpdateWeatherDisplay(game);

        // Animate the newly placed tile
        AnimatePlacedTile(gridPos, result, game);
    }

    private static string DescribeResult(GameState game, PlacementResult result)
    {
        var placer = game.Players[result.PlacerIndex];
        var text = $"{placer.Name} scored +{result.Points} with a {TileColors.GetTileName(result.PlacedType)}";
        foreach (var (playerIndex, bonus) in result.CollaborationBonuses)
            text += $"\nTeamwork! {game.Players[playerIndex].Name} gets +{bonus}";
        if (result.WeatherChanged)
            text += $"\nThe weather is changing to {GameEventInfo.GetWeatherName(result.CurrentWeather)}!";
        return text;
    }

    private void OnHandTileSelected(int _handIndex)
    {
        _previewPos = null;
        ShowValidPlacements();

        var tile = _handPanel.SelectedTile;
        if (tile != null)
            _tileHint.Text = $"{TileColors.GetScoringHint(tile.Type)}\nNumbers show your points for each spot. Gold = best spot.";
        else
            _tileHint.Text = PickTileHint;
    }

    private void OnMenuPressed()
    {
        GameManager.Instance.GoToMainMenu();
    }

    // --- Tutorial ---

    private static readonly string[] TutorialSteps = new[]
    {
        "Welcome to Realm Builders!\n\nEveryone builds one shared realm, one tile per turn. Most points wins!",
        "1. Tap a tile in your hand at the bottom.\n\nEvery open spot shows how many points it's worth to you. The gold spot is your best move.",
        "2. Tap a spot to preview it, then tap it again to place.\n\nDrag to look around, pinch to zoom.",
        "3. Teamwork! When your tile scores using a friend's tiles, they get half your points too (\"+2 team\").\n\nHelping each other helps everyone climb.",
        "4. Weather changes every few turns and bends the rules - check the top-left corner.\n\nTap any placed tile to see what it does.",
    };

    private void ShowTutorial()
    {
        _tutorialStep = 0;
        _showingTutorial = true;
        _tutorialOverlay.Visible = true;
        _tutorialLabel.Text = TutorialSteps[0];
    }

    private void AdvanceTutorial()
    {
        _tutorialStep++;
        if (_tutorialStep >= TutorialSteps.Length)
        {
            _showingTutorial = false;
            _tutorialOverlay.Visible = false;
        }
        else
        {
            _tutorialLabel.Text = TutorialSteps[_tutorialStep];
        }
    }

    // --- Coordinate Conversion (Pointy-Top Hex, Axial) ---

    private Vector2 GridToScreen(GridPosition pos)
    {
        // Axial to pixel (pointy-top):
        //   x = size * (sqrt(3) * q + sqrt(3)/2 * r)
        //   y = size * (3/2 * r)
        float x = CellSize * (Mathf.Sqrt(3) * pos.Q + Mathf.Sqrt(3) / 2f * pos.R);
        float y = CellSize * (1.5f * pos.R);
        return new Vector2(x, -y); // negate Y for screen coords (Y-down)
    }

    private GridPosition ScreenToGrid(Vector2 screenPos)
    {
        // Pixel to axial (pointy-top) with cube rounding
        float sy = -screenPos.Y; // un-negate Y
        float q = (Mathf.Sqrt(3) / 3f * screenPos.X - 1f / 3f * sy) / CellSize;
        float r = (2f / 3f * sy) / CellSize;

        // Cube round: convert to cube coords, round, fix constraint q+r+s=0
        float s = -q - r;
        int rq = Mathf.RoundToInt(q);
        int rr = Mathf.RoundToInt(r);
        int rs = Mathf.RoundToInt(s);

        float dq = Mathf.Abs(rq - q);
        float dr = Mathf.Abs(rr - r);
        float ds = Mathf.Abs(rs - s);

        if (dq > dr && dq > ds)
            rq = -rr - rs;
        else if (dr > ds)
            rr = -rq - rs;
        // else rs = -rq - rr (don't need s)

        return new GridPosition(rq, rr);
    }

    /// <summary>Creates a pointy-top hex polygon centered at origin with given size.</summary>
    private static Vector2[] HexPolygon(float size)
    {
        var points = new Vector2[6];
        for (int i = 0; i < 6; i++)
        {
            float angle = Mathf.DegToRad(60 * i - 30); // pointy-top starts at -30°
            points[i] = new Vector2(size * Mathf.Cos(angle), size * Mathf.Sin(angle));
        }
        return points;
    }

    // --- Animations ---

    private bool _exiting;

    public override void _ExitTree()
    {
        _exiting = true;
    }

    private void AnimatePlacedTile(GridPosition gridPos, PlacementResult result, GameState game)
    {
        // Find the tile display we just rendered for this position
        var targetScreenPos = GridToScreen(gridPos) - new Vector2(HexWidth / 2, HexHeight / 2);
        TileDisplay? placed = null;
        foreach (var child in _tileContainer.GetChildren())
        {
            if (child is TileDisplay td && td.Position.DistanceTo(targetScreenPos) < 2f)
            {
                placed = td;
                break;
            }
        }

        if (placed != null)
        {
            // Scale-in animation: start small, bounce to full size
            placed.Scale = new Vector2(0.3f, 0.3f);
            placed.PivotOffset = new Vector2(HexWidth / 2, HexHeight / 2);
            var tween = CreateTween();
            tween.TweenProperty(placed, "scale", new Vector2(1.1f, 1.1f), 0.15f)
                .SetEase(Tween.EaseType.Out)
                .SetTrans(Tween.TransitionType.Back);
            tween.TweenProperty(placed, "scale", Vector2.One, 0.1f)
                .SetEase(Tween.EaseType.InOut);
        }

        var placerColor = PlayerColor(result.PlacerIndex);

        // Store result for after events
        _pendingResult = result;

        // Show score popup after animation
        var popupTimer = GetTree().CreateTimer(0.15f);
        popupTimer.Timeout += () =>
        {
            if (_exiting || !IsInsideTree()) return;

            if (result.Points > 0)
            {
                var popup = ScorePopup.Create($"+{result.Points}", placerColor, 40);
                popup.Position = GridToScreen(gridPos) + new Vector2(-HexWidth / 2, -CellSize * 1.4f);
                popup.Size = new Vector2(HexWidth, 0);
                _popupLayer.AddChild(popup);
                PlayScoreSound();
            }

            // Stack teamwork popups so each partner sees their own share
            int row = 0;
            foreach (var (playerIndex, bonus) in result.CollaborationBonuses)
            {
                var popup = ScorePopup.Create($"+{bonus} {game.Players[playerIndex].Name}",
                    PlayerColor(playerIndex), 26);
                popup.Position = GridToScreen(gridPos) + new Vector2(-HexWidth, -CellSize * 0.6f + row * 34);
                popup.Size = new Vector2(HexWidth * 2, 0);
                _popupLayer.AddChild(popup);
                row++;
            }
        };

        // After popups: check if we need to show events or weather change, then end turn
        float endDelay = 0.8f;

        // If weather changed, show a brief notification
        if (result.WeatherChanged)
            endDelay = 1.2f; // give more time

        var endTimer = GetTree().CreateTimer(endDelay);
        endTimer.Timeout += () =>
        {
            if (_exiting || !IsInsideTree()) return;

            // Update scores display in case events changed them
            _scoreBoard.UpdateScores(game.Players);

            // Show event popups if any
            if (result.TriggeredEvents.Count > 0)
            {
                foreach (var evt in result.TriggeredEvents)
                    _pendingEvents.Enqueue(evt);

                // Re-render to show any ruins
                RenderBoard();

                ShowEventPopup(_pendingEvents.Dequeue(), game);
                return;
            }

            // If flooding happened, re-render and give a moment
            if (result.FloodedPositions.Count > 0)
            {
                RenderBoard();
            }

            ShowConfirmButton();
        };
    }

    // --- Sound Effects ---

    private void PlayScoreSound()
    {
        try
        {
            var player = new AudioStreamPlayer();
            AddChild(player);
            player.Stream = GenerateTone(880, 0.12f);
            player.VolumeDb = -12;
            player.Play();
            player.Finished += player.QueueFree;
        }
        catch { /* audio not available */ }
    }

    public static void PlayPlaceSound(Node parent)
    {
        try
        {
            var player = new AudioStreamPlayer();
            parent.AddChild(player);
            player.Stream = GenerateTone(440, 0.08f);
            player.VolumeDb = -15;
            player.Play();
            player.Finished += player.QueueFree;
        }
        catch { /* audio not available */ }
    }

    private static AudioStreamWav GenerateTone(float frequency, float duration)
    {
        int sampleRate = 22050;
        int sampleCount = (int)(sampleRate * duration);
        var data = new byte[sampleCount * 2]; // 16-bit mono

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = 1.0f - (float)i / sampleCount; // linear fade
            float sample = Mathf.Sin(2 * Mathf.Pi * frequency * t) * envelope * 0.5f;
            short s = (short)(sample * short.MaxValue);
            data[i * 2] = (byte)(s & 0xFF);
            data[i * 2 + 1] = (byte)((s >> 8) & 0xFF);
        }

        var stream = new AudioStreamWav();
        stream.Format = AudioStreamWav.FormatEnum.Format16Bits;
        stream.MixRate = sampleRate;
        stream.Stereo = false;
        stream.Data = data;
        return stream;
    }
}
