// Game flow: level loading, fixed-tick simulation, input, camera.
using System.Globalization;
using Godot;

namespace SpaghettiBandit;

public partial class Main : Node2D
{
	static readonly Color DefaultSky = new(135 / 255f, 206 / 255f, 235 / 255f);
	static readonly Color DefaultGround = new(80 / 255f, 180 / 255f, 80 / 255f);

	public Node2D World;
	Camera2D _camera;
	public Ui Ui;
	public Player Player;
	WorldEntity _finish;

	public override void _Ready()
	{
		CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
		CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
		Config.RegisterInputs();
		GameState.SfxHost = this;

		var bgLayer = new CanvasLayer { Layer = -10 };
		AddChild(bgLayer);
		bgLayer.AddChild(new Background());

		World = new Node2D();
		AddChild(World);
		_camera = new Camera2D { PositionSmoothingEnabled = false };
		AddChild(_camera);
		_camera.MakeCurrent();

		Ui = new Ui { Game = this };
		AddChild(Ui);

		Player = new Player { Visible = false };
		World.AddChild(Player);
		GameState.Player = Player;
		GameState.PlayerDied += TriggerDeath;
		GameState.CoinHit += CollectCoin;

		GameState.LoadPbs();
		Ui.ShowMainMenu();
	}

	public override void _ExitTree()
	{
		GameState.PlayerDied -= TriggerDeath;
		GameState.CoinHit -= CollectCoin;
	}

	// ── Menus / level management ───────────────────────────────────────────
	public void EnterMenu()
	{
		GameState.InLevel = false;
		GameState.GameRunning = false;
		GameState.Paused = false;
		GameState.ClearEntities();
		if (_finish != null) { _finish.QueueFree(); _finish = null; }
		Player.Visible = false;
		Ui.HideHud();
		GameState.CamX = 0f;
		_camera.Position = Vector2.Zero;
		GameState.GroundColor = DefaultGround;
		RenderingServer.SetDefaultClearColor(DefaultSky);
	}

	public void LoadLevel(int levelId)
	{
		GameState.ClearEntities();
		_finish?.QueueFree();
		Ui.Close();

		var level = Levels.All[levelId - 1];
		GameState.CurrentLevel = levelId;
		GameState.LevelTimer = 0f;
		GameState.TimerStarted = false;
		GameState.LevelComplete = false;
		GameState.NumCoins = 0;
		GameState.Paused = false;
		GameState.GroundColor = level.Ground;
		RenderingServer.SetDefaultClearColor(level.Sky);

		if (Config.SpawnCars)
			foreach (var cx in level.Cars)
			{
				var car = new Car();
				World.AddChild(car);
				car.Init(cx);
				GameState.Cars.Add(car);
			}
		foreach (var h in level.Helicopters)
		{
			var a = new Anchor();
			World.AddChild(a);
			a.InitHeli(h.X, h.Y);
			GameState.Helicopters.Add(a);
		}
		foreach (var l in level.LaunchPoints)
		{
			var a = new Anchor();
			World.AddChild(a);
			a.InitLaunch(l.X, l.Y);
			GameState.LaunchPoints.Add(a);
		}
		foreach (var d in level.ChargingDrones)
		{
			var cd = new ChargingDrone();
			World.AddChild(cd);
			cd.Init(d.X, d.Y);
			GameState.Charging.Add(cd);
		}
		foreach (var sx in level.ShootingDrones)
		{
			var sd = new ShootingDrone();
			World.AddChild(sd);
			sd.Init(sx);
			GameState.Shooting.Add(sd);
		}
		foreach (var c in level.Coins)
		{
			var coin = new Coin();
			World.AddChild(coin);
			coin.Init(c.X, c.Y);
			GameState.Coins.Add(coin);
		}

		// Finish line: tall gold stripe at the end of the level
		_finish = new WorldEntity();
		World.AddChild(_finish);
		_finish.Setup(level.Length, Config.GroundY + 12f, 1f, 24f);
		_finish.Fill = new Color(1f, 215 / 255f, 0f);

		World.MoveChild(Player, -1);   // player draws on top
		Player.Visible = true;
		Player.ResetPlayer();
		UpdateCamera();

		GameState.InLevel = true;
		GameState.GameRunning = true;
		Ui.ShowHud();
	}

	public void StartGame(int levelId = 1) => LoadLevel(levelId);
	public void RestartLevel() => LoadLevel(GameState.CurrentLevel);

	// ── Death / coin / level complete ──────────────────────────────────────
	public void TriggerDeath()
	{
		if (!GameState.GameRunning) return;
		GameState.GameRunning = false;
		GameState.PlaySfx("death");
		Player.Alive = false;
		Ui.HideHud();
		Ui.ShowDeathScreen();
	}

	void CollectCoin(Coin coin)
	{
		GameState.NumCoins++;
		GameState.Coins.Remove(coin);
		coin.QueueFree();
		GameState.PlaySfx("coin");
	}

	public void CompleteLevel()
	{
		if (!GameState.GameRunning || GameState.LevelComplete) return;
		GameState.LevelComplete = true;
		GameState.GameRunning = false;

		int id = GameState.CurrentLevel;
		float t = GameState.LevelTimer;
		bool had = GameState.Pbs.TryGetValue(id, out var oldPb);
		bool isPb = !had || t < oldPb;
		if (isPb)
		{
			GameState.Pbs[id] = t;
			GameState.SavePbs();
		}

		GameState.PlaySfx("coin");
		Ui.HideHud();
		Ui.ShowLevelComplete(t, GameState.Pbs[id], isPb, id);
	}

	// ── Simulation: one fixed 120 Hz tick ──────────────────────────────────
	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;
		if (GameState.Paused || !GameState.GameRunning) return;

		if (GameState.TimerStarted) GameState.LevelTimer += dt;

		int walk = (Input.IsActionPressed("move_right") ? 1 : 0) - (Input.IsActionPressed("move_left") ? 1 : 0);
		bool duck = Input.IsActionPressed("duck");
		Player.Tick(dt, walk, duck);
		if (!GameState.GameRunning) return;   // died this tick

		StepAll(GameState.Coins, dt);
		StepAll(GameState.Helicopters, dt);
		StepAll(GameState.LaunchPoints, dt);
		StepAll(GameState.Charging, dt);
		StepAll(GameState.Shooting, dt);
		StepAll(GameState.Projectiles, dt);

		// Finish line: a simple x check is reliable in 2D
		if (_finish != null && Player.X >= _finish.X - _finish.W / 2f)
		{
			CompleteLevel();
			return;
		}

		UpdateCamera();
	}

	static void StepAll<T>(System.Collections.Generic.List<T> list, float dt) where T : WorldEntity
	{
		foreach (var e in list.ToArray())
			if (GodotObject.IsInstanceValid(e)) e.Step(dt);
	}

	void UpdateCamera()
	{
		GameState.CamX = Player.X + Config.CameraOffset;
		_camera.Position = new Vector2(GameState.CamX * Config.PPU, 0f);
	}

	public override void _Process(double delta) => Ui.UpdateHud();

	// ── Input ──────────────────────────────────────────────────────────────
	public override void _Input(InputEvent ev)
	{
		if (ev is InputEventKey { Echo: true }) return;
		bool playing = GameState.GameRunning && !GameState.Paused;

		if (ev.IsActionPressed("pause"))
		{
			if (Ui.HasBack) Ui.GoBack();
			else if (playing) Ui.ShowPause();
			return;
		}
		if (ev.IsActionPressed("fullscreen")) ToggleFullscreen();
		if (ev.IsActionPressed("hitboxes")) ToggleHitboxes();

		if (ev.IsActionReleased("grapple") && GameState.InLevel) Player.ReleaseGrapple();

		if (playing)
		{
			// the clock starts on your first input
			if (!GameState.TimerStarted)
				foreach (var a in new[] { "jump", "grapple", "move_left", "move_right", "duck" })
					if (ev.IsActionPressed(a)) GameState.TimerStarted = true;
			if (ev.IsActionPressed("jump")) Player.DoJump();
			else if (ev.IsActionPressed("grapple")) Player.StartGrapple();
			else if (ev.IsActionPressed("parry")) Player.DoParry();
		}

		// Quick restart: works mid-run, after dying and after clearing a level
		if (ev.IsActionPressed("restart") && GameState.InLevel && !GameState.Paused) RestartLevel();
	}

	public void ToggleFullscreen()
	{
		bool fs = DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
		DisplayServer.WindowSetMode(fs ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Fullscreen);
	}

	public void ToggleHitboxes()
	{
		GameState.ShowHitboxes = !GameState.ShowHitboxes;
		foreach (var e in GameState.Cars) e.QueueRedraw();
		foreach (var e in GameState.Charging) e.QueueRedraw();
		Player.QueueRedraw();
	}
}
