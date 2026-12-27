using System.Runtime.CompilerServices;
using Godot;
// control player movement and input, animation
// assign player ownership

public partial class Player : CharacterBody2D
{
	public const float Speed = 300.0f;
	public const float JumpVelocity = -1000.0f;

	private AnimatedSprite2D animatedSprite;
	//private RobotCarry robotCarry;


	private Callable ownerChangedCallback;
	// Callable is a method reference, used for signal callback

	public override void _Ready()
	{
		animatedSprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
//robotCarry = GetNodeOrNull<RobotCarry>("CarryArea");

		// Listen for ownership changes
		ownerChangedCallback = Callable.From<int>(OnOwnerChanged);
		GDSync.ConnectGDSyncOwnerChanged(this, ownerChangedCallback);

	}

	private void OnOwnerChanged(int ownerId)
	{
		bool isOwner = GDSync.IsGDSyncOwner(this);

		// Only enable the local player's camera
		GetNode<Camera2D>("Camera2D").Enabled = GDSync.IsGDSyncOwner(this);
	}


	public override void _PhysicsProcess(double delta)
	{
		// only the owner can control the robot
		if (!GDSync.IsGDSyncOwner(this))
		{
			return;
		}
		// Press Q to lift your teammate. Press Q again to release them.
		//if (robotCarry != null && Input.IsActionJustPressed("Stack"))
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
			//robotCarry.ToggleCarry(IsOnFloor(), releasePosition, releaseVelocity);
		}

		// Use A and D to move left and right, and W to jump.
		Vector2 velocity = Velocity;
		float horizontalDirection = Input.GetAxis("left", "right");
		velocity.X = horizontalDirection * Speed;

		if (!IsOnFloor())
		{
			velocity = velocity + GetGravity() * (float)delta;
		}
		else if (Input.IsActionJustPressed("jump"))
		{
			velocity.Y = JumpVelocity;
		}

		Velocity = velocity;
		MoveAndSlide();
		UpdateAnimation();
	}

	private void UpdateAnimation()
	{
		float horizontalSpeed = Velocity.X;
		bool moving = !Mathf.IsZeroApprox(horizontalSpeed);
		if (moving)
		{
			animatedSprite.FlipH = horizontalSpeed < 0;
		}

		// Update the animation state.
		if (!IsOnFloor())
		{
			PlayAnimation("jump");
		}
		else if (moving)
		{
			PlayAnimation("walk", Mathf.Abs(horizontalSpeed) / Speed);
		}
		else
		{
			PlayAnimation("idle");
		}
	}
	private void PlayAnimation(string name, float speed = 1.0f)
	{
		animatedSprite.SpeedScale = speed;

		// Only synchronize when the animation changes or stops
		if (animatedSprite.Animation != name || !animatedSprite.IsPlaying())
		{
			animatedSprite.Call("play_synced", name);
		}
	}

	// use them in future
	private void Spawn()
	{
		if (!GDSync.IsGDSyncOwner(this))
		{
			return;
		}
	}

	private void Kill()
	{
		if (!GDSync.IsGDSyncOwner(this))
		{
			return;
		}
	}

	// Called by a spring on the computer that controls this robot.
	public bool TrySpringBounce(float launchSpeed)
	{
		if (!GDSync.IsGDSyncOwner(this))
		{
			return false;
		}

		if (!IsPhysicsProcessing() || !Visible || !float.IsFinite(launchSpeed)
			|| launchSpeed <= 0 || Velocity.Y < -1.0f)
			return false;

		Velocity = new Vector2(Velocity.X, -launchSpeed);
		return true;
	}

	public override void _ExitTree()
	{
		// Stop listening for ownership changes
		GDSync.DisconnectGDSyncOwnerChanged(this, ownerChangedCallback);
	}
}
