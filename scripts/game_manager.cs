using Godot;

public partial class GameManager : Node
{
    private const string LogTag = "GameManager";

    public override void _EnterTree()
    {
        ProcessMode = ProcessModeEnum.Always;
        Init();
    }

    public void Init()
    {
        Log.Info("Initialized Game Manager!", LogTag);
    }
}
