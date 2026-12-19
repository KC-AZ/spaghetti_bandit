// Grapple anchor: a helicopter (swing point) or a launch point (fires you forward).
// The outer ring shrinks onto the inner dot as you enter grapple range: release on the dot.
using Godot;

namespace SpaghettiBandit;

public partial class Anchor : WorldEntity
{
	const float InnerR = 0.2f;      // radius of the inner static dot (units)
	const float OuterMax = 3.5f;    // radius of the outer ring when the player is far away
	const float Detect = 50f;       // distance at which the outer ring is at its maximum size

	public bool IsLaunch;
	float _baseY, _bobT;
	float _bobSpeed = 3f, _bobAmp = 0.15f;
	float _ringR = OuterMax;
	Color _ringColour = Colors.White;

	public void InitHeli(float px, float py)
	{
		IsLaunch = false;
		_baseY = py;
		Setup(px, py, 3f, 1.2f);
	}

	public void InitLaunch(float px, float py)
	{
		IsLaunch = true;
		_baseY = py;
		_bobSpeed = 2f;
		_bobAmp = 0.1f;
		_ringColour = new Color(1f, 180 / 255f, 50 / 255f);
		Setup(px, py, 2f, 0.5f);
	}

	public override void Step(float dt)
	{
		_bobT += dt * _bobSpeed;
		Y = _baseY + Mathf.Sin(_bobT) * _bobAmp;

		var p = GameState.Player;
		float dist = new Vector2(p.X - X, p.Y - Y).Length();
		float t = Mathf.Clamp((dist - Config.GrappleRange) / (Detect - Config.GrappleRange), 0f, 1f);
		_ringR = InnerR + t * (OuterMax - InnerR);
		SyncPos();
	}

	public override void _Draw()
	{
		const float P = Config.PPU;
		if (IsLaunch)
		{
			DrawRect(BoxPx(W, H), new Color(220 / 255f, 120 / 255f, 20 / 255f));
			// Chevron pointing right: suggests launch direction
			DrawColoredPolygon(new[]
			{
				new Vector2(-0.25f, -0.25f) * P, new Vector2(0.25f, 0f) * P, new Vector2(-0.25f, 0.25f) * P,
			}, new Color(1f, 220 / 255f, 50 / 255f));
		}
		else
		{
			DrawRect(BoxPx(W, H), new Color(90 / 255f, 55 / 255f, 25 / 255f));
			DrawRect(BoxPx(1.3f * W, 0.1f, 0f, 0.55f * H), new Color(60 / 255f, 60 / 255f, 60 / 255f));
		}
		DrawCircle(Vector2.Zero, InnerR * P, Colors.White);
		DrawArc(Vector2.Zero, _ringR * P, 0f, Mathf.Tau, 48, _ringColour, 2f);
	}
}
