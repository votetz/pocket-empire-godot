using Godot;
using PocketEmpire.Config;
using PocketEmpire.Tiles;
using PocketEmpire.World;

namespace PocketEmpire.Godot;

public partial class MainController : Node2D
{
	[Export] public int MapWidth { get; set; } = 35;
	[Export] public int MapHeight { get; set; } = 35;
	[Export] public long WorldSeed { get; set; } = 12345;

	private MapView _mapView = null!;
	private CameraController _camera = null!;
	private Label _infoLabel = null!;
	private Button _regenerateButton = null!;

	private Map? _currentMap;

	public override void _Ready()
	{
		_mapView = GetNode<MapView>("MapView");
		_camera = GetNode<CameraController>("Camera2D");
		_infoLabel = GetNode<Label>("CanvasLayer/Panel/Margin/VBox/LabelInfo");
		_regenerateButton = GetNode<Button>("CanvasLayer/Panel/Margin/VBox/Regenerate");

		_regenerateButton.Pressed += OnRegeneratePressed;

		LoadConfigs();
		GenerateAndRender(WorldSeed);
		_camera.FocusOn(_mapView.ToGlobal(_mapView.GetMapCenterLocal(_currentMap!)));
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F11 })
		{
			var mode = DisplayServer.WindowGetMode();
			DisplayServer.WindowSetMode(mode == DisplayServer.WindowMode.Fullscreen
				? DisplayServer.WindowMode.Windowed
				: DisplayServer.WindowMode.Fullscreen);
			return;
		}

		if (_currentMap is null) return;

		if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
		{
			var tile = _mapView.GetTileAtLocalMouse(_currentMap);
			if (tile is null) return;

			_infoLabel.Text =
				$"Seed: {WorldSeed}\n" +
				$"Hex (q, r): ({tile.Q}, {tile.R})\n" +
				$"Type: {tile.Type}\n" +
				$"Move Cost: {tile.Type.MovementCost()}\n" +
				$"Defend Bonus: {tile.Type.DefendBonus()}\n" +
				$"Attack Mod: {tile.Type.AttackModifier()}\n" +
				$"Passable: {!tile.Type.BlocksMovement()}";
		}
	}

	private void OnRegeneratePressed()
	{
		long nextSeed = Random.Shared.Next(1, int.MaxValue);
		GenerateAndRender(nextSeed);
	}

	private void GenerateAndRender(long seed)
	{
		WorldSeed = seed;
		_currentMap = MapGenerator.GenerateRandomMap(MapWidth, MapHeight, seed);
		_mapView.RenderMap(_currentMap);
		_infoLabel.Text = $"Seed: {WorldSeed}\nMap: {MapWidth}x{MapHeight}\nЛКМ — инфо тайла\nПКМ/СКМ — тянуть, WASD — камера";
	}

	private static void LoadConfigs()
	{
		string baseResources = Path.Combine(AppContext.BaseDirectory, "resources");
		if (!Directory.Exists(baseResources))
			baseResources = ProjectSettings.GlobalizePath("res://../../resources");

		GameConfigLoader.LoadAllFromDirectory(baseResources);
	}
}
