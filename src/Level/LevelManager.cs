using Godot;
using System.Collections.Generic;

public partial class LevelManager : Node2D
{
	[Export] public PackedScene RelayCistern { get; set; }
	[Export] public PackedScene TransitVault { get; set; }
	[Export] public Godot.Collections.Array<PackedScene> RoomScenes { get; set; } = new();
	[Export] public Godot.Collections.Array<string> RoomTitles { get; set; } = new();
	public int RoomCount => RoomScenes.Count > 0 ? RoomScenes.Count : 3;
	public int Revision { get; private set; }
	[Export] public bool UseLan { get; set; } = true;

	public int CurrentRoom { get; private set; }
	public bool IsChanging { get; private set; }

	private Node2D _currentRoom;
	private Node2D _startTemplate;
	private CharacterBody2D[] _robots;

	private double _exitCooldown = 1.0;
	private Callable _receiveRoom;
	private Callable _receiveKey;
	private readonly HashSet<string> _collectedKeys = new();
	private Label _roomLabel;

	private const int CopyFlags = (int)(
		Node.DuplicateFlags.Scripts |
		Node.DuplicateFlags.Groups |
		Node.DuplicateFlags.UseInstantiation
	);

	public override void _Ready()
	{
		_robots = new[]
		{
			GetNode<CharacterBody2D>("../Robot"),
			GetNode<CharacterBody2D>("../Robot2")
		};

		_currentRoom = GetNode<Node2D>("StartRoom");

		// Keep a copy so we can return to the starting map.
		_startTemplate =
			(Node2D)_currentRoom.Duplicate(CopyFlags);

		var ui = new CanvasLayer
		{
			Name = "RoomStatus",
			Layer = 2
		};

		AddChild(ui);

		_roomLabel = new Label
		{
			Position = new Vector2(12, 60),
			MouseFilter = Control.MouseFilterEnum.Ignore
		};

		ui.AddChild(_roomLabel);
		UpdateLabel();

		if (UseLan)
		{
			_receiveRoom = new Callable(this, nameof(ReceiveRoom));

			GDSync.ExposeFunction(_receiveRoom, GDSync.EXPOSE_PERMISSION.HOST);

			_receiveKey = new Callable(this, nameof(ReceiveKey));
			GDSync.ExposeFunction(_receiveKey, GDSync.EXPOSE_PERMISSION.HOST);
			GDSync.ClientJoined += OnClientJoined;
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		_exitCooldown = Mathf.Max(0, _exitCooldown - delta);
	}


	public bool HasKey(string keyId) => _collectedKeys.Contains(keyId);

	public void TryCollectKey(RoomKey key)
	{
		if (IsChanging || HasKey(key.KeyId) || string.IsNullOrWhiteSpace(key.KeyId)) return;
		if (UseLan && (!GDSync.IsActive() || !GDSync.IsHost() || GDSync.GetLobbyPlayerCount() != 2)) return;
		foreach (var robot in _robots)
		{
			if (!robot.Visible || !key.ContainsRobot(robot)) continue;
			ReceiveKey(key.KeyId);
			if (UseLan && GDSync.IsActive()) GDSync.CallFunc(_receiveKey, key.KeyId);
			return;
		}
	}

	// Host-only exposed function. Keys belong to the team and survive room reloads.
	public void ReceiveKey(string keyId)
	{
		if (string.IsNullOrWhiteSpace(keyId)) return;
		_collectedKeys.Add(keyId);
		foreach (Node node in GetTree().GetNodesInGroup("room_keys"))
			if (node is RoomKey key) key.Refresh();
		if (_roomLabel != null) UpdateLabel();
	}

	public void TryExit(LevelExit exit)
	{
		if (IsChanging || _exitCooldown > 0 || !exit.CanOpen)
			return;

		// Only the host decides when both players can leave.
		if (UseLan && (!GDSync.IsActive() || !GDSync.IsHost() || GDSync.GetLobbyPlayerCount() != 2))
		{
			return;
		}

		foreach (var robot in _robots)
		{
			if (!robot.Visible ||
				!exit.ContainsRobot(robot))
			{
				return;
			}
		}

		bool hasLocalControl = _robots[0].IsPhysicsProcessing() || _robots[1].IsPhysicsProcessing();

		if (!hasLocalControl)
			return;

		RequestRoom(exit.TargetRoom, exit.ArrivalSide);
	}

	public void RequestRoom( int roomNumber, string arrivalSide = "Left")
	{
		if (IsChanging || roomNumber < 0 || roomNumber >= RoomCount)
		{
			return;
		}

		if (UseLan && GDSync.IsActive())
		{
			if (!GDSync.IsHost())
				return;

			// Tell the other computer to load the same room.
			GDSync.CallFunc(_receiveRoom, roomNumber, arrivalSide, Revision + 1);
		}

		ReceiveRoom(roomNumber, arrivalSide, Revision + 1);
	}

	public void ReceiveRoom(int roomNumber, string arrivalSide, int revision = -1)
	{
		if (IsChanging || roomNumber < 0 || roomNumber >= RoomCount)
		{
			return;
		}

		if (revision >= 0 && revision <= Revision) return;
		IsChanging = true;
		Revision = revision >= 0 ? revision : Revision + 1;

		// Change rooms after the current physics operation.
		Callable.From(() => ChangeRoom(roomNumber, arrivalSide)).CallDeferred();
	}

	private async void ChangeRoom(int number, string side)
	{
		Node2D next = RoomScenes.Count > 0 ? RoomScenes[number]?.Instantiate<Node2D>() : number switch
		{
			0 => (Node2D)_startTemplate.Duplicate(CopyFlags),
			1 => RelayCistern?.Instantiate<Node2D>(),
			2 => TransitVault?.Instantiate<Node2D>(),
			_ => null
		};

		if (next == null)
		{
			GD.PushError(
                "Assign RelayCistern and TransitVault on Rooms."
			);

			IsChanging = false;
			return;
		}

		string markerName = "Start" + side;

		Marker2D start = next.GetNodeOrNull<Marker2D>(markerName);

		if (start == null)
		{
			GD.PushError( "Room requires StartLeft and StartRight markers."
			);

			next.Free();
			IsChanging = false;
			return;
		}

		GetNodeOrNull<RobotLanSession>("../CanvasLayer")?.BeginLevelTransition();

		// Remember which robot this computer controls.
		bool[] enabled =
		{
			_robots[0].IsPhysicsProcessing(),
			_robots[1].IsPhysicsProcessing()
		};

		foreach (var robot in _robots)
			robot.SetPhysicsProcess(false);

		RemoveChild(_currentRoom);
		_currentRoom.QueueFree();

		AddChild(next);

		_currentRoom = next;
		CurrentRoom = number;

		for (int i = 0; i < _robots.Length; i++)
		{
			// Place the robots beside each other.
			_robots[i].GlobalPosition =
				start.GlobalPosition +
				new Vector2(i * 42, 0);

			_robots[i].Velocity = Vector2.Zero;

			foreach (Node child in _robots[i].GetChildren())
			{
				if (child is Camera2D camera)
					camera.ResetSmoothing();
			}
		}

		// Let the physics engine register the new map.
		await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);

		await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);

		if (!IsInsideTree())
			return;

		for (int i = 0; i < _robots.Length; i++)
			_robots[i].SetPhysicsProcess(enabled[i]);

		_exitCooldown = 1.0;
		GetNodeOrNull<RobotLanSession>("../CanvasLayer")?.EndLevelTransition();
		IsChanging = false;

		UpdateLabel();
		GD.Print($"Room {number}: {_currentRoom.Name}");
	}

	private void UpdateLabel()
	{
		string title = RoomTitles.Count > CurrentRoom ? RoomTitles[CurrentRoom] : CurrentRoom switch
		{
			0 => "Starting Area",
			1 => "Relay Cistern",
			_ => "Transit Vault"
		};

		_roomLabel.Text =
			$"{CurrentRoom + 1}/{RoomCount}  {title}" + "  |  Find key, then BOTH meet at exit" + $"  |  Team keys: {_collectedKeys.Count}";
	}

	private async void OnClientJoined(int clientId)
	{
		if (!GDSync.IsHost())
			return;

		await ToSignal(GetTree().CreateTimer(0.4), Timer.SignalName.Timeout);

		if (IsInsideTree() && GDSync.IsActive() && GDSync.IsHost())
		{
			foreach (string keyId in _collectedKeys)
				GDSync.CallFuncOn(clientId, _receiveKey, keyId);
			if (CurrentRoom != 0 || Revision != 0)
				GDSync.CallFuncOn(clientId, _receiveRoom, CurrentRoom, "Left", Revision);
		}
	}

	public override void _ExitTree()
	{
		if (UseLan)
		{
			GDSync.ClientJoined -= OnClientJoined;
			GDSync.HideFunction(_receiveRoom);
			GDSync.HideFunction(_receiveKey);
		}

		if (GodotObject.IsInstanceValid(_startTemplate))
			_startTemplate.Free();
	}
}
