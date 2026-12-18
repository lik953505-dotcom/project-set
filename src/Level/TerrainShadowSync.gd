@tool
extends TileMapLayer
## Keeps this layer an exact copy of the cells in `source_layers`, so the
## drop shadow follows the terrain automatically.
## Paint on Terrain / Catwalks_OneWay only; anything painted here by hand is
## replaced on the next sync.
## In the editor it re-checks the source layers a few times per second;
## in game it syncs once when the room loads.

@export var source_layers: Array[NodePath] = [^"../Terrain", ^"../Catwalks_OneWay"]

const EDITOR_CHECK_INTERVAL := 0.2

var _last_signature := 0
var _since_check := 0.0


func _ready() -> void:
	_sync()
	set_process(Engine.is_editor_hint())


func _process(delta: float) -> void:
	_since_check += delta
	if _since_check < EDITOR_CHECK_INTERVAL:
		return
	_since_check = 0.0
	if _signature() != _last_signature:
		_sync()


func _sources() -> Array[TileMapLayer]:
	var layers: Array[TileMapLayer] = []
	for path in source_layers:
		var layer := get_node_or_null(path) as TileMapLayer
		if layer:
			layers.append(layer)
	return layers


func _signature() -> int:
	var parts := []
	for layer in _sources():
		parts.append(layer.tile_map_data)
	return hash(parts)


func _sync() -> void:
	clear()
	for layer in _sources():
		for cell in layer.get_used_cells():
			set_cell(cell, layer.get_cell_source_id(cell), layer.get_cell_atlas_coords(cell), layer.get_cell_alternative_tile(cell))
	_last_signature = _signature()
