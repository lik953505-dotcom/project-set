using Godot;

public class CarrySync
{
    private readonly CharacterBody2D localRobot;
    private readonly CharacterBody2D remoteRobot;
    private readonly RobotCarry localCarry;
    private readonly RobotCarry remoteCarry;
    private bool lastSentCarryState;

    public bool LocalRobotIsCarrying => localCarry.IsAttached;
    public bool RemoteRobotIsCarrying => remoteCarry.IsAttached;

    public CarrySync(CharacterBody2D localRobot, CharacterBody2D remoteRobot)
    {
        this.localRobot = localRobot;
        this.remoteRobot = remoteRobot;

        // Both robots use RobotCarry. The first argument is always the carrier.
        localCarry = localRobot.GetNode<RobotCarry>("CarryArea");
        localCarry.Configure(localRobot, remoteRobot);

        remoteCarry = remoteRobot.GetNode<RobotCarry>("CarryArea");
        remoteCarry.Configure(remoteRobot, localRobot);
    }

    public void SendCarryChange(Callable receiveCarryState, int revision = 0)
    {
        if (localCarry.IsAttached == lastSentCarryState)
        {
            return;
        }

        if (localCarry.IsAttached)
        {
            // Start the stack at the actual pickup point, even if a pose is delayed.
            GDSync.CallFunc(receiveCarryState, true, localRobot.GlobalPosition, localRobot.Velocity, revision);
        }
        else
        {
            GDSync.CallFunc(receiveCarryState, false, remoteRobot.GlobalPosition, remoteRobot.Velocity, revision);
        }

        lastSentCarryState = localCarry.IsAttached;
    }

    public void ApplyCarryState(bool teammateIsCarrying, Vector2 position, Vector2 velocity)
    {
        if (position.IsFinite() == false || velocity.IsFinite() == false)
        {
            return;
        }

        if (teammateIsCarrying == false)
        {
            remoteCarry.Detach(position, velocity);
            return;
        }

        // If both players press Q at once, the host takes priority to prevent mutual pickup.
        if (localCarry.IsAttached)
        {
            if (GDSync.IsHost())
            {
                return;
            }

            localCarry.Detach(remoteRobot.GlobalPosition, Vector2.Zero);
        }

        remoteRobot.GlobalPosition = position;
        remoteRobot.Velocity = velocity;
        remoteCarry.Attach();
    }

    public void Reset()
    {
        localCarry.Detach(remoteRobot.GlobalPosition, Vector2.Zero);
        remoteCarry.Detach(localRobot.GlobalPosition, Vector2.Zero);
        lastSentCarryState = false;
    }
}
