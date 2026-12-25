using System.Collections.Generic;
using Godot;

// Synchronize position, velocity, and animation. Robot.cs handles keyboard input.
public class RobotSync
{
    private readonly CharacterBody2D localRobot;
    private readonly CharacterBody2D remoteRobot;
    private readonly AnimatedSprite2D localAnimatedSprite;
    private readonly AnimatedSprite2D remoteAnimatedSprite;

    public const double PoseInterval = 1.0 / 20.0;
    private readonly Queue<Vector2> pendingPositions = new Queue<Vector2>();
    private Vector2 movementStart;
    private double movementTime;

    private long sentSequenceNumber;
    private long lastReceivedSequenceNumber;


    public RobotSync(CharacterBody2D localRobot, CharacterBody2D remoteRobot)
    {
        this.localRobot = localRobot;
        this.remoteRobot = remoteRobot;
        localAnimatedSprite = localRobot.GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        remoteAnimatedSprite = remoteRobot.GetNode<AnimatedSprite2D>("AnimatedSprite2D");
    }

    public void SendPose(Callable receivePose, int revision = 0)
    {
        sentSequenceNumber = sentSequenceNumber + 1;

        GDSync.CallFunc(
            receivePose,
            sentSequenceNumber,
            localRobot.GlobalPosition,
            localRobot.Velocity,
            localAnimatedSprite.Animation.ToString(),
            localAnimatedSprite.Frame,
            localAnimatedSprite.FlipH,
            revision
        );
    }

    public void ApplyPose(long sequenceNumber, Vector2 position, Vector2 velocity,
                          string animationName, int animationFrame, bool facingLeft)
    {
        if (sequenceNumber <= lastReceivedSequenceNumber)
        {
            return;
        }

        if (position.IsFinite() == false || velocity.IsFinite() == false)
        {
            return;
        }

        SpriteFrames animations = remoteAnimatedSprite.SpriteFrames;
        if (animations.HasAnimation(animationName) == false)
        {
            return;
        }

        if (animationFrame < 0 || animationFrame >= animations.GetFrameCount(animationName))
        {
            return;
        }

        if (lastReceivedSequenceNumber == 0)
        {
            remoteRobot.GlobalPosition = position;
        }
        else
        {
            // Keep a small buffer for uneven delivery without replaying old movement.
            if (pendingPositions.Count == 2)
            {
                pendingPositions.Dequeue();
                movementTime = 0.0;
            }
            pendingPositions.Enqueue(position);
        }

        lastReceivedSequenceNumber = sequenceNumber;
        remoteRobot.Velocity = velocity;

        // Display the exact frame sent by the teammate to keep both animations in sync.
        remoteAnimatedSprite.Pause();
        remoteAnimatedSprite.Animation = animationName;
        remoteAnimatedSprite.Frame = animationFrame;
        remoteAnimatedSprite.FlipH = facingLeft;
    }

    public void ResetMovement()
    {
        pendingPositions.Clear();
        movementTime = 0.0;
    }

    public void UpdateRemotePosition(double delta, bool remoteRobotIsCarrying)
    {
        if (pendingPositions.Count == 0)
        {
            return;
        }

        if (movementTime == 0.0)
        {
            movementStart = remoteRobot.GlobalPosition;
        }

        movementTime = movementTime + delta;
        float progress = Mathf.Min((float)(movementTime / PoseInterval), 1.0f);
        Vector2 nextPosition = movementStart.Lerp(pendingPositions.Peek(), progress);

        if (remoteRobotIsCarrying)
        {
            // A straight line between two network positions can cut across a corner.
            Vector2 motion = nextPosition - remoteRobot.GlobalPosition;
            KinematicCollision2D collision = remoteRobot.MoveAndCollide(motion);
            if (collision != null)
            {
                Vector2 remainingMotion = collision.GetRemainder().Slide(collision.GetNormal());
                remoteRobot.MoveAndCollide(remainingMotion);
            }
        }
        else
        {
            remoteRobot.GlobalPosition = nextPosition;
        }

        if (progress == 1.0f)
        {
            pendingPositions.Dequeue();
            movementTime = 0.0;
        }
    }
}
