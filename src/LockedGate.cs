using Godot;

// Visual only: LevelExit and LevelManager still decide who can leave.
public partial class LockedGate : Node2D
{
	private LevelExit _exit;
	private AnimationPlayer _animation;
	private bool _wasOpen;

	public override void _Ready()
	{
		_exit = GetParent() as LevelExit;
		_animation = GetNode<AnimationPlayer>("AnimationPlayer");
		_wasOpen = _exit?.CanOpen ?? false;
		// Restore the appearance immediately when revisiting an unlocked room.
		_animation.Play(_wasOpen ? "1_open" : "0_closed");
		_animation.Seek(_animation.CurrentAnimationLength, true);
	}

	public override void _Process(double delta)
	{
		if (_exit == null || _exit.CanOpen == _wasOpen) return;
		_wasOpen = _exit.CanOpen;
		_animation.Play(_wasOpen ? "1_open" : "0_closed");
	}
}
