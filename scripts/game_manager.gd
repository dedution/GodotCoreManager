extends Node


func _enter_tree() -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS
	init()


func init() -> void:
	Log.info("Initialized Game Manager!", "GameManager")
	# Start loading game modules...
