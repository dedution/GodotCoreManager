class_name NodePool
extends Node

const LOG_TAG := "NodePool"

signal node_acquired(node: Node)
signal node_released(node: Node)

var available_count: int:
	get:
		return _available.size()

var in_use_count: int:
	get:
		return _in_use.size()

var total_count: int:
	get:
		return available_count + in_use_count

var _factory: Callable
var _max_size: int = 0
var _available: Array[Node] = []
var _in_use: Dictionary[int, Node] = {}
var _managed: Dictionary[int, Node] = {}


## Configures the pool. A max size of zero allows unlimited growth.
func configure(
	factory: Callable,
	initial_size: int = 0,
	max_size: int = 0
) -> void:
	if not _managed.is_empty():
		Log.error("Cannot reconfigure a populated pool.", LOG_TAG)
		return

	if not factory.is_valid():
		Log.error("Cannot configure a pool with an invalid factory.", LOG_TAG)
		return

	_factory = factory
	_max_size = maxi(max_size, 0)

	var requested_size := maxi(initial_size, 0)
	if _max_size > 0:
		requested_size = mini(requested_size, _max_size)

	for _index in requested_size:
		var node := _create_node()
		if node == null:
			break
		if node.has_method("_on_pool_released"):
			node.call("_on_pool_released")
		_available.append(node)


## Returns an available node, growing the pool when capacity permits.
func acquire() -> Node:
	var node: Node

	if not _available.is_empty():
		node = _available.pop_back()
	elif _max_size == 0 or total_count < _max_size:
		node = _create_node()
	else:
		Log.warn("Pool capacity reached.", LOG_TAG)
		return null

	if node == null:
		return null

	var instance_id := node.get_instance_id()
	_in_use[instance_id] = node

	if node.has_method("_on_pool_acquired"):
		node.call("_on_pool_acquired")

	node_acquired.emit(node)
	return node


## Returns a node to this pool. Returns false for unmanaged or duplicate releases.
func release(node: Node) -> bool:
	if not is_instance_valid(node):
		Log.warn("Cannot release an invalid node.", LOG_TAG)
		return false

	var instance_id := node.get_instance_id()
	if not _managed.has(instance_id):
		Log.warn("Cannot release a node owned by another pool.", LOG_TAG)
		return false

	if not _in_use.erase(instance_id):
		Log.warn("Cannot release a node that is not in use.", LOG_TAG)
		return false

	if node.has_method("_on_pool_released"):
		node.call("_on_pool_released")

	_available.append(node)
	node_released.emit(node)
	return true


## Frees every pooled node and resets the pool.
func clear() -> void:
	for node in _managed.values():
		if is_instance_valid(node):
			node.queue_free()

	_available.clear()
	_in_use.clear()
	_managed.clear()


func owns(node: Node) -> bool:
	return is_instance_valid(node) and _managed.has(node.get_instance_id())


func is_in_use(node: Node) -> bool:
	return is_instance_valid(node) and _in_use.has(node.get_instance_id())


func _create_node() -> Node:
	if not _factory.is_valid():
		Log.error("Pool has not been configured.", LOG_TAG)
		return null

	var value: Variant = _factory.call()
	if not value is Node:
		Log.error("Pool factory must return a Node.", LOG_TAG)
		return null

	var node: Node = value
	if node.get_parent() != null:
		Log.error("Pool factory returned a node that already has a parent.", LOG_TAG)
		return null

	add_child(node)
	_managed[node.get_instance_id()] = node
	node.tree_exiting.connect(_on_managed_node_exiting.bind(node))
	return node


func _on_managed_node_exiting(node: Node) -> void:
	var instance_id := node.get_instance_id()
	_available.erase(node)
	_in_use.erase(instance_id)
	_managed.erase(instance_id)
