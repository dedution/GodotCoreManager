class_name EventDispatcher

const LOG_TAG := "EventDispatcher"

static var _event_dictionary: Dictionary = {}


static func subscribe(
	event_name: StringName,
	listener: Callable,
	once: bool = false
) -> void:
	if not listener.is_valid():
		return

	var listeners: Array = _event_dictionary.get(event_name, [])

	for entry in listeners:
		if entry.callable == listener:
			return

	listeners.append({
		"callable": listener,
		"once": once
	})

	_event_dictionary[event_name] = listeners


static func unsubscribe(event_name: StringName, listener: Callable) -> void:
	if not _event_dictionary.has(event_name):
		return

	var listeners: Array = _event_dictionary[event_name]

	for i in range(listeners.size() - 1, -1, -1):
		if listeners[i].callable == listener:
			listeners.remove_at(i)

	if listeners.is_empty():
		_event_dictionary.erase(event_name)


static func trigger(event_name: StringName, message: Dictionary = {}) -> void:
	var listeners: Array = _event_dictionary.get(event_name, [])

	for entry in listeners.duplicate():
		var listener: Callable = entry.callable

		if listener.is_valid():
			listener.call(message)

		if entry.once:
			unsubscribe(event_name, listener)
