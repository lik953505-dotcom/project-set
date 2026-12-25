using Godot;


public partial class Robot : CharacterBody2D
{
	public const float Speed = 250.0f;
	public const float JumpVelocity = -750.0f;


	// Shared by both robots so one key press is only used once.
	private static bool magnetKeyWasDown;


	private AnimatedSprite2D animatedSprite;
	private RobotCarry robotCarry;
	private ItemMagnet itemMagnet;
	private Callable receiveMagnetPosition;


	public override void _Ready()
	{
		animatedSprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
		robotCarry = GetNodeOrNull<RobotCarry>("CarryArea");
		itemMagnet = GetNodeOrNull<ItemMagnet>("MagnetArea");


		// Lets the robots find each other for the magnet.
		AddToGroup("Robots");


		// Lets the other computer call ReceiveMagnetPosition through GD-Sync.
		receiveMagnetPosition = new Callable(this, nameof(ReceiveMagnetPosition));
		GDSync.ExposeFunction(receiveMagnetPosition);
	}


	public override void _ExitTree()
	{
		GDSync.HideFunction(receiveMagnetPosition);
	}


	// Finds the other robot in the level and sets it as the magnet target.
	private bool FindMagnetTarget()
	{
		foreach (Node node in GetTree().GetNodesInGroup("Robots"))
		{
			if (node is Robot otherRobot && otherRobot != this)
			{
				itemMagnet.Configure(this, otherRobot);
				return true;
			}
		}


		return false;
	}


	private void UseMagnet()
	{
		if (itemMagnet == null)
		{
			GD.Print("Magnet: MagnetArea is missing or ItemMagnet.cs is not attached to it.");
			return;
		}


		if (itemMagnet.IsMagnetized == false && FindMagnetTarget() == false)
		{
			GD.Print("Magnet: there is no other robot in the level.");
			return;
		}


		itemMagnet.ToggleMagnet();
	}


	// Tells the computer that controls this robot where the magnet moved it.
	public void SendMagnetPosition(Vector2 position)
	{
		if (GDSync.IsActive() && GDSync.GetLobbyPlayerCount() > 1)
		{
			GDSync.CallFunc(receiveMagnetPosition, position);
		}
	}


	public void ReceiveMagnetPosition(Vector2 position)
	{
		// Only the computer that controls this robot runs its physics.
		if (IsPhysicsProcessing() && position.IsFinite())
		{
			GlobalPosition = position;
			Velocity = Vector2.Zero;
		}
	}


	public override void _PhysicsProcess(double delta)
	{
		bool isMagnetizing = itemMagnet != null && itemMagnet.IsMagnetized;


		// Press Q to lift your teammate. Press Q again to release them.
		if (robotCarry != null && isMagnetizing == false && Input.IsActionJustPressed("Stack"))
		{
			int facingDirection = 1;
			if (animatedSprite.FlipH)
			{
				facingDirection = -1;
			}
			Vector2 releasePosition = GlobalPosition + new Vector2(facingDirection * 24.0f, 0.0f);
			Vector2 releaseVelocity = new Vector2(facingDirection * 120.0f, -150.0f);
			robotCarry.ToggleCarry(IsOnFloor(), releasePosition, releaseVelocity);
		}


		// Press M to pull your teammate in. They are let go when they arrive.
		// This reads the M key directly, so no Input Map action is needed.
		bool magnetKeyIsDown = Input.IsPhysicalKeyPressed(Key.M);
		bool magnetKeyPressed = magnetKeyIsDown && magnetKeyWasDown == false;
		magnetKeyWasDown = magnetKeyIsDown;
		if (magnetKeyPressed)
		{
			UseMagnet();
		}


		// Use A and D to move left and right, and W to jump.
		Vector2 velocity = Velocity;
		float horizontalDirection = Input.GetAxis("left", "right");
		velocity.X = horizontalDirection * Speed;


		if (IsOnFloor() == false)
		{
			velocity = velocity + GetGravity() * (float)delta;
		}
		else if (Input.IsActionJustPressed("jump"))
		{
			velocity.Y = JumpVelocity;
		}


		Velocity = velocity;
		MoveAndSlide();


		if (horizontalDirection < 0.0f)
		{
			animatedSprite.FlipH = true;
		}
		else if (horizontalDirection > 0.0f)
		{
			animatedSprite.FlipH = false;
		}


		if (IsOnFloor() == false)
		{
			animatedSprite.Play("jump");
		}
		else if (Mathf.IsZeroApprox(Velocity.X))
		{
			animatedSprite.Play("idle");
		}
		else
		{
			animatedSprite.Play("walk");
		}
	}


	// Called by a spring on the computer that controls this robot.
	public bool TrySpringBounce(float launchSpeed)
	{
		if (!IsPhysicsProcessing() || !Visible || !float.IsFinite(launchSpeed)
			|| launchSpeed <= 0 || Velocity.Y < -1.0f)
			return false;


		Velocity = new Vector2(Velocity.X, -launchSpeed);
		return true;
	}
}
