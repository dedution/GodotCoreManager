class_name Orchestrator
extends Node

const LOG_TAG := "Orchestrator"

## The goal of this class is to build something similar to the plot orchestrator but for the game events, puzzles and goals

@export var game_context: GameContext
@export var game_goals: Array[Goal]

var _current_goal: Goal = null
var _goal_index: int = 0


func _ready() -> void:
	start_next_goal()


func _restore_data() -> void:
	_goal_index = 0


# System loads and starts the game
func start_next_goal() -> void:
	if game_goals.is_empty() or _goal_index > game_goals.size() - 1:
		Log.warn("No game goals available. Please recheck configurations", LOG_TAG)
		return

	var goal: Goal = game_goals[_goal_index].duplicate(true)
	goal.goal_finished.connect(advance_goals, CONNECT_ONE_SHOT)
	goal.start(game_context)
	_current_goal = goal
	set_process(true)


# Update current goal
func _process(delta: float) -> void:
	if _current_goal:
		_current_goal.process()


func advance_goals() -> void:
	set_process(false)
	_goal_index += 1
	start_next_goal()
