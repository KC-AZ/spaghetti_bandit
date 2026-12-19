## Game flow: level loading, fixed-tick simulation, input, camera.
extends Node2D

const PlayerScript = preload("res://scripts/player.gd")
const CarScript = preload("res://scripts/car.gd")
const CoinScript = preload("res://scripts/coin.gd")
const AnchorScript = preload("res://scripts/anchor.gd")
const ChargingScript = preload("res://scripts/charging_drone.gd")
const ShootingScript = preload("res://scripts/shooting_drone.gd")
const WorldEntityScript = preload("res://scripts/world_entity.gd")
const BackgroundScript = preload("res://scripts/background.gd")
const UIScript = preload("res://scripts/ui.gd")

const DEFAULT_SKY := Color8(135, 206, 235)
const DEFAULT_GROUND := Color8(80, 180, 80)

var world: Node2D
var camera: Camera2D
var ui
var player
var finish


func _ready() -> void:
	var bg_layer := CanvasLayer.new()
	bg_layer.layer = -10
	add_child(bg_layer)
	bg_layer.add_child(BackgroundScript.new())

	world = Node2D.new()
	add_child(world)
	camera = Camera2D.new()
	camera.position_smoothing_enabled = false
	add_child(camera)
	camera.make_current()

	ui = UIScript.new()
	ui.main = self
	add_child(ui)

	player = PlayerScript.new()
	player.visible = false
	world.add_child(player)
	GameState.player = player
	GameState.player_died.connect(trigger_death)
	GameState.coin_hit.connect(collect_coin)

	GameState.load_pbs()
	ui.show_main_menu()


# ── Menus / level management ───────────────────────────────────────────────
func enter_menu() -> void:
	GameState.in_level = false
	GameState.game_running = false
	GameState.paused = false
	GameState.clear_entities()
	if finish:
		finish.queue_free()
		finish = null
	player.visible = false
	ui.hide_hud()
	GameState.cam_x = 0.0
	camera.position = Vector2.ZERO
	GameState.ground_color = DEFAULT_GROUND
	RenderingServer.set_default_clear_color(DEFAULT_SKY)


func load_level(level_id: int) -> void:
	GameState.clear_entities()
	if finish:
		finish.queue_free()
	ui.close()

	var level: Dictionary = Levels.LEVELS[level_id - 1]
	GameState.current_level = level_id
	GameState.level_timer = 0.0
	GameState.timer_started = false
	GameState.level_complete = false
	GameState.num_coins = 0
	GameState.paused = false
	GameState.ground_color = level["ground_color"]
	RenderingServer.set_default_clear_color(level["sky_color"])

	if Config.SPAWN_CARS:
		for c in level.get("cars", []):
			var car = CarScript.new()
			world.add_child(car)
			car.init_car(c["x"])
			GameState.cars.append(car)
	for hd in level.get("helicopters", []):
		var a = AnchorScript.new()
		world.add_child(a)
		a.init_heli(hd["x"], hd["y"])
		GameState.helicopters.append(a)
	for lp in level.get("launch_points", []):
		var a = AnchorScript.new()
		world.add_child(a)
		a.init_launch(lp["x"], lp["y"])
		GameState.launch_points.append(a)
	for d in level.get("charging_drones", []):
		var cd = ChargingScript.new()
		world.add_child(cd)
		cd.init_drone(d["x"], d["y"])
		GameState.charging.append(cd)
	for d in level.get("shooting_drones", []):
		var sd = ShootingScript.new()
		world.add_child(sd)
		sd.init_shooter(d["x"])
		GameState.shooting.append(sd)
	for c in level.get("coins", []):
		var coin = CoinScript.new()
		world.add_child(coin)
		coin.init_coin(c["x"], c["y"])
		GameState.coins.append(coin)

	# Finish line — tall gold stripe at the end of the level
	finish = WorldEntityScript.new()
	world.add_child(finish)
	finish.setup(level["length"], Config.GROUND_Y + 12.0, 1.0, 24.0)
	finish.fill = Color8(255, 215, 0)

	world.move_child(player, -1)   # player draws on top
	player.visible = true
	player.reset()
	_update_camera()

	GameState.in_level = true
	GameState.game_running = true
	ui.show_hud()


func start_game(level_id: int = 1) -> void:
	load_level(level_id)


func restart_level() -> void:
	load_level(GameState.current_level)


# ── Death / coin / level complete ──────────────────────────────────────────
func trigger_death() -> void:
	if not GameState.game_running:
		return
	GameState.game_running = false
	GameState.play_sfx("death")
	player.alive = false
	ui.hide_hud()
	ui.show_death_screen()


func collect_coin(coin) -> void:
	GameState.num_coins += 1
	GameState.coins.erase(coin)
	coin.queue_free()
	GameState.play_sfx("coin")


func complete_level() -> void:
	if not GameState.game_running or GameState.level_complete:
		return
	GameState.level_complete = true
	GameState.game_running = false

	var lvl_id := GameState.current_level
	var t := GameState.level_timer
	var old_pb = GameState.pbs.get(lvl_id)
	var is_pb: bool = old_pb == null or t < float(old_pb)
	if is_pb:
		GameState.pbs[lvl_id] = t
		GameState.save_pbs()

	GameState.play_sfx("coin")
	ui.hide_hud()
	ui.show_level_complete(t, GameState.pbs.get(lvl_id), is_pb, lvl_id)


# ── Simulation: one fixed 120 Hz tick ──────────────────────────────────────
func _physics_process(dt: float) -> void:
	if GameState.paused or not GameState.game_running:
		return

	if GameState.timer_started:
		GameState.level_timer += dt

	var walk := int(Input.is_action_pressed("move_right")) - int(Input.is_action_pressed("move_left"))
	var duck := Input.is_action_pressed("duck")
	player.tick(dt, walk, duck)
	if not GameState.game_running:   # died this tick
		return

	for lst in [GameState.coins, GameState.helicopters, GameState.launch_points,
			GameState.charging, GameState.shooting, GameState.projectiles]:
		for e in lst.duplicate():
			if is_instance_valid(e):
				e.step(dt)

	# Finish line — a simple x check is reliable in 2D
	if finish and player.x >= finish.x - finish.w / 2.0:
		complete_level()
		return

	_update_camera()


func _update_camera() -> void:
	GameState.cam_x = player.x + Config.CAMERA_OFFSET
	camera.position = Vector2(GameState.cam_x * Config.PPU, 0.0)


func _process(_dt: float) -> void:
	ui.update_hud()


# ── Input ──────────────────────────────────────────────────────────────────
func _input(event: InputEvent) -> void:
	if event is InputEventKey and event.echo:
		return
	var playing: bool = GameState.game_running and not GameState.paused

	if event.is_action_pressed("pause"):
		if ui.has_back():
			ui.go_back()
		elif playing:
			ui.show_pause()
		return
	if event.is_action_pressed("fullscreen"):
		toggle_fullscreen()
	if event.is_action_pressed("hitboxes"):
		toggle_hitboxes()

	if event.is_action_released("grapple") and GameState.in_level:
		player.release_grapple()

	if playing:
		# the clock starts on your first input
		if not GameState.timer_started:
			for a in ["jump", "grapple", "move_left", "move_right", "duck"]:
				if event.is_action_pressed(a):
					GameState.timer_started = true
		if event.is_action_pressed("jump"):
			player.do_jump()
		elif event.is_action_pressed("grapple"):
			player.start_grapple()
		elif event.is_action_pressed("parry"):
			player.do_parry()

	# Quick restart — works mid-run, after dying and after clearing a level
	if event.is_action_pressed("restart") and GameState.in_level and not GameState.paused:
		restart_level()


func toggle_fullscreen() -> void:
	var fs := DisplayServer.window_get_mode() == DisplayServer.WINDOW_MODE_FULLSCREEN
	DisplayServer.window_set_mode(
		DisplayServer.WINDOW_MODE_WINDOWED if fs else DisplayServer.WINDOW_MODE_FULLSCREEN)


func toggle_hitboxes() -> void:
	GameState.show_hitboxes = not GameState.show_hitboxes
	for e in GameState.cars + GameState.charging + GameState.projectiles + GameState.coins:
		e.queue_redraw()
	player.queue_redraw()
