using Godot;

// A coin-style pickup. The host checks both robots, so either player can collect it.
public partial class RoomKey : Area2D
{
    [Export] public string KeyId { get; set; } = "start_key";
    private LevelManager _manager;

    public override void _Ready()
    {
        AddToGroup("room_keys");
        for (Node parent = GetParent(); parent != null; parent = parent.GetParent())
            if (parent is LevelManager manager) { _manager = manager; break; }
        Refresh();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Visible) _manager?.TryCollectKey(this);
    }

    public bool ContainsRobot(CharacterBody2D robot)
    {
        var shape = GetNodeOrNull<CollisionShape2D>("Shape");
        if (shape?.Shape is not RectangleShape2D rectangle) return false;
        // The small margin includes the robot body, not only its centre point.
        return new Rect2(-rectangle.Size / 2, rectangle.Size).Grow(4)
            .HasPoint(shape.ToLocal(robot.GlobalPosition));
    }

    public void Refresh()
    {
        Visible = _manager == null || !_manager.HasKey(KeyId);
    }
}
