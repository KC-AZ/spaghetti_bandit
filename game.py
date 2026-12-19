"""
Entry point: game loop, level loading, input, camera.
Run with: python game.py
"""
import sys

import pygame

import render
import state
import ui
from audio import AudioManager
from config import (SCREEN_W, SCREEN_H, GROUND_Y, CAMERA_OFFSET, PHYSICS_DT,
                    SPAWN_CARS)
from enemies import ChargingDrone, ShootingDrone
from entity import Entity
from level_data import LEVELS
from obstacles import Car, Coin, Helicopter, LaunchPoint
from player import Player, Input, load_sprites

DEFAULT_SKY    = (135, 206, 235)
DEFAULT_GROUND = (80, 180, 80)

inp = Input()      # held-key snapshot, refreshed once per rendered frame


# ── Death / coin / level complete ──────────────────────────────────────────
def trigger_death():
    if not state.game_running:
        return
    state.game_running = False
    state.audio.play('death')
    state.player.alive = False
    ui.show_death_screen()


def collect_coin(coin):
    state.num_coins += 1
    if coin in state.coins_list:
        state.coins_list.remove(coin)
    state.audio.play('coin')


def complete_level():
    if not state.game_running or state.level_complete:
        return
    state.level_complete = True
    state.game_running   = False

    lvl_id = state.current_level
    t      = state.level_timer
    old_pb = state.pbs.get(lvl_id)
    is_pb  = old_pb is None or t < old_pb
    if is_pb:
        state.pbs[lvl_id] = t
        state.save_pbs()

    state.audio.play('coin')
    ui.show_level_complete(t, state.pbs.get(lvl_id), is_pb, lvl_id)


# ── Level management ───────────────────────────────────────────────────────
def load_level(level_id):
    state.clear_level_entities()
    ui.close()

    level = LEVELS[level_id - 1]
    state.current_level  = level_id
    state.level_timer    = 0.0
    state.timer_started  = False
    state.level_complete = False
    state.num_coins      = 0
    state.paused         = False

    if SPAWN_CARS:
        for c in level.get('cars', []):
            state.cars.append(Car(c['x']))
    for h in level.get('helicopters', []):
        state.helicopters.append(Helicopter(h['x'], h['y']))
    for lp in level.get('launch_points', []):
        state.launch_points.append(LaunchPoint(lp['x'], lp['y']))
    for d in level.get('charging_drones', []):
        state.charging_drones.append(ChargingDrone(d['x'], d['y']))
    for d in level.get('shooting_drones', []):
        state.shooting_drones.append(ShootingDrone(d['x'], d['y']))
    for c in level.get('coins', []):
        state.coins_list.append(Coin(c['x'], c['y']))

    # Finish line — tall gold stripe at the end of the level
    state.finish_line = Entity(level['length'], GROUND_Y + 12, 1.0, 24)

    state.player.reset()
    render.set_camera(state.player.x + CAMERA_OFFSET)

    state.in_level     = True
    state.game_running = True


def start_game(level_id=1):
    load_level(level_id)
    state.audio.play_music()


def restart_level():
    load_level(state.current_level)


# ── Simulation ─────────────────────────────────────────────────────────────
def step(dt):
    """Advance the world by one fixed physics tick."""
    if state.paused or not state.game_running:
        return

    if state.timer_started:
        state.level_timer += dt

    p = state.player
    p.update(dt, inp)
    if not state.game_running:      # died this tick
        return

    for lst in (state.coins_list, state.helicopters, state.launch_points,
                state.charging_drones, state.shooting_drones,
                state.drone_projectiles):
        for ent in list(lst):
            ent.update(dt)

    # Finish line — a simple x check is reliable in 2D
    fl = state.finish_line
    if fl and p.x >= fl.x - fl.w / 2:
        complete_level()
        return

    render.set_camera(p.x + CAMERA_OFFSET)


# ── Drawing ────────────────────────────────────────────────────────────────
def draw_world(surf):
    level  = LEVELS[state.current_level - 1] if state.in_level else None
    sky    = level['sky_color']    if level else DEFAULT_SKY
    ground = level['ground_color'] if level else DEFAULT_GROUND

    surf.fill(sky)
    render.draw_backgrounds(surf)
    ground_top = round(render.sy(GROUND_Y + 0.5))
    pygame.draw.rect(surf, ground, (0, ground_top, SCREEN_W, SCREEN_H - ground_top))

    if not state.in_level:
        return

    fl = state.finish_line
    if fl:
        pygame.draw.rect(surf, (255, 215, 0), render.world_rect(fl.x, fl.y, fl.w, fl.h))

    for lst in (state.coins_list, state.cars, state.helicopters, state.launch_points,
                state.shooting_drones, state.charging_drones, state.drone_projectiles):
        for ent in lst:
            ent.draw(surf)
    state.player.draw(surf)

    if state.show_hitboxes:
        for lst in (state.cars, state.charging_drones, state.drone_projectiles, state.coins_list):
            for ent in lst:
                pygame.draw.rect(surf, (255, 0, 0),
                                 render.world_rect(ent.x, ent.y, ent.w, ent.h), 1)


def draw(surf):
    draw_world(surf)
    if state.in_level and state.game_running:
        ui.draw_hud(surf)
    ui.draw(surf)


# ── Input ──────────────────────────────────────────────────────────────────
_SHIFTS = (pygame.K_LSHIFT, pygame.K_RSHIFT)
_TIMER_KEYS = (pygame.K_SPACE, pygame.K_LSHIFT, pygame.K_RSHIFT,
               pygame.K_a, pygame.K_d, pygame.K_s)


def handle_event(e):
    """Returns False when the game should quit."""
    if e.type == pygame.QUIT:
        return False

    if ui.handle_event(e):
        return True

    if e.type == pygame.KEYUP and e.key in _SHIFTS and state.player:
        state.player.release_grapple()

    if e.type != pygame.KEYDOWN:
        return True
    k       = e.key
    playing = state.game_running and not state.paused

    if k == pygame.K_ESCAPE and playing:
        ui.show_pause()
        return True
    if k == pygame.K_F11:
        pygame.display.toggle_fullscreen()
    if k == pygame.K_F3:
        state.show_hitboxes = not state.show_hitboxes

    if playing:
        if not state.timer_started and k in _TIMER_KEYS:
            state.timer_started = True      # the clock starts on your first input
        if k == pygame.K_SPACE:
            state.player.do_jump()
        elif k in _SHIFTS:
            state.player.start_grapple()
        elif k == pygame.K_f:
            state.player.do_parry()

    # Quick restart — works mid-run, after dying and after clearing a level
    if k == pygame.K_r and state.in_level and not state.paused:
        restart_level()
    return True


def read_held_keys():
    keys = pygame.key.get_pressed()
    inp.walk = int(keys[pygame.K_d]) - int(keys[pygame.K_a])
    inp.duck = bool(keys[pygame.K_s])


# ── Setup ──────────────────────────────────────────────────────────────────
def init(surface_flags=pygame.SCALED | pygame.RESIZABLE):
    """Create the window, load assets and wire up shared state."""
    pygame.init()
    try:
        screen = pygame.display.set_mode((SCREEN_W, SCREEN_H), surface_flags, vsync=1)
    except pygame.error:
        screen = pygame.display.set_mode((SCREEN_W, SCREEN_H), surface_flags)
    pygame.display.set_caption('Spaghetti Bandit')

    render.load_backgrounds()
    load_sprites()

    state.audio    = AudioManager()
    state.player   = Player()
    state.on_death = trigger_death
    state.on_coin  = collect_coin
    state.load_pbs()
    return screen


def main():
    screen = init()
    ui.show_main_menu()

    clock = pygame.time.Clock()
    acc   = 0.0
    running = True
    while running:
        frame_dt = min(clock.tick(240) / 1000.0, 0.1)
        for e in pygame.event.get():
            if not handle_event(e):
                running = False
        read_held_keys()

        acc += frame_dt
        while acc >= PHYSICS_DT:
            step(PHYSICS_DT)
            acc -= PHYSICS_DT

        draw(screen)
        pygame.display.flip()

    pygame.quit()
    sys.exit()


if __name__ == '__main__':
    main()
