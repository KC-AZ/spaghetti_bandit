# Spaghetti Bandit (Godot 4)

Godot 4.4 / GDScript port of the speedrun platformer. Same physics and levels as the pygame version.

## Run
1. Install Godot 4.4 or newer (standard build, no .NET needed) from https://godotengine.org/download
2. Godot Project Manager > Import > pick `godot/project.godot` > Edit, then press F5.

## Controls
A/D move, S duck, Space jump (tap just before landing to bhop), Shift grapple (hold; release to let go),
F parry, R restart, Esc pause, F3 hitboxes, F11 fullscreen.

## Layout
- `scripts/config.gd`: all tuning constants (autoload, also registers input keys)
- `scripts/levels.gd`: level data (generated from `level_data.py`)
- `scripts/player.gd`: movement, bhop, grapple swing
- `scripts/main.gd`: level loading, fixed 120 Hz tick, camera, input
- `scripts/ui.gd`: HUD and menus

## Tests
`godot --headless --path godot --import` once, then
`godot --headless --path godot -s tests/smoke.gd`
