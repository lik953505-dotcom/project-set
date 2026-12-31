using Godot;

public partial class FloorButton : Area2D
{
    [Export] public string DisplayLabel { get; set; } = "A";
    [Export] public string SwitchId { get; set; } = "";
    private RoomCircuits circuits;
    private Node2D plunger;
    private Polygon2D light;
    public bool IsPressed => circuits?.IsPressed(SwitchId) == true;

    public override void _Ready()
    {
        circuits = RoomCircuits.Find(this);
        plunger = GetNode<Node2D>("Plunger");
        light = GetNode<Polygon2D>("Indicator");
        GetNode<Label>("Caption").Text = DisplayLabel;
    }

    public bool ContainsRobot(CharacterBody2D robot)
    {
        var sensor = GetNode<CollisionShape2D>("Shape");
        if (sensor.Shape is not RectangleShape2D rectangle) return false;
        Vector2 local = sensor.ToLocal(robot.GlobalPosition);
        // A centre inside this short strip means the robot is standing on the pad.
        return new Rect2(-rectangle.Size / 2, rectangle.Size).HasPoint(local);
    }

    public override void _PhysicsProcess(double delta)
    {
        circuits?.TryPress(this);
        bool pressed = IsPressed;
        plunger.Position = plunger.Position.Lerp(new Vector2(0, pressed ? 5 : 0),
            Mathf.Min(1, (float)delta * 18));
        light.Color = pressed ? new Color(0.35f, 0.9f, 0.75f) : new Color(0.9f, 0.65f, 0.28f);
    }
}
