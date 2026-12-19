// Waits at its world position until the player is close, then appears off-screen right,
// swoops in, hovers (flashing red = about to charge), then charges straight back at you.
using Godot;

namespace SpaghettiBandit;

public enum DroneState { Waiting, Swooping, Hovering, Charging }

public partial class ChargingDrone : WorldEntity
{
	const float HoverCamOffset = 18f;   // units right of camera centre while hovering
	const float SwoopSpeed = 35f;       // units/s: outruns any player bhop speed
	const float ActivationDist = 30f;
	const float ChargeSpeed = 22f;

	public DroneState State = DroneState.Waiting;
	float _triggerX, _spawnY;
	float _hoverTimer, _swoopTimer, _hoverDuration = 2f;
	float _ramp, _lockedY;
	Color _colour = new(0f, 1f, 1f);

	public void Init(float px, float py)
	{
		_triggerX = px;
		_spawnY = py;
		_hoverDuration = (float)GD.RandRange(1.5, 2.5);
		Setup(px, py, 1.6f, 1f);
		Visible = false;
	}

	public override void Step(float dt)
	{
		var p = GameState.Player;

		if (State == DroneState.Waiting)
		{
			if (p.X > _triggerX - ActivationDist)
			{
				// Start well off the right edge so the swoop-in is fully visible
				X = GameState.CamX + 42f;
				Y = _spawnY;
				State = DroneState.Swooping;
				Visible = true;
				SyncPos();
			}
			return;
		}

		float hoverX = GameState.CamX + HoverCamOffset;   // far-right anchor, follows camera

		switch (State)
		{
			case DroneState.Swooping:
			{
				float ddx = hoverX - X, ddy = p.Y - Y;
				float d = Mathf.Max(0.1f, new Vector2(ddx, ddy).Length());
				X += ddx / d * SwoopSpeed * dt;
				Y += ddy / d * SwoopSpeed * dt;
				_swoopTimer += dt;
				if (Mathf.Abs(X - hoverX) < 2f || _swoopTimer > 4f)
				{
					State = DroneState.Hovering;
					_hoverTimer = 0f;
				}
				break;
			}
			case DroneState.Hovering:
				// Lock to far-right edge of screen; smooth y to match player height
				X = hoverX;
				Y += (p.Y - Y) * 6f * dt;
				_hoverTimer += dt;
				_colour = (int)(_hoverTimer * 6f) % 2 == 0 ? new Color(1f, 0f, 0f) : new Color(0f, 1f, 1f);
				if (_hoverTimer >= _hoverDuration)
				{
					_lockedY = Y;
					State = DroneState.Charging;
					_ramp = 0f;
				}
				break;
			case DroneState.Charging:
				_ramp = Mathf.Min(_ramp + dt * 4f, 1f);
				X -= ChargeSpeed * _ramp * dt;
				Y = _lockedY;
				break;
		}

		// Despawn when well behind the player
		if (X + W / 2f < p.X - 15f)
		{
			GameState.Charging.Remove(this);
			QueueFree();
			return;
		}
		SyncPos();
	}

	public override void _Draw()
	{
		DrawRect(BoxPx(W, H), _colour);
		if (GameState.ShowHitboxes) DrawRect(BoxPx(W, H), Colors.Green, false, 2f);
	}
}
