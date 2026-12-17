using Godot;

/// Attach to a CanvasLayer in the level and assign the two existing robot bodies.
/// This script owns one local GD-Sync session while this level is open.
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

    private Callable receivePose;

    public override void _Ready()
    {
        BuildMenu();

        if (HostRobot == null ||
            GuestRobot == null ||
            HostRobot == GuestRobot)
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

        GDSync.StartLocalMultiplayer();
    }

    private void BuildMenu()
    {
        var panel = new PanelContainer
        {
            Position = new Vector2(12, 12)
        };

        AddChild(panel);

        var rows = new VBoxContainer();
        panel.AddChild(rows);

        controls = new HBoxContainer();
        rows.AddChild(controls);

        room = new LineEdit
        {
            Text = "ROBOT01",
            MaxLength = 32,
            CustomMinimumSize = new Vector2(140, 0)
        };

        host = new Button
        {
            Text = "Host",
            Disabled = true,
            FocusMode = Control.FocusModeEnum.None
        };

        join = new Button
        {
            Text = "Join",
            Disabled = true,
            FocusMode = Control.FocusModeEnum.None
        };

        controls.AddChild(room);
        controls.AddChild(host);
        controls.AddChild(join);

        status = new Label
        {
            Text = "Starting LAN..."
        };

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

        status.Text = create
            ? $"Creating {name}..."
            : $"Joining {name}...";

        if (create)
            GDSync.CreateLobby(name, playerLimit: 2);
        else
            GDSync.JoinLobby(name);
    }

    private void OnCreated(string name)
        => GDSync.JoinLobby(name);

    private void OnRoomError(string name, int error)
    {
        EnableButtons(true);
        status.Text =
            $"Room {name}: error {error}. Check the name and try again.";
    }

    private static T FirstChildOfType<T>(
        Node parent,
        string godotType
    ) where T : Node
    {
        var matches = parent.FindChildren(
            "*",
            godotType,
            recursive: true,
            owned: false
        );

        return matches.Count > 0
            ? matches[0] as T
            : null;
    }

    private void OnJoined(string name)
    {
        localRobot = creating ? HostRobot : GuestRobot;
        remoteRobot = creating ? GuestRobot : HostRobot;

        localSprite = FirstChildOfType<AnimatedSprite2D>(
            localRobot,
            "AnimatedSprite2D"
        );

        remoteSprite = FirstChildOfType<AnimatedSprite2D>(
            remoteRobot,
            "AnimatedSprite2D"
        );

        var localCamera = FirstChildOfType<Camera2D>(
            localRobot,
            "Camera2D"
        );

        var otherCamera = FirstChildOfType<Camera2D>(
            remoteRobot,
            "Camera2D"
        );

        if (otherCamera != null)
            otherCamera.Enabled = false;

        if (localCamera != null)
        {
            localCamera.Enabled = true;
            localCamera.MakeCurrent();
        }

        // Robot.cs reads the keyboard only on the locally owned body.
        localRobot.SetPhysicsProcess(true);

        remoteRobot.SetPhysicsProcess(false);
        remoteRobot.ProcessMode = ProcessModeEnum.Disabled;
        remoteRobot.Hide();

        joined = true;
        controls.Hide();

        status.Text =
            $"Joined {name}. You control {localRobot.Name}. Waiting for teammate...";
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!joined || GDSync.GetLobbyPlayerCount() < 2)
            return;

        sendTime += delta;

        if (sendTime < 1.0 / 20.0)
            return;

        sendTime = 0;

        string animation = localSprite == null
            ? ""
            : localSprite.Animation.ToString();

        GDSync.CallFunc(
            receivePose,
            ++sequence,
            localRobot.GlobalPosition,
            localRobot.Velocity,
            animation,
            localSprite?.Frame ?? 0,
            localSprite?.FlipH ?? false
        );
    }

    public void ReceivePose(
        long number,
        Vector2 position,
        Vector2 velocity,
        string animation,
        int frame,
        bool flipH
    )
    {
        if (!joined || number <= lastReceived)
            return;

        lastReceived = number;

        remoteRobot.GlobalPosition = position;
        remoteRobot.Velocity = velocity;

        if (!remoteRobot.Visible)
        {
            remoteRobot.ProcessMode = ProcessModeEnum.Inherit;
            remoteRobot.SetPhysicsProcess(false);
            remoteRobot.Show();

            status.Text =
                $"Connected. You control {localRobot.Name}.";
        }

        if (remoteSprite != null &&
            remoteSprite.SpriteFrames != null &&
            remoteSprite.SpriteFrames.HasAnimation(animation))
        {
            remoteSprite.Pause();
            remoteSprite.Animation = animation;
            remoteSprite.Frame = frame;
            remoteSprite.FlipH = flipH;
        }
    }

    private void OnClientLeft(int clientId)
    {
        if (!joined || clientId == GDSync.GetClientID())
            return;

        remoteRobot.Hide();
        remoteRobot.ProcessMode = ProcessModeEnum.Disabled;

        lastReceived = -1;
        status.Text = "Teammate left the room.";
    }

    private void OnConnectionFailed(int error)
    {
        status.Text =
            $"LAN startup failed ({error}). Check network and restart.";
    }

    private void OnDisconnected()
    {
        if (joined)
        {
            remoteRobot.Hide();
            remoteRobot.ProcessMode = ProcessModeEnum.Disabled;
            localRobot.SetPhysicsProcess(false);
        }

        joined = false;
        EnableButtons(false);

        status.Text =
            "Disconnected. Restart the level to reconnect.";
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

        GDSync.HideFunction(receivePose);
        GDSync.StopMultiplayer();
    }
}