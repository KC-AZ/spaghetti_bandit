// Parallax skyline layers + the ground strip, drawn in screen space behind the world.
// Layer i scrolls at (i + 1) * 12% of the camera speed, so nearer layers move more.
using Godot;

namespace SpaghettiBandit;

public partial class Background : Node2D
{
	// world width, world height, centre height above the ground line
	static readonly float[][] Defs =
	{
		new[] { 400f, 46f, 21f }, new[] { 360f, 38f, 17f }, new[] { 320f, 32f, 15f },
		new[] { 280f, 28f, 13f }, new[] { 240f, 24f, 10f }, new[] { 200f, 20f, 8f },
	};
	const float ParallaxStep = 0.12f;

	readonly Texture2D[] _textures = new Texture2D[Defs.Length];

	public Background()
	{
		TextureFilter = TextureFilterEnum.Linear;
		for (int i = 0; i < Defs.Length; i++)
			_textures[i] = GD.Load<Texture2D>($"res://assets/images/{i + 1}.png");
	}

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		const float P = Config.PPU;
		float halfView = Config.ScreenW / (2f * P);
		float camX = GameState.CamX;

		for (int i = 0; i < Defs.Length; i++)
		{
			float lw = Defs[i][0], lh = Defs[i][1], yOff = Defs[i][2];
			float scroll = camX * ParallaxStep * (i + 1);
			int k0 = Mathf.FloorToInt((scroll - halfView) / lw);
			int k1 = Mathf.FloorToInt((scroll + halfView) / lw);
			float centreY = Config.GroundY + 0.5f + yOff;
			float topPx = Config.ScreenH / 2f - (centreY + lh / 2f) * P;
			for (int k = k0; k <= k1; k++)
			{
				float left = Config.ScreenW / 2f + (k * lw - scroll) * P;
				DrawTextureRect(_textures[i], new Rect2(left, topPx, lw * P, lh * P), false);
			}
		}

		float groundTop = Config.ScreenH / 2f - (Config.GroundY + 0.5f) * P;
		DrawRect(new Rect2(0f, groundTop, Config.ScreenW, Config.ScreenH - groundTop + 2f), GameState.GroundColor);
	}
}
