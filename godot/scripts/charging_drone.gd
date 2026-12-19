## Waits at its world position until the player is close, then appears off-screen right,
## swoops in, hovers (flashing red = about to charge), then charges straight back at you.
extends "res://scripts/world_entity.gd"

const HOVER_CAM_OFFSET := 18.0   # units right of camera centre while hovering
const SWOOP_SPEED := 35.0        # units/s — outruns any player bhop speed
const ACTIVATION_DIST := 30.0

var trigger_x: float = 0.0
var spawn_y: float = 0.0
var drone_state: String = "waiting"
var hover_timer: float = 0.0
var swoop_timer: float = 0.0
var hover_duration: float = 2.0
var charge_speed: float = 22.0
var ramp: float = 0.0
var locked_y: float = 0.0
var colour: Color = Color8(0, 255, 255)


func init_drone(px: float, py: float) -> void:
	trigger_x = px
	spawn_y = py
	hover_duration = randf_range(1.5, 2.5)
	setup(px, py, 1.6, 1.0)
	visible = false


func step(dt: float) -> void:
	var p = GameState.player

	if drone_state == "waiting":
		if p.x > trigger_x - ACTIVATION_DIST:
			# Start well off the right edge so the swoop-in is fully visible
			x = GameState.cam_x + 42.0
			y = spawn_y
			drone_state = "swooping"
			visible = true
			sync_pos()
		return

	var hover_x: float = GameState.cam_x + HOVER_CAM_OFFSET   # far-right anchor, follows camera

	if drone_state == "swooping":
		var ddx := hover_x - x
		var ddy: float = p.y - y
		var d := maxf(0.1, Vector2(ddx, ddy).length())
		x += (ddx / d) * SWOOP_SPEED * dt
		y += (ddy / d) * SWOOP_SPEED * dt
		swoop_timer += dt
		if absf(x - hover_x) < 2.0 or swoop_timer > 4.0:
			drone_state = "hovering"
			hover_timer = 0.0
	elif drone_state == "hovering":
		# Lock to far-right edge of screen; smooth y to match player height
		x = hover_x
		y += (p.y - y) * 6.0 * dt
		hover_timer += dt
		colour = Color8(255, 0, 0) if int(hover_timer * 6.0) % 2 == 0 else Color8(0, 255, 255)
		if hover_timer >= hover_duration:
			locked_y = y
			drone_state = "charging"
			ramp = 0.0
	elif drone_state == "charging":
		ramp = minf(ramp + dt * 4.0, 1.0)
		x -= charge_speed * ramp * dt
		y = locked_y

	# Despawn when well behind the player
	if x + w / 2.0 < p.x - 15.0:
		GameState.charging.erase(self)
		queue_free()
		return
	sync_pos()


func _draw() -> void:
	draw_rect(box_px(w, h), colour)
