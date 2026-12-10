using Godot;
using System;

public partial class Robot : CharacterBody2D
{
	public const float Speed = 250.0f;
	public const float JumpVelocity = -750.0f;
	private AnimatedSprite2D _sprite;

	public override void _Ready()
	{
		_sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
	}

	public override void _PhysicsProcess(double delta)
	{
		// add animation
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


		Vector2 velocity = Velocity;

		// Add the gravity.
		if (!IsOnFloor())
		{
			velocity += GetGravity() * (float)delta;
		}

		// Handle Jump.
		if (Input.IsActionJustPressed("jump") && IsOnFloor())
		{
			velocity.Y = JumpVelocity;
		}

		// Get the input direction and handle the movement/deceleration.
		// As good practice, you should replace UI actions with custom gameplay actions.
		float direction = Input.GetAxis("left", "right");

		// direction gives -1, 0, 1
		if (direction != 0f)
		{
			velocity.X = direction * Speed;
		}
		else
		{
			velocity.X = Mathf.MoveToward(Velocity.X, 0, Speed);
		}

		Velocity = velocity;

		MoveAndSlide();
		// physic finished here

		// flip animation
		if (direction == 1f){
			_sprite.FlipH = false;
		}
		if (direction == -1f)
		{
			_sprite.FlipH = true;
		}
		
		
	}
}
