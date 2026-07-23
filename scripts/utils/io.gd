class_name IO
extends RefCounted

const LOG_TAG := "IO"


## Runs a task on a worker thread and invokes the callback on the main thread.
static func run_async(task: Callable, on_completed: Callable = Callable()) -> void:
	WorkerThreadPool.add_task(func():
		var result: Variant = task.call()

		if on_completed.is_valid():
			on_completed.call_deferred(result)
	)


static func _resolve_path(path: String, for_write: bool = false) -> String:
	if path.begins_with("user://") or path.begins_with("res://"):
		return path

	var executable_dir := ProjectSettings.localize_path(
		OS.get_executable_path().get_base_dir()
	)

	var executable_path := executable_dir.path_join(path)

	if FileAccess.file_exists(executable_path):
		return executable_path

	var user_path := "user://%s" % path
	if FileAccess.file_exists(user_path):
		return user_path

	var resource_path := "res://%s" % path
	if FileAccess.file_exists(resource_path):
		return resource_path

	return user_path if for_write else executable_path


## Loads a UTF-8 text file.
static func load_text(path: String, on_completed: Callable = Callable()) -> Variant:
	if on_completed.is_valid():
		run_async(load_text.bind(path), on_completed)
		return null

	path = _resolve_path(path)

	var file := FileAccess.open(path, FileAccess.READ)

	if file == null:
		Log.error("Failed to open file: %s" % path, LOG_TAG)
		return ""

	return file.get_as_text()


## Saves a UTF-8 text file.
static func save_text(
	path: String,
	text: String,
	on_completed: Callable = Callable()
) -> Variant:
	if on_completed.is_valid():
		run_async(save_text.bind(path, text), on_completed)
		return null

	path = _resolve_path(path, true)

	var file := FileAccess.open(path, FileAccess.WRITE)

	if file == null:
		Log.error("Failed to open file for writing: %s" % path, LOG_TAG)
		return false

	file.store_string(text)
	var error := file.get_error()
	file.close()

	if error != OK:
		Log.error("Failed to write file %s: %s" % [path, error_string(error)], LOG_TAG)
		return false

	return true


## Loads binary data.
static func load_bytes(path: String, on_completed: Callable = Callable()) -> Variant:
	if on_completed.is_valid():
		run_async(load_bytes.bind(path), on_completed)
		return null

	path = _resolve_path(path)

	var file := FileAccess.open(path, FileAccess.READ)

	if file == null:
		Log.error("Failed to open file: %s" % path, LOG_TAG)
		return PackedByteArray()

	return file.get_buffer(file.get_length())


## Saves binary data.
static func save_bytes(
	path: String,
	data: PackedByteArray,
	on_completed: Callable = Callable()
) -> Variant:
	if on_completed.is_valid():
		run_async(save_bytes.bind(path, data), on_completed)
		return null

	path = _resolve_path(path, true)

	var file := FileAccess.open(path, FileAccess.WRITE)

	if file == null:
		Log.error("Failed to open file for writing: %s" % path, LOG_TAG)
		return false

	file.store_buffer(data)
	var error := file.get_error()
	file.close()

	if error != OK:
		Log.error("Failed to write file %s: %s" % [path, error_string(error)], LOG_TAG)
		return false

	return true
