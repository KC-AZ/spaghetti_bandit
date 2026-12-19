## Static ground enemy: stands on the floor and fires at the player once they get in range.
extends "res://scripts/world_entity.gd"

const ProjectileScript = preload("res://scripts/projectile.gd")

const SCALE_W := 0.9
const SCALE_H := 1.6
const ACTIVATION_DIST := 35.0

var trigger_x: float = 0.0
var active: bool = false
var shoot_timer: float = 0.0
var shoot_interval: float = 2.0


func init_shooter(px: float) -> void:   # y from level data is ignored — always on the ground
	trigger_x = px
	shoot_interval = randf_range(1.5, 2.5)
	setup(px, Config.GROUND_Y + 0.5 + SCALE_H / 2.0, SCALE_W, SCALE_H)
	fill = Color8(200, 55, 55)


func step(dt: float) -> void:
	var p = GameState.player

	if not active:
		if p.x > trigger_x - ACTIVATION_DIST:
			active = true
		return

	shoot_timer += dt
	if shoot_timer >= shoot_interval:
		shoot_timer = 0.0
		# Fire from the upper body toward the player
		var ox := x
		var oy := y + h * 0.25
		var proj = ProjectileScript.new()
		get_parent().add_child(proj)
		proj.init_projectile(ox, oy, p.x - ox, p.y - oy)

	# Despawn once well behind the player
	if x < p.x - 20.0:
		GameState.shooting.erase(self)
		queue_free()
