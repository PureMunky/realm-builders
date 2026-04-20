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
        _handPanel.ShowHand(game.CurrentPlayer);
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

        string icon = game.Weather.CurrentWeather switch
        {
            WeatherType.ClearSkies => "Sun",
            WeatherType.Rain => "Rain",
            WeatherType.Fog => "Fog",
            WeatherType.Storm => "Storm",
            WeatherType.EnchantedWind => "Wind",
            _ => ""
        };

        _weatherLabel.Text = $"{icon}: {current}  |  Next: {next}\n{effect}";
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
        _confirmBtn.Visible = true;
    }

    private void OnConfirmTurn()
    {
        _confirmBtn.Visible = false;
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
    }

    private void ShowValidPlacements()
    {
        foreach (var child in _placementContainer.GetChildren())
            child.QueueFree();

        var game = GameManager.Instance.CurrentGame;
        if (game == null) return;

        var hexPoints = HexPolygon(CellSize * 0.92f); // slightly smaller for gap

        foreach (var pos in game.Board.GetValidPlacements())
        {
            var indicator = new Polygon2D();
            indicator.Polygon = hexPoints;
            indicator.Color = TileColors.ValidPlacement;
            indicator.Position = GridToScreen(pos);
            _placementContainer.AddChild(indicator);
        }
    }

    // --- Tile Placement Input ---

    private void HandleBoardInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            return;

        if (_handPanel.SelectedTile == null) return;

        // Convert click position to grid coordinates
        var game = GameManager.Instance.CurrentGame;
        if (game == null) return;

        // Get click position in the SubViewport's coordinate space
        var boardViewport = GetNode<SubViewportContainer>("BoardViewport");
        var localPos = boardViewport.GetLocalMousePosition();

        // Transform through camera
        var worldPos = _camera.Position + (localPos - boardViewport.Size / 2) / _camera.Zoom;
        var gridPos = ScreenToGrid(worldPos);

        if (!game.Board.CanPlace(gridPos)) return;

        // Place the tile
        var tile = _handPanel.SelectedTile;
        // Store placement info for turn transition display
        GameManager.Instance.LastPlacedTileType = tile.Type;
        GameManager.Instance.LastPlacerName = game.CurrentPlayer.Name;
        var result = GameManager.Instance.PlaceTile(tile, gridPos);
        GameManager.Instance.LastPlacementResult = result;

        // Haptic feedback
        try { Input.VibrateHandheld(30); } catch { /* no permission */ }

        // Update UI immediately (before animation)
        _scoreBoard.UpdateScores(game.Players);
        _handPanel.ClearSelection();
        _tileHint.Text = "";
        RenderBoard();
        ShowValidPlacements();
        UpdateWeatherDisplay(game);

        // Animate the newly placed tile
        AnimatePlacedTile(gridPos, result, game);
    }

    private void OnHandTileSelected(int _handIndex)
    {
        ShowValidPlacements();

        var tile = _handPanel.SelectedTile;
        if (tile != null)
            _tileHint.Text = TileColors.GetScoringHint(tile.Type);
        else
            _tileHint.Text = "";
    }

    private void OnMenuPressed()
    {
        GameManager.Instance.GoToMainMenu();
    }

    // --- Tutorial ---

    private static readonly string[] TutorialSteps = new[]
    {
        "Welcome to Realm Builders!\n\nPlace tiles to build your realm and earn points.",
        "1. Tap a tile in your hand at the bottom to select it.\n\nThe scoring hint will appear above your hand.",
        "2. Tap a green hex on the board to place your tile.\n\nTiles must be placed next to existing tiles.",
        "3. Points depend on the tile type and its neighbors.\n\nWatch the weather — it changes every 4 turns and affects scoring!",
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

        // Calculate colors now while game state is valid
        int placerIndex = game.Players[(game.CurrentPlayerIndex + game.Players.Count - 1) % game.Players.Count].Index;
        var placerColor = placerIndex < TileColors.PlayerColors.Length
            ? TileColors.PlayerColors[placerIndex]
            : Colors.White;

        // Store result for after events
        _pendingResult = result;

        // Show score popup after animation
        var popupTimer = GetTree().CreateTimer(0.15f);
        popupTimer.Timeout += () =>
        {
            if (_exiting || !IsInsideTree()) return;

            if (result.Points > 0)
            {
                var popup = ScorePopup.Create(result.Points, placerColor);
                popup.Position = GridToScreen(gridPos) + new Vector2(0, -CellSize);
                _popupLayer.AddChild(popup);
                PlayScoreSound();
            }

            foreach (var (playerIndex, bonus) in result.CollaborationBonuses)
            {
                var color = playerIndex < TileColors.PlayerColors.Length
                    ? TileColors.PlayerColors[playerIndex]
                    : Colors.White;
                var popup = ScorePopup.Create(bonus, color);
                popup.Position = GridToScreen(gridPos) + new Vector2(30, -CellSize);
                _popupLayer.AddChild(popup);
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
