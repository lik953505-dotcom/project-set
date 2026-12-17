using Godot;

public partial class RobotLanSession : CanvasLayer
{
    [Export] public CharacterBody2D HostRobot { get; set; }
    [Export] public CharacterBody2D GuestRobot { get; set; }

    private CharacterBody2D localRobot;
    private CharacterBody2D remoteRobot;
    private RobotSync robotSynchronization;
    private CarrySync carrySynchronization;
    // Level transitions are handled by the Rooms/LevelManager node.

    private LineEdit roomNameInput;
    private Button hostButton;
    private Button joinButton;
    private Label statusLabel;
    private HBoxContainer controls;

    private bool subscribedToNetworkEvents;
    private bool joinedRoom;
    private bool teammateConnected;
    private int teammateIdentifier;
    private double timeSinceLastPose;

    private LevelManager Rooms => GetParent().GetNodeOrNull<LevelManager>("Rooms");
    private int LevelRevision => Rooms?.Revision ?? 0;

    public void BeginLevelTransition()
    {
        carrySynchronization?.Reset();
        robotSynchronization?.ResetMovement();
    }

    public void EndLevelTransition()
    {
        robotSynchronization?.ResetMovement();
        timeSinceLastPose = 0;
    }

    private Callable receivePose;
    private Callable receiveCarryState;

    public override void _Ready()
    {
        BuildMenu();

        if (HostRobot == null || GuestRobot == null || HostRobot == GuestRobot)
        {
            statusLabel.Text = "Assign two different robots in the Inspector.";
            return;
        }

        HostRobot.SetPhysicsProcess(false);
        GuestRobot.SetPhysicsProcess(false);

        hostButton.Pressed += () => RequestRoom(true);
        joinButton.Pressed += () => RequestRoom(false);

        GDSync.Connected += OnReadyForLan;
        GDSync.ConnectionFailed += OnConnectionFailed;
        GDSync.Disconnected += OnDisconnected;
        GDSync.Kicked += OnDisconnected;
        GDSync.LobbyCreated += OnCreated;
        GDSync.LobbyJoined += OnJoined;
        GDSync.LobbyCreationFailed += OnRoomError;
        GDSync.LobbyJoinFailed += OnRoomError;
        GDSync.ClientJoined += OnClientJoined;
        GDSync.ClientLeft += OnClientLeft;
        subscribedToNetworkEvents = true;

        receivePose = new Callable(this, nameof(ReceivePose));
        receiveCarryState = new Callable(this, nameof(ReceiveCarryState));
        GDSync.ExposeFunction(receivePose);
        GDSync.ExposeFunction(receiveCarryState);
        GDSync.StartLocalMultiplayer();
    }

    private void BuildMenu()
    {
        PanelContainer panel = new PanelContainer();
        panel.Position = new Vector2(12, 12);
        AddChild(panel);

        VBoxContainer rows = new VBoxContainer();
        panel.AddChild(rows);

        controls = new HBoxContainer();
        rows.AddChild(controls);

        roomNameInput = new LineEdit();
        roomNameInput.Text = "ROBOT01";
        roomNameInput.MaxLength = 32;
        roomNameInput.CustomMinimumSize = new Vector2(140, 0);
        controls.AddChild(roomNameInput);

        hostButton = new Button();
        hostButton.Text = "Host";
        hostButton.FocusMode = Control.FocusModeEnum.None;
        controls.AddChild(hostButton);

        joinButton = new Button();
        joinButton.Text = "Join";
        joinButton.FocusMode = Control.FocusModeEnum.None;
        controls.AddChild(joinButton);

        statusLabel = new Label();
        statusLabel.Text = "Starting LAN...";
        rows.AddChild(statusLabel);
        EnableButtons(false);
    }

    private void EnableButtons(bool enabled)
    {
        hostButton.Disabled = !enabled;
        joinButton.Disabled = !enabled;
        roomNameInput.Editable = enabled;
    }

    private void OnReadyForLan()
    {
        EnableButtons(true);
        statusLabel.Text = "LAN ready. Choose Host or Join.";
    }

    private void RequestRoom(bool createRoom)
    {
        string roomName = roomNameInput.Text.Trim();
        if (roomName.Length < 3)
        {
            statusLabel.Text = "Enter a room name of 3 to 32 characters.";
            return;
        }

        roomNameInput.ReleaseFocus();
        EnableButtons(false);

        if (createRoom)
        {
            statusLabel.Text = $"Creating {roomName}...";
            GDSync.CreateLobby(roomName, playerLimit: 2);
        }
        else
        {
            statusLabel.Text = $"Joining {roomName}...";
            GDSync.JoinLobby(roomName);
        }
    }

    // The host must join the room after GD-Sync creates it.
    private void OnCreated(string roomName) => GDSync.JoinLobby(roomName);

    private void OnRoomError(string roomName, int errorCode)
    {
        EnableButtons(true);
        statusLabel.Text = $"Room {roomName}: error {errorCode}. Check the name and try again.";
    }

    private void OnJoined(string roomName)
    {
        if (GDSync.IsHost())
        {
            localRobot = HostRobot;
            remoteRobot = GuestRobot;
        }
        else
        {
            localRobot = GuestRobot;
            remoteRobot = HostRobot;
        }

        Camera2D localCamera = localRobot.GetNode<Camera2D>("Camera2D");
        Camera2D remoteCamera = remoteRobot.GetNode<Camera2D>("Camera2D");
        remoteCamera.Enabled = false;
        localCamera.Enabled = true;
        localCamera.MakeCurrent();

        // Only the local robot runs the input and movement code in Robot.cs.
        localRobot.SetPhysicsProcess(true);
        remoteRobot.SetPhysicsProcess(false);
        remoteRobot.ProcessMode = ProcessModeEnum.Disabled;
        remoteRobot.Hide();

        carrySynchronization = new CarrySync(localRobot, remoteRobot);
        joinedRoom = true;
        controls.Hide();
        statusLabel.Text = $"Joined {roomName}. You control {localRobot.Name}. Waiting for teammate...";
    }

    private void OnClientJoined(int clientIdentifier)
    {
        if (joinedRoom == false || clientIdentifier == GDSync.GetClientID())
        {
            return;
        }

        teammateIdentifier = clientIdentifier;
        teammateConnected = true;
        robotSynchronization = new RobotSync(localRobot, remoteRobot);
        remoteRobot.ProcessMode = ProcessModeEnum.Inherit;
        remoteRobot.SetPhysicsProcess(false);
        remoteRobot.Show();
        statusLabel.Text = $"Connected. You control {localRobot.Name}.";
    }

    public override void _PhysicsProcess(double delta)
    {
        if (teammateConnected == false || Rooms?.IsChanging == true)
        {
            return;
        }

        // Send carry changes immediately and movement updates 20 times per second.
        carrySynchronization.SendCarryChange(receiveCarryState, LevelRevision);

        if (carrySynchronization.LocalRobotIsCarrying)
        {
            robotSynchronization.ResetMovement();
        }
        else
        {
            robotSynchronization.UpdateRemotePosition(delta, carrySynchronization.RemoteRobotIsCarrying);
        }

        // A rider follows the carrier and has no independent motion to send.
        if (carrySynchronization.RemoteRobotIsCarrying)
        {
            return;
        }

        timeSinceLastPose = timeSinceLastPose + delta;
        if (timeSinceLastPose >= RobotSync.PoseInterval)
        {
            timeSinceLastPose = timeSinceLastPose - RobotSync.PoseInterval;
            robotSynchronization.SendPose(receivePose, LevelRevision);
        }
    }

    public void ReceivePose(long sequenceNumber, Vector2 position, Vector2 velocity,
                            string animationName, int animationFrame, bool facingLeft, int revision = 0)
    {
        if (Rooms?.IsChanging == true || revision != LevelRevision) return;
        if (teammateConnected == false || GDSync.GetSenderID() != teammateIdentifier)
        {
            return;
        }

        // While carrying a teammate, use CarryPoint and ignore stale position updates.
        if (carrySynchronization.LocalRobotIsCarrying)
        {
            return;
        }

        robotSynchronization.ApplyPose(
            sequenceNumber, position, velocity, animationName, animationFrame, facingLeft
        );
    }

    public void ReceiveCarryState(bool teammateIsCarrying, Vector2 position, Vector2 velocity, int revision = 0)
    {
        if (Rooms?.IsChanging == true || revision != LevelRevision) return;
        if (teammateConnected == false || GDSync.GetSenderID() != teammateIdentifier)
        {
            return;
        }

        carrySynchronization.ApplyCarryState(teammateIsCarrying, position, velocity);
        if (carrySynchronization.RemoteRobotIsCarrying)
        {
            robotSynchronization.ResetMovement();
        }
    }

    private void OnClientLeft(int clientIdentifier)
    {
        if (teammateConnected == false || clientIdentifier != teammateIdentifier)
        {
            return;
        }

        RemoveTeammate();
        statusLabel.Text = "Teammate left the room.";
    }

    private void RemoveTeammate()
    {
        teammateConnected = false;
        carrySynchronization.Reset();
        remoteRobot.Hide();
        remoteRobot.ProcessMode = ProcessModeEnum.Disabled;
    }

    private void OnConnectionFailed(int errorCode)
    {
        statusLabel.Text = $"LAN startup failed ({errorCode}). Check network and restart.";
    }

    private void OnDisconnected()
    {
        if (joinedRoom)
        {
            RemoveTeammate();
            localRobot.SetPhysicsProcess(false);
            joinedRoom = false;
        }

        EnableButtons(false);
        statusLabel.Text = "Disconnected. Restart the level to reconnect.";
    }

    public override void _ExitTree()
    {
        if (subscribedToNetworkEvents == false)
        {
            return;
        }

        GDSync.Connected -= OnReadyForLan;
        GDSync.ConnectionFailed -= OnConnectionFailed;
        GDSync.Disconnected -= OnDisconnected;
        GDSync.Kicked -= OnDisconnected;
        GDSync.LobbyCreated -= OnCreated;
        GDSync.LobbyJoined -= OnJoined;
        GDSync.LobbyCreationFailed -= OnRoomError;
        GDSync.LobbyJoinFailed -= OnRoomError;
        GDSync.ClientJoined -= OnClientJoined;
        GDSync.ClientLeft -= OnClientLeft;

        GDSync.HideFunction(receivePose);
        GDSync.HideFunction(receiveCarryState);
        GDSync.StopMultiplayer();
    }
}
