using Godot;

public partial class Game : Node
{
	private int _physicsTicks;

	public override void _PhysicsProcess(double delta)
	{
		_physicsTicks++;

		if (_physicsTicks == 60)
		{
			GD.Print("Game loop is running: 60 physics ticks completed.");
		}
	}
}
