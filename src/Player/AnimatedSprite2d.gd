# this class uses gdScript because C# can't inherit from a gdScript class

extends SynchronizedAnimatedSprite2D

@export var max_speed: float = 300.0

func _on_character_moved(velocity: Vector2, moving: bool, on_floor: bool) -> void:
	if moving:
		play_synced("move")
		flip_h = velocity.x >= 0
		speed_scale = velocity.x / max_speed
	else:
		play_synced("idle")
		speed_scale = 1
func died() -> void:
	play_synced("dead")