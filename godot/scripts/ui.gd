## All UI: HUD, main menu, level select, settings, pause, death, level complete.
## Screens are built in code from Control nodes; `main` is the game-flow node (main.gd).
extends CanvasLayer

const W := 1280.0
const H := 720.0

const ORANGE := Color8(255, 140, 40)
const CYAN := Color8(0, 255, 255)
const YELLOW := Color8(255, 230, 0)
const GOLD := Color8(255, 200, 0)
const LIME := Color8(50, 255, 50)
const RED := Color8(255, 60, 60)
const GREY := Color8(160, 160, 160)
const LIGHT := Color8(210, 210, 210)

var main = null
var current: Control = null
var back_fn: Callable = Callable()

var hud: Control
var hud_timer: Label
var hud_level: Label
var hud_pb: Label
var hud_goal: Label
var hud_parry: Label


func _init() -> void:
	layer = 10


func _ready() -> void:
	_build_hud()
	hud.visible = false


# ── Helpers ────────────────────────────────────────────────────────────────
static func fmt(t) -> String:
	if t == null:
		return "--:--.--"
	var mins := int(t) / 60
	var secs := fmod(float(t), 60.0)
	return "%d:%05.2f" % [mins, secs] if mins > 0 else "%.2f" % secs


func _label(parent: Control, text: String, cx: float, cy: float, size: int, col: Color,
		width: float = W, align: int = HORIZONTAL_ALIGNMENT_CENTER) -> Label:
	var l := Label.new()
	l.text = text
	l.add_theme_font_size_override("font_size", size)
	l.add_theme_color_override("font_color", col)
	l.add_theme_color_override("font_outline_color", Color.BLACK)
	l.add_theme_constant_override("outline_size", maxi(2, size / 12))
	l.horizontal_alignment = align as HorizontalAlignment
	l.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	l.size = Vector2(width, size * 1.5)
	l.position = Vector2(cx - width / 2.0, cy - l.size.y / 2.0)
	l.mouse_filter = Control.MOUSE_FILTER_IGNORE
	parent.add_child(l)
	return l


func _button(parent: Control, text: String, cx: float, cy: float, bw: float, bh: float,
		cb: Callable) -> Button:
	var b := Button.new()
	b.text = text
	b.add_theme_font_size_override("font_size", 28)
	b.size = Vector2(bw, bh)
	b.position = Vector2(cx - bw / 2.0, cy - bh / 2.0)
	b.focus_mode = Control.FOCUS_NONE   # so Space / Enter never "press" a button mid-run
	b.pressed.connect(cb)
	parent.add_child(b)
	return b


func _backdrop(parent: Control, bw: float, bh: float, alpha: int) -> void:
	var r := ColorRect.new()
	r.color = Color(0, 0, 0, alpha / 255.0)
	r.size = Vector2(bw, bh)
	r.position = Vector2((W - bw) / 2.0, (H - bh) / 2.0)
	r.mouse_filter = Control.MOUSE_FILTER_IGNORE
	parent.add_child(r)


## Start a new screen: closes any current one and returns its root Control.
func _screen(back: Callable = Callable()) -> Control:
	close()
	current = Control.new()
	current.size = Vector2(W, H)
	current.mouse_filter = Control.MOUSE_FILTER_STOP
	back_fn = back
	add_child(current)
	return current


func close() -> void:
	if current:
		current.queue_free()
		current = null
	back_fn = Callable()


func has_back() -> bool:
	return back_fn.is_valid()


func go_back() -> void:
	if back_fn.is_valid():
		back_fn.call()


# ── HUD ────────────────────────────────────────────────────────────────────
func _build_hud() -> void:
	hud = Control.new()
	hud.size = Vector2(W, H)
	hud.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(hud)
	hud_timer = _label(hud, "0.00", W / 2.0, 44, 84, Color.WHITE, 400.0)
	hud_level = _label(hud, "", 220, 30, 36, ORANGE, 400.0, HORIZONTAL_ALIGNMENT_LEFT)
	hud_level.position.x = 20.0
	hud_pb = _label(hud, "", W - 220.0, 30, 32, CYAN, 400.0, HORIZONTAL_ALIGNMENT_RIGHT)
	hud_pb.position.x = W - 420.0
	hud_goal = _label(hud, "", W - 220.0, 66, 32, YELLOW, 400.0, HORIZONTAL_ALIGNMENT_RIGHT)
	hud_goal.position.x = W - 420.0
	hud_parry = _label(hud, "", 220, H - 30, 32, LIME, 400.0, HORIZONTAL_ALIGNMENT_LEFT)
	hud_parry.position.x = 20.0


func show_hud() -> void:
	var lvl: Dictionary = Levels.LEVELS[GameState.current_level - 1]
	hud_level.text = lvl["name"]
	hud_pb.text = "PB: " + fmt(GameState.pbs.get(GameState.current_level))
	hud_goal.text = "GOAL: " + fmt(lvl.get("baseline_time"))
	hud.visible = true


func hide_hud() -> void:
	hud.visible = false


func update_hud() -> void:
	if not hud.visible:
		return
	hud_timer.text = fmt(GameState.level_timer)
	var p = GameState.player
	if p.parry_active:
		hud_parry.text = "PARRY: ACTIVE"
		hud_parry.add_theme_color_override("font_color", CYAN)
	elif p.parry_cooldown > 0.0:
		hud_parry.text = "PARRY: %.1fs" % p.parry_cooldown
		hud_parry.add_theme_color_override("font_color", GREY)
	else:
		hud_parry.text = "PARRY: READY"
		hud_parry.add_theme_color_override("font_color", LIME)


# ── Main menu ──────────────────────────────────────────────────────────────
func show_main_menu() -> void:
	main.enter_menu()
	var s := _screen()
	_backdrop(s, W, H, 200)
	_label(s, "SPAGHETTI BANDIT", W / 2.0, 130, 110, ORANGE)
	_label(s, "A/D - Move   |   S - Duck   |   Space - Jump", W / 2.0, 260, 30, GREY)
	_label(s, "Shift - Grapple   |   F - Parry   |   R - Restart", W / 2.0, 300, 30, GREY)
	_button(s, "Play", W / 2.0, 380, 300, 70, show_level_select)
	_button(s, "Settings", W / 2.0, 470, 300, 70, func(): show_settings(show_main_menu))
	_button(s, "Quit", W / 2.0, 560, 300, 70, func(): get_tree().quit())


# ── Level select ───────────────────────────────────────────────────────────
func show_level_select() -> void:
	GameState.in_level = false
	var s := _screen(show_main_menu)
	_backdrop(s, W, H, 200)
	_label(s, "SELECT LEVEL", W / 2.0, 90, 80, ORANGE)

	var col_xs := [W / 2.0 - 400.0, W / 2.0, W / 2.0 + 400.0]
	var row_ys := [260.0, 460.0]
	var levels: Array = Levels.LEVELS
	for idx in range(levels.size()):
		var lvl: Dictionary = levels[idx]
		var lid: int = lvl["id"]
		var cx: float = col_xs[idx % 3]
		var cy: float = row_ys[mini(idx / 3, row_ys.size() - 1)]
		_button(s, "%d. %s" % [lid, lvl["name"]], cx, cy, 340, 70,
				func(): main.start_game(lid))
		_label(s, "GOAL " + fmt(lvl.get("baseline_time")), cx, cy + 56, 26, YELLOW, 340.0)
		_label(s, "PB  " + fmt(GameState.pbs.get(lid)), cx, cy + 86, 26, CYAN, 340.0)
	_button(s, "Back", W / 2.0, H - 60, 260, 64, show_main_menu)


# ── Settings ───────────────────────────────────────────────────────────────
func show_settings(back: Callable) -> void:
	var s := _screen(back)
	_backdrop(s, 700, 620, 235)
	_label(s, "Settings", W / 2.0, H / 2.0 - 230, 70, Color.WHITE)
	_label(s, "Display", W / 2.0, H / 2.0 - 150, 34, LIGHT)
	_button(s, "Toggle Fullscreen (F11)", W / 2.0, H / 2.0 - 80, 440, 66, main.toggle_fullscreen)
	_label(s, "Debug", W / 2.0, H / 2.0 + 10, 34, LIGHT)
	_button(s, "Show hitboxes (F3): %s" % ("ON" if GameState.show_hitboxes else "OFF"),
			W / 2.0, H / 2.0 + 80, 440, 66,
			func():
				main.toggle_hitboxes()
				show_settings(back))
	_button(s, "Back", W / 2.0, H / 2.0 + 220, 300, 66, back)


# ── Pause ──────────────────────────────────────────────────────────────────
func show_pause() -> void:
	GameState.paused = true
	var resume := func():
		GameState.paused = false
		close()
	var s := _screen(resume)
	_backdrop(s, 520, 560, 180)
	_label(s, "PAUSED", W / 2.0, H / 2.0 - 210, 90, Color.WHITE)
	_button(s, "Resume", W / 2.0, H / 2.0 - 100, 330, 72, resume)
	_button(s, "Restart", W / 2.0, H / 2.0 - 10, 330, 72, func():
		GameState.paused = false
		main.restart_level())
	_button(s, "Settings", W / 2.0, H / 2.0 + 80, 330, 72, func(): show_settings(show_pause))
	_button(s, "Main Menu", W / 2.0, H / 2.0 + 170, 330, 72, show_main_menu)


# ── Death screen ───────────────────────────────────────────────────────────
func show_death_screen() -> void:
	var lvl: Dictionary = Levels.LEVELS[GameState.current_level - 1]
	var goal = lvl.get("baseline_time")
	var s := _screen()
	_backdrop(s, 540, 430, 210)
	_label(s, "DEAD", W / 2.0, H / 2.0 - 150, 130, RED)
	_label(s, lvl["name"], W / 2.0, H / 2.0 - 70, 40, ORANGE)
	_label(s, "Time: " + fmt(GameState.level_timer), W / 2.0, H / 2.0 - 20, 48, Color.WHITE)
	if goal != null:
		var delta: float = GameState.level_timer - float(goal)
		_label(s, "Goal: %s  (%s%.2fs)" % [fmt(goal), "+" if delta >= 0.0 else "", delta],
				W / 2.0, H / 2.0 + 30, 30, LIME if delta < 0.0 else RED)
	_button(s, "Restart (R)", W / 2.0, H / 2.0 + 100, 300, 66, main.restart_level)
	_button(s, "Main Menu", W / 2.0, H / 2.0 + 175, 300, 66, show_main_menu)


# ── Level complete ─────────────────────────────────────────────────────────
func show_level_complete(run_time: float, pb_time, is_new_pb: bool, level_id: int) -> void:
	var lvl: Dictionary = Levels.LEVELS[level_id - 1]
	var goal = lvl.get("baseline_time")
	var s := _screen()
	_backdrop(s, 660, 560, 215)
	_label(s, "LEVEL CLEAR", W / 2.0, H / 2.0 - 220, 100, GOLD)
	_label(s, lvl["name"], W / 2.0, H / 2.0 - 150, 40, ORANGE)
	_label(s, "TIME", W / 2.0, H / 2.0 - 100, 28, LIGHT)
	_label(s, fmt(run_time), W / 2.0, H / 2.0 - 55, 84, Color.WHITE)

	if goal != null:
		var delta: float = run_time - float(goal)
		var tag := "GOAL BEATEN!" if delta < 0.0 else "goal missed"
		_label(s, "Goal: %s   %s%.2fs  %s" % [fmt(goal), "+" if delta >= 0.0 else "", delta, tag],
				W / 2.0, H / 2.0 + 5, 28, LIME if delta < 0.0 else RED)

	if is_new_pb:
		_label(s, "NEW RECORD!", W / 2.0, H / 2.0 + 60, 56, YELLOW)
	else:
		_label(s, "PB  " + fmt(pb_time), W / 2.0, H / 2.0 + 60, 38, CYAN)

	if level_id < Levels.LEVELS.size():
		_button(s, "Next Level", W / 2.0 - 200, H / 2.0 + 160, 190, 66, func(): main.start_game(level_id + 1))
		_button(s, "Retry (R)", W / 2.0, H / 2.0 + 160, 190, 66, main.restart_level)
		_button(s, "Menu", W / 2.0 + 200, H / 2.0 + 160, 190, 66, show_main_menu)
	else:
		_label(s, "YOU WIN!", W / 2.0, H / 2.0 + 120, 60, GOLD)
		_button(s, "Retry (R)", W / 2.0 - 140, H / 2.0 + 200, 230, 66, main.restart_level)
		_button(s, "Main Menu", W / 2.0 + 140, H / 2.0 + 200, 230, 66, show_main_menu)
