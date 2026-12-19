## Tunable constants (autoload: Config). World units: 1 unit = PPU screen pixels,
## x to the right, y up. All values carried over unchanged from the pygame/Ursina versions.
extends Node

# ── Display ────────────────────────────────────────────────────────────────
const SCREEN_W := 1280.0
const SCREEN_H := 720.0
const PPU := 18.0               # pixels per world unit

# ── World ──────────────────────────────────────────────────────────────────
const CAMERA_OFFSET := 20.0     # camera sits this far ahead of the player
const GROUND_Y := -18.0
const GRAPPLE_RANGE := 30.0
const PLAYER_HIT_W := 1.2       # hitbox width; height follows the (ducking) sprite height

# The Ursina build never spawned the 'cars' listed in the level data. Flip to spawn them.
const SPAWN_CARS := false

# ── Movement ───────────────────────────────────────────────────────────────
const WALK_SPEED := 8.0         # units/s walking left or right
const DUCK_SPEED := 4.0         # units/s while ducking

# ── Jump / gravity ─────────────────────────────────────────────────────────
const GRAVITY := 38.0
const JUMP_FORCE := 17.0
const DOUBLE_JUMP_FORCE := 13.0 # second jump is weaker — recovery tool
const FALL_MULT := 3.5          # gravity multiplier on the way down
const COYOTE_TIME := 0.1        # seconds after leaving ground where jump still works

# ── Bhop ───────────────────────────────────────────────────────────────────
const BHOP_BOOST := 3.0         # vel_x added per bhop (diminishing returns apply)
const BHOP_MAX_VEL_X := 20.0    # hard cap — earned through grapple chains
const BHOP_BUFFER := 0.25       # input buffer window (easy timing)

# ── Horizontal drag ────────────────────────────────────────────────────────
const GRAPPLE_X_DRAG := 0.08    # air drag — momentum persists while airborne
const GROUND_FRICTION := 2.5    # ground drag — speed bleeds if you don't bhop

# ── Grapple ────────────────────────────────────────────────────────────────
const GRAPPLE_REEL_SPEED := 17.5       # how fast the rope pulls in
const GRAPPLE_SWING_MULT := 2.5
const GRAPPLE_REEL_MIN_LENGTH := 8.0   # below this rope length, no reel-in
const GRAPPLE_SLACK_MAX := 16.0        # max rope length for slack phase; beyond this snaps taut

# ── Launch point ───────────────────────────────────────────────────────────
const LAUNCH_SPEED := 45.0       # units/s player is propelled on launch
const LAUNCH_REEL_SPEED := 40.0  # units/s pull-in speed toward anchor before launch
const LAUNCH_TRIGGER_DIST := 1.5 # rope length at which launch fires


func _ready() -> void:
	_add_key("move_left", KEY_A)
	_add_key("move_right", KEY_D)
	_add_key("duck", KEY_S)
	_add_key("jump", KEY_SPACE)
	_add_key("grapple", KEY_SHIFT)
	_add_key("parry", KEY_F)
	_add_key("restart", KEY_R)
	_add_key("pause", KEY_ESCAPE)
	_add_key("hitboxes", KEY_F3)
	_add_key("fullscreen", KEY_F11)


func _add_key(action: String, keycode: Key) -> void:
	if not InputMap.has_action(action):
		InputMap.add_action(action)
	var ev := InputEventKey.new()
	ev.physical_keycode = keycode
	InputMap.action_add_event(action, ev)
