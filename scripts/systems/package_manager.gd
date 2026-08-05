class_name PackageManager
extends Node

## Package manager handles mod loading and integrations into Godot.
## Mods are ZIP archives with a .mod extension containing manifest.txt and a PCK.

const LOG_TAG := "PackageManager"

var MODS_FOLDER := (
	ProjectSettings.globalize_path("res://mods")
	if Engine.is_editor_hint()
	else OS.get_executable_path().get_base_dir().path_join("mods")
)


## Returns an array of mod names without extensions inside MODS_FOLDER
func get_available_mods() -> Array[String]:
	var mods: Array[String] = []
	var directory := DirAccess.open(MODS_FOLDER)

	if directory == null:
		return mods
		
	for file_name in directory.get_files():
		if file_name.get_extension() == "mod":
			mods.append(file_name.get_basename())
			
	return mods


func get_manifest_data(archive: ZIPReader) -> Array[String]:
	var paths: Array[String] = []
	if !archive.file_exists("manifest.txt"):
		return paths

	for line in archive.read_file("manifest.txt").get_string_from_utf8().split("\n"):
		var path := line.strip_edges()
		if !path.is_empty():
			paths.append(path)
	return paths


func load_all_mods(reload_nodes: bool = false) -> void:
	var available_mods: Array[String] = get_available_mods()
	
	for mod_name in available_mods:
		load_mod(mod_name, reload_nodes)


## Load mod by name.
func load_mod(mod_name: String, reload_nodes: bool = false) -> void:
	var mod_path := MODS_FOLDER.path_join(mod_name + ".mod")

	if !FileAccess.file_exists(mod_path):
		Log.error("Mod does not exist! %s" % mod_name, LOG_TAG)
		return

	var archive := ZIPReader.new()
	if archive.open(mod_path) != OK:
		Log.error("Failed to open mod archive! %s" % mod_path, LOG_TAG)
		return

	var changed_resources := get_manifest_data(archive)
	if changed_resources.is_empty():
		Log.error("Invalid mod manifest! %s" % mod_path, LOG_TAG)
		archive.close()
		return

	var pack_path := "content.pck"
	if !archive.file_exists(pack_path):
		Log.error("Mod archive has no content.pck! %s" % mod_path, LOG_TAG)
		archive.close()
		return

	var temp_pck_path := _extract_pck(archive, pack_path, mod_path)
	archive.close()
	if temp_pck_path.is_empty() or !_load_pck(temp_pck_path):
		return

	Log.info("Mod loaded successfully! %s" % mod_name, LOG_TAG)
	if reload_nodes:
		_reload_resources(changed_resources)


func _extract_pck(
	archive: ZIPReader,
	pack_path: String,
	mod_path: String
) -> String:
	var temp_dir := OS.get_temp_dir().path_join("godot_package_manager")
	if DirAccess.make_dir_recursive_absolute(temp_dir) != OK:
		Log.error("Failed to create temporary mod directory! %s" % temp_dir, LOG_TAG)
		return ""

	var temp_pck_path := temp_dir.path_join(mod_path.sha256_text() + ".pck")
	var temp_pck := FileAccess.open(temp_pck_path, FileAccess.WRITE)
	if temp_pck == null:
		Log.error("Failed to create temporary PCK! %s" % temp_pck_path, LOG_TAG)
		return ""

	temp_pck.store_buffer(archive.read_file(pack_path))
	temp_pck.close()
	return temp_pck_path


func _reload_resources(paths: Array) -> bool:
	for raw_path in paths:
		if typeof(raw_path) != TYPE_STRING:
			Log.error("Invalid resource path in mod manifest!", LOG_TAG)
			continue

		var path: String = raw_path.strip_edges()
		if path.is_empty():
			continue

		var resource := ResourceLoader.load(
			path,
			"",
			ResourceLoader.CACHE_MODE_REPLACE
		)
		if resource == null:
			Log.error("Failed to reload mod resource! %s" % path, LOG_TAG)

	return true


func _load_pck(pck_file_path: String) -> bool:
	var success = ProjectSettings.load_resource_pack(pck_file_path)
	
	if success:
		Log.info("Mod data loaded successfully! %s" % pck_file_path, LOG_TAG)
	else:
		Log.error("Failed to load mod file! %s" % pck_file_path, LOG_TAG)
		
	return success 
