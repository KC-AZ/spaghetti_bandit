extends "res://scripts/world_entity.gd"

var dx: float = 1.0
var dy: float = 0.0
var speed: float = 11.0
var reflected: bool = false


func init_projectile(px: float, py: float, dir_x: float, dir_y: float) -> void:
	var mag := Vector2(dir_x, dir_y).length()
	if mag < 0.0001:
		mag = 1.0
		dir_x = 1.0
	dx = dir_x / mag
	dy = dir_y / mag
	setup(px, py, 0.45, 0.45)
	GameState.projectiles.append(self)


## Send it back where it came from (parry). Only ever happens once.
func reflect() -> void:
	if reflected:
		return
	reflected = true
	dx = -dx
	dy = -dy


func remove() -> void:
	GameState.projectiles.erase(self)
	queue_free()


func step(dt: float) -> void:
	x += dx * speed * dt
	y += dy * speed * dt
	var p = GameState.player
	# Despawn when well off-screen relative to the player
	if x < p.x - 8.0 or x > p.x + 60.0 or y < Config.GROUND_Y - 2.0:
		remove()
		return
	sync_pos()


func _draw() -> void:
	var r := box_px(w, h)
	draw_rect(r, Color8(255, 60, 60) if reflected else Color8(255, 230, 0))
	draw_rect(r, Color8(255, 140, 0), false, 2.0)
