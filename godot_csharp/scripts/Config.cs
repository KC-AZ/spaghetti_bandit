// Tunable constants. World units: 1 unit = PPU screen pixels, x to the right, y up.
// All values carried over unchanged from the pygame/Ursina versions.
using Godot;

namespace SpaghettiBandit;

public static class Config
{
	// ── Display ────────────────────────────────────────────────────────────
	public const float ScreenW = 1280f;
	public const float ScreenH = 720f;
	public const float PPU = 18f;               // pixels per world unit

	// ── World ──────────────────────────────────────────────────────────────
	public const float CameraOffset = 20f;      // camera sits this far ahead of the player
	public const float GroundY = -18f;
	public const float GrappleRange = 30f;
	public const float PlayerHitW = 1.2f;       // hitbox width; height follows the (ducking) sprite height

	// The Ursina build never spawned the 'cars' listed in the level data. Flip to spawn them.
	public static readonly bool SpawnCars = false;

	// ── Movement ───────────────────────────────────────────────────────────
	public const float WalkSpeed = 8f;          // units/s walking left or right
	public const float DuckSpeed = 4f;          // units/s while ducking

	// ── Jump / gravity ─────────────────────────────────────────────────────
	public const float Gravity = 38f;
	public const float JumpForce = 17f;
	public const float DoubleJumpForce = 13f;   // second jump is weaker: a recovery tool
	public const float FallMult = 3.5f;         // gravity multiplier on the way down
	public const float CoyoteTime = 0.1f;       // seconds after leaving ground where jump still works

	// ── Bhop ───────────────────────────────────────────────────────────────
	public const float BhopBoost = 3f;          // vel_x added per bhop (diminishing returns apply)
	public const float BhopMaxVelX = 20f;       // hard cap, earned through grapple chains
	public const float BhopBuffer = 0.25f;      // input buffer window (easy timing)

	// ── Horizontal drag ────────────────────────────────────────────────────
	public const float GrappleXDrag = 0.08f;    // air drag: momentum persists while airborne
	public const float GroundFriction = 2.5f;   // ground drag: speed bleeds if you don't bhop

	// ── Grapple ────────────────────────────────────────────────────────────
	public const float GrappleReelSpeed = 17.5f;      // how fast the rope pulls in
	public const float GrappleSwingMult = 2.5f;
	public const float GrappleReelMinLength = 8f;     // below this rope length, no reel-in
	public const float GrappleSlackMax = 16f;         // max rope length for slack phase; beyond this snaps taut

	// ── Launch point ───────────────────────────────────────────────────────
	public const float LaunchSpeed = 45f;       // units/s player is propelled on launch
	public const float LaunchReelSpeed = 40f;   // units/s pull-in speed toward anchor before launch
	public const float LaunchTriggerDist = 1.5f; // rope length at which launch fires

	/// <summary>Registers the keyboard actions. Called once from Main.</summary>
	public static void RegisterInputs()
	{
		AddKey("move_left", Key.A);
		AddKey("move_right", Key.D);
		AddKey("duck", Key.S);
		AddKey("jump", Key.Space);
		AddKey("grapple", Key.Shift);
		AddKey("parry", Key.F);
		AddKey("restart", Key.R);
		AddKey("pause", Key.Escape);
		AddKey("hitboxes", Key.F3);
		AddKey("fullscreen", Key.F11);
	}

	static void AddKey(string action, Key key)
	{
		if (!InputMap.HasAction(action))
			InputMap.AddAction(action);
		InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });
	}
}
