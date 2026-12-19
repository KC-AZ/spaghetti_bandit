using Godot;

namespace SpaghettiBandit;

public partial class Projectile : WorldEntity
{
	float _dx = 1f, _dy;
	const float Speed = 11f;
	public bool Reflected;

	public void Init(float px, float py, float dirX, float dirY)
	{
		float mag = new Vector2(dirX, dirY).Length();
		if (mag < 0.0001f) { mag = 1f; dirX = 1f; }
		_dx = dirX / mag;
		_dy = dirY / mag;
		Setup(px, py, 0.45f, 0.45f);
		GameState.Projectiles.Add(this);
	}

	/// <summary>Send it back where it came from (parry). Only ever happens once.</summary>
	public void Reflect()
	{
		if (Reflected) return;
		Reflected = true;
		_dx = -_dx;
		_dy = -_dy;
	}

	void Remove()
	{
		GameState.Projectiles.Remove(this);
		QueueFree();
	}

	public override void Step(float dt)
	{
		X += _dx * Speed * dt;
		Y += _dy * Speed * dt;
		var p = GameState.Player;
		// Despawn when well off-screen relative to the player
		if (X < p.X - 8f || X > p.X + 60f || Y < Config.GroundY - 2f)
		{
			Remove();
			return;
		}
		SyncPos();
	}

	public override void _Draw()
	{
		var r = BoxPx(W, H);
		DrawRect(r, Reflected ? new Color(1f, 60 / 255f, 60 / 255f) : new Color(1f, 230 / 255f, 0f));
		DrawRect(r, new Color(1f, 140 / 255f, 0f), false, 2f);
	}
}
