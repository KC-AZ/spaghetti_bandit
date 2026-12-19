"""
Shared mutable state: entity lists, level/run state, personal bests.
"""
import json
import os
import sys as _sys

# ── References ─────────────────────────────────────────────────────────────
audio        = None
player       = None
finish_line  = None      # Entity at the end of the level

# Callbacks installed by game.py (keeps player/enemies free of circular imports)
on_death = None
on_coin  = None

# ── Entity lists ───────────────────────────────────────────────────────────
cars              = []
coins_list        = []
helicopters       = []
launch_points     = []
charging_drones   = []
shooting_drones   = []
drone_projectiles = []

# ── Game / level state ─────────────────────────────────────────────────────
current_level  = 1
level_timer    = 0.0
timer_started  = False
level_complete = False
num_coins      = 0
paused         = False
game_running   = False   # simulation is live (False on death / level clear / menus)
in_level       = False   # a level is loaded (world is drawn behind overlays)
show_hitboxes  = False   # F3 toggles

# ── Personal bests ─────────────────────────────────────────────────────────
# { level_id (int): best_time (float) }
pbs = {}

# Save location: next to the executable when frozen, next to this file otherwise.
_BASE = (os.path.dirname(_sys.executable)
         if getattr(_sys, 'frozen', False)
         else os.path.dirname(os.path.abspath(__file__)))
PB_FILE = os.path.join(_BASE, 'saves', 'pbs.json')


def load_pbs():
    global pbs
    if os.path.exists(PB_FILE):
        try:
            with open(PB_FILE) as f:
                raw = json.load(f)
            pbs = {int(k): float(v) for k, v in raw.items()}
        except Exception:
            pbs = {}


def save_pbs():
    os.makedirs(os.path.dirname(PB_FILE), exist_ok=True)
    with open(PB_FILE, 'w') as f:
        json.dump(pbs, f)


def clear_level_entities():
    global finish_line
    for lst in (cars, coins_list, helicopters, launch_points,
                charging_drones, shooting_drones, drone_projectiles):
        lst.clear()
    finish_line = None
