using Godot;

public partial class LevelExit : Area2D
{
	[Export] public string Direction { get; set; } = "Right";
	[Export] public string RequiredKeyId { get; set; } = "";

	public bool CanOpen => string.IsNullOrWhiteSpace(RequiredKeyId) ||
		(_manager != null && _manager.HasKey(RequiredKeyId));

	[Export] public int TargetRoom { get; set; } = 1;

	[Export]
	public string ArrivalSide { get; set; } = "Left";

	private LevelManager _manager;

	public override void _Ready()
	{
		Node parent = GetParent();

		while (parent != null &&
			   parent is not LevelManager)
		{
			parent = parent.GetParent();
		}

		_manager = parent as LevelManager;
	}

	public override void _PhysicsProcess(double delta)
	{
		var label = GetNodeOrNull<Label>("Label");
		if (label != null && !string.IsNullOrWhiteSpace(RequiredKeyId))
			label.Text = "NEXT " + (Direction switch { "Top" => "^", "Bottom" => "v", "Left" => "<", _ => ">" }) +
				(CanOpen ? "" : "\nFind the key");

		// Keep checking while one robot waits.
		_manager?.TryExit(this);
	}

	public bool ContainsRobot(CharacterBody2D robot)
	{
		// Find the child node named "Shape".
		var shape = GetNodeOrNull<CollisionShape2D>("Shape");

		// No Shape, or not a rectangle -> not an exit.
		if (shape?.Shape is not RectangleShape2D rect)
			return false;

		// Convert the robot position into the Shape's local space.
		// This includes the Shape's position and scale.
		Vector2 local = shape.ToLocal(robot.GlobalPosition);

		// Rectangle centered on the Shape.
		var area = new Rect2(-rect.Size / 2, rect.Size);

		return area.HasPoint(local);
	}
}
