@tool
extends Node2D

@export var chapter: int = 1
@export var dash_texture: Texture2D

var _elapsed := 0.0
var _signature := 0
var _capture_pending := false
var _capturing := false
var _capture_due := 0.0

func _ready() -> void:
	if has_meta("layout_capture"):
		set_process(false)
		return
	_refresh_connections()
	_signature = _geometry_signature()
	set_process(Engine.is_editor_hint())
	if Engine.is_editor_hint():
		_watch_shared_resources()
		_capture_pending = true
		_capture_due = 1.5

func _watch_shared_resources() -> void:
	for room in get_node("Rooms").get_children():
		for name in ["Terrain", "OneWayPlatforms"]:
			var layer: TileMapLayer = room.get_node("Environment/" + name)
			if layer.tile_set != null and not layer.tile_set.changed.is_connected(_mark_dirty):
				layer.tile_set.changed.connect(_mark_dirty)

func _mark_dirty() -> void:
	_signature = 0
	_capture_pending = true
	_capture_due = 1.5

func _process(delta: float) -> void:
	_elapsed += delta
	if _elapsed >= 0.5:
		_elapsed = 0.0
		var current := _geometry_signature()
		if current != _signature:
			_signature = current
			_refresh_connections()
			_capture_pending = true
			_capture_due = 1.5
	if _capture_pending and not _capturing:
		_capture_due -= delta
		if _capture_due <= 0.0:
			_capture_pending = false
			_export_png()

func _geometry_signature() -> int:
	var values: Array = []
	_append_geometry(get_node_or_null("Rooms"), values)
	return hash(values)

func _append_geometry(node: Node, values: Array) -> void:
	if node == null:
		return
	values.append(node.name)
	if node is Node2D:
		values.append(node.transform)
	if node is TileMapLayer:
		values.append(node.get("tile_map_data"))
		values.append(node.tile_set)
	if node is Polygon2D:
		values.append(node.polygon)
		values.append(node.color)
	if node is Label:
		values.append(node.text)
	if node.get_parent() != null and node.get_parent().name == "Exits":
		values.append(node.get("TargetRoom"))
		values.append(node.get("ArrivalSide"))
	for child in node.get_children():
		_append_geometry(child, values)

func _room_index(id: String) -> int:
	var parts := id.split("-")
	if parts.size() != 2:
		return -1
	return (int(parts[0]) - 1) * 10 + int(parts[1]) - 1

func _room_id(index: int) -> String:
	return "%d-%d" % [index / 10 + 1, index % 10 + 1]

func _refresh_connections() -> void:
	var container := get_node_or_null("Connections")
	var rooms := get_node_or_null("Rooms")
	if container == null or rooms == null:
		return
	for child in container.get_children():
		container.remove_child(child)
		child.queue_free()
	var by_index := {}
	for room in rooms.get_children():
		by_index[_room_index(str(room.name))] = room
	var seen := {}
	for room in rooms.get_children():
		var source_index := _room_index(str(room.name))
		for door in room.get_node("Exits").get_children():
			var raw_target: Variant = door.get("TargetRoom")
			if raw_target == null:
				continue
			var target_index := int(raw_target)
			var arrival := str(door.get("ArrivalSide"))
			var start: Vector2 = room.position + door.position
			var end := start
			var target_room: Node2D = by_index.get(target_index)
			if target_room != null:
				var target_number := target_index % 10 + 1
				var other := target_room.get_node_or_null("Exits/E%02d_%s" % [target_number, arrival])
				if other == null:
					continue
				var key := "%d:%s|%d:%s" % [source_index, door.name, target_index, other.name]
				var reverse := "%d:%s|%d:%s" % [target_index, other.name, source_index, door.name]
				if seen.has(reverse):
					continue
				seen[key] = true
				end = target_room.position + other.position
			else:
				var direction := str(door.get("Direction"))
				var offset := Vector2.RIGHT * 288.0
				if direction == "Left": offset = Vector2.LEFT * 288.0
				if direction == "Top": offset = Vector2.UP * 288.0
				if direction == "Bottom": offset = Vector2.DOWN * 288.0
				end += offset
				var label := Label.new()
				label.name = "To_" + _room_id(target_index)
				label.text = "EXIT → " + _room_id(target_index)
				label.position = end + Vector2(-65, -60)
				label.add_theme_font_size_override("font_size", 38)
				container.add_child(label)
			var line := Line2D.new()
			line.name = "Connection_%s_%s" % [room.name, door.name]
			line.points = PackedVector2Array([start, end])
			line.width = 4.0
			line.default_color = Color(0.6, 0.82, 0.84, 0.8)
			line.texture = dash_texture
			line.texture_mode = Line2D.LINE_TEXTURE_TILE
			line.texture_repeat = CanvasItem.TEXTURE_REPEAT_ENABLED
			container.add_child(line)

func _content_bounds() -> Rect2:
	var bounds := Rect2()
	var first := true
	for room in get_node("Rooms").get_children():
		var backdrop: Polygon2D = room.get_node("Background/BackgroundLayers/SharedBackground/Backdrop")
		for point in backdrop.polygon:
			var p: Vector2 = room.position + point
			if first:
				bounds = Rect2(p, Vector2.ZERO)
				first = false
			else:
				bounds = bounds.expand(p)
	return bounds.grow(350.0)

const GLYPHS := {
 "0":["111","101","101","101","111"], "1":["010","110","010","010","111"],
 "2":["111","001","111","100","111"], "3":["111","001","111","001","111"],
 "4":["101","101","111","001","001"], "5":["111","100","111","001","111"],
 "6":["111","100","111","101","111"], "7":["111","001","010","010","010"],
 "8":["111","101","111","101","111"], "9":["111","101","111","001","111"],
 "-":["000","000","111","000","000"], " ":["000","000","000","000","000"],
 "E":["111","100","110","100","111"], "X":["101","101","010","101","101"],
 "I":["111","010","010","010","111"], "T":["111","010","010","010","010"],
 ">":["100","010","001","010","100"], "C":["111","100","100","100","111"],
 "H":["101","101","111","101","101"], "A":["010","101","111","101","101"],
 "P":["111","101","111","100","100"], "R":["110","101","110","101","101"]
}

func _pixel(point: Vector2, bounds: Rect2, factor: float) -> Vector2i:
	return Vector2i((point - bounds.position) * factor)

func _raster_text(image: Image, text: String, position: Vector2i, size: int = 2) -> void:
	var cursor := position
	for character in text:
		var glyph: Array = GLYPHS.get(character, GLYPHS[" "])
		for y in 5:
			for x in 3:
				if glyph[y][x] == "1":
					image.fill_rect(Rect2i(cursor + Vector2i(x, y) * size, Vector2i.ONE * size), Color("dce7ed"))
		cursor.x += size * 4

func _raster_polygon(image: Image, polygon: PackedVector2Array, color: Color) -> void:
	if polygon.is_empty(): return
	var low := image.get_height()
	var high := 0
	for p in polygon:
		low = mini(low, floori(p.y)); high = maxi(high, ceili(p.y))
	for y in range(maxi(0, low), mini(image.get_height(), high)):
		var intersections: Array[float] = []
		for i in polygon.size():
			var a := polygon[i]; var b := polygon[(i + 1) % polygon.size()]
			if (a.y > y + 0.5) != (b.y > y + 0.5):
				intersections.append(a.x + (y + 0.5 - a.y) * (b.x - a.x) / (b.y - a.y))
		intersections.sort()
		for i in range(0, intersections.size() - 1, 2):
			var left := maxi(0, floori(intersections[i]))
			var right := mini(image.get_width(), ceili(intersections[i + 1]))
			if right > left: image.fill_rect(Rect2i(left, y, right - left, 1), color)

func _raster_tiles(image: Image, layer: TileMapLayer, bounds: Rect2, factor: float, cache: Dictionary) -> void:
	if layer.tile_set == null: return
	var cell_size := Vector2(layer.tile_set.tile_size)
	var dimensions := Vector2i((layer.global_transform.get_scale() * cell_size * factor).ceil())
	dimensions.x = maxi(1, dimensions.x); dimensions.y = maxi(1, dimensions.y)
	for cell in layer.get_used_cells():
		var source = layer.tile_set.get_source(layer.get_cell_source_id(cell))
		if not source is TileSetAtlasSource: continue
		var atlas := layer.get_cell_atlas_coords(cell)
		var key := "%s:%s:%s:%s" % [source.get_instance_id(), atlas, dimensions, layer.modulate]
		if not cache.has(key):
			var region: Rect2i = source.get_tile_texture_region(atlas)
			var tile: Image = source.texture.get_image().get_region(region)
			tile.convert(Image.FORMAT_RGBA8)
			if layer.modulate != Color.WHITE:
				for y in tile.get_height():
					for x in tile.get_width(): tile.set_pixel(x, y, tile.get_pixel(x, y) * layer.modulate)
			tile.resize(dimensions.x, dimensions.y, Image.INTERPOLATE_NEAREST)
			cache[key] = tile
		var origin := to_local(layer.to_global(layer.map_to_local(cell) - cell_size / 2.0))
		image.blend_rect(cache[key], Rect2i(Vector2i.ZERO, dimensions), _pixel(origin, bounds, factor))

func _raster_objects(image: Image, node: Node, bounds: Rect2, factor: float) -> void:
	if node is CanvasItem and not node.visible: return
	if node is TileMapLayer:
		_raster_tiles(image, node, bounds, factor, {})
	if node is Polygon2D:
		var points := PackedVector2Array()
		for p in node.polygon: points.append(Vector2(_pixel(to_local(node.to_global(p)), bounds, factor)))
		_raster_polygon(image, points, node.color)
	if node is Line2D:
		for i in range(node.points.size() - 1):
			var a := Vector2(_pixel(to_local(node.to_global(node.points[i])), bounds, factor))
			var b := Vector2(_pixel(to_local(node.to_global(node.points[i + 1])), bounds, factor))
			var steps := maxi(1, ceili(a.distance_to(b)))
			for step in steps + 1:
				image.fill_rect(Rect2i(Vector2i(a.lerp(b, float(step) / steps)), Vector2i.ONE), node.default_color)
	var texture: Texture2D
	if node is AnimatedSprite2D and node.sprite_frames != null:
		texture = node.sprite_frames.get_frame_texture(node.animation, 0)
	elif node is Sprite2D: texture = node.texture
	if texture != null:
		var art: Image = texture.get_image().duplicate()
		var dimensions := Vector2i((Vector2(art.get_size()) * node.global_transform.get_scale() * factor).ceil())
		if dimensions.x > 0 and dimensions.y > 0:
			var origin := to_local(node.to_global(-Vector2(art.get_size()) / 2.0))
			art.resize(dimensions.x, dimensions.y, Image.INTERPOLATE_NEAREST)
			art.convert(Image.FORMAT_RGBA8)
			image.blend_rect(art, Rect2i(Vector2i.ZERO, dimensions), _pixel(origin, bounds, factor))
	for child in node.get_children(): _raster_objects(image, child, bounds, factor)

func _export_png() -> void:
	if not is_inside_tree(): return
	_capturing = true
	var bounds := _content_bounds()
	var factor := 1536.0 / maxf(bounds.size.x, bounds.size.y)
	var dimensions := Vector2i((bounds.size * factor).ceil())
	var image := Image.create(dimensions.x, dimensions.y, false, Image.FORMAT_RGBA8)
	image.fill(Color("10151d"))
	for node in get_node("Connections").get_children():
		if node is Line2D:
			var a := Vector2(_pixel(node.points[0], bounds, factor))
			var b := Vector2(_pixel(node.points[1], bounds, factor))
			var length := maxi(1, ceili(a.distance_to(b)))
			for i in length:
				if i % 12 < 6:
					var p := Vector2i(a.lerp(b, float(i) / length))
					image.fill_rect(Rect2i(p, Vector2i(2,2)), Color("99d1d6"))
	var cache := {}
	for room in get_node("Rooms").get_children():
		var backdrop: Polygon2D = room.get_node("Background/BackgroundLayers/SharedBackground/Backdrop")
		var polygon := PackedVector2Array()
		for p in backdrop.polygon: polygon.append(Vector2(_pixel(to_local(backdrop.to_global(p)), bounds, factor)))
		_raster_polygon(image, polygon, backdrop.color)
		for name in ["Terrain", "OneWayPlatforms"]:
			_raster_tiles(image, room.get_node("Environment/" + name), bounds, factor, cache)
		_raster_objects(image, room.get_node("InteractiveObjects"), bounds, factor)
		_raster_objects(image, room.get_node("Exits"), bounds, factor)
		_raster_text(image, str(room.name), _pixel(room.position + Vector2(0,-80), bounds, factor))
	for node in get_node("Connections").get_children():
		if node is Label: _raster_text(image, node.text.replace("→", ">"), _pixel(node.position, bounds, factor), 1)
	_raster_text(image, "CHAPTER " + str(chapter), Vector2i(16,12), 3)
	var output := "res://scenes/Chapter%d_World/Preview/Layout.png" % chapter
	var error := image.save_png(ProjectSettings.globalize_path(output))
	if error != OK: push_warning("Layout PNG could not be updated: " + error_string(error))
	_capturing = false
