using Godot;
using System;

public partial class Robot : CharacterBody2D
{
	public const float Speed = 250.0f;
	public const float JumpVelocity = -750.0f;

	private AnimatedSprite2D _sprite;
	private float _pendingSpringSpeed = 0.0f;

	public override void _Ready()
	{
		_sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
	}

	public override void _PhysicsProcess(double delta)
	{
		Vector2 velocity = Velocity;

		// Apply gravity while airborne.
		if (!IsOnFloor())
		{
			velocity += GetGravity() * (float)delta;
		}

		// Jump only while standing on a surface.
		if (Input.IsActionJustPressed("jump") && IsOnFloor())
		{
			velocity.Y = JumpVelocity;
		}

		// Read horizontal movement.
		float direction = Input.GetAxis("left", "right");

		if (direction != 0.0f)
		{
			velocity.X = direction * Speed;
		}
		else
		{
			velocity.X = Mathf.MoveToward(velocity.X, 0.0f, Speed);
		}

		// Apply a requested spring launch.
		if (_pendingSpringSpeed > 0.0f)
		{
			velocity.Y = -_pendingSpringSpeed;
			_pendingSpringSpeed = 0.0f;
		}

		// Move the robot and resolve collisions.
		Velocity = velocity;
		MoveAndSlide();

		// Update animation after movement.
		if (!IsOnFloor())
		{
			_sprite.Play("jump");
		}
		else if (!Mathf.IsZeroApprox(Velocity.X))
		{
			_sprite.Play("walk");
		}
		else
		{
			_sprite.Play("idle");
		}

		// Face the direction of movement.
		if (direction > 0.0f)
		{
			_sprite.FlipH = false;
		}
		else if (direction < 0.0f)
		{
			_sprite.FlipH = true;
		}
	}

	public bool TrySpringBounce(float launchSpeed)
	{
		// Ignore robots not controlled by this computer.
		if (!IsPhysicsProcessing())
		{
			return false;
		}

		// Ignore contact while moving upward.
		if (Velocity.Y < 0.0f)
		{
			return false;
		}

		// Reject invalid launch speeds.
		if (launchSpeed <= 0.0f)
		{
			return false;
		}

		// Apply this launch during the next physics update.
		_pendingSpringSpeed = launchSpeed;
		return true;
	}
}
