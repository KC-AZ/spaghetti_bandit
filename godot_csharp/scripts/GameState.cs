// Shared mutable state: entity lists, run state, personal bests, sound hook.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Godot;

namespace SpaghettiBandit;

public static class GameState
{
	public static event Action PlayerDied;
	public static event Action<Coin> CoinHit;
	public static void RaisePlayerDied() => PlayerDied?.Invoke();
	public static void RaiseCoinHit(Coin c) => CoinHit?.Invoke(c);

	// ── References ─────────────────────────────────────────────────────────
	public static Player Player;
	public static float CamX;                       // world x of the camera centre (units)
	public static Color GroundColor = new(80 / 255f, 180 / 255f, 80 / 255f);

	// ── Entity lists ───────────────────────────────────────────────────────
	public static readonly List<Car> Cars = new();
	public static readonly List<Coin> Coins = new();
	public static readonly List<Anchor> Helicopters = new();
	public static readonly List<Anchor> LaunchPoints = new();
	public static readonly List<ChargingDrone> Charging = new();
	public static readonly List<ShootingDrone> Shooting = new();
	public static readonly List<Projectile> Projectiles = new();

	// ── Game / level state ─────────────────────────────────────────────────
	public static int CurrentLevel = 1;
	public static float LevelTimer;
	public static bool TimerStarted;
	public static bool LevelComplete;
	public static int NumCoins;
	public static bool Paused;
	public static bool GameRunning;     // simulation is live (false on death / level clear / menus)
	public static bool InLevel;         // a level is loaded
	public static bool ShowHitboxes;    // F3 toggles

	// ── Personal bests: level id -> best time ──────────────────────────────
	public static Dictionary<int, float> Pbs = new();

	static string PbPath => ProjectSettings.GlobalizePath("user://pbs.json");

	public static void LoadPbs()
	{
		Pbs = new();
		try
		{
			if (!File.Exists(PbPath)) return;
			var raw = JsonSerializer.Deserialize<Dictionary<string, double>>(File.ReadAllText(PbPath));
			foreach (var kv in raw)
				Pbs[int.Parse(kv.Key, CultureInfo.InvariantCulture)] = (float)kv.Value;
		}
		catch (Exception e) { GD.PrintErr("Could not read personal bests: ", e.Message); }
	}

	public static void SavePbs()
	{
		try
		{
			var raw = new Dictionary<string, double>();
			foreach (var kv in Pbs) raw[kv.Key.ToString(CultureInfo.InvariantCulture)] = kv.Value;
			File.WriteAllText(PbPath, JsonSerializer.Serialize(raw));
		}
		catch (Exception e) { GD.PrintErr("Could not save personal bests: ", e.Message); }
	}

	static void ClearList<T>(List<T> list) where T : Node
	{
		foreach (var e in list)
			if (GodotObject.IsInstanceValid(e)) e.QueueFree();
		list.Clear();
	}

	public static void ClearEntities()
	{
		ClearList(Cars); ClearList(Coins); ClearList(Helicopters); ClearList(LaunchPoints);
		ClearList(Charging); ClearList(Shooting); ClearList(Projectiles);
	}

	// ── Sound hook ─────────────────────────────────────────────────────────
	// Drop .ogg/.wav files in res://assets/audio/ named jump, coin, death, grapple and they
	// play; missing files are skipped. Main sets SfxHost.
	public static Node SfxHost;
	static readonly Dictionary<string, AudioStream> Sfx = new();

	public static void PlaySfx(string name)
	{
		if (SfxHost == null) return;
		if (!Sfx.TryGetValue(name, out var stream))
		{
			foreach (var ext in new[] { "ogg", "wav", "mp3" })
			{
				var path = $"res://assets/audio/{name}.{ext}";
				if (ResourceLoader.Exists(path)) { stream = GD.Load<AudioStream>(path); break; }
			}
			Sfx[name] = stream;
		}
		if (stream == null) return;
		var p = new AudioStreamPlayer { Stream = stream };
		SfxHost.AddChild(p);
		p.Finished += p.QueueFree;
		p.Play();
	}
}
