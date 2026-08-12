using Godot;

public partial class Goal : Resource
{
    private const string LogTag = "Goal";

    [Signal]
    public delegate void GoalFinishedEventHandler();

    public void Start(GameContext gameContext)
    {
        OnEnterGoal(gameContext);
    }

    protected virtual void OnEnterGoal(GameContext gameContext)
    {
    }

    protected virtual bool ProcessGoal()
    {
        return false;
    }

    protected virtual void OnFinishGoal()
    {
    }

    public void Process()
    {
        if (!ProcessGoal())
            return;

        OnFinishGoal();
        EmitSignal(SignalName.GoalFinished);
    }

    protected void DevSay(string message)
    {
        Log.Info(message, LogTag);
    }
}
