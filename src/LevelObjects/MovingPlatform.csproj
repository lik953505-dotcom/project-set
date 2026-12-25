using Godot;
using System;

// Restored from our earlier room lesson: one complete cosine-shaped round trip.
[Tool]
public partial class MovingPlatform : AnimatableBody2D
{
	[Export] public Vector2 TravelOffset { get; set; } = new(192, 0);
	[Export(PropertyHint.Range, "2,20,0.1")]
	public float RoundTripSeconds { get; set; } = 6.0f;
	[Export] public float PhaseSeconds { get; set; } = 0.0f;
	[Export] public bool UseSharedLanClock { get; set; } = true;
	[Export] public bool MossTop { get; set; } = false;

	private Vector2 _start;
	private double _elapsed;
	private bool _hasLanClock;

	public override void _Ready()
	{
		EnsurePlatformTilesVisible();
		if (Engine.IsEditorHint()) return;

		_start = Position;
		SyncToPhysics = true;
		// Update the floor before the robot reads its floor velocity.
		ProcessPhysicsPriority = -50;
		_hasLanClock = GetNodeOrNull<Node>("/root/GDSyncSharp") != null;
		var moss = GetNodeOrNull<Sprite2D>("MossStrip");
		if (moss != null) moss.Visible = MossTop;
	}

	private void EnsurePlatformTilesVisible()
	{
		// Keep the existing atlas, painted cells, scale, position and collision shapes.
		var tiles = GetNodeOrNull<TileMapLayer>("PlatformTiles");
		if (tiles == null)
		{
			GD.PushWarning($"{Name}: PlatformTiles must be a child of the moving body.");
			return;
		}
		Show();
		tiles.Enabled = true;
		tiles.Show();
		// Draw the moving tiles above static terrain at the same Canvas layer.
		tiles.ZIndex = 1;
		tiles.UpdateInternals();
		tiles.QueueRedraw();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (Engine.IsEditorHint()) return;
		_elapsed += delta;
		double seconds = _elapsed;

		// Both peers evaluate the same motion; RobotLanSession.cs stays unchanged.
		if (UseSharedLanClock && _hasLanClock &&
			GDSync.IsActive() && GDSync.GetLobbyPlayerCount() == 2)
		{
			seconds = GetNode<Node>("/root/GDSync").Call("get_multiplayer_time").AsDouble();
		}

		double period = Math.Max(RoundTripSeconds, 0.1f);
		double phase = ((seconds + PhaseSeconds) % period) / period;
		float progress = (float)((1.0 - Math.Cos(phase * Math.Tau)) * 0.5);
		Position = _start + TravelOffset * progress;
	}
}
