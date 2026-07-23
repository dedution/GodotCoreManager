extends Node

const LOG_TAG := "GameManager"


func _enter_tree() -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS
	init()


func init() -> void:
	Log.info("Initialized Game Manager!", LOG_TAG)
	# Start loading game features...
