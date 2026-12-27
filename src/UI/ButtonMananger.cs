using Godot;

public partial class LobbyMenu : Control
{
    private RobotLanSession session;

    private Button hostButton;
    private Button joinButton;
    private Label statusLabel;

    public override void _Ready()
    {
        hostButton = GetNode<Button>("HostButton");
        joinButton = GetNode<Button>("JoinButton");
        statusLabel = GetNode<Label>("StatusLabel");

        UpdateMenu("Starting LAN...", false);
    }

    public void ConnectToSession(RobotLanSession session)
    {
        this.session = session;

        hostButton.Pressed += session.HostGame;
        joinButton.Pressed += session.JoinGame;

        session.StatusChanged += UpdateMenu;
    }

    private void UpdateMenu(string message, bool canChoose)
    {
        statusLabel.Text = message;

        hostButton.Disabled = !canChoose;
        joinButton.Disabled = !canChoose;
    }

    public override void _ExitTree()
    {
        if (session == null)
            return;

        hostButton.Pressed -= session.HostGame;
        joinButton.Pressed -= session.JoinGame;

        session.StatusChanged -= UpdateMenu;
    }
}