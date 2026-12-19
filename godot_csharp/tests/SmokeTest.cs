// Headless smoke test. Run (after one import + build):
//   godot --headless --path godot_csharp res://tests/smoke.tscn
using System.Threading.Tasks;
using Godot;

namespace SpaghettiBandit;

public partial class SmokeTest : Node
{
	int _fails;
	const float Dt = 1f / 120f;

	void Check(bool cond, string msg)
	{
		GD.Print((cond ? "PASS  " : "FAIL  ") + msg);
		if (!cond) _fails++;
	}

	public override async void _Ready()
	{
		var main = (Main)GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate();
		AddChild(main);
		await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		Check(Levels.All.Length == 6, "6 levels loaded");

		main.StartGame(1);
		await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		var p = GameState.Player;
		Check(GameState.GameRunning, "level 1 running");
		Check(p.OnGround, "player starts on ground");

		// Walk right
		float x0 = p.X;
		for (int i = 0; i < 120; i++) p.Tick(Dt, 1, false);
		Check(p.X > x0 + 5f, $"walking moves player right ({p.X - x0:0.00})");

		// Jump leaves ground and lands
		p.DoJump();
		Check(p.VelY > 0f, "jump gives upward velocity");
		for (int i = 0; i < 240; i++) p.Tick(Dt, 0, false);
		Check(p.OnGround, "player lands again");

		// Bhop: tap jump just before touching down while holding right
		p.VelX = 0f;
		p.DoJump();
		float peak = 0f;
		for (int i = 0; i < 1200; i++)
		{
			if (!p.OnGround && p.VelY < 0f && p.Y - p.FloorY < 1f && p.JumpBuffer <= 0f) p.DoJump();
			p.Tick(Dt, 1, false);
			peak = Mathf.Max(peak, p.VelX);
		}
		Check(peak > 10f && peak <= 20.01f, $"bhop builds speed (peak {peak:0.00})");

		// Grapple attaches to a heli ahead and releases cleanly
		var h = GameState.Helicopters[0];
		p.X = h.X - 10f;
		p.Y = h.Y - 5f;
		p.VelX = 5f;
		p.StartGrapple();
		Check(p.Grappling, "grapple attaches");
		for (int i = 0; i < 240; i++) p.Tick(Dt, 0, false);
		p.ReleaseGrapple();
		Check(!p.Grappling, "grapple releases");

		// Finish line completes level and saves PB
		main.RestartLevel();
		await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		GameState.TimerStarted = true;
		p = GameState.Player;
		p.X = 1000f;
		main._PhysicsProcess(Dt);
		Check(GameState.LevelComplete, "finish line completes level");
		Check(GameState.Pbs.ContainsKey(1), "PB recorded");

		// Death
		main.RestartLevel();
		await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		GameState.RaisePlayerDied();
		Check(!GameState.GameRunning, "death stops the game");

		// Every level loads
		for (int i = 1; i <= 6; i++)
		{
			main.StartGame(i);
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			Check(GameState.GameRunning && GameState.CurrentLevel == i, $"level {i} loads");
		}

		GD.Print($"DONE failures={_fails}");
		GetTree().Quit(_fails > 0 ? 1 : 0);
	}
}
