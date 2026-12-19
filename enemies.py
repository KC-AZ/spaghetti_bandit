"""
Enemies: ChargingDrone, ShootingDrone, DroneProjectile.
Enemies are placed at world positions and activate when the player approaches.
"""
import math
import random

import pygame

import render
import state
from config import GROUND_Y
from entity import Entity


# ── Drone projectile ───────────────────────────────────────────────────────
class DroneProjectile(Entity):
    name = 'drone_projectile'

    def __init__(self, x, y, dx, dy):
        super().__init__(x, y, 0.45, 0.45)
        mag = math.hypot(dx, dy) or 1.0
        self.dx, self.dy = dx / mag, dy / mag
        self.speed     = 11
        self.reflected = False
        state.drone_projectiles.append(self)

    def reflect(self):
        """Send it back where it came from (parry). Only ever happens once."""
        if self.reflected:
            return
        self.reflected = True
        self.dx, self.dy = -self.dx, -self.dy

    def remove(self):
        if self in state.drone_projectiles:
            state.drone_projectiles.remove(self)

    def update(self, dt):
        self.x += self.dx * self.speed * dt
        self.y += self.dy * self.speed * dt
        # Despawn when well off-screen relative to the player
        if (self.x < state.player.x - 8 or
                self.x > state.player.x + 60 or
                self.y < GROUND_Y - 2):
            self.remove()

    def draw(self, surf):
        if not render.on_screen(self.x, self.w / 2):
            return
        r = render.world_rect(self.x, self.y, self.w, self.h)
        pygame.draw.rect(surf, (255, 60, 60) if self.reflected else (255, 230, 0), r)
        pygame.draw.rect(surf, (255, 140, 0), r, 2)


# ── Charging drone ─────────────────────────────────────────────────────────
class ChargingDrone(Entity):
    """
    Waits at its world position until the player is close, then repositions
    just off-screen right and swoops in at a fixed speed.
    """
    name = 'charging_drone'

    HOVER_CAM_OFFSET = 18   # units right of camera centre while hovering (near far-right edge)
    SWOOP_SPEED      = 35   # units/s — outruns any player bhop speed
    ACTIVATION_DIST  = 30

    def __init__(self, x, y):
        super().__init__(x, y, 1.6, 1.0)
        self.trigger_x      = x
        self.spawn_y        = y
        self.drone_state    = 'waiting'
        self.hover_timer    = 0.0
        self.swoop_timer    = 0.0
        self.hover_duration = random.uniform(1.5, 2.5)
        self.charge_speed   = 22.0
        self.ramp           = 0.0
        self.locked_y       = 0.0
        self.colour         = (0, 255, 255)

    def update(self, dt):
        p = state.player

        if self.drone_state == 'waiting':
            if p.x > self.trigger_x - self.ACTIVATION_DIST:
                # Start well off the right edge so the swoop-in is fully visible
                self.x = render.cam_x + 42
                self.y = self.spawn_y
                self.drone_state = 'swooping'
            return

        hover_x = render.cam_x + self.HOVER_CAM_OFFSET   # far-right anchor, follows the camera

        if self.drone_state == 'swooping':
            dx = hover_x - self.x
            dy = p.y - self.y
            d  = max(0.1, math.hypot(dx, dy))
            self.x += (dx / d) * self.SWOOP_SPEED * dt
            self.y += (dy / d) * self.SWOOP_SPEED * dt
            self.swoop_timer += dt
            if abs(self.x - hover_x) < 2.0 or self.swoop_timer > 4.0:
                self.drone_state = 'hovering'
                self.hover_timer = 0.0

        elif self.drone_state == 'hovering':
            # Lock to far-right edge of screen; smooth y to match player height
            self.x  = hover_x
            self.y += (p.y - self.y) * 6 * dt
            self.hover_timer += dt
            self.colour = (255, 0, 0) if int(self.hover_timer * 6) % 2 == 0 else (0, 255, 255)
            if self.hover_timer >= self.hover_duration:
                self.locked_y    = self.y
                self.drone_state = 'charging'
                self.ramp        = 0.0

        elif self.drone_state == 'charging':
            self.ramp = min(self.ramp + dt * 4, 1.0)
            self.x   -= self.charge_speed * self.ramp * dt
            self.y    = self.locked_y

        # Despawn when well behind the player
        if self.x + self.w / 2 < p.x - 15:
            if self in state.charging_drones:
                state.charging_drones.remove(self)

    def draw(self, surf):
        if self.drone_state == 'waiting' or not render.on_screen(self.x, self.w / 2):
            return
        pygame.draw.rect(surf, self.colour, render.world_rect(self.x, self.y, self.w, self.h))


# ── Ground shooter ─────────────────────────────────────────────────────────
class ShootingDrone(Entity):
    """
    Static ground enemy. Stands on the floor and fires at the player
    when they get within range. Kept as ShootingDrone for level-data compat.
    """
    name = 'shooting_drone'

    SCALE_W         = 0.9
    SCALE_H         = 1.6
    ACTIVATION_DIST = 35

    def __init__(self, x, y):   # y from level data is ignored — always on ground
        super().__init__(x, GROUND_Y + 0.5 + self.SCALE_H / 2, self.SCALE_W, self.SCALE_H)
        self.trigger_x      = x
        self.active         = False
        self.shoot_timer    = 0.0
        self.shoot_interval = random.uniform(1.5, 2.5)

    def update(self, dt):
        p = state.player

        if not self.active:
            if p.x > self.trigger_x - self.ACTIVATION_DIST:
                self.active = True
            return

        self.shoot_timer += dt
        if self.shoot_timer >= self.shoot_interval:
            self.shoot_timer = 0.0
            # Fire from upper body toward the player
            ox, oy = self.x, self.y + self.h * 0.25
            DroneProjectile(ox, oy, p.x - ox, p.y - oy)

        # Despawn once well behind the player
        if self.x < p.x - 20:
            if self in state.shooting_drones:
                state.shooting_drones.remove(self)

    def draw(self, surf):
        if not render.on_screen(self.x, self.w / 2):
            return
        pygame.draw.rect(surf, (200, 55, 55), render.world_rect(self.x, self.y, self.w, self.h))
