class_name DataSerializer
extends RefCounted

const LOG_TAG := "DataSerializer"


## Serializes a Variant without allowing executable Object data.
static func serialize(data: Variant) -> PackedByteArray:
	return var_to_bytes(data)


## Deserializes trusted Variant data. Returns null when the payload is invalid.
static func deserialize(bytes: PackedByteArray) -> Variant:
	if bytes.is_empty():
		return null

	return bytes_to_var(bytes)
