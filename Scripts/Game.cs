using Godot;
using System.Collections.Generic;

public partial class Game : Node2D
{
    [Export] public CharacterBody2D BlueRobot { get; set; }
    [Export] public CharacterBody2D OrangeRobot { get; set; }

    private Node _gdSync;
    private readonly HashSet<int> _players = new();

	// Called when the node enters the scene tree for the first time.
    public override void _Ready()
    {
        SetProcess(false);

        if (BlueRobot == null || OrangeRobot == null || BlueRobot == OrangeRobot)
        {
            GD.PushError("Game: please select player");
            return;
        }

        _gdSync = GetNodeOrNull<Node>("/root/GDSync");

        if (_gdSync == null)
        {
            GD.PushError("Game: cannot find /root/GDSync");
            return;
        }

        _gdSync.Connect("client_joined", Callable.From<int>(OnClientJoined));
        _gdSync.Connect("client_left", Callable.From<int>(OnClientLeft));

        GD.Print("Game: ready, waitimg for player to join");
    }

    private void OnClientJoined(int clientId)
    {
        _players.Add(clientId);
        GD.Print($"Game: player {clientId} is joined");

        SetProcess(true);
    }

// Called every frame. 'delta' is the elapsed time since the previous frame.
    public override void _Process(double delta)
    {
        if (_players.Count != 2)
            return;

        int hostId = _gdSync.Call("get_host").AsInt32();

        if (!_players.Contains(hostId))
            return;

        if (_gdSync.Call("is_host").AsBool())
        {
            foreach (int playerId in _players)
            {
                if (playerId == hostId)
                    continue;

                AssignRobots(hostId, playerId);
                break;
            }
        }

        // only one time
        SetProcess(false);
    }

    private void AssignRobots(int hostId, int teammateId)
    {
        _gdSync.Call("set_gdsync_owner", BlueRobot, hostId);
        _gdSync.Call("set_gdsync_owner", OrangeRobot, teammateId);

        GD.Print($"Game: player 1 {hostId}, player 2 {teammateId}");
    }

    private void OnClientLeft(int clientId)
    {
        _players.Remove(clientId);
        SetProcess(false);
        GD.Print($"Game: player {clientId} is left");
    }
}