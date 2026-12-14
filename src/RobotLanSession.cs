using Godot;

public partial class RobotLanSession : CanvasLayer
{
    [Export] public CharacterBody2D HostRobot { get; set; }
    [Export] public CharacterBody2D GuestRobot { get; set; }

    private CharacterBody2D localRobot, remoteRobot;
    private AnimatedSprite2D localSprite, remoteSprite;
    private LineEdit room;
    private Button host, join;
    private Label status;
    private HBoxContainer controls;
    private bool creating, joined, subscribed;
    private double sendTime;
    private long sequence, lastReceived = -1;
    private enum CarryAction { None, Grab, StepOff, JumpOff }
    private enum Carrier { None, Host, Guest }

    private Callable receivePose, requestCarry, receiveCarry;
    private RobotCarry hostCarry, guestCarry;
    private Carrier carrier;
    private long carryRevision, requestedRevision;
    private CarryAction guestAction;
    private bool remoteGrounded;

    private Carrier LocalPlayer => creating ? Carrier.Host : Carrier.Guest;
    private bool LocalIsRider => carrier != Carrier.None && carrier != LocalPlayer;
    private RobotCarry ActiveCarry => carrier == Carrier.Host ? hostCarry : guestCarry;

    [Export] public float SeparationDistance { get; set; } = 32.0f;

    public override void _Ready()
    {
        ProcessPhysicsPriority = 10;
        BuildMenu();
        if (HostRobot == null || GuestRobot == null || HostRobot == GuestRobot)
        {
            status.Text = "Assign two different robot nodes in the Inspector.";
            return;
        }

        HostRobot.SetPhysicsProcess(false);
        GuestRobot.SetPhysicsProcess(false);
        host.Pressed += () => RequestRoom(true);
        join.Pressed += () => RequestRoom(false);

        GDSync.Connected += OnReadyForLan;
        GDSync.ConnectionFailed += OnConnectionFailed;
        GDSync.Disconnected += OnDisconnected;
        GDSync.LobbyCreated += OnCreated;
        GDSync.LobbyJoined += OnJoined;
        GDSync.LobbyCreationFailed += OnRoomError;
        GDSync.LobbyJoinFailed += OnRoomError;
        GDSync.ClientLeft += OnClientLeft;
        subscribed = true;

        receivePose = new Callable(this, nameof(ReceivePose));
        GDSync.ExposeFunction(receivePose);
        requestCarry = new Callable(this, nameof(RequestCarry));
        receiveCarry = new Callable(this, nameof(ReceiveCarry));
        GDSync.ExposeFunction(requestCarry);
        GDSync.ExposeFunction(receiveCarry);
        GDSync.StartLocalMultiplayer();
    }

    private void BuildMenu()
    {
        var panel = new PanelContainer { Position = new Vector2(12, 12) };
        AddChild(panel);
        var rows = new VBoxContainer();
        panel.AddChild(rows);
        controls = new HBoxContainer();
        rows.AddChild(controls);
        room = new LineEdit { Text = "ROBOT01", MaxLength = 32, CustomMinimumSize = new Vector2(140, 0) };
        host = new Button { Text = "Host", Disabled = true, FocusMode = Control.FocusModeEnum.None };
        join = new Button { Text = "Join", Disabled = true, FocusMode = Control.FocusModeEnum.None };
        controls.AddChild(room);
        controls.AddChild(host);
        controls.AddChild(join);
        status = new Label { Text = "Starting LAN..." };
        rows.AddChild(status);
    }

    private void EnableButtons(bool enabled)
    {
        host.Disabled = !enabled;
        join.Disabled = !enabled;
        room.Editable = enabled;
    }

    private void OnReadyForLan()
    {
        EnableButtons(true);
        status.Text = "LAN ready. Choose Host or Join.";
    }

    private void RequestRoom(bool create)
    {
        string name = room.Text.Trim();
        if (name.Length < 3)
        {
            status.Text = "Enter a room name of 3 to 32 characters.";
            return;
        }

        creating = create;
        room.ReleaseFocus();
        EnableButtons(false);
        status.Text = create ? $"Creating {name}..." : $"Joining {name}...";
        if (create)
            GDSync.CreateLobby(name, playerLimit: 2);
        else
            GDSync.JoinLobby(name);
    }

    private void OnCreated(string name) => GDSync.JoinLobby(name);

    private void OnRoomError(string name, int error)
    {
        EnableButtons(true);
        status.Text = $"Room {name}: error {error}. Check the name and try again.";
    }

    private static T FirstChildOfType<T>(Node parent, string godotType) where T : Node
    {
        var matches = parent.FindChildren("*", godotType, recursive: true, owned: false);
        return matches.Count > 0 ? matches[0] as T : null;
    }

    private void OnJoined(string name)
    {
        localRobot = creating ? HostRobot : GuestRobot;
        remoteRobot = creating ? GuestRobot : HostRobot;
        localSprite = FirstChildOfType<AnimatedSprite2D>(localRobot, "AnimatedSprite2D");
        remoteSprite = FirstChildOfType<AnimatedSprite2D>(remoteRobot, "AnimatedSprite2D");
        var localCamera = FirstChildOfType<Camera2D>(localRobot, "Camera2D");
        var otherCamera = FirstChildOfType<Camera2D>(remoteRobot, "Camera2D");
        if (otherCamera != null)
            otherCamera.Enabled = false;
        if (localCamera != null)
        {
            localCamera.Enabled = true;
            localCamera.MakeCurrent();
        }

        localRobot.SetPhysicsProcess(true);
        remoteRobot.SetPhysicsProcess(false);
        remoteRobot.ProcessMode = ProcessModeEnum.Disabled;
        remoteRobot.Hide();
        hostCarry = HostRobot.GetNode<RobotCarry>("CarryArea");
        guestCarry = GuestRobot.GetNode<RobotCarry>("CarryArea");
        hostCarry.Configure(HostRobot, GuestRobot, controlsRider: !creating);
        guestCarry.Configure(GuestRobot, HostRobot, controlsRider: creating);
        joined = true;
        controls.Hide();
        status.Text = $"Joined {name}. You control {localRobot.Name}. Waiting for teammate...";
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!joined || GDSync.GetLobbyPlayerCount() < 2)
            return;

        var action = ReadCarryAction();
        if (action != CarryAction.None)
        {
            if (creating)
                HandleCarry(Carrier.Host, action);
            else
            {
                if (action == CarryAction.Grab)
                    SendPose();
                GDSync.CallFunc(requestCarry, carryRevision, (int)action);
            }
        }
        if (creating && guestAction != CarryAction.None)
        {
            if (requestedRevision == carryRevision)
                HandleCarry(Carrier.Guest, guestAction);
            guestAction = CarryAction.None;
        }

        if (carrier != Carrier.None)
            ActiveCarry.Follow();
        if (LocalIsRider)
            return;
        sendTime += delta;
        if (sendTime >= 1.0 / 20.0)
        {
            sendTime = 0;
            SendPose();
        }
    }

    private CarryAction ReadCarryAction()
    {
        if (LocalIsRider && Input.IsActionJustPressed("jump"))
            return CarryAction.JumpOff;
        if (!Input.IsActionJustPressed("Stack"))
            return CarryAction.None;
        if (LocalIsRider)
            return CarryAction.StepOff;
        return carrier == Carrier.None ? CarryAction.Grab : CarryAction.None;
    }

    public void RequestCarry(long revision, int action)
    {
        if (!joined || !creating || revision != carryRevision ||
            action < (int)CarryAction.Grab || action > (int)CarryAction.JumpOff)
            return;
        guestAction = (CarryAction)action;
        requestedRevision = revision;
    }

    private void HandleCarry(Carrier actor, CarryAction action)
    {
        if (!remoteRobot.Visible)
            return;
        if (action == CarryAction.Grab)
        {
            if (carrier != Carrier.None)
                return;
            bool hostActs = actor == Carrier.Host;
            var area = hostActs ? hostCarry : guestCarry;
            if (area.CanLift(hostActs ? HostRobot.IsOnFloor() : remoteGrounded))
            {
                var body = hostActs ? HostRobot : GuestRobot;
                PublishCarry(actor, body.GlobalPosition, body.Velocity);
            }
            return;
        }
        if (carrier == Carrier.None || actor == carrier)
            return;
        var carrierBody = carrier == Carrier.Host ? HostRobot : GuestRobot;
        Vector2 position = ActiveCarry.CarryPosition;
        Vector2 velocity = carrierBody.Velocity;
        if (action == CarryAction.JumpOff)
            velocity.Y = Mathf.Min(velocity.Y, 0f) + Robot.JumpVelocity;
        else
        {
            float offset = ActiveCarry.FindStepOffset(SeparationDistance);
            if (offset == 0f)
                return;
            position.X += offset;
        }
        PublishCarry(Carrier.None, position, velocity);
    }

    private void PublishCarry(Carrier next, Vector2 position, Vector2 velocity)
    {
        ApplyCarry(carryRevision + 1, next, position, velocity);
        GDSync.CallFunc(receiveCarry, carryRevision, (int)next, position, velocity);
    }

    public void ReceiveCarry(long revision, int next, Vector2 position, Vector2 velocity)
    {
        if (!joined || creating || revision <= carryRevision ||
            next < (int)Carrier.None || next > (int)Carrier.Guest)
            return;
        ShowRemote();
        ApplyCarry(revision, (Carrier)next, position, velocity);
    }

    private void ApplyCarry(long revision, Carrier next, Vector2 position, Vector2 velocity)
    {
        if (carrier != Carrier.None)
            ActiveCarry.SetAttached(false, position, velocity);
        carrier = next;
        carryRevision = revision;
        if (carrier != Carrier.None)
        {
            if (carrier != LocalPlayer)
            {
                remoteRobot.GlobalPosition = position;
                remoteRobot.Velocity = velocity;
            }
            ActiveCarry.SetAttached(true, Vector2.Zero, Vector2.Zero);
        }
        status.Text = LocalIsRider ? "W: jump off. Q: step off."
            : carrier == Carrier.None ? "Move close and press Q to grab." : "Carrying teammate.";
    }

    private void SendPose()
    {
        string animation = localSprite == null ? "" : localSprite.Animation.ToString();
        GDSync.CallFunc(receivePose, ++sequence, localRobot.GlobalPosition, localRobot.Velocity,
            animation, localSprite?.Frame ?? 0, localSprite?.FlipH ?? false,
            carryRevision, localRobot.IsOnFloor());
    }

    private void ShowRemote()
    {
        if (remoteRobot.Visible)
            return;
        remoteRobot.ProcessMode = ProcessModeEnum.Inherit;
        remoteRobot.SetPhysicsProcess(false);
        remoteRobot.Show();
        status.Text = "Connected. Move close and press Q to grab.";
    }

    public void ReceivePose(long number, Vector2 position, Vector2 velocity,
        string animation, int frame, bool flipH, long revision, bool grounded)
    {
        if (!joined || number <= lastReceived || revision != carryRevision)
            return;
        lastReceived = number;
        if (carrier == LocalPlayer)
            return;
        ShowRemote();
        remoteGrounded = grounded;
        remoteRobot.GlobalPosition = position;
        remoteRobot.Velocity = velocity;
        if (LocalIsRider)
            ActiveCarry.Follow();
        if (remoteSprite != null && remoteSprite.SpriteFrames != null &&
            remoteSprite.SpriteFrames.HasAnimation(animation))
        {
            remoteSprite.Pause();
            remoteSprite.Animation = animation;
            remoteSprite.Frame = frame;
            remoteSprite.FlipH = flipH;
        }
    }

    private void ResetCarry()
    {
        if (carrier != Carrier.None)
            ActiveCarry.SetAttached(false, ActiveCarry.CarryPosition, Vector2.Zero);
        carrier = Carrier.None;
        carryRevision = 0;
        guestAction = CarryAction.None;
        remoteGrounded = false;
    }

    private void OnClientLeft(int clientId)
    {
        if (!joined || clientId == GDSync.GetClientID())
            return;
        remoteRobot.Hide();
        remoteRobot.ProcessMode = ProcessModeEnum.Disabled;
        ResetCarry();
        lastReceived = -1;
        status.Text = "Teammate left the room.";
    }

    private void OnConnectionFailed(int error)
    {
        status.Text = $"LAN startup failed ({error}). Check network and restart.";
    }

    private void OnDisconnected()
    {
        if (joined)
        {
            ResetCarry();
            remoteRobot.Hide();
            remoteRobot.ProcessMode = ProcessModeEnum.Disabled;
            localRobot.SetPhysicsProcess(false);
        }
        joined = false;
        EnableButtons(false);
        status.Text = "Disconnected. Restart the level to reconnect.";
    }

    public override void _ExitTree()
    {
        if (!subscribed)
            return;
        GDSync.Connected -= OnReadyForLan;
        GDSync.ConnectionFailed -= OnConnectionFailed;
        GDSync.Disconnected -= OnDisconnected;
        GDSync.LobbyCreated -= OnCreated;
        GDSync.LobbyJoined -= OnJoined;
        GDSync.LobbyCreationFailed -= OnRoomError;
        GDSync.LobbyJoinFailed -= OnRoomError;
        GDSync.ClientLeft -= OnClientLeft;
        GDSync.HideFunction(requestCarry);
        GDSync.HideFunction(receiveCarry);
        GDSync.HideFunction(receivePose);
        GDSync.StopMultiplayer();
    }
}
