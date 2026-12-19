using Godot;

namespace SpaghettiBandit;

public partial class Car : WorldEntity
{
	static readonly (float w, float h, Color c)[] Defs =
	{
		(1.8f, 0.9f, new Color(140 / 255f, 140 / 255f, 220 / 255f)),   // small
		(2.8f, 1.2f, new Color(100 / 255f, 190 / 255f, 100 / 255f)),   // medium
		(3.8f, 1.5f, new Color(210 / 255f, 150 / 255f, 70 / 255f)),    // large
		(5.2f, 2.3f, new Color(210 / 255f, 70 / 255f, 70 / 255f)),     // truck
	};
	Color _colour = Colors.White;

	public void Init(float px)
	{
		var d = Defs[(int)(GD.Randi() % (uint)Defs.Length)];
		_colour = d.c;
		Setup(px, Config.GroundY + 0.5f + d.h / 2f, d.w, d.h);
	}

	public override void _Draw()
	{
		DrawRect(BoxPx(W, H), _colour);
		foreach (var wx in new[] { -0.28f, 0.28f })
			DrawRect(BoxPx(0.14f * W, 0.2f * H, wx * W, -0.42f * H), new Color(0.25f, 0.25f, 0.25f));
		if (GameState.ShowHitboxes) DrawRect(BoxPx(W, H), Colors.Green, false, 2f);
	}
}
