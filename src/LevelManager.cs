using Godot;

public partial class LevelManager : Node2D
{
	[Export] public PackedScene RelayCistern { get; set; }
	[Export] public PackedScene TransitVault { get; set; }
	[Export] public bool UseLan { get; set; } = true;

	public int CurrentRoom { get; private set; }
	public bool IsChanging { get; private set; }

	private Node2D _currentRoom;
	private Node2D _startTemplate;
	private CharacterBody2D[] _robots;

	private double _exitCooldown = 1.0;
	private Callable _receiveRoom;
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

			GDSync.ClientJoined += OnClientJoined;
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		_exitCooldown = Mathf.Max(0, _exitCooldown - delta);
	}

	public void TryExit(LevelExit exit)
	{
		if (IsChanging || _exitCooldown > 0)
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
		if (IsChanging || roomNumber < 0 || roomNumber > 2)
		{
			return;
		}

		if (UseLan && GDSync.IsActive())
		{
			if (!GDSync.IsHost())
				return;

			// Tell the other computer to load the same room.
			GDSync.CallFunc(_receiveRoom, roomNumber, arrivalSide);
		}

		ReceiveRoom(roomNumber, arrivalSide);
	}

	public void ReceiveRoom(int roomNumber, string arrivalSide)
	{
		if (IsChanging || roomNumber < 0 || roomNumber > 2)
		{
			return;
		}

		IsChanging = true;

		// Change rooms after the current physics operation.
		Callable.From(() => ChangeRoom(roomNumber, arrivalSide)).CallDeferred();
	}

	private async void ChangeRoom(int number, string side)
	{
		Node2D next = number switch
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

		string markerName = side == "Right" ? "StartRight" : "StartLeft";

		Marker2D start = next.GetNodeOrNull<Marker2D>(markerName);

		if (start == null)
		{
			GD.PushError( "Room requires StartLeft and StartRight markers."
			);

			next.Free();
			IsChanging = false;
			return;
		}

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

		await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame	);

		if (!IsInsideTree())
			return;

		for (int i = 0; i < _robots.Length; i++)
			_robots[i].SetPhysicsProcess(enabled[i]);

		_exitCooldown = 1.0;
		IsChanging = false;

		UpdateLabel();
		GD.Print($"Room {number}: {_currentRoom.Name}");
	}

	private void UpdateLabel()
	{
		string title = CurrentRoom switch
		{
			0 => "Starting Area",
			1 => "Relay Cistern",
			_ => "Transit Vault"
		};

		_roomLabel.Text =
			$"{CurrentRoom + 1}/3  {title}" + "  |  Meet at the marked exit";
	}

	private async void OnClientJoined(int clientId)
	{
		if (!GDSync.IsHost() || CurrentRoom == 0)
			return;

		await ToSignal(GetTree().CreateTimer(0.4), Timer.SignalName.Timeout);

		if (IsInsideTree() && GDSync.IsActive() && GDSync.IsHost())
		{
			GDSync.CallFuncOn( clientId, _receiveRoom, CurrentRoom, "Left");
		}
	}

	public override void _ExitTree()
	{
		if (UseLan)
		{
			GDSync.ClientJoined -= OnClientJoined;
			GDSync.HideFunction(_receiveRoom);
		}

		if (GodotObject.IsInstanceValid(_startTemplate))
			_startTemplate.Free();
	}
}
