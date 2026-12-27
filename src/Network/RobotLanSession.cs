using System;
using Godot;

public partial class RobotLanSession : Node
{
    public override void _Ready()

    {

        // Subscribe to the signals
        GDSync.Connected += OnConnected;
        GDSync.ConnectionFailed += OnConnectionFailed;

        GDSync.LobbyCreated += OnLobbyCreated;
        GDSync.LobbyCreationFailed += OnLobbyCreationFailed;

        GDSync.LobbyJoined += OnLobbyJoined;
        GDSync.LobbyJoinFailed += OnLobbyJoinFailed;

    }
    public event Action<string, bool> StatusChanged;
    public void StartLan()
    {
        GDSync.StartLocalMultiplayer();
    }

    public void HostGame()
    {
        UpdateMenu("Creating lobby...", false);
        GDSync.CreateLobby("Test Lobby", playerLimit: 2);
    }

    public void JoinGame()
    {
        UpdateMenu("Joining lobby...", false);
        GDSync.JoinLobby("Test Lobby");
    }


    private void OnConnected()
    {
        GD.Print("LAN ready, choose host or join");
        UpdateMenu("LAN ready", true);

    }

    private void OnConnectionFailed(int error)
    {
        UpdateMenu(
            $"LAN failed: {(GDSync.CONNECTION_FAILED)error}",
            false
        );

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
    }

    private void OnLobbyJoined(string lobbyName)
    {
        GD.Print("Joined lobby ", lobbyName);
    }
    private void OnLobbyJoinFailed(string lobbyName, int error)
    {
        GD.Print("Lobby join failed ", lobbyName);
        GD.Print((GDSync.LOBBY_JOIN_ERROR)error);
        UpdateMenu(
        $"Join failed: {(GDSync.LOBBY_JOIN_ERROR)error}",
        true
    );
    }
    private void UpdateMenu(string message, bool canChoose)
    {
        GD.Print(message);
        StatusChanged?.Invoke(message, canChoose);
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

    }
}