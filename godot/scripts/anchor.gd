## Grapple anchor: a helicopter (swing point) or a launch point (fires you forward).
## The outer ring shrinks onto the inner dot as you enter grapple range — release on the dot.
extends "res://scripts/world_entity.gd"

const INNER_R := 0.2     # radius of the inner static dot (units)
const OUTER_MAX := 3.5   # radius of the outer ring when the player is far away
const DETECT := 50.0     # distance at which the outer ring is at its maximum size

var is_launch: bool = false
var base_y: float = 0.0
var bob_t: float = 0.0
var bob_speed: float = 3.0
var bob_amp: float = 0.15
var ring_r: float = OUTER_MAX
var ring_colour: Color = Color.WHITE


func init_heli(px: float, py: float) -> void:
	is_launch = false
	base_y = py
	setup(px, py, 3.0, 1.2)


func init_launch(px: float, py: float) -> void:
	is_launch = true
	base_y = py
	bob_speed = 2.0
	bob_amp = 0.1
	ring_colour = Color8(255, 180, 50)
	setup(px, py, 2.0, 0.5)


func step(dt: float) -> void:
	bob_t += dt * bob_speed
	y = base_y + sin(bob_t) * bob_amp

	var p = GameState.player
	var dist := Vector2(p.x - x, p.y - y).length()
	var t := clampf((dist - Config.GRAPPLE_RANGE) / (DETECT - Config.GRAPPLE_RANGE), 0.0, 1.0)
	ring_r = INNER_R + t * (OUTER_MAX - INNER_R)
	sync_pos()


func _draw() -> void:
	var P := Config.PPU
	if is_launch:
		draw_rect(box_px(w, h), Color8(220, 120, 20))
		# Chevron pointing right — suggests launch direction
		draw_colored_polygon(PackedVector2Array([
			Vector2(-0.25, -0.25) * P, Vector2(0.25, 0.0) * P, Vector2(-0.25, 0.25) * P]),
			Color8(255, 220, 50))
	else:
		draw_rect(box_px(w, h), Color8(90, 55, 25))
		draw_rect(box_px(1.3 * w, 0.1, 0.0, 0.55 * h), Color8(60, 60, 60))
	draw_circle(Vector2.ZERO, INNER_R * P, Color.WHITE)
	draw_arc(Vector2.ZERO, ring_r * P, 0.0, TAU, 48, ring_colour, 2.0)
