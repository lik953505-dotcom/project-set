using System;
using Godot;

public partial class RobotLanSession : CanvasLayer
{
    // tempory menu system, will be removed to UI
    private Button hostButton;
    private Button joinButton;
    private Label statusLabel;


    public override void _Ready()

    {
        hostButton = GetNode<Button>("HostButton");
        joinButton = GetNode<Button>("JoinButton");
        statusLabel = GetNode<Label>("StatusLabel");

        // listen for player input
        hostButton.Pressed += HostGame;
        joinButton.Pressed += JoinGame;

        UpdateMenu("Starting LAN...", false);


        // Subscribe to the signals
        GDSync.Connected += OnConnected;
        GDSync.ConnectionFailed += OnConnectionFailed;

        GDSync.LobbyCreated += OnLobbyCreated;
        GDSync.LobbyCreationFailed += OnLobbyCreationFailed;

        GDSync.LobbyJoined += OnLobbyJoined;
        GDSync.LobbyJoinFailed += OnLobbyJoinFailed;


        GDSync.StartLocalMultiplayer();
    }
    public void HostGame()
    {
        GDSync.CreateLobby("Test Lobby", playerLimit: 2);
    }

    public void JoinGame()
    {
        GDSync.JoinLobby("Test Lobby");
    }

    private void UpdateMenu(string message, bool canChoose)
    {
        statusLabel.Text = message;

        hostButton.Disabled = !canChoose;
        joinButton.Disabled = !canChoose;
    }

    private void OnConnected()
    {
        GD.Print("LAN ready, choose host or join");
        UpdateMenu("LAN ready", true);

    }

    private void OnConnectionFailed(int error)
    {
        UpdateMenu($"LAN failed ({error})", false);
        if (error == (int)GDSync.CONNECTION_FAILED.INVALID_PUBLIC_KEY)
            GD.PushError("The public or private key you entered were invalid.");

        else if (error == (int)GDSync.CONNECTION_FAILED.TIMEOUT)
            GD.PushError("Unable to connect, please check your internet connection.");
    }

    private void OnLobbyCreated(string lobbyName)
    {
        GD.Print("Created Lobby: " + lobbyName);
        GDSync.JoinLobby("Test Lobby");
    }

    private void OnLobbyCreationFailed(string lobbyName, int error)
    {
        GD.Print("Failed to create lobby ", lobbyName);
        // If the lobby already exists we can just join it instead
        if (error == (int)GDSync.LOBBY_CREATION_ERROR.LOBBY_ALREADY_EXISTS)
            GDSync.JoinLobby(lobbyName);
    }

    private void OnLobbyJoined(string lobbyName)
    {
        GD.Print("Joined lobby ", lobbyName);
    }
    private void OnLobbyJoinFailed(string lobbyName, int error)
    {
        GD.Print("Lobby join failed ", lobbyName);
    }

    public override void _ExitTree()
    {
        // unsubscribe to the signals
        GDSync.Connected -= OnConnected;
        GDSync.ConnectionFailed -= OnConnectionFailed;

        GDSync.LobbyCreated -= OnLobbyCreated;
        GDSync.LobbyCreationFailed -= OnLobbyCreationFailed;

        GDSync.LobbyJoined -= OnLobbyJoined;
        GDSync.LobbyJoinFailed -= OnLobbyJoinFailed;

        hostButton.Pressed -= HostGame;
        joinButton.Pressed -= JoinGame;
    }
}