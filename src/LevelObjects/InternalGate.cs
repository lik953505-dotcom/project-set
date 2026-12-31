using Godot;
using Godot.Collections;

// A physical shutter inside a room. It never calls RequestRoom or changes maps.
public partial class InternalGate : Node2D
{
    [Export] public string DisplayLabel { get; set; } = "A";
    [Export] public Array<string> RequiredSwitches { get; set; } = new();
    [Export] public string RequiredKeyId { get; set; } = "";
    [Export] public float OpenDistance { get; set; } = 144;
    private RoomCircuits circuits;
    private LevelManager rooms;
    private CollisionShape2D barrier;
    private Node2D bars;
    private Polygon2D light;
    private float progress;
    private bool collisionRemoved;

    public bool IsOpen { get; private set; }

    public override void _Ready()
    {
        circuits = RoomCircuits.Find(this);
        for (Node parent = GetParent(); parent != null; parent = parent.GetParent())
            if (parent is LevelManager manager) { rooms = manager; break; }
        barrier = GetNode<CollisionShape2D>("Barrier/Shape");
        bars = GetNode<Node2D>("Bars");
        light = GetNode<Polygon2D>("Indicator");
        GetNode<Label>("Caption").Text = DisplayLabel;
        // A revisited shutter restores its state before a robot reaches it.
        IsOpen = RequirementsMet();
        progress = IsOpen ? 1 : 0;
        collisionRemoved = IsOpen;
        barrier.SetDeferred(CollisionShape2D.PropertyName.Disabled, IsOpen);
        UpdateAppearance();
    }

    private bool RequirementsMet()
    {
        if (RequiredSwitches.Count == 0 && string.IsNullOrWhiteSpace(RequiredKeyId)) return false;
        foreach (string switchId in RequiredSwitches)
            if (circuits?.IsPressed(switchId) != true) return false;
        return string.IsNullOrWhiteSpace(RequiredKeyId) || rooms?.HasKey(RequiredKeyId) == true;
    }

    public override void _PhysicsProcess(double delta)
    {
        // Latching shutters only open; a teammate cannot be crushed by a closing door.
        IsOpen = IsOpen || RequirementsMet();
        if (IsOpen) progress = Mathf.MoveToward(progress, 1, (float)delta / 0.35f);
        if (!collisionRemoved && progress >= 0.95f)
        {
            collisionRemoved = true;
            barrier.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
        }
        UpdateAppearance();
    }

    private void UpdateAppearance()
    {
        bars.Position = new Vector2(0, -OpenDistance * progress);
        bars.Modulate = new Color(1, 1, 1, 1 - progress);
        light.Color = IsOpen ? new Color(0.35f, 0.9f, 0.75f) : new Color(0.9f, 0.65f, 0.28f);
    }
}
