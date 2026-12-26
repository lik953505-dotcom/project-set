using Godot;

public partial class Spring : Area2D
{
	[Export]
	public float LaunchSpeed { get; set; } = 1000.0f;

	private AnimatedSprite2D _sprite;
	private AudioStreamPlayer2D _sound;

	public override void _Ready()
	{
		_sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
		_sound = GetNode<AudioStreamPlayer2D>("AudioStreamPlayer2D");

		BodyEntered += OnBodyEntered;
		_sprite.AnimationFinished += OnAnimationFinished;

		_sprite.Play("idle");
	}

	private void OnBodyEntered(Node2D body)
	{
		// Ignore objects that are not robots.
		if (body is not Player robot)
		{
			return;
		}

		// Ignore robots entering from below.
		if (robot.GlobalPosition.Y >= GlobalPosition.Y)
		{
			return;
		}

		// Ask the robot to launch upward.
		if (!robot.TrySpringBounce(LaunchSpeed))
		{
			return;
		}

		_sprite.Stop();
		_sprite.Play("bounce");

		_sound.Play();
	}

	private void OnAnimationFinished()
	{
		if (_sprite.Animation == "bounce")
		{
			_sprite.Play("idle");
		}
	}
}
