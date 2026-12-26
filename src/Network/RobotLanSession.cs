using System;
using Godot;

public partial class RobotLanSession : Node
{

    [Export] public CharacterBody2D HostRobot { get; set; }
    [Export] public CharacterBody2D GuestRobot { get; set; }

    public override void _Ready()
    {
        // Subscribe to the signals
        GDSync.Connected += OnConnected;
        GDSync.ConnectionFailed += OnConnectionFailed;

        GDSync.LobbyCreated += OnLobbyCreated;
        GDSync.LobbyCreationFailed += OnLobbyCreationFailed;

        GDSync.LobbyJoined += OnLobbyJoined;
        GDSync.LobbyJoinFailed += OnLobbyJoinFailed;


        GDSync.StartLocalMultiplayer();
    }

    private void OnConnected()
    {
        GD.Print("LAN ready, choose host or join");
        // Automatically join the lobby after successfully creating it
        GDSync.CreateLobby("Test Lobby");

    }

    private void OnConnectionFailed(int error)
    {
        if (error == (int)GDSync.CONNECTION_FAILED.INVALID_PUBLIC_KEY)
            GD.PushError("The public or private key you entered were invalid.");

        else if (error == (int)GDSync.CONNECTION_FAILED.TIMEOUT)
            GD.PushError("Unable to connect, please check your internet connection.");
    }

    private void OnLobbyCreated(string lobbyName)
    {
        GD.Print("Created Lobby: " + lobbyName);
        GDSync.JoinLobby(lobbyName);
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
    }
}