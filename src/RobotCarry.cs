using Godot;

public partial class RobotCarry : Area2D
{
    private CharacterBody2D carrier;
    private CharacterBody2D rider;
    private Marker2D socket;
    private CollisionShape2D riderShape;
    private CollisionShape2D upperShape;
    private AnimatedSprite2D riderSprite;
    private uint riderLayer;
    private uint riderMask;
    private bool controlsRider;

    public bool Attached { get; private set; }
    public Vector2 CarryPosition => socket.GlobalPosition;

    public void Configure(CharacterBody2D carrier, CharacterBody2D rider, bool controlsRider)
    {
        this.carrier = carrier;
        this.rider = rider;
        this.controlsRider = controlsRider;
        socket = carrier.GetNode<Marker2D>("CarryPoint");
        riderShape = rider.GetNode<CollisionShape2D>("CollisionShape2D");
        riderSprite = rider.GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        riderLayer = rider.CollisionLayer;
        riderMask = rider.CollisionMask;

        upperShape = new CollisionShape2D { Shape = riderShape.Shape, Disabled = true };
        carrier.AddChild(upperShape);
    }

    private Transform2D ShapeAt(Vector2 target)
    {
        var transform = riderShape.GlobalTransform;
        transform.Origin += target - rider.GlobalPosition;
        return transform;
    }

    private bool CanPlace(Vector2 from, Vector2 to)
    {
        using var query = new PhysicsShapeQueryParameters2D
        {
            Shape = riderShape.Shape,
            Transform = ShapeAt(to),
            CollisionMask = riderMask,
            Exclude = new Godot.Collections.Array<Rid> { carrier.GetRid(), rider.GetRid() }
        };
        var space = rider.GetWorld2D().DirectSpaceState;
        if (space.IntersectShape(query, 1).Count != 0)
            return false;
        query.Transform = ShapeAt(from);
        query.Motion = to - from;
        return space.CastMotion(query)[0] >= 1.0f;
    }

    public bool CanLift(bool grounded)
    {
        return grounded && rider.Visible && OverlapsBody(rider)
            && CanPlace(rider.GlobalPosition, CarryPosition);
    }

    public float FindStepOffset(float distance)
    {
        if (CanPlace(CarryPosition, CarryPosition + Vector2.Right * distance))
            return distance;
        if (CanPlace(CarryPosition, CarryPosition + Vector2.Left * distance))
            return -distance;
        return 0f;
    }

    public void SetAttached(bool attached, Vector2 releasePosition, Vector2 releaseVelocity)
    {
        Attached = attached;
        rider.SetPhysicsProcess(controlsRider && !attached);
        if (attached)
        {
            upperShape.Transform = carrier.GlobalTransform.AffineInverse() * ShapeAt(socket.GlobalPosition);
            rider.CollisionLayer = 0;
            rider.CollisionMask = 0;
            upperShape.Disabled = false;
            riderSprite.Play("idle");
            Follow();
        }
        else
        {
            upperShape.Disabled = true;
            rider.GlobalPosition = releasePosition;
            rider.Velocity = releaseVelocity;
            rider.CollisionLayer = riderLayer;
            rider.CollisionMask = riderMask;
        }
    }

    public void Follow()
    {
        if (!Attached)
            return;
        rider.GlobalPosition = socket.GlobalPosition;
        rider.Velocity = Vector2.Zero;
    }
}
