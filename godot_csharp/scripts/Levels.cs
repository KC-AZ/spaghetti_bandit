// Level definitions, generated from the original level_data.py.
// Positions are world units: x to the right, y up (the ground line is y = -17.5).
using Godot;

namespace SpaghettiBandit;

public record Pos(float X, float Y);

public record LevelData(
	int Id, string Name, float? BaselineTime, float Length, Color Sky, Color Ground,
	float[] Cars, Pos[] Helicopters, Pos[] LaunchPoints, Pos[] ChargingDrones, float[] ShootingDrones, Pos[] Coins);

public static class Levels
{
	static Color C(int r, int g, int b) => new(r / 255f, g / 255f, b / 255f);

	public static readonly LevelData[] All =
	{
		new LevelData(1, "City Streets", 6.53f, 200f, C(135, 206, 235), C(80, 180, 80),
			Cars: new float[] { 30f, 58f, 88f, 118f, 152f, 178f },
			Helicopters: new Pos[] { new(42f, 9f), new(74f, 11f), new(104f, 8f), new(136f, 10f), new(166f, 9f) },
			LaunchPoints: new Pos[] { new(15f, 5f) },
			ChargingDrones: new Pos[] {  },
			ShootingDrones: new float[] {  },
			Coins: new Pos[] { new(36f, -11f), new(66f, -11f), new(96f, -11f), new(126f, -11f), new(158f, -11f) }),
		new LevelData(2, "The Chase", 8.8f, 260f, C(160, 200, 220), C(90, 160, 90),
			Cars: new float[] { 22f, 44f, 72f, 96f, 124f, 148f, 176f, 200f, 228f, 248f },
			Helicopters: new Pos[] { new(52f, 9f), new(88f, 11f), new(132f, 8f), new(168f, 10f), new(212f, 9f) },
			LaunchPoints: new Pos[] { new(15f, 5f) },
			ChargingDrones: new Pos[] {  },
			ShootingDrones: new float[] { 84f, 168f },
			Coins: new Pos[] { new(58f, -11f), new(108f, -11f), new(156f, -11f), new(204f, -11f) }),
		new LevelData(3, "Rush Hour", 9.5f, 310f, C(255, 140, 60), C(90, 150, 90),
			Cars: new float[] { 18f, 36f, 58f, 80f, 100f, 124f, 148f, 168f, 192f, 216f, 240f, 262f, 285f },
			Helicopters: new Pos[] { new(46f, 10f), new(90f, 8f), new(138f, 11f), new(182f, 9f), new(228f, 10f), new(272f, 8f) },
			LaunchPoints: new Pos[] { new(15f, 5f) },
			ChargingDrones: new Pos[] { new(130f, 12f), new(240f, 11f) },
			ShootingDrones: new float[] { 72f, 195f },
			Coins: new Pos[] { new(62f, -11f), new(112f, -11f), new(162f, -11f), new(212f, -11f), new(258f, -11f) }),
		new LevelData(4, "The Gauntlet", 9.75f, 360f, C(70, 70, 120), C(70, 130, 70),
			Cars: new float[] { 18f, 32f, 52f, 68f, 92f, 112f, 132f, 152f, 178f, 196f, 218f, 242f, 264f, 284f, 308f, 328f, 342f },
			Helicopters: new Pos[] { new(44f, 10f), new(84f, 9f), new(124f, 11f), new(168f, 8f), new(208f, 10f), new(252f, 9f), new(294f, 11f), new(336f, 8f) },
			LaunchPoints: new Pos[] { new(15f, 5f) },
			ChargingDrones: new Pos[] { new(100f, 12f), new(186f, 11f), new(272f, 12f), new(322f, 10f) },
			ShootingDrones: new float[] { 62f, 144f, 234f, 302f },
			Coins: new Pos[] { new(50f, -11f), new(100f, -11f), new(160f, -11f), new(220f, -11f), new(280f, -11f), new(335f, -11f) }),
		new LevelData(5, "Final Run", 115.0f, 420f, C(20, 15, 50), C(50, 110, 50),
			Cars: new float[] { 18f, 30f, 46f, 62f, 82f, 96f, 114f, 134f, 154f, 170f, 190f, 210f, 232f, 248f, 268f, 290f, 310f, 328f, 348f, 368f, 386f, 402f },
			Helicopters: new Pos[] { new(38f, 10f), new(72f, 9f), new(108f, 11f), new(144f, 8f), new(180f, 10f), new(216f, 9f), new(252f, 11f), new(288f, 8f), new(324f, 10f), new(360f, 9f), new(396f, 11f) },
			LaunchPoints: new Pos[] { new(15f, 5f) },
			ChargingDrones: new Pos[] { new(88f, 12f), new(156f, 11f), new(228f, 12f), new(298f, 11f), new(368f, 12f) },
			ShootingDrones: new float[] { 58f, 124f, 196f, 262f, 332f, 392f },
			Coins: new Pos[] { new(48f, -11f), new(92f, -11f), new(140f, -11f), new(190f, -11f), new(240f, -11f), new(290f, -11f), new(340f, -11f), new(388f, -11f) }),
		new LevelData(6, "Grapple Test Area", null, 820f, C(40, 180, 160), C(60, 160, 100),
			Cars: new float[] {  },
			Helicopters: new Pos[] { new(22f, 8f), new(55f, 8f), new(88f, 8f), new(121f, 8f), new(154f, 8f), new(187f, 8f), new(220f, 8f), new(270f, 7f), new(292f, 11f), new(336f, 7f), new(358f, 11f), new(402f, 7f), new(424f, 11f), new(468f, 7f), new(490f, 11f), new(550f, 9f), new(578f, 13f), new(606f, 9f), new(634f, 13f), new(662f, 9f), new(690f, 13f), new(718f, 9f), new(750f, 13f), new(778f, 9f) },
			LaunchPoints: new Pos[] { new(242f, 9f), new(512f, 11f) },
			ChargingDrones: new Pos[] {  },
			ShootingDrones: new float[] {  },
			Coins: new Pos[] { new(33f, -14f), new(77f, -14f), new(121f, -14f), new(165f, -14f), new(209f, -14f), new(281f, -14f), new(325f, -14f), new(369f, -14f), new(413f, -14f), new(457f, -14f), new(501f, -14f), new(559f, -14f), new(595f, -14f), new(631f, -14f), new(667f, -14f), new(703f, -14f), new(739f, -14f), new(775f, -14f) }),
	};
}
