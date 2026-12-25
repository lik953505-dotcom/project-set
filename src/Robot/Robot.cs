using Godot;

public partial class Robot : CharacterBody2D
{
	public const float Speed = 250.0f;
	public const float JumpVelocity = -750.0f;

	private AnimatedSprite2D animatedSprite;
	private RobotCarry robotCarry;

	[Export] public Camera2D PlayerCamera { get; set; }
    private Callable ownerChangedCallback;

	public override void _Ready()
	{
		animatedSprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
		robotCarry = GetNodeOrNull<RobotCarry>("CarryArea");

		// Listen for ownership changes
        ownerChangedCallback = Callable.From<int>(OnOwnerChanged);
        GDSync.ConnectGDSyncOwnerChanged(this, ownerChangedCallback);

        // Set the initial camera state
        PlayerCamera.Enabled = GDSync.IsGDSyncOwner(this);
	}

	private void OnOwnerChanged(int ownerId)
    {
        bool isOwner = GDSync.IsGDSyncOwner(this);

        // Only enable the local player's camera
        PlayerCamera.Enabled = isOwner;
    }


	public override void _PhysicsProcess(double delta)
	{
		// Press Q to lift your teammate. Press Q again to release them.
		if (robotCarry != null && Input.IsActionJustPressed("Stack"))
		{
			//tight
			int facingDirection = 1;
			if (animatedSprite.FlipH)
			{
				// left
				facingDirection = -1;
			}
			// offset to relase robot on ground
			Vector2 releasePosition = GlobalPosition + new Vector2(facingDirection * 24.0f, 0.0f);
			Vector2 releaseVelocity = new Vector2(facingDirection * 120.0f, -150.0f);
			robotCarry.ToggleCarry(IsOnFloor(), releasePosition, releaseVelocity);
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
