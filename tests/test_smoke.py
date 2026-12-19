"""Headless smoke tests: python -m pytest tests  (or: python tests/test_smoke.py)"""
import os
import sys

os.environ.setdefault('SDL_VIDEODRIVER', 'dummy')
os.environ.setdefault('SDL_AUDIODRIVER', 'dummy')
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))

import pygame

import game
import state
import ui
from config import PHYSICS_DT, GROUND_Y

screen = game.init(0)
state.PB_FILE = os.path.join(os.path.dirname(__file__), '_tmp_pbs.json')   # never touch real saves


def run(seconds, walk=0, duck=False):
    game.inp.walk, game.inp.duck = walk, duck
    for _ in range(round(seconds / PHYSICS_DT)):
        game.step(PHYSICS_DT)


def key(k):
    pygame.event.post(pygame.event.Event(pygame.KEYDOWN, key=k))
    for e in pygame.event.get():
        game.handle_event(e)


def test_all_levels_load_and_render():
    for lvl in game.LEVELS:
        game.start_game(lvl['id'])
        run(0.2)
        game.draw(screen)
        assert state.game_running


def test_bhop_builds_speed():
    game.start_game(1)
    p = state.player
    key(pygame.K_SPACE)             # start the timer + first jump
    peak = 0.0
    game.inp.walk = 1
    for _ in range(round(8 / PHYSICS_DT)):
        # a decent player taps jump just before touching down; the input buffer does the rest
        if not p.on_ground and p.vel_y < 0 and p.y - p._floor() < 2.0:
            key(pygame.K_SPACE)
        game.step(PHYSICS_DT)
        peak = max(peak, p.vel_x)
    assert 10.0 < peak <= 20.0, peak     # climbs towards the 20 cap, never beyond


def test_grapple_attaches_and_swings():
    game.start_game(6)
    p = state.player
    p.x, p.y, p.on_ground = 15.0, 0.0, False    # in the air, behind the first helicopter
    key(pygame.K_LSHIFT)
    assert p.grappling
    run(1.5)
    pygame.event.post(pygame.event.Event(pygame.KEYUP, key=pygame.K_LSHIFT))
    for e in pygame.event.get():
        game.handle_event(e)
    assert not p.grappling


def test_finish_saves_pb_and_death_restart():
    game.start_game(1)
    state.pbs.clear()
    state.timer_started = True
    state.level_timer = 5.0
    state.player.x = 10_000
    run(0.05)
    assert state.level_complete and abs(state.pbs[1] - 5.0) < 0.05
    key(pygame.K_r)                 # restart works from the clear screen
    assert state.game_running and state.player.x == 0.0
    game.trigger_death()
    assert not state.game_running
    key(pygame.K_r)                 # ...and from the death screen
    assert state.game_running


def test_parry_reflects_projectile_once():
    from enemies import DroneProjectile
    game.start_game(2)
    p = state.player
    pr = DroneProjectile(p.x + 2, p.y, -1, 0)
    p.do_parry()
    run(0.1)
    assert pr.reflected and pr.dx > 0


if __name__ == '__main__':
    for name, fn in list(globals().items()):
        if name.startswith('test_'):
            fn()
            print('ok', name)
    if os.path.exists(state.PB_FILE):
        os.remove(state.PB_FILE)
