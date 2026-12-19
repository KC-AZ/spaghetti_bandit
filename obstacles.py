"""
Obstacles and grapple anchors: Car, Coin, Helicopter, LaunchPoint.
All are placed at explicit world positions (no auto-scrolling).
"""
import math
import random

import pygame

import render
import state
from config import GROUND_Y, GRAPPLE_RANGE
from entity import Entity


# ── Car ────────────────────────────────────────────────────────────────────
CAR_DEFS = [
    (1.8, 0.9, (140, 140, 220)),   # small
    (2.8, 1.2, (100, 190, 100)),   # medium
    (3.8, 1.5, (210, 150,  70)),   # large
    (5.2, 2.3, (210,  70,  70)),   # truck
]


class Car(Entity):
    name = 'car'

    def __init__(self, x):
        w, h, self.colour = random.choice(CAR_DEFS)
        super().__init__(x, GROUND_Y + 0.5 + h / 2, w, h)

    def draw(self, surf):
        if not render.on_screen(self.x, self.w / 2):
            return
        pygame.draw.rect(surf, self.colour, render.world_rect(self.x, self.y, self.w, self.h))
        for wx in (-0.28, 0.28):
            pygame.draw.rect(surf, (64, 64, 64), render.world_rect(
                self.x + wx * self.w, self.y - 0.42 * self.h, 0.14 * self.w, 0.2 * self.h))


# ── Coin ───────────────────────────────────────────────────────────────────
class Coin(Entity):
    name = 'coin'

    def __init__(self, x, y):
        super().__init__(x, y, 0.65, 0.65)
        self.base_y = y
        self.bob_t  = random.uniform(0, math.tau)

    def update(self, dt):
        self.bob_t += dt * 3
        self.y      = self.base_y + math.sin(self.bob_t) * 0.25

    def draw(self, surf):
        if not render.on_screen(self.x, self.w / 2):
            return
        render.draw_circle(surf, (255, 215, 0), self.x, self.y, self.w / 2)
        render.draw_circle(surf, (200, 150, 0), self.x, self.y, self.w / 2, 2)


# ── Grapple anchors share a timing-ring helper ─────────────────────────────
_ANCHOR_INNER_R = 0.2    # radius of the inner static dot
_ANCHOR_OUTER_MAX = 3.5  # radius of the outer ring when the player is far away
_ANCHOR_DETECT  = 50.0   # distance at which the outer ring is at its maximum size


class _Anchor(Entity):
    ring_colour = (255, 255, 255)
    bob_speed   = 3.0
    bob_amp     = 0.15

    def __init__(self, x, y, w, h):
        super().__init__(x, y, w, h)
        self.base_y = y
        self.bob_t  = 0.0
        self.ring_r = _ANCHOR_OUTER_MAX

    def update(self, dt):
        self.bob_t += dt * self.bob_speed
        self.y      = self.base_y + math.sin(self.bob_t) * self.bob_amp

        # Outer ring shrinks onto the inner dot as the player enters grapple range
        p = state.player
        dist = math.hypot(p.x - self.x, p.y - self.y)
        t = max(0.0, min(1.0, (dist - GRAPPLE_RANGE) / (_ANCHOR_DETECT - GRAPPLE_RANGE)))
        self.ring_r = _ANCHOR_INNER_R + t * (_ANCHOR_OUTER_MAX - _ANCHOR_INNER_R)

    def draw_rings(self, surf):
        render.draw_circle(surf, (255, 255, 255), self.x, self.y, _ANCHOR_INNER_R)
        render.draw_circle(surf, self.ring_colour, self.x, self.y, self.ring_r, 2)


# ── Helicopter ─────────────────────────────────────────────────────────────
class Helicopter(_Anchor):
    name = 'helicopter'

    def __init__(self, x, y):
        super().__init__(x, y, 3.0, 1.2)

    def draw(self, surf):
        if not render.on_screen(self.x, _ANCHOR_OUTER_MAX + self.w / 2):
            return
        pygame.draw.rect(surf, (90, 55, 25), render.world_rect(self.x, self.y, self.w, self.h))
        pygame.draw.rect(surf, (60, 60, 60),
                         render.world_rect(self.x, self.y + 0.55 * self.h, 1.3 * self.w, 0.1))
        self.draw_rings(surf)


# ── Launch Point ───────────────────────────────────────────────────────────
class LaunchPoint(_Anchor):
    name = 'launch_point'
    ring_colour = (255, 180, 50)
    bob_speed   = 2.0
    bob_amp     = 0.1

    def __init__(self, x, y):
        super().__init__(x, y, 2.0, 0.5)

    def draw(self, surf):
        if not render.on_screen(self.x, _ANCHOR_OUTER_MAX + self.w / 2):
            return
        pygame.draw.rect(surf, (220, 120, 20), render.world_rect(self.x, self.y, self.w, self.h))
        # Chevron pointing right — suggests launch direction
        pts = [(self.x - 0.25, self.y + 0.25), (self.x + 0.25, self.y), (self.x - 0.25, self.y - 0.25)]
        pygame.draw.polygon(surf, (255, 220, 50),
                            [(render.sx(px), render.sy(py)) for px, py in pts])
        self.draw_rings(surf)
