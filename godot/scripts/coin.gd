extends "res://scripts/world_entity.gd"

var base_y: float = 0.0
var bob_t: float = 0.0


func init_coin(px: float, py: float) -> void:
	base_y = py
	bob_t = randf() * TAU
	setup(px, py, 0.65, 0.65)


func step(dt: float) -> void:
	bob_t += dt * 3.0
	y = base_y + sin(bob_t) * 0.25
	sync_pos()


func _draw() -> void:
	var r := w / 2.0 * Config.PPU
	draw_circle(Vector2.ZERO, r, Color8(255, 215, 0))
	draw_arc(Vector2.ZERO, r, 0.0, TAU, 24, Color8(200, 150, 0), 2.0)
