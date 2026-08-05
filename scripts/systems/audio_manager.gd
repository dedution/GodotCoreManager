class_name AudioManager
extends Node

const LOG_TAG := "AudioManager"

@export_range(0, 128, 1) var initial_pool_size: int = 8
@export_range(0, 256, 1) var max_pool_size: int = 32
@export var default_bus: StringName = &"Master"

var active_player_count: int:
	get:
		return _player_pool.in_use_count if _player_pool != null else 0

var available_player_count: int:
	get:
		return _player_pool.available_count if _player_pool != null else 0

var _player_pool: NodePool


func _ready() -> void:
	_player_pool = NodePool.new()
	_player_pool.name = "AudioPlayerPool"
	add_child(_player_pool)
	_player_pool.configure(_create_player, initial_pool_size, max_pool_size)


## Plays a stream with a pooled player. Returns null when no player is available.
func play(
	stream: AudioStream,
	volume_db: float = 0.0,
	pitch_scale: float = 1.0,
	bus: StringName = &""
) -> AudioStreamPlayer:
	if stream == null:
		Log.warn("Cannot play a null audio stream.", LOG_TAG)
		return null

	if _player_pool == null:
		Log.error("Audio manager is not ready.", LOG_TAG)
		return null

	var player := _player_pool.acquire() as AudioStreamPlayer
	if player == null:
		Log.warn("No audio player is available.", LOG_TAG)
		return null

	player.stream = stream
	player.volume_db = volume_db
	player.pitch_scale = pitch_scale
	player.bus = default_bus if bus.is_empty() else bus
	player.play()
	return player


## Stops a player returned by play() and immediately returns it to the pool.
func stop(player: AudioStreamPlayer) -> void:
	if _player_pool == null or not _player_pool.is_in_use(player):
		Log.warn("Cannot stop an audio player not owned by this manager.", LOG_TAG)
		return

	player.stop()
	_release_player(player)


## Stops every active player and returns it to the pool.
func stop_all() -> void:
	if _player_pool == null:
		return

	for child in _player_pool.get_children():
		var player := child as AudioStreamPlayer
		if player != null and _player_pool.is_in_use(player):
			player.stop()
			_release_player(player)


func _create_player() -> AudioStreamPlayer:
	var player := AudioStreamPlayer.new()
	player.finished.connect(_on_player_finished.bind(player))
	return player


func _on_player_finished(player: AudioStreamPlayer) -> void:
	if _player_pool != null and _player_pool.is_in_use(player):
		_release_player(player)


func _release_player(player: AudioStreamPlayer) -> void:
	player.stream = null
	player.volume_db = 0.0
	player.pitch_scale = 1.0
	player.bus = default_bus
	_player_pool.release(player)
