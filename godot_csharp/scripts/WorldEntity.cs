// Base class for everything in the world. Logic uses world units (x right, y up);
// the node's position is kept in sync in pixels (y down) for drawing.
using Godot;

namespace SpaghettiBandit;

public partial class WorldEntity : Node2D
{
	public float X, Y;
	public float W = 1f, H = 1f;
	public Color Fill = new(0, 0, 0, 0);   // if alpha > 0, _Draw fills the box with this

	public void Setup(float px, float py, float pw, float ph)
	{
		X = px; Y = py; W = pw; H = ph;
		SyncPos();
	}

	public void SyncPos()
	{
		Position = new Vector2(X * Config.PPU, -Y * Config.PPU);
		QueueRedraw();
	}

	public bool Overlaps(float cx, float cy, float ow, float oh) =>
		Mathf.Abs(X - cx) < (W + ow) / 2f && Mathf.Abs(Y - cy) < (H + oh) / 2f;

	/// <summary>Rect of a world-space box (size in units) centred on this node, in pixels.</summary>
	public Rect2 BoxPx(float bw, float bh, float offX = 0f, float offY = 0f)
	{
		const float P = Config.PPU;
		return new Rect2((offX - bw / 2f) * P, (-offY - bh / 2f) * P, bw * P, bh * P);
	}

	/// <summary>Called once per fixed physics tick by Main.</summary>
	public virtual void Step(float dt) { }

	public override void _Draw()
	{
		if (Fill.A > 0f) DrawRect(BoxPx(W, H), Fill);
	}
}
