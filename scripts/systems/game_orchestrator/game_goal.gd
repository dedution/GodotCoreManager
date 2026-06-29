class_name Goal
extends Resource

signal goal_finished


func start(_game_context: GameContext) -> void:
	_on_enter_goal(_game_context)


## Prepare the elements needed for goal to be completed
func _on_enter_goal(_game_context: GameContext) -> void:
	pass


## Checks if goal is completed
func _process_goal() -> bool:
	return false


## Finish and maybe cleanup remanants of the goal
func _on_finish_goal() -> void:
	pass


func process() -> void:
	if _process_goal():
		_on_finish_goal()
		goal_finished.emit()


func _dev_say(message: String):
	Stats.push_notification(message, StatsNotification.NotificationTypes.INFO)
