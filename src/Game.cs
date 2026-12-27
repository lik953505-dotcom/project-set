using System.ComponentModel.DataAnnotations.Schema;
using Godot;

[GlobalClass]
public partial class Game : Node2D
{
	//public override void _Ready() => GD.Print("game start");

	// [Export] public CharacterBody2D HostRobot { get; set; }
	// [Export] public CharacterBody2D GuestRobot { get; set; }

	// [Export] private LevelManager levelManager;
	[Export] private RobotLanSession robotLanSession;


	private bool IsGameRunning { get; set; }
	public override void _Ready()
{
    RobotLanSession session =
        GetNode<RobotLanSession>("RobotLanSession");

    LobbyMenu menu =
        GetNode<LobbyMenu>("CanvasLayer/LobbyMenu");

    menu.ConnectToSession(session);

    session.StartLan();
}

	public void EndGame()
	{
		IsGameRunning = false;
		GD.Print("Game end");
	}

	public void ReturnToMenu()
	{

	}

}
