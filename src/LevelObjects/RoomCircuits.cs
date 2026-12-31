using Godot;
using System.Collections.Generic;

// Latching room switches use their own state; they are not exits or team keys.
public partial class RoomCircuits : Node
{
    private readonly HashSet<string> pressedSwitches = new();
    private Callable receiveSwitch;
    private bool networkRegistered;
    private LevelManager Rooms => GetParent().GetNodeOrNull<LevelManager>("Rooms");

    public bool IsPressed(string switchId) => pressedSwitches.Contains(switchId);

    public static RoomCircuits Find(Node node)
    {
        for (Node parent = node; parent != null; parent = parent.GetParent())
        {
            if (parent is LevelManager)
                return parent.GetParent().GetNodeOrNull<RoomCircuits>("Circuits");
        }
        return null;
    }

    public override void _Ready()
    {
        if (Rooms?.UseLan != true || GetNodeOrNull<Node>("/root/GDSyncSharp") == null)
            return;

        receiveSwitch = new Callable(this, nameof(ReceiveSwitch));
        GDSync.ExposeFunction(receiveSwitch, GDSync.EXPOSE_PERMISSION.HOST);
        GDSync.ClientJoined += OnClientJoined;
        networkRegistered = true;
    }

    public void TryPress(FloorButton button)
    {
        if (Rooms == null || Rooms.IsChanging || !button.Visible ||
            string.IsNullOrWhiteSpace(button.SwitchId) || IsPressed(button.SwitchId))
            return;

        // The host checks both synchronized robot positions, just like team keys.
        if (Rooms.UseLan && (!networkRegistered || !GDSync.IsActive() ||
            !GDSync.IsHost() || GDSync.GetLobbyPlayerCount() != 2))
            return;

        foreach (string robotName in new[] { "Robot", "Robot2" })
        {
            var robot = GetParent().GetNodeOrNull<CharacterBody2D>(robotName);
            if (robot == null || !robot.Visible || !button.ContainsRobot(robot))
                continue;

            ReceiveSwitch(button.SwitchId);
            if (Rooms.UseLan) GDSync.CallFunc(receiveSwitch, button.SwitchId);
            return;
        }
    }

    public void ReceiveSwitch(string switchId)
    {
        if (!string.IsNullOrWhiteSpace(switchId) && switchId.Length <= 80)
            pressedSwitches.Add(switchId);
    }

    private async void OnClientJoined(int clientId)
    {
        if (!GDSync.IsHost()) return;
        await ToSignal(GetTree().CreateTimer(0.4), Timer.SignalName.Timeout);
        if (!IsInsideTree() || !GDSync.IsActive() || !GDSync.IsHost()) return;
        foreach (string switchId in pressedSwitches)
            GDSync.CallFuncOn(clientId, receiveSwitch, switchId);
    }

    public override void _ExitTree()
    {
        if (!networkRegistered) return;
        GDSync.ClientJoined -= OnClientJoined;
        GDSync.HideFunction(receiveSwitch);
    }
}
