class_name Log

const LOG_TAG := "Log"

## TODO: Handle log file writting...

static func info(message: Variant, tag: String) -> void:
	print(_format_message(message, tag))


static func warn(message: Variant, tag: String) -> void:
	push_warning(_format_message(message, tag))


static func error(message: Variant, tag: String) -> void:
	push_error(_format_message(message, tag))


static func _format_message(message: Variant, source: String) -> String:
	var parts: Array[String] = ["[%s]" % _get_formated_date_time(), "[%s] " % source, str(message)]
	return "".join(parts)


static func _get_formated_date_time() -> String:
	var datetime := Time.get_datetime_dict_from_system()
	return "%04d-%02d-%02d %02d:%02d:%02d" % [
		datetime.year,
		datetime.month,
		datetime.day,
		datetime.hour,
		datetime.minute,
		datetime.second
	]
