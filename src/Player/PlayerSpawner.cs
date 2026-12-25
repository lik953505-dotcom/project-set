using Godot;
using System;
// spawn all players from code
public partial class PlayerSpawner : Node2D
{
    // Assign the player scene in the Inspector
    [Export] public PackedScene PlayerScene { get; set; }

    public override void _Ready()
    {
        // Listen for clients joining or leaving the lobby
        GDSync.ClientJoined += OnClientJoined;
        GDSync.ClientLeft += OnClientLeft;
    }

    private void OnClientJoined(int clientId)
    {
        GD.Print("Client joined ", clientId);

        // Check if the client is our own local client
        if (clientId == GDSync.GetClientID())
        {
            GD.Print("Own ID ", clientId);
        }

        // Instantiate the player scene
        Node2D player = PlayerScene.Instantiate<Node2D>();
        AddChild(player);

        // Set the player's name to the client ID
        player.Name = clientId.ToString();

        // Grant ownership to the corresponding client
        GDSync.SetGDSyncOwner(player, clientId);
    }

    private void OnClientLeft(int clientId)
    {
        GD.Print("Client left ", clientId);

        // Find the player associated with the disconnected client
        Node2D player = GetNodeOrNull<Node2D>(clientId.ToString());

        if (player != null)
        {
            // delete node
            player.QueueFree();
        }
    }

    public override void _ExitTree()
    {
        // Unsubscribe the signals
        GDSync.ClientJoined -= OnClientJoined;
        GDSync.ClientLeft -= OnClientLeft;
    }
}
