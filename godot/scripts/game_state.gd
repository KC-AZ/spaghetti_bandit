## Shared mutable state (autoload: GameState): entity lists, run state, personal bests.
extends Node

signal player_died
signal coin_hit(coin)

# ── References ─────────────────────────────────────────────────────────────
var player = null
var cam_x: float = 0.0           # world x of the camera centre (units)
var ground_color: Color = Color8(80, 180, 80)

# ── Entity lists ───────────────────────────────────────────────────────────
var cars: Array = []
var coins: Array = []
var helicopters: Array = []
var launch_points: Array = []
var charging: Array = []
var shooting: Array = []
var projectiles: Array = []

# ── Game / level state ─────────────────────────────────────────────────────
var current_level: int = 1
var level_timer: float = 0.0
var timer_started: bool = false
var level_complete: bool = false
var num_coins: int = 0
var paused: bool = false
var game_running: bool = false   # simulation is live (false on death / level clear / menus)
var in_level: bool = false       # a level is loaded
var show_hitboxes: bool = false  # F3 toggles

# ── Personal bests: { level_id (int): best_time (float) } ──────────────────
var pbs: Dictionary = {}
const PB_FILE := "user://pbs.json"


func load_pbs() -> void:
	pbs = {}
	if not FileAccess.file_exists(PB_FILE):
		return
	var f := FileAccess.open(PB_FILE, FileAccess.READ)
	if f == null:
		return
	var data = JSON.parse_string(f.get_as_text())
	if data is Dictionary:
		for k in data:
			pbs[int(k)] = float(data[k])


func save_pbs() -> void:
	var f := FileAccess.open(PB_FILE, FileAccess.WRITE)
	if f:
		f.store_string(JSON.stringify(pbs))


func clear_entities() -> void:
	for lst in [cars, coins, helicopters, launch_points, charging, shooting, projectiles]:
		for e in lst:
			if is_instance_valid(e):
				e.queue_free()
		lst.clear()


## Sound hook. Drop .ogg/.wav files in res://assets/audio/ named jump, coin, death, grapple
## and they play; missing files are skipped.
var _sfx: Dictionary = {}

func play_sfx(sfx_name: String) -> void:
	if not _sfx.has(sfx_name):
		var stream: AudioStream = null
		for ext in ["ogg", "wav", "mp3"]:
			var path := "res://assets/audio/%s.%s" % [sfx_name, ext]
			if ResourceLoader.exists(path):
				stream = load(path)
				break
		_sfx[sfx_name] = stream
	var s: AudioStream = _sfx[sfx_name]
	if s:
		var p := AudioStreamPlayer.new()
		p.stream = s
		add_child(p)
		p.finished.connect(p.queue_free)
		p.play()
