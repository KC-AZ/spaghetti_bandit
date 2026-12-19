# Spaghetti Bandit

A side-scrolling speedrun platformer built on **bunny-hopping** and a **grapple**.
Chain bhops to build speed, swing off helicopters, fire yourself from launch pads,
and race for the fastest time on progressively harder levels. Pygame.

## Run

```
pip install -r requirements.txt
python game.py
```

## Controls

| Key | Action |
| --- | --- |
| A / D | Walk |
| S | Duck |
| Space | Jump (tap just before landing to bhop) |
| Shift | Grapple (hold to swing, release to let go) |
| F | Parry (reflects drone shots) |
| R | Instant restart |
| Esc | Pause |
| F3 / F11 | Show hitboxes / fullscreen |

The timer starts on your first input. Personal bests are stored in `saves/pbs.json`.

## Layout

- `game.py` - main loop, level loading, input
- `player.py` - movement, bhop, grapple physics, sprite animation
- `obstacles.py`, `enemies.py` - helicopters, launch points, coins, drones
- `level_data.py` - hand-built levels
- `config.py` - all tuning constants (movement, grapple, physics tick rate)
- `ui.py`, `render.py`, `audio.py`, `state.py` - menus/HUD, camera + drawing, sound, shared state

Physics runs on a fixed 120 Hz tick, so times are the same at any frame rate.

## Tests / build

```
python tests/test_smoke.py     # headless smoke tests
build.bat                      # Windows exe via PyInstaller
```
