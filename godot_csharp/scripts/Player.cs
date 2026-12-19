// Player: movement, jump, bhop, grapple swing, animation, collision.
// Controls: A/D walk, S duck, Space jump, Shift grapple, F parry.
// A straight port of the pygame/Ursina physics: only rendering and input plumbing changed.
using Godot;

namespace SpaghettiBandit;

public partial class Player : WorldEntity
{
	const float SpriteW = 3f;     // drawn sprite width in world units
	const float StandH = 3f;      // standing sprite / hitbox height
	const float DuckH = 1.5f;
	const float FrameFrac = 0.9f; // use the central 90% of each sprite cell

	static readonly (string name, string path, int frames)[] SheetDefs =
	{
		("idle", "res://assets/idle.png", 10),
		("running", "res://assets/run.png", 8),
		("jumping", "res://assets/jump.png", 6),
	};
	readonly System.Collections.Generic.Dictionary<string, (Texture2D tex, int n)> _sheets = new();

	public float ScaleY = StandH;

	// Animation
	string _animState = "idle";
	int _frame;
	float _animTimer;
	const float AnimSpeed = 0.09f;
	Color _tint = Colors.White;
	int _faceDir = 1;             // 1 = right, -1 = left

	// Physics
	public float VelX, VelY;
	public bool OnGround, Ducking, Alive = true;
	public int JumpsRemaining = 2;
	public float JumpBuffer, CoyoteTimer;

	// Grapple
	public bool Grappling;
	Anchor _anchor;
	float _ropeLength;
	bool _ropeTaut;
	float _swingAngle, _angularVel, _entryVelX, _minSwingY;
	bool _grappleIsLaunch;
	Vector2 _launchDir = new(1f, 0f);
	public bool RopeTaut => _ropeTaut;

	// Parry
	public bool ParryActive;
	float _parryTimer;
	public float ParryCooldown;

	public Player()
	{
		TextureFilter = TextureFilterEnum.Nearest;   // keep the pixel art crisp
		W = Config.PlayerHitW;
		H = StandH;
		foreach (var d in SheetDefs)
			_sheets[d.name] = (GD.Load<Texture2D>(d.path), d.frames);
	}

	public float FloorY => Config.GroundY + 0.5f + ScaleY / 2f;

	void SetHeight(float v) { ScaleY = v; H = v; }

	/// <summary>Put the player back at the start line, ready to run.</summary>
	public void ResetPlayer()
	{
		SetHeight(StandH);
		X = 0f;
		Y = FloorY;
		VelX = VelY = 0f;
		OnGround = true;
		Ducking = false;
		_faceDir = 1;
		Alive = true;
		Grappling = false;
		_anchor = null;
		_grappleIsLaunch = false;
		_ropeTaut = false;
		JumpsRemaining = 2;
		JumpBuffer = CoyoteTimer = 0f;
		ParryActive = false;
		_parryTimer = ParryCooldown = 0f;
		_tint = Colors.White;
		_animState = "idle";
		_frame = 0;
		_animTimer = 0f;
		SyncPos();
	}

	// ── Animation ──────────────────────────────────────────────────────────
	void SetAnim(string anim)
	{
		if (anim == _animState) return;
		_animState = anim;
		_frame = 0;
		_animTimer = 0f;
	}

	// ── Parry ──────────────────────────────────────────────────────────────
	public void DoParry()
	{
		if (ParryCooldown > 0f || !GameState.GameRunning || GameState.Paused) return;
		ParryActive = true;
		_parryTimer = 1.5f;
		ParryCooldown = 3f;
	}

	void UpdateParry(float dt)
	{
		if (ParryCooldown > 0f) ParryCooldown = Mathf.Max(0f, ParryCooldown - dt);
		if (ParryActive)
		{
			_tint = new Color(0f, 1f, 1f);
			_parryTimer -= dt;
			if (_parryTimer <= 0f)
				ParryActive = false;
			else
				foreach (var proj in GameState.Projectiles)
					if (new Vector2(X - proj.X, Y - proj.Y).Length() < 4f) proj.Reflect();
		}
		else if (ParryCooldown > 0f)
			_tint = new Color(160 / 255f, 160 / 255f, 160 / 255f);   // grey = on cooldown
		else
			_tint = Colors.White;                                    // white = ready
	}

	// ── Jump ───────────────────────────────────────────────────────────────
	void ExecuteJump(bool bhop = false)
	{
		VelY = JumpsRemaining == 1 ? Config.DoubleJumpForce : Config.JumpForce;
		JumpsRemaining--;
		if (bhop)
		{
			float boost = Config.BhopBoost * (1f - VelX / Config.BhopMaxVelX);
			VelX = Mathf.Min(VelX + Mathf.Max(boost, 0f), Config.BhopMaxVelX);
		}
		SetAnim("jumping");
		GameState.PlaySfx("jump");
	}

	public void DoJump()
	{
		if (Grappling) return;
		if (!OnGround) JumpBuffer = Config.BhopBuffer;
		if (JumpsRemaining > 0) ExecuteJump();
	}

	// ── Duck ───────────────────────────────────────────────────────────────
	void HandleDuck(bool want)
	{
		bool wantDuck = want && OnGround && !Grappling;
		if (wantDuck == Ducking) return;
		Ducking = wantDuck;
		SetHeight(Ducking ? DuckH : StandH);
		if (OnGround) Y = FloorY;
	}

	// ── Grapple ────────────────────────────────────────────────────────────
	public void StartGrapple()
	{
		if (Grappling) return;
		Anchor best = null;
		float bestD = Config.GrappleRange;
		foreach (var list in new[] { GameState.Helicopters, GameState.LaunchPoints })
			foreach (var ent in list)
			{
				if (ent.X <= X) continue;
				float d = new Vector2(X - ent.X, Y - ent.Y).Length();
				if (d < bestD) { bestD = d; best = ent; }
			}
		if (best == null) return;

		_anchor = best;
		_ropeLength = Mathf.Min(bestD, Config.GrappleSlackMax);
		Grappling = true;
		_grappleIsLaunch = best.IsLaunch;
		if (_grappleIsLaunch)
		{
			float ldx = best.X - X, ldy = best.Y - Y;
			float mag = Mathf.Max(new Vector2(ldx, ldy).Length(), 0.0001f);
			_launchDir = new Vector2(ldx / mag, ldy / mag);
		}

		if (OnGround && _grappleIsLaunch)
		{
			// Launch from the ground: fire immediately in the grapple direction
			VelX = _launchDir.X * Config.LaunchSpeed;
			VelY = _launchDir.Y * Config.LaunchSpeed;
			Grappling = false;
			_grappleIsLaunch = false;
			_anchor = null;
		}
		else if (_grappleIsLaunch)
		{
			// Launch from the air: go taut immediately at full rope length so the fast
			// reel-in drags the player to the anchor, then fires the launch
			_ropeLength = bestD;
			_swingAngle = Mathf.Atan2(Y - best.Y, X - best.X);
			_angularVel = 0f;
			_entryVelX = VelX;
			_minSwingY = Y;
			VelX = VelY = 0f;
			_ropeTaut = true;
		}
		else if (OnGround)
		{
			// Skip the slack phase when standing: go taut immediately so the pendulum
			// repositions the player above the floor before the ground clamp fires
			_ropeLength = bestD;
			_swingAngle = Mathf.Atan2(Y - best.Y, X - best.X);
			float tang = VelX * -Mathf.Sin(_swingAngle) + VelY * Mathf.Cos(_swingAngle);
			float radial = VelX * Mathf.Cos(_swingAngle) + VelY * Mathf.Sin(_swingAngle);
			tang += Mathf.Max(0f, -radial) * 0.4f;
			_angularVel = tang / Mathf.Max(bestD, 0.5f);
			_entryVelX = VelX;
			_minSwingY = Y;
			VelX = VelY = 0f;
			_ropeTaut = true;
			// Nudge above the floor so the ground clamp doesn't release us this frame
			Y = Mathf.Max(Y, FloorY + 0.15f);
		}
		else
		{
			_ropeTaut = false;   // rope starts slack; VelX/VelY untouched
		}

		GameState.PlaySfx("grapple");
	}

	public void ReleaseGrapple()
	{
		if (!Grappling) return;
		if (_ropeTaut)
		{
			float tangSpeed = _angularVel * _ropeLength;
			float swingVelX = tangSpeed * -Mathf.Sin(_swingAngle);
			float swingVelY = tangSpeed * Mathf.Cos(_swingAngle);
			bool pastLowest = Y > _minSwingY + 2f;
			VelX = pastLowest ? swingVelX : Mathf.Max(swingVelX, _entryVelX);
			VelY = swingVelY;
		}
		// if still slack, VelX/VelY are already correct from free flight
		Grappling = false;
		_ropeTaut = false;
		_anchor = null;
		_grappleIsLaunch = false;
	}

	// ── Update (called once per fixed physics tick) ────────────────────────
	public void Tick(float dt, int walk, bool duck)
	{
		if (!Alive) return;

		HandleDuck(duck);

		if (Grappling) SwingUpdate(dt);
		else GravityUpdate(dt, walk);

		// Ground clamp
		float floorY = FloorY;
		if (Y <= floorY)
		{
			Y = floorY;
			VelY = 0f;
			OnGround = true;
			JumpsRemaining = 2;
			CoyoteTimer = Config.CoyoteTime;
			if (Grappling && _ropeTaut)
				ReleaseGrapple();
			else if (JumpBuffer > 0f)
			{
				JumpBuffer = 0f;
				ExecuteJump(true);
			}
		}
		else
		{
			OnGround = false;
			CoyoteTimer = Mathf.Max(0f, CoyoteTimer - dt);
			JumpBuffer = Mathf.Max(0f, JumpBuffer - dt);
			if (CoyoteTimer > 0f && JumpBuffer > 0f && !Grappling)
			{
				JumpBuffer = 0f;
				CoyoteTimer = 0f;
				ExecuteJump(true);
			}
		}

		UpdateParry(dt);
		CheckHits();

		// Animation
		int walkInput = Grappling ? 0 : walk;
		string anim = "idle";
		if (Grappling || !OnGround) anim = "jumping";
		else if (Mathf.Abs(walkInput) > 0 || VelX > 0.5f) anim = "running";
		SetAnim(anim);

		_animTimer += dt;
		if (_animTimer >= AnimSpeed)
		{
			_frame = (_frame + 1) % _sheets[_animState].n;
			_animTimer -= AnimSpeed;
		}

		SyncPos();
	}

	void GravityUpdate(float dt, int walk)
	{
		VelY -= Config.Gravity * dt;
		if (VelY < 0f) VelY -= Config.Gravity * (Config.FallMult - 1f) * dt;
		Y += VelY * dt;

		// Horizontal: walk input + bhop momentum
		float speed = Ducking ? Config.DuckSpeed : Config.WalkSpeed;
		X += walk * speed * dt;

		if (walk > 0) _faceDir = 1;
		else if (walk < 0) _faceDir = -1;

		// Bhop momentum drag
		float drag = OnGround ? Config.GroundFriction : Config.GrappleXDrag;
		VelX = Mathf.Max(0f, VelX - VelX * drag * dt);
		X += VelX * dt;
	}

	void SwingUpdate(float dt)
	{
		var anchor = _anchor;
		if (anchor == null || !GodotObject.IsInstanceValid(anchor))
		{
			ReleaseGrapple();
			return;
		}

		if (!_ropeTaut)
		{
			// Slack phase: free flight under gravity: velocity fully preserved
			VelY -= Config.Gravity * dt;
			if (VelY < 0f) VelY -= Config.Gravity * (Config.FallMult - 1f) * dt;
			X += VelX * dt;
			Y += VelY * dt;
			VelX = Mathf.Max(0f, VelX - VelX * Config.GrappleXDrag * dt);

			float dx = X - anchor.X, dy = Y - anchor.Y;
			float dist = new Vector2(dx, dy).Length();
			if (dist >= _ropeLength)
			{
				// Rope snaps taut: convert velocity to angular now
				_ropeLength = dist;
				_swingAngle = Mathf.Atan2(dy, dx);
				float tang = VelX * -Mathf.Sin(_swingAngle) + VelY * Mathf.Cos(_swingAngle);
				float radial = VelX * Mathf.Cos(_swingAngle) + VelY * Mathf.Sin(_swingAngle);
				// Redirect 40% of any outward radial speed into the swing
				tang += Mathf.Max(0f, -radial) * 0.4f;
				_angularVel = tang / Mathf.Max(_ropeLength, 0.5f);
				_entryVelX = VelX;
				_minSwingY = Y;
				VelX = VelY = 0f;
				_ropeTaut = true;
			}
			return;
		}

		// Taut, launch point: fast reel-in, fire when the player reaches the anchor
		if (_grappleIsLaunch)
		{
			_ropeLength = Mathf.Max(Config.LaunchTriggerDist, _ropeLength - Config.LaunchReelSpeed * dt);
			X = anchor.X + _ropeLength * Mathf.Cos(_swingAngle);
			Y = anchor.Y + _ropeLength * Mathf.Sin(_swingAngle);
			if (_ropeLength <= Config.LaunchTriggerDist)
			{
				VelX = _launchDir.X * Config.LaunchSpeed;
				VelY = _launchDir.Y * Config.LaunchSpeed;
				ReleaseGrapple();
			}
			return;
		}

		// Taut pendulum physics: reel in unless already close to the helicopter
		if (_ropeLength > Config.GrappleReelMinLength)
		{
			float oldLen = _ropeLength;
			_ropeLength = Mathf.Max(Config.GrappleReelMinLength, _ropeLength - Config.GrappleReelSpeed * dt);
			_angularVel *= oldLen / _ropeLength;
		}

		_minSwingY = Mathf.Min(_minSwingY, Y);

		float alpha = -(Config.Gravity * Config.GrappleSwingMult / _ropeLength) * Mathf.Sin(_swingAngle + Mathf.Pi / 2f);
		// 0.999 per tick was tuned at ~60 fps; keep the same decay per second at any tick rate
		_angularVel = _angularVel * Mathf.Pow(0.999f, dt * 60f) + alpha * dt;
		_swingAngle += _angularVel * dt;
		X = anchor.X + _ropeLength * Mathf.Cos(_swingAngle);
		Y = anchor.Y + _ropeLength * Mathf.Sin(_swingAngle);
	}

	// ── Collisions ─────────────────────────────────────────────────────────
	void CheckHits()
	{
		foreach (var car in GameState.Cars)
		{
			if (!car.Overlaps(X, Y, W, H)) continue;
			float carTop = car.Y + car.H / 2f;
			if (VelY <= 0f && Y - ScaleY / 2f >= carTop - 0.4f)
			{
				Y = carTop + ScaleY / 2f;
				VelY = 0f;
				OnGround = true;
				JumpsRemaining = 2;
			}
			else
			{
				GameState.RaisePlayerDied();
				return;
			}
		}

		foreach (var proj in GameState.Projectiles)
			if (proj.Overlaps(X, Y, W, H) && !ParryActive)
			{
				GameState.RaisePlayerDied();
				return;
			}

		foreach (var drone in GameState.Charging)
			if (drone.State != DroneState.Waiting && drone.Overlaps(X, Y, W, H))
			{
				GameState.RaisePlayerDied();
				return;
			}

		foreach (var coin in GameState.Coins.ToArray())
			if (coin.Overlaps(X, Y, W, H))
				GameState.RaiseCoinHit(coin);
	}

	// ── Drawing ────────────────────────────────────────────────────────────
	public override void _Draw()
	{
		const float P = Config.PPU;

		if (Grappling && _anchor != null && GodotObject.IsInstanceValid(_anchor))
			DrawLine(Vector2.Zero, ToLocal(_anchor.Position), new Color(60 / 255f, 35 / 255f, 10 / 255f), 0.3f * P);

		var (tex, n) = _sheets[_animState];
		float cell = (float)tex.GetWidth() / n;
		float pad = cell * (1f - FrameFrac) / 2f;
		var src = new Rect2(_frame * cell + pad, 0f, cell * FrameFrac, tex.GetHeight());
		var dest = BoxPx(SpriteW, ScaleY);
		if (_faceDir < 0) DrawSetTransform(Vector2.Zero, 0f, new Vector2(-1f, 1f));
		DrawTextureRectRegion(tex, dest, src, _tint);
		DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

		if (GameState.ShowHitboxes) DrawRect(BoxPx(W, H), Colors.Green, false, 2f);
	}
}
