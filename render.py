"""
Camera and drawing helpers. The view is a side-on orthographic camera:
world +x is right, world +y is up, camera y is fixed at 0.
"""
import math
import os
import sys

import pygame

from config import SCREEN_W, SCREEN_H, PPU, GROUND_Y

cam_x = 0.0


def base_dir():
    """Folder holding the assets (the PyInstaller bundle dir when frozen)."""
    if getattr(sys, 'frozen', False):
        return getattr(sys, '_MEIPASS', os.path.dirname(sys.executable))
    return os.path.dirname(os.path.abspath(__file__))


def asset(*parts):
    return os.path.join(base_dir(), *parts)


def set_camera(x):
    global cam_x
    cam_x = x


def sx(wx):
    return SCREEN_W / 2 + (wx - cam_x) * PPU


def sy(wy):
    return SCREEN_H / 2 - wy * PPU


def world_rect(cx, cy, w, h):
    """Screen rect for a world-space box given by centre and size."""
    left   = round(sx(cx - w / 2))
    right  = round(sx(cx + w / 2))
    top    = round(sy(cy + h / 2))
    bottom = round(sy(cy - h / 2))
    return pygame.Rect(left, top, max(1, right - left), max(1, bottom - top))


def on_screen(x, half_w=0.0, margin=4.0):
    return abs(x - cam_x) - half_w < SCREEN_W / (2 * PPU) + margin


# ── Parallax background ────────────────────────────────────────────────────
# (world width, world height, centre height above the ground line)
_BG_DEFS = [
    (400, 46, 21),
    (360, 38, 17),
    (320, 32, 15),
    (280, 28, 13),
    (240, 24, 10),
    (200, 20, 8),
]
_PARALLAX_STEP = 0.12      # layer i scrolls at (i + 1) * this fraction of the camera speed

_bg_layers = []            # [(surface, world_w, centre_y, speed)]


def load_backgrounds():
    _bg_layers.clear()
    for i, (w, h, y_off) in enumerate(_BG_DEFS):
        img = pygame.image.load(asset('assets', 'images', f'{i + 1}.png')).convert_alpha()
        img = pygame.transform.smoothscale(img, (w * PPU, h * PPU))
        _bg_layers.append((img, w, GROUND_Y + 0.5 + y_off, _PARALLAX_STEP * (i + 1)))


def draw_backgrounds(surf):
    half_view = SCREEN_W / (2 * PPU)
    for img, w, cy, speed in _bg_layers:
        scroll = cam_x * speed
        k0 = math.floor((scroll - half_view) / w)
        k1 = math.floor((scroll + half_view) / w)
        top = round(SCREEN_H / 2 - (cy + img.get_height() / PPU / 2) * PPU)
        for k in range(k0, k1 + 1):
            surf.blit(img, (round(SCREEN_W / 2 + (k * w - scroll) * PPU), top))


# ── Small shape helpers ────────────────────────────────────────────────────
def draw_circle(surf, colour, wx, wy, radius, width=0):
    pygame.draw.circle(surf, colour, (round(sx(wx)), round(sy(wy))),
                       max(1, round(radius * PPU)), width)
