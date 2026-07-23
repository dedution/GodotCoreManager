class_name SaveManager
extends RefCounted

const LOG_TAG := "SaveManager"

const SAVE_DIRECTORY := "user://storage"
const SAVE_FILE_PATH := "%s/data.dat" % SAVE_DIRECTORY
const CONFIG_FILE_PATH := "%s/settings.dat" % SAVE_DIRECTORY

const GAME_DATA := "game_data"
const CONFIG_DATA := "config_data"

## TODO: Plug DataEncryptor into the serialization pipeline.
## TODO: Add save preview/metadata loading without replacing the current save.
## TODO: Support profile changing

enum State {
	IDLE,
	LOADING,
	SAVING,
	LOADING_CONFIG,
	SAVING_CONFIG
}

static var current_state: State = State.IDLE

static var _save_data := {
	GAME_DATA: {},
	CONFIG_DATA: {}
}


## Clears all locally loaded save data
static func reset_local_data() -> void:
	_save_data = {
		GAME_DATA: {},
		CONFIG_DATA: {}
	}


## Loads configuration data
static func load_config_data() -> void:
	if not _begin_operation(State.LOADING_CONFIG):
		return

	if not _ensure_save_directory():
		_set_state(State.IDLE)
		return

	if not FileAccess.file_exists(CONFIG_FILE_PATH):
		_set_state(State.IDLE)
		Log.info("Configuration file not found. Using defaults.", LOG_TAG)
		return

	IO.load_bytes(
		CONFIG_FILE_PATH,
		func(bytes: PackedByteArray):
			_set_state(State.IDLE)

			if bytes.is_empty():
				Log.error("Configuration file is empty or unreadable.", LOG_TAG)
				return

			var data := DataSerializer.deserialize(bytes)

			if data is Dictionary:
				_save_data[CONFIG_DATA] = data
				Log.info("Configuration loaded.", LOG_TAG)
			else:
				Log.error(
					"Failed to deserialize configuration.",
					LOG_TAG
				)
	)


## Saves configuration data
static func save_config_data() -> void:
	if not _begin_operation(State.SAVING_CONFIG):
		return

	if not _ensure_save_directory():
		_set_state(State.IDLE)
		return

	var bytes := DataSerializer.serialize(_save_data[CONFIG_DATA])

	IO.save_bytes(
		CONFIG_FILE_PATH,
		bytes,
		func(success: bool):
			_set_state(State.IDLE)

			if success:
				Log.info("Configuration saved.", LOG_TAG)
			else:
				Log.error(
					"Saving configuration failed. Could not open %s"
					% CONFIG_FILE_PATH,
					LOG_TAG
				)
	)


## Stores game data associated with a game actor
static func game_data_set(
	actor_guid: String,
	key: String,
	data: Variant
) -> void:
	var game_data: Dictionary = _save_data[GAME_DATA]

	if not game_data.has(actor_guid):
		game_data[actor_guid] = {}

	game_data[actor_guid][key] = data


## Gets game data associated with a game actor
static func game_data_get(
	actor_guid: String,
	key: String,
	default_data: Variant
) -> Variant:
	var game_data: Dictionary = _save_data[GAME_DATA]

	if not game_data.has(actor_guid):
		return default_data

	return game_data[actor_guid].get(key, default_data)


## Sets configuration data
static func config_set(
	key: String,
	data: Variant
) -> void:
	_save_data[CONFIG_DATA][key] = data


## Gets configuration data
static func config_get(
	key: String,
	default_data: Variant
) -> Variant:
	return _save_data[CONFIG_DATA].get(key, default_data)


## Saves the current game
static func game_save() -> void:
	if not _begin_operation(State.SAVING):
		return

	if not _ensure_save_directory():
		_set_state(State.IDLE)
		return

	var bytes := DataSerializer.serialize(_save_data[GAME_DATA])

	IO.save_bytes(
		SAVE_FILE_PATH,
		bytes,
		func(success: bool):
			_set_state(State.IDLE)

			if success:
				Log.info("Save successful.", LOG_TAG)
			else:
				Log.error(
					"Saving data failed. Could not open %s"
					% SAVE_FILE_PATH,
					LOG_TAG
				)
	)


## Loads the current game
static func game_load() -> void:
	if not _begin_operation(State.LOADING):
		return

	if not FileAccess.file_exists(SAVE_FILE_PATH):
		_set_state(State.IDLE)
		Log.error("Save file not found: %s" % SAVE_FILE_PATH, LOG_TAG)
		return

	IO.load_bytes(
		SAVE_FILE_PATH,
		func(bytes: PackedByteArray):
			_set_state(State.IDLE)

			if bytes.is_empty():
				Log.error(
					"Loading data failed. Could not load %s"
					% SAVE_FILE_PATH,
					LOG_TAG
				)
				return

			var data := DataSerializer.deserialize(bytes)

			if data is Dictionary:
				_save_data[GAME_DATA] = data
				Log.info("Load successful.", LOG_TAG)
			else:
				Log.error(
					"Failed to deserialize save data.",
					LOG_TAG
				)
	)


## Starts an operation if the save system is idle.
static func _begin_operation(state: State) -> bool:
	if current_state != State.IDLE:
		Log.warn(
			"Cannot start %s while save system is in state %s."
			% [State.keys()[state], State.keys()[current_state]],
			LOG_TAG
		)
		return false

	_set_state(state)
	return true


## Ensures the save directory exists.
static func _ensure_save_directory() -> bool:
	if DirAccess.dir_exists_absolute(SAVE_DIRECTORY):
		return true

	var error := DirAccess.make_dir_recursive_absolute(SAVE_DIRECTORY)
	if error != OK:
		Log.error(
			"Failed to create save directory %s: %s"
			% [SAVE_DIRECTORY, error_string(error)],
			LOG_TAG
		)
		return false

	return true


## Sets the current save system state
static func _set_state(state: State) -> void:
	var previous_state := current_state
	current_state = state

	EventDispatcher.trigger("SaveSystem", {
		"previous_state": previous_state,
		"state": current_state
	})
