using Godot;

[GlobalClass]
public partial class Game : Node2D
{
    public override void _Ready() => GD.Print("game start");
}
