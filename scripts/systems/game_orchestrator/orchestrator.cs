using Godot;

public partial class Orchestrator : Node
{
    private const string LogTag = "Orchestrator";

    [Export] public GameContext GameContext { get; set; }
    [Export] public Godot.Collections.Array<Goal> GameGoals { get; set; } = new();

    private Goal _currentGoal;
    private int _goalIndex;

    public override void _Ready() => StartNextGoal();

    private void RestoreData() => _goalIndex = 0;

    public void StartNextGoal()
    {
        if (GameGoals == null || GameGoals.Count == 0 || _goalIndex >= GameGoals.Count)
        {
            Log.Warn("No game goals available. Please recheck configurations", LogTag);
            return;
        }

        var goal = GameGoals[_goalIndex].Duplicate(true) as Goal;
        if (goal == null) return;
        goal.GoalFinished += AdvanceGoals;
        goal.Start(GameContext);
        _currentGoal = goal;
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        _currentGoal?.Process();
    }

    public void AdvanceGoals()
    {
        SetProcess(false);
        _goalIndex++;
        StartNextGoal();
    }
}
