using Godot;

public partial class RobotCarry : Area2D
{
    // The carrier lifts the rider.
    private CharacterBody2D carrier;
    private CharacterBody2D rider;
    private Marker2D carryPoint;
    private CollisionShape2D riderCollisionShape;
    private CollisionShape2D upperCollisionShape;
    private AnimatedSprite2D riderAnimatedSprite;

    private bool riderCollisionWasDisabled;
    private bool riderPhysicsWasRunning;

    public bool IsAttached { get; private set; }
    public Vector2 CarryPosition => carryPoint.GlobalPosition;

    public void Configure(CharacterBody2D carrier, CharacterBody2D rider)
    {
        this.carrier = carrier;
        this.rider = rider;

        carryPoint = carrier.GetNode<Marker2D>("CarryPoint");
        riderCollisionShape = rider.GetNode<CollisionShape2D>("CollisionShape2D");
        riderAnimatedSprite = rider.GetNode<AnimatedSprite2D>("AnimatedSprite2D");

        // MoveAndSlide checks both shapes on the carrier as one body.
        upperCollisionShape = carrier.GetNode<CollisionShape2D>("RiderCollisionShape");
        upperCollisionShape.Shape = riderCollisionShape.Shape;
        upperCollisionShape.Transform = carryPoint.Transform * riderCollisionShape.Transform;

        // Follow after the network session has moved the remote carrier.
        ProcessPhysicsPriority = 1;
    }

    public bool CanLift(bool grounded)
    {
        if (rider == null || rider.Visible == false)
        {
            return false;
        }

        return grounded && OverlapsBody(rider) && CanMoveRiderTo(CarryPosition);
    }

    private bool CanMoveRiderTo(Vector2 destination)
    {
        // Ignore the two robots, but check the entire path for walls and ceilings.
        PhysicsShapeQueryParameters2D query = new PhysicsShapeQueryParameters2D();
        query.Shape = riderCollisionShape.Shape;
        query.Transform = riderCollisionShape.GlobalTransform;
        query.CollisionMask = rider.CollisionMask;
        query.Exclude = new Godot.Collections.Array<Rid> { carrier.GetRid(), rider.GetRid() };
        query.Motion = destination - rider.GlobalPosition;

        PhysicsDirectSpaceState2D space = GetWorld2D().DirectSpaceState;
        float[] travel = space.CastMotion(query);

        // The second value is the first contact along the path.
        // Contact at the endpoint is allowed so the rider can land on the floor.
        return travel.Length == 2 && travel[1] == 1.0f;
    }

    public void ToggleCarry(bool grounded, Vector2 releasePosition, Vector2 releaseVelocity)
    {
        if (IsAttached)
        {
            if (CanMoveRiderTo(releasePosition))
            {
                Detach(releasePosition, releaseVelocity);
            }
        }
        else if (CanLift(grounded))
        {
            Attach();
        }
    }

    public void Attach()
    {
        if (IsAttached)
        {
            return;
        }

        IsAttached = true;
        riderPhysicsWasRunning = rider.IsPhysicsProcessing();
        riderCollisionWasDisabled = riderCollisionShape.Disabled;

        rider.SetPhysicsProcess(false);
        riderCollisionShape.Disabled = true;
        upperCollisionShape.Disabled = false;
        riderAnimatedSprite.Play("idle");
        Follow();
    }

    public void Follow()
    {
        if (IsAttached)
        {
            rider.GlobalPosition = CarryPosition;
            rider.Velocity = Vector2.Zero;
        }
    }

    public void Detach(Vector2 releasePosition, Vector2 releaseVelocity)
    {
        if (IsAttached == false)
        {
            return;
        }

        IsAttached = false;
        upperCollisionShape.Disabled = true;
        rider.GlobalPosition = releasePosition;
        rider.Velocity = releaseVelocity;

        // Restore the previous physics setting so the remote robot ignores local input.
        riderCollisionShape.Disabled = riderCollisionWasDisabled;
        rider.SetPhysicsProcess(riderPhysicsWasRunning);
    }

    public override void _PhysicsProcess(double delta)
    {
        Follow();
    }
}
