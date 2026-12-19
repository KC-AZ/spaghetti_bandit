// Static ground enemy: stands on the floor and fires at the player once they get in range.
using Godot;

namespace SpaghettiBandit;

public partial class ShootingDrone : WorldEntity
{
	const float ScaleW = 0.9f;
	const float ScaleH = 1.6f;
	const float ActivationDist = 35f;

	float _triggerX;
	bool _active;
	float _shootTimer, _shootInterval = 2f;

	public void Init(float px)   // y from level data is ignored: always on the ground
	{
		_triggerX = px;
		_shootInterval = (float)GD.RandRange(1.5, 2.5);
		Setup(px, Config.GroundY + 0.5f + ScaleH / 2f, ScaleW, ScaleH);
		Fill = new Color(200 / 255f, 55 / 255f, 55 / 255f);
	}

	public override void Step(float dt)
	{
		var p = GameState.Player;

		if (!_active)
		{
			if (p.X > _triggerX - ActivationDist) _active = true;
			return;
		}

		_shootTimer += dt;
		if (_shootTimer >= _shootInterval)
		{
			_shootTimer = 0f;
			// Fire from the upper body toward the player
			float ox = X, oy = Y + H * 0.25f;
			var proj = new Projectile();
			GetParent().AddChild(proj);
			proj.Init(ox, oy, p.X - ox, p.Y - oy);
		}

		// Despawn once well behind the player
		if (X < p.X - 20f)
		{
			GameState.Shooting.Remove(this);
			QueueFree();
		}
	}
}
