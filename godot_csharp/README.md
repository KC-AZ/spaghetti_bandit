# Spaghetti Bandit (Godot 4, C#)

C# port of the Godot version. Same physics and levels as the pygame/GDScript versions.

## Requirements
- Godot 4.4.1 **.NET** build (not the standard one): https://godotengine.org/download
- .NET 8 SDK: https://dotnet.microsoft.com/download/dotnet/8.0

## Run
Open `project.godot` in Godot .NET (Project Manager > Import), then press F5. The first run builds the C# project.

## Code map (`scripts/`)
- `Config.cs`: tuning constants and key bindings
- `GameState.cs`: shared state, entity lists, personal bests, sound hook
- `Levels.cs`: level data (generated from `level_data.py`)
- `Player.cs`: movement, bhop, grapple swing
- `Main.cs`: level loading, fixed 120 Hz tick, camera, input
- `Ui.cs`: HUD and menus
- `Background.cs`: parallax skyline
- `WorldEntity.cs`, `Car.cs`, `Coin.cs`, `Anchor.cs`, `Projectile.cs`, `ChargingDrone.cs`, `ShootingDrone.cs`: world objects

## Tests
`godot --headless --path godot_csharp res://tests/smoke.tscn` (after one import and `dotnet build`)
