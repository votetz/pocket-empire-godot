using Godot;

namespace PocketEmpire.Godot;

public partial class CameraController : Camera2D
{
	[ExportGroup("Movement")]
	[Export] public float MoveSpeed { get; set; } = 600.0f;
	[Export] public float SmoothSpeed { get; set; } = 12.0f;
	[Export] public float DragSensitivity { get; set; } = 1.0f;

	[ExportGroup("Zoom")]
	[Export] public float ZoomStep { get; set; } = 0.15f;
	[Export] public float MinZoom { get; set; } = 0.4f;
	[Export] public float MaxZoom { get; set; } = 3.5f;

	private bool _dragging;
	private Vector2 _targetPosition;

	public override void _Ready()
	{
		MakeCurrent();
		PositionSmoothingEnabled = false;
		_targetPosition = GlobalPosition;
	}

	public void FocusOn(Vector2 worldPosition)
	{
		_targetPosition = worldPosition;
		GlobalPosition = worldPosition;
	}

	public override void _Process(double delta)
	{
		var direction = Vector2.Zero;
		if (Input.IsPhysicalKeyPressed(Key.W) || Input.IsPhysicalKeyPressed(Key.Up)) direction.Y -= 1.0f;
		if (Input.IsPhysicalKeyPressed(Key.S) || Input.IsPhysicalKeyPressed(Key.Down)) direction.Y += 1.0f;
		if (Input.IsPhysicalKeyPressed(Key.A) || Input.IsPhysicalKeyPressed(Key.Left)) direction.X -= 1.0f;
		if (Input.IsPhysicalKeyPressed(Key.D) || Input.IsPhysicalKeyPressed(Key.Right)) direction.X += 1.0f;

		if (direction != Vector2.Zero)
		{
			direction = direction.Normalized();
			_targetPosition += direction * MoveSpeed * (float)delta / Zoom.X;
		}

		GlobalPosition = GlobalPosition.Lerp(
			_targetPosition,
			1.0f - Mathf.Exp(-SmoothSpeed * (float)delta));
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventMouseButton mb)
		{
			if (mb.ButtonIndex is MouseButton.Right or MouseButton.Middle)
				_dragging = mb.Pressed;

			if (mb.Pressed && mb.ButtonIndex == MouseButton.WheelUp)
				ChangeZoom(1.0f + ZoomStep);

			if (mb.Pressed && mb.ButtonIndex == MouseButton.WheelDown)
				ChangeZoom(1.0f / (1.0f + ZoomStep));
		}

		if (@event is InputEventMouseMotion motion && _dragging)
		{
			Vector2 movement = motion.Relative / Zoom.X;
			_targetPosition -= movement * DragSensitivity;
			GlobalPosition = _targetPosition;
		}
	}

	private void ChangeZoom(float factor)
	{
		float newZoom = Mathf.Clamp(Zoom.X * factor, MinZoom, MaxZoom);
		Zoom = new Vector2(newZoom, newZoom);
	}
}
