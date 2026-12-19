## Player: movement, jump, bhop, grapple swing, animation, collision.
## Controls: A/D walk, S duck, Space jump, Shift grapple, F parry.
## A straight port of the pygame/Ursina physics — only rendering and input plumbing changed.
extends "res://scripts/world_entity.gd"

const SPRITE_W := 3.0     # drawn sprite width in world units
const STAND_H := 3.0      # standing sprite / hitbox height
const DUCK_H := 1.5
const FRAME_FRAC := 0.9   # use the central 90% of each sprite cell

const SHEETS := {
	"idle": {"tex": preload("res://assets/idle.png"), "n": 10},
	"running": {"tex": preload("res://assets/run.png"), "n": 8},
	"jumping": {"tex": preload("res://assets/jump.png"), "n": 6},
}

var scale_y: float = STAND_H

# Animation
var anim_state: String = "idle"
var current_frame: int = 0
var anim_timer: float = 0.0
var anim_speed: float = 0.09
var tint: Color = Color.WHITE
var face_dir: int = 1          # 1 = right, -1 = left

# Physics
var vel_x: float = 0.0
var vel_y: float = 0.0
var on_ground: bool = false
var ducking: bool = false
var alive: bool = true
var jumps_remaining: int = 2
var jump_buffer: float = 0.0
var coyote_timer: float = 0.0
var last_walk: int = 0

# Grapple
var grappling: bool = false
var grapple_anchor = null
var rope_length: float = 0.0
var rope_taut: bool = false
var swing_angle: float = 0.0
var angular_vel: float = 0.0
var entry_vel_x: float = 0.0
var min_swing_y: float = 0.0
var grapple_is_launch: bool = false
var launch_dir: Vector2 = Vector2(1.0, 0.0)

# Parry
var parry_active: bool = false
var parry_timer: float = 0.0
var parry_cooldown: float = 0.0


func _init() -> void:
	texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST   # keep the pixel art crisp
	w = Config.PLAYER_HIT_W
	h = STAND_H


func _floor() -> float:
	return Config.GROUND_Y + 0.5 + scale_y / 2.0


func _set_height(v: float) -> void:
	scale_y = v
	h = v


## Put the player back at the start line, ready to run.
func reset() -> void:
	_set_height(STAND_H)
	x = 0.0
	y = _floor()
	vel_x = 0.0
	vel_y = 0.0
	on_ground = true
	ducking = false
	face_dir = 1
	alive = true
	grappling = false
	grapple_anchor = null
	grapple_is_launch = false
	rope_taut = false
	jumps_remaining = 2
	jump_buffer = 0.0
	coyote_timer = 0.0
	parry_active = false
	parry_timer = 0.0
	parry_cooldown = 0.0
	tint = Color.WHITE
	anim_state = "idle"
	current_frame = 0
	anim_timer = 0.0
	sync_pos()


# ── Animation ──────────────────────────────────────────────────────────────
func _set_anim(anim: String) -> void:
	if anim == anim_state:
		return
	anim_state = anim
	current_frame = 0
	anim_timer = 0.0


# ── Parry ──────────────────────────────────────────────────────────────────
func do_parry() -> void:
	if parry_cooldown > 0.0 or not GameState.game_running or GameState.paused:
		return
	parry_active = true
	parry_timer = 1.5
	parry_cooldown = 3.0


func _update_parry(dt: float) -> void:
	if parry_cooldown > 0.0:
		parry_cooldown = maxf(0.0, parry_cooldown - dt)
	if parry_active:
		tint = Color8(0, 255, 255)
		parry_timer -= dt
		if parry_timer <= 0.0:
			parry_active = false
		else:
			for proj in GameState.projectiles:
				if Vector2(x - proj.x, y - proj.y).length() < 4.0:
					proj.reflect()
	elif parry_cooldown > 0.0:
		tint = Color8(160, 160, 160)   # grey = on cooldown
	else:
		tint = Color.WHITE             # white = ready


# ── Jump ───────────────────────────────────────────────────────────────────
func _execute_jump(bhop: bool = false) -> void:
	vel_y = Config.DOUBLE_JUMP_FORCE if jumps_remaining == 1 else Config.JUMP_FORCE
	jumps_remaining -= 1
	if bhop:
		var boost: float = Config.BHOP_BOOST * (1.0 - vel_x / Config.BHOP_MAX_VEL_X)
		vel_x = minf(vel_x + maxf(boost, 0.0), Config.BHOP_MAX_VEL_X)
	_set_anim("jumping")
	GameState.play_sfx("jump")


func do_jump() -> void:
	if grappling:
		return
	if not on_ground:
		jump_buffer = Config.BHOP_BUFFER
	if jumps_remaining > 0:
		_execute_jump()


# ── Duck ───────────────────────────────────────────────────────────────────
func _handle_duck(want: bool) -> void:
	var want_duck := want and on_ground and not grappling
	if want_duck == ducking:
		return
	ducking = want_duck
	_set_height(DUCK_H if ducking else STAND_H)
	if on_ground:
		y = _floor()


# ── Grapple ────────────────────────────────────────────────────────────────
func start_grapple() -> void:
	if grappling:
		return
	var best = null
	var best_d: float = Config.GRAPPLE_RANGE
	for ent in GameState.helicopters + GameState.launch_points:
		if ent.x <= x:
			continue
		var d := Vector2(x - ent.x, y - ent.y).length()
		if d < best_d:
			best_d = d
			best = ent
	if best == null:
		return
	grapple_anchor = best
	rope_length = minf(best_d, Config.GRAPPLE_SLACK_MAX)
	grappling = true
	grapple_is_launch = best.is_launch
	if grapple_is_launch:
		var ldx: float = best.x - x
		var ldy: float = best.y - y
		var mag := maxf(Vector2(ldx, ldy).length(), 0.0001)
		launch_dir = Vector2(ldx / mag, ldy / mag)

	if on_ground and grapple_is_launch:
		# Launch from the ground: fire immediately in the grapple direction
		vel_x = launch_dir.x * Config.LAUNCH_SPEED
		vel_y = launch_dir.y * Config.LAUNCH_SPEED
		grappling = false
		grapple_is_launch = false
		grapple_anchor = null
	elif grapple_is_launch:
		# Launch from the air: go taut immediately at full rope length so the fast
		# reel-in drags the player to the anchor, then fires the launch
		rope_length = best_d
		swing_angle = atan2(y - best.y, x - best.x)
		angular_vel = 0.0
		entry_vel_x = vel_x
		min_swing_y = y
		vel_x = 0.0
		vel_y = 0.0
		rope_taut = true
	elif on_ground:
		# Skip the slack phase when standing — go taut immediately so the pendulum
		# repositions the player above the floor before the ground clamp fires
		rope_length = best_d
		swing_angle = atan2(y - best.y, x - best.x)
		var tang_vel: float = vel_x * (-sin(swing_angle)) + vel_y * cos(swing_angle)
		var radial_vel: float = vel_x * cos(swing_angle) + vel_y * sin(swing_angle)
		tang_vel += maxf(0.0, -radial_vel) * 0.4
		angular_vel = tang_vel / maxf(best_d, 0.5)
		entry_vel_x = vel_x
		min_swing_y = y
		vel_x = 0.0
		vel_y = 0.0
		rope_taut = true
		# Nudge above the floor so the ground clamp doesn't release us this frame
		y = maxf(y, _floor() + 0.15)
	else:
		rope_taut = false   # rope starts slack; vel_x/vel_y untouched

	GameState.play_sfx("grapple")


func release_grapple() -> void:
	if not grappling:
		return
	if rope_taut:
		var tang_speed := angular_vel * rope_length
		var swing_vel_x := tang_speed * (-sin(swing_angle))
		var swing_vel_y := tang_speed * cos(swing_angle)
		var past_lowest := y > min_swing_y + 2.0
		if not past_lowest:
			vel_x = maxf(swing_vel_x, entry_vel_x)
		else:
			vel_x = swing_vel_x
		vel_y = swing_vel_y
	# if still slack, vel_x/vel_y are already correct from free flight
	grappling = false
	rope_taut = false
	grapple_anchor = null
	grapple_is_launch = false


# ── Update (called once per fixed physics tick) ────────────────────────────
func tick(dt: float, walk: int, duck: bool) -> void:
	if not alive:
		return
	last_walk = walk

	_handle_duck(duck)

	if grappling:
		_swing_update(dt)
	else:
		_gravity_update(dt, walk)

	# Ground clamp
	var floor_y := _floor()
	if y <= floor_y:
		y = floor_y
		vel_y = 0.0
		on_ground = true
		jumps_remaining = 2
		coyote_timer = Config.COYOTE_TIME
		if grappling and rope_taut:
			release_grapple()
		elif jump_buffer > 0.0:
			jump_buffer = 0.0
			_execute_jump(true)
	else:
		on_ground = false
		coyote_timer = maxf(0.0, coyote_timer - dt)
		jump_buffer = maxf(0.0, jump_buffer - dt)
		if coyote_timer > 0.0 and jump_buffer > 0.0 and not grappling:
			jump_buffer = 0.0
			coyote_timer = 0.0
			_execute_jump(true)

	_update_parry(dt)
	_check_hits()

	# Animation
	var walk_input := 0 if grappling else walk
	var anim := "idle"
	if grappling or not on_ground:
		anim = "jumping"
	elif absi(walk_input) > 0 or vel_x > 0.5:
		anim = "running"
	_set_anim(anim)

	anim_timer += dt
	if anim_timer >= anim_speed:
		current_frame = (current_frame + 1) % int(SHEETS[anim_state]["n"])
		anim_timer -= anim_speed

	sync_pos()


func _gravity_update(dt: float, walk: int) -> void:
	vel_y -= Config.GRAVITY * dt
	if vel_y < 0.0:
		vel_y -= Config.GRAVITY * (Config.FALL_MULT - 1.0) * dt
	y += vel_y * dt

	# Horizontal: walk input + bhop momentum
	var speed: float = Config.DUCK_SPEED if ducking else Config.WALK_SPEED
	x += walk * speed * dt

	if walk > 0:
		face_dir = 1
	elif walk < 0:
		face_dir = -1

	# Bhop momentum drag
	var drag: float = Config.GROUND_FRICTION if on_ground else Config.GRAPPLE_X_DRAG
	vel_x = maxf(0.0, vel_x - vel_x * drag * dt)
	x += vel_x * dt


func _swing_update(dt: float) -> void:
	var anchor = grapple_anchor
	if anchor == null or not is_instance_valid(anchor):
		release_grapple()
		return

	if not rope_taut:
		# Slack phase: free flight under gravity — velocity fully preserved
		vel_y -= Config.GRAVITY * dt
		if vel_y < 0.0:
			vel_y -= Config.GRAVITY * (Config.FALL_MULT - 1.0) * dt
		x += vel_x * dt
		y += vel_y * dt
		vel_x = maxf(0.0, vel_x - vel_x * Config.GRAPPLE_X_DRAG * dt)

		var dx: float = x - anchor.x
		var dy: float = y - anchor.y
		var dist := Vector2(dx, dy).length()
		if dist >= rope_length:
			# Rope snaps taut — convert velocity to angular now
			rope_length = dist
			swing_angle = atan2(dy, dx)
			var tang_vel: float = vel_x * (-sin(swing_angle)) + vel_y * cos(swing_angle)
			var radial_vel: float = vel_x * cos(swing_angle) + vel_y * sin(swing_angle)
			# Redirect 40% of any outward radial speed into the swing
			tang_vel += maxf(0.0, -radial_vel) * 0.4
			angular_vel = tang_vel / maxf(rope_length, 0.5)
			entry_vel_x = vel_x
			min_swing_y = y
			vel_x = 0.0
			vel_y = 0.0
			rope_taut = true
		return

	# Taut — launch point: fast reel-in, fire when the player reaches the anchor
	if grapple_is_launch:
		rope_length = maxf(Config.LAUNCH_TRIGGER_DIST, rope_length - Config.LAUNCH_REEL_SPEED * dt)
		x = anchor.x + rope_length * cos(swing_angle)
		y = anchor.y + rope_length * sin(swing_angle)
		if rope_length <= Config.LAUNCH_TRIGGER_DIST:
			vel_x = launch_dir.x * Config.LAUNCH_SPEED
			vel_y = launch_dir.y * Config.LAUNCH_SPEED
			release_grapple()
		return

	# Taut pendulum physics — reel in unless already close to the helicopter
	if rope_length > Config.GRAPPLE_REEL_MIN_LENGTH:
		var old_len := rope_length
		rope_length = maxf(Config.GRAPPLE_REEL_MIN_LENGTH, rope_length - Config.GRAPPLE_REEL_SPEED * dt)
		angular_vel *= old_len / rope_length

	min_swing_y = minf(min_swing_y, y)

	var alpha := -(Config.GRAVITY * Config.GRAPPLE_SWING_MULT / rope_length) * sin(swing_angle + PI / 2.0)
	# 0.999 per tick was tuned at ~60 fps; keep the same decay per second at any tick rate
	angular_vel = angular_vel * pow(0.999, dt * 60.0) + alpha * dt
	swing_angle += angular_vel * dt
	x = anchor.x + rope_length * cos(swing_angle)
	y = anchor.y + rope_length * sin(swing_angle)


# ── Collisions ─────────────────────────────────────────────────────────────
func _check_hits() -> void:
	for car in GameState.cars:
		if not car.overlaps(x, y, w, h):
			continue
		var car_top: float = car.y + car.h / 2.0
		if vel_y <= 0.0 and y - scale_y / 2.0 >= car_top - 0.4:
			y = car_top + scale_y / 2.0
			vel_y = 0.0
			on_ground = true
			jumps_remaining = 2
		else:
			GameState.player_died.emit()
			return

	for proj in GameState.projectiles:
		if proj.overlaps(x, y, w, h) and not parry_active:
			GameState.player_died.emit()
			return

	for drone in GameState.charging:
		if drone.drone_state != "waiting" and drone.overlaps(x, y, w, h):
			GameState.player_died.emit()
			return

	for coin in GameState.coins.duplicate():
		if coin.overlaps(x, y, w, h):
			GameState.coin_hit.emit(coin)


# ── Drawing ────────────────────────────────────────────────────────────────
func _draw() -> void:
	var P := Config.PPU

	if grappling and grapple_anchor != null and is_instance_valid(grapple_anchor):
		draw_line(Vector2.ZERO, to_local(grapple_anchor.position), Color8(60, 35, 10), 0.3 * P)

	var sheet: Dictionary = SHEETS[anim_state]
	var tex: Texture2D = sheet["tex"]
	var n: int = sheet["n"]
	var cell := float(tex.get_width()) / n
	var pad := cell * (1.0 - FRAME_FRAC) / 2.0
	var src := Rect2(current_frame * cell + pad, 0.0, cell * FRAME_FRAC, tex.get_height())
	var dest := box_px(SPRITE_W, scale_y)
	if face_dir < 0:
		draw_set_transform(Vector2.ZERO, 0.0, Vector2(-1.0, 1.0))
	draw_texture_rect_region(tex, dest, src, tint)
	draw_set_transform(Vector2.ZERO, 0.0, Vector2.ONE)

	if GameState.show_hitboxes:
		draw_rect(box_px(w, h), Color.GREEN, false, 2.0)
