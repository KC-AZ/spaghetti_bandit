using Godot;

namespace SpaghettiBandit;

public partial class Coin : WorldEntity
{
	float _baseY, _bobT;

	public void Init(float px, float py)
	{
		_baseY = py;
		_bobT = GD.Randf() * Mathf.Tau;
		Setup(px, py, 0.65f, 0.65f);
	}

	public override void Step(float dt)
	{
		_bobT += dt * 3f;
		Y = _baseY + Mathf.Sin(_bobT) * 0.25f;
		SyncPos();
	}

	public override void _Draw()
	{
		float r = W / 2f * Config.PPU;
		DrawCircle(Vector2.Zero, r, new Color(1f, 215 / 255f, 0f));
		DrawArc(Vector2.Zero, r, 0f, Mathf.Tau, 24, new Color(200 / 255f, 150 / 255f, 0f), 2f);
	}
}
