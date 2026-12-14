using Godot;

public partial class Robot : CharacterBody2D
{
    public const float Speed = 250.0f;
    public const float JumpVelocity = -750.0f;

    private AnimatedSprite2D sprite;

    public override void _Ready()
    {
        sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
    }

    public override void _PhysicsProcess(double delta)
    {
        Vector2 velocity = Velocity;
        float direction = Input.GetAxis("left", "right");
        velocity.X = direction * Speed;

        if (!IsOnFloor())
            velocity += GetGravity() * (float)delta;
        else if (Input.IsActionJustPressed("jump"))
            velocity.Y = JumpVelocity;

        Velocity = velocity;
        MoveAndSlide();

        if (direction != 0f)
            sprite.FlipH = direction < 0f;

        if (!IsOnFloor())
            sprite.Play("jump");
        else if (Mathf.IsZeroApprox(Velocity.X))
            sprite.Play("idle");
        else
            sprite.Play("walk");
    }
}
