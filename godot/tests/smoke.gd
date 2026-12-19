extends SceneTree
# Run: godot --headless --path godot -s tests/smoke.gd

var fails := 0

func check(cond: bool, msg: String) -> void:
	if cond:
		print("PASS  ", msg)
	else:
		print("FAIL  ", msg)
		fails += 1

func _initialize() -> void:
	var main = load("res://scenes/main.tscn").instantiate()
	root.add_child(main)
	await process_frame
	var gs = root.get_node("GameState")
	var cfg = root.get_node("Config")

	check(root.get_node("Levels").LEVELS.size() == 6, "6 levels loaded")

	main.start_game(1)
	await process_frame
	var p = gs.player
	check(gs.game_running, "level 1 running")
	check(p.on_ground, "player starts on ground")

	# Walk right
	var x0: float = p.x
	for i in range(120):
		p.tick(1.0 / 120.0, 1, false)
	check(p.x > x0 + 5.0, "walking moves player right (%.2f)" % (p.x - x0))

	# Jump leaves ground and lands
	p.do_jump()
	check(p.vel_y > 0.0, "jump gives upward velocity")
	for i in range(240):
		p.tick(1.0 / 120.0, 0, false)
	check(p.on_ground, "player lands again")

	# Bhop: tap jump just before touching down while holding right
	p.vel_x = 0.0
	p.do_jump()
	var peak := 0.0
	for i in range(1200):
		if not p.on_ground and p.vel_y < 0.0 and p.y - p._floor() < 1.0 and p.jump_buffer <= 0.0:
			p.do_jump()
		p.tick(1.0 / 120.0, 1, false)
		peak = maxf(peak, p.vel_x)
	check(peak > 10.0 and peak <= 20.01, "bhop builds speed (peak %.2f)" % peak)

	# Grapple attaches to a heli ahead and releases cleanly
	if gs.helicopters.size() > 0:
		var h = gs.helicopters[0]
		p.x = h.x - 10.0
		p.y = h.y - 5.0
		p.vel_x = 5.0
		p.start_grapple()
		check(p.grappling, "grapple attaches")
		for i in range(240):
			p.tick(1.0 / 120.0, 0, false)
		p.release_grapple()
		check(not p.grappling, "grapple releases")

	# Finish line completes level and saves PB
	main.restart_level()
	await process_frame
	gs.timer_started = true
	p = gs.player
	p.x = main.finish.x + 1.0
	main._physics_process(1.0 / 120.0)
	check(gs.level_complete, "finish line completes level")
	check(gs.pbs.has(1), "PB recorded")

	# Death
	main.restart_level()
	await process_frame
	gs.player_died.emit()
	check(not gs.game_running, "death stops the game")

	# Every level loads
	for i in range(1, 7):
		main.start_game(i)
		await process_frame
		check(gs.game_running and gs.current_level == i, "level %d loads" % i)

	print("DONE failures=", fails)
	quit(1 if fails > 0 else 0)
