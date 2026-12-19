// All UI: HUD, main menu, level select, settings, pause, death, level complete.
// Screens are built in code from Control nodes; Main is the game-flow node.
using System;
using System.Globalization;
using Godot;

namespace SpaghettiBandit;

public partial class Ui : CanvasLayer
{
	const float W = 1280f;
	const float H = 720f;

	static readonly Color Orange = new(1f, 140 / 255f, 40 / 255f);
	static readonly Color Cyan = new(0f, 1f, 1f);
	static readonly Color Yellow = new(1f, 230 / 255f, 0f);
	static readonly Color Gold = new(1f, 200 / 255f, 0f);
	static readonly Color Lime = new(50 / 255f, 1f, 50 / 255f);
	static readonly Color Red = new(1f, 60 / 255f, 60 / 255f);
	static readonly Color Grey = new(160 / 255f, 160 / 255f, 160 / 255f);
	static readonly Color Light = new(210 / 255f, 210 / 255f, 210 / 255f);

	public Main Game;
	Control _current;
	Action _back;

	Control _hud;
	Label _hudTimer, _hudLevel, _hudPb, _hudGoal, _hudParry;

	public Ui() { Layer = 10; }

	public override void _Ready()
	{
		BuildHud();
		_hud.Visible = false;
	}

	// ── Helpers ────────────────────────────────────────────────────────────
	public static string Fmt(float? t)
	{
		if (t == null) return "--:--.--";
		int mins = (int)(t.Value / 60f);
		float secs = t.Value % 60f;
		var inv = CultureInfo.InvariantCulture;
		return mins > 0 ? $"{mins}:{secs.ToString("00.00", inv)}" : secs.ToString("0.00", inv);
	}

	static string Signed(float v) => (v >= 0f ? "+" : "") + v.ToString("0.00", CultureInfo.InvariantCulture) + "s";

	Label MakeLabel(Control parent, string text, float cx, float cy, int size, Color col,
		float width = W, HorizontalAlignment align = HorizontalAlignment.Center)
	{
		var l = new Label { Text = text, HorizontalAlignment = align, VerticalAlignment = VerticalAlignment.Center,
			MouseFilter = Control.MouseFilterEnum.Ignore };
		l.AddThemeFontSizeOverride("font_size", size);
		l.AddThemeColorOverride("font_color", col);
		l.AddThemeColorOverride("font_outline_color", Colors.Black);
		l.AddThemeConstantOverride("outline_size", Math.Max(2, size / 12));
		l.Size = new Vector2(width, size * 1.5f);
		l.Position = new Vector2(cx - width / 2f, cy - l.Size.Y / 2f);
		parent.AddChild(l);
		return l;
	}

	Button MakeButton(Control parent, string text, float cx, float cy, float bw, float bh, Action cb)
	{
		var b = new Button { Text = text, Size = new Vector2(bw, bh),
			Position = new Vector2(cx - bw / 2f, cy - bh / 2f),
			FocusMode = Control.FocusModeEnum.None };   // so Space / Enter never "press" a button mid-run
		b.AddThemeFontSizeOverride("font_size", 28);
		b.Pressed += cb;
		parent.AddChild(b);
		return b;
	}

	void Backdrop(Control parent, float bw, float bh, int alpha)
	{
		parent.AddChild(new ColorRect
		{
			Color = new Color(0f, 0f, 0f, alpha / 255f),
			Size = new Vector2(bw, bh),
			Position = new Vector2((W - bw) / 2f, (H - bh) / 2f),
			MouseFilter = Control.MouseFilterEnum.Ignore,
		});
	}

	/// <summary>Start a new screen: closes any current one and returns its root Control.</summary>
	Control Screen(Action back = null)
	{
		Close();
		_current = new Control { Size = new Vector2(W, H), MouseFilter = Control.MouseFilterEnum.Stop };
		_back = back;
		AddChild(_current);
		return _current;
	}

	public void Close()
	{
		_current?.QueueFree();
		_current = null;
		_back = null;
	}

	public bool HasBack => _back != null;
	public void GoBack() => _back?.Invoke();

	// ── HUD ────────────────────────────────────────────────────────────────
	void BuildHud()
	{
		_hud = new Control { Size = new Vector2(W, H), MouseFilter = Control.MouseFilterEnum.Ignore };
		AddChild(_hud);
		_hudTimer = MakeLabel(_hud, "0.00", W / 2f, 44, 84, Colors.White, 400f);
		_hudLevel = MakeLabel(_hud, "", 220, 30, 36, Orange, 400f, HorizontalAlignment.Left);
		_hudLevel.Position = new Vector2(20f, _hudLevel.Position.Y);
		_hudPb = MakeLabel(_hud, "", W - 220f, 30, 32, Cyan, 400f, HorizontalAlignment.Right);
		_hudPb.Position = new Vector2(W - 420f, _hudPb.Position.Y);
		_hudGoal = MakeLabel(_hud, "", W - 220f, 66, 32, Yellow, 400f, HorizontalAlignment.Right);
		_hudGoal.Position = new Vector2(W - 420f, _hudGoal.Position.Y);
		_hudParry = MakeLabel(_hud, "", 220, H - 30, 32, Lime, 400f, HorizontalAlignment.Left);
		_hudParry.Position = new Vector2(20f, _hudParry.Position.Y);
	}

	public void ShowHud()
	{
		var lvl = Levels.All[GameState.CurrentLevel - 1];
		_hudLevel.Text = lvl.Name;
		GameState.Pbs.TryGetValue(GameState.CurrentLevel, out var pb);
		_hudPb.Text = "PB: " + Fmt(GameState.Pbs.ContainsKey(GameState.CurrentLevel) ? pb : null);
		_hudGoal.Text = "GOAL: " + Fmt(lvl.BaselineTime);
		_hud.Visible = true;
	}

	public void HideHud() => _hud.Visible = false;

	public void UpdateHud()
	{
		if (!_hud.Visible) return;
		_hudTimer.Text = Fmt(GameState.LevelTimer);
		var p = GameState.Player;
		if (p.ParryActive)
		{
			_hudParry.Text = "PARRY: ACTIVE";
			_hudParry.AddThemeColorOverride("font_color", Cyan);
		}
		else if (p.ParryCooldown > 0f)
		{
			_hudParry.Text = $"PARRY: {p.ParryCooldown.ToString("0.0", CultureInfo.InvariantCulture)}s";
			_hudParry.AddThemeColorOverride("font_color", Grey);
		}
		else
		{
			_hudParry.Text = "PARRY: READY";
			_hudParry.AddThemeColorOverride("font_color", Lime);
		}
	}

	// ── Main menu ──────────────────────────────────────────────────────────
	public void ShowMainMenu()
	{
		Game.EnterMenu();
		var s = Screen();
		Backdrop(s, W, H, 200);
		MakeLabel(s, "SPAGHETTI BANDIT", W / 2f, 130, 110, Orange);
		MakeLabel(s, "A/D - Move   |   S - Duck   |   Space - Jump", W / 2f, 260, 30, Grey);
		MakeLabel(s, "Shift - Grapple   |   F - Parry   |   R - Restart", W / 2f, 300, 30, Grey);
		MakeButton(s, "Play", W / 2f, 380, 300, 70, ShowLevelSelect);
		MakeButton(s, "Settings", W / 2f, 470, 300, 70, () => ShowSettings(ShowMainMenu));
		MakeButton(s, "Quit", W / 2f, 560, 300, 70, () => GetTree().Quit());
	}

	// ── Level select ───────────────────────────────────────────────────────
	public void ShowLevelSelect()
	{
		GameState.InLevel = false;
		var s = Screen(ShowMainMenu);
		Backdrop(s, W, H, 200);
		MakeLabel(s, "SELECT LEVEL", W / 2f, 90, 80, Orange);

		float[] colXs = { W / 2f - 400f, W / 2f, W / 2f + 400f };
		float[] rowYs = { 260f, 460f };
		for (int idx = 0; idx < Levels.All.Length; idx++)
		{
			var lvl = Levels.All[idx];
			int lid = lvl.Id;
			float cx = colXs[idx % 3];
			float cy = rowYs[Math.Min(idx / 3, rowYs.Length - 1)];
			MakeButton(s, $"{lid}. {lvl.Name}", cx, cy, 340, 70, () => Game.StartGame(lid));
			MakeLabel(s, "GOAL " + Fmt(lvl.BaselineTime), cx, cy + 56, 26, Yellow, 340f);
			MakeLabel(s, "PB  " + Fmt(GameState.Pbs.TryGetValue(lid, out var pb) ? pb : null), cx, cy + 86, 26, Cyan, 340f);
		}
		MakeButton(s, "Back", W / 2f, H - 60, 260, 64, ShowMainMenu);
	}

	// ── Settings ───────────────────────────────────────────────────────────
	public void ShowSettings(Action back)
	{
		var s = Screen(back);
		Backdrop(s, 700, 620, 235);
		MakeLabel(s, "Settings", W / 2f, H / 2f - 230, 70, Colors.White);
		MakeLabel(s, "Display", W / 2f, H / 2f - 150, 34, Light);
		MakeButton(s, "Toggle Fullscreen (F11)", W / 2f, H / 2f - 80, 440, 66, Game.ToggleFullscreen);
		MakeLabel(s, "Debug", W / 2f, H / 2f + 10, 34, Light);
		MakeButton(s, $"Show hitboxes (F3): {(GameState.ShowHitboxes ? "ON" : "OFF")}", W / 2f, H / 2f + 80, 440, 66,
			() => { Game.ToggleHitboxes(); ShowSettings(back); });
		MakeButton(s, "Back", W / 2f, H / 2f + 220, 300, 66, back);
	}

	// ── Pause ──────────────────────────────────────────────────────────────
	public void ShowPause()
	{
		GameState.Paused = true;
		Action resume = () => { GameState.Paused = false; Close(); };
		var s = Screen(resume);
		Backdrop(s, 520, 560, 180);
		MakeLabel(s, "PAUSED", W / 2f, H / 2f - 210, 90, Colors.White);
		MakeButton(s, "Resume", W / 2f, H / 2f - 100, 330, 72, resume);
		MakeButton(s, "Restart", W / 2f, H / 2f - 10, 330, 72, () => { GameState.Paused = false; Game.RestartLevel(); });
		MakeButton(s, "Settings", W / 2f, H / 2f + 80, 330, 72, () => ShowSettings(ShowPause));
		MakeButton(s, "Main Menu", W / 2f, H / 2f + 170, 330, 72, ShowMainMenu);
	}

	// ── Death screen ───────────────────────────────────────────────────────
	public void ShowDeathScreen()
	{
		var lvl = Levels.All[GameState.CurrentLevel - 1];
		var s = Screen();
		Backdrop(s, 540, 430, 210);
		MakeLabel(s, "DEAD", W / 2f, H / 2f - 150, 130, Red);
		MakeLabel(s, lvl.Name, W / 2f, H / 2f - 70, 40, Orange);
		MakeLabel(s, "Time: " + Fmt(GameState.LevelTimer), W / 2f, H / 2f - 20, 48, Colors.White);
		if (lvl.BaselineTime is float goal)
		{
			float delta = GameState.LevelTimer - goal;
			MakeLabel(s, $"Goal: {Fmt(goal)}  ({Signed(delta)})", W / 2f, H / 2f + 30, 30, delta < 0f ? Lime : Red);
		}
		MakeButton(s, "Restart (R)", W / 2f, H / 2f + 100, 300, 66, Game.RestartLevel);
		MakeButton(s, "Main Menu", W / 2f, H / 2f + 175, 300, 66, ShowMainMenu);
	}

	// ── Level complete ─────────────────────────────────────────────────────
	public void ShowLevelComplete(float runTime, float? pbTime, bool isNewPb, int levelId)
	{
		var lvl = Levels.All[levelId - 1];
		var s = Screen();
		Backdrop(s, 660, 560, 215);
		MakeLabel(s, "LEVEL CLEAR", W / 2f, H / 2f - 220, 100, Gold);
		MakeLabel(s, lvl.Name, W / 2f, H / 2f - 150, 40, Orange);
		MakeLabel(s, "TIME", W / 2f, H / 2f - 100, 28, Light);
		MakeLabel(s, Fmt(runTime), W / 2f, H / 2f - 55, 84, Colors.White);

		if (lvl.BaselineTime is float goal)
		{
			float delta = runTime - goal;
			string tag = delta < 0f ? "GOAL BEATEN!" : "goal missed";
			MakeLabel(s, $"Goal: {Fmt(goal)}   {Signed(delta)}  {tag}", W / 2f, H / 2f + 5, 28, delta < 0f ? Lime : Red);
		}

		if (isNewPb) MakeLabel(s, "NEW RECORD!", W / 2f, H / 2f + 60, 56, Yellow);
		else MakeLabel(s, "PB  " + Fmt(pbTime), W / 2f, H / 2f + 60, 38, Cyan);

		if (levelId < Levels.All.Length)
		{
			MakeButton(s, "Next Level", W / 2f - 200, H / 2f + 160, 190, 66, () => Game.StartGame(levelId + 1));
			MakeButton(s, "Retry (R)", W / 2f, H / 2f + 160, 190, 66, Game.RestartLevel);
			MakeButton(s, "Menu", W / 2f + 200, H / 2f + 160, 190, 66, ShowMainMenu);
		}
		else
		{
			MakeLabel(s, "YOU WIN!", W / 2f, H / 2f + 120, 60, Gold);
			MakeButton(s, "Retry (R)", W / 2f - 140, H / 2f + 200, 230, 66, Game.RestartLevel);
			MakeButton(s, "Main Menu", W / 2f + 140, H / 2f + 200, 230, 66, ShowMainMenu);
		}
	}
}
