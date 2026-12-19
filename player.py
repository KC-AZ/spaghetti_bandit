"""
Player: movement, jump, grapple swing, animation, collision.
Controls: A/D = walk, S = duck, Space = jump, Shift = grapple, F = parry

The physics is a straight port of the old Ursina version; only rendering,
input and collision plumbing changed.
"""
import math

import pygame

import render
import state
from config import Config, GROUND_Y, GRAPPLE_RANGE, PLAYER_HIT_W, PPU

SPRITE_W = 3.0      # drawn sprite width in world units
STAND_H  = 3.0      # standing sprite / hitbox height
DUCK_H   = 1.5


class Input:
    """Held-key snapshot for one frame."""
    walk = 0         # -1 left, 0 none, +1 right
    duck = False


# ── Sprite sheets ──────────────────────────────────────────────────────────
_SHEETS = {          # name: (file, frame count)
    'idle':    ('idle.png', 10),
    'running': ('run.png',   8),
    'jumping': ('jump.png',  6),
}
_FRAME_FRAC = 0.9    # use the central 90% of each cell (trims bleed from neighbours)
_frames = {}         # anim -> [Surface]
_tinted = {}         # (anim, frame, flip, duck, tint) -> Surface


def load_sprites():
    _frames.clear()
    _tinted.clear()
    for anim, (fname, n) in _SHEETS.items():
        sheet = pygame.image.load(render.asset(fname)).convert_alpha()
        cell  = sheet.get_width() / n
        pad   = cell * (1 - _FRAME_FRAC) / 2
        w     = int(cell * _FRAME_FRAC)
        _frames[anim] = [
            sheet.subsurface(pygame.Rect(round(i * cell + pad), 0, w, sheet.get_height())).copy()
            for i in range(n)
        ]


def _sprite(anim, frame, flip, duck, tint):
    key = (anim, frame, flip, duck, tint)
    surf = _tinted.get(key)
    if surf is None:
        src  = _frames[anim][frame]
        size = (round(SPRITE_W * PPU), round((DUCK_H if duck else STAND_H) * PPU))
        surf = pygame.transform.scale(src, size)      # nearest-neighbour keeps pixel art crisp
        if flip:
            surf = pygame.transform.flip(surf, True, False)
        if tint != (255, 255, 255):
            surf.fill(tint + (255,), special_flags=pygame.BLEND_RGBA_MULT)
        _tinted[key] = surf
    return surf


class Player:
    name = 'player'

    def __init__(self):
        self.x = 0.0
        self.y = GROUND_Y + 2.0
        self.scale_y = STAND_H

        # Animation
        self.anim_state    = 'idle'
        self.current_frame = 0
        self.anim_timer    = 0.0
        self.anim_speed    = 0.09
        self.tint          = (255, 255, 255)

        # Physics
        self.vel_x           = 0.0
        self.vel_y           = 0.0
        self.face_dir        = 1       # 1 = right, -1 = left
        self.on_ground       = False
        self.ducking         = False
        self.alive           = True
        self.jumps_remaining = 2
        self.jump_buffer     = 0.0
        self.coyote_timer    = 0.0

        # Grapple
        self.grappling         = False
        self.grapple_anchor    = None
        self.rope_length       = 0.0
        self.rope_taut         = False
        self.swing_angle       = 0.0
        self.angular_vel       = 0.0
        self.entry_vel_x       = 0.0
        self.min_swing_y       = 0.0
        self.grapple_is_launch = False
        self.launch_dir        = (1.0, 0.0)   # normalised (dx, dy) toward anchor

        # Parry
        self.parry_active   = False
        self.parry_timer    = 0.0
        self.parry_cooldown = 0.0

    # ── Geometry ───────────────────────────────────────────────────────────
    @property
    def hit_w(self):
        return PLAYER_HIT_W

    def _floor(self):
        return GROUND_Y + 0.5 + self.scale_y / 2

    def reset(self):
        """Put the player back at the start line, ready to run."""
        self.scale_y   = STAND_H
        self.x         = 0.0
        self.y         = self._floor()
        self.vel_x     = 0.0
        self.vel_y     = 0.0
        self.on_ground = True
        self.ducking   = False
        self.face_dir  = 1
        self.alive     = True
        self.grappling         = False
        self.grapple_anchor    = None
        self.grapple_is_launch = False
        self.rope_taut         = False
        self.jumps_remaining   = 2
        self.jump_buffer       = 0.0
        self.coyote_timer      = 0.0
        self.parry_active      = False
        self.parry_timer       = 0.0
        self.parry_cooldown    = 0.0
        self.tint              = (255, 255, 255)
        self.anim_state        = 'idle'
        self.current_frame     = 0
        self.anim_timer        = 0.0

    # ── Animation ──────────────────────────────────────────────────────────
    def _set_anim(self, anim):
        if anim == self.anim_state:
            return
        self.anim_state    = anim
        self.current_frame = 0
        self.anim_timer    = 0.0

    # ── Parry ──────────────────────────────────────────────────────────────
    def do_parry(self):
        if self.parry_cooldown > 0 or not state.game_running or state.paused:
            return
        self.parry_active   = True
        self.parry_timer    = 1.5
        self.parry_cooldown = 3.0

    def _update_parry(self, dt):
        if self.parry_cooldown > 0:
            self.parry_cooldown = max(0.0, self.parry_cooldown - dt)
        if self.parry_active:
            self.tint = (0, 255, 255)
            self.parry_timer -= dt
            if self.parry_timer <= 0:
                self.parry_active = False
            else:
                for proj in list(state.drone_projectiles):
                    if math.hypot(self.x - proj.x, self.y - proj.y) < 4:
                        proj.reflect()
        elif self.parry_cooldown > 0:
            self.tint = (160, 160, 160)     # grey = on cooldown
        else:
            self.tint = (255, 255, 255)     # white = ready

    # ── Jump ───────────────────────────────────────────────────────────────
    def _execute_jump(self, bhop=False):
        self.vel_y = Config.DOUBLE_JUMP_FORCE if self.jumps_remaining == 1 else Config.JUMP_FORCE
        self.jumps_remaining -= 1
        if bhop:
            boost      = Config.BHOP_BOOST * (1.0 - self.vel_x / Config.BHOP_MAX_VEL_X)
            self.vel_x = min(self.vel_x + max(boost, 0.0), Config.BHOP_MAX_VEL_X)
        self._set_anim('jumping')
        state.audio.play('jump')

    def do_jump(self):
        if self.grappling:
            return
        if not self.on_ground:
            self.jump_buffer = Config.BHOP_BUFFER
        if self.jumps_remaining > 0:
            self._execute_jump()

    # ── Duck ───────────────────────────────────────────────────────────────
    def _handle_duck(self, inp):
        want_duck = inp.duck and self.on_ground and not self.grappling
        if want_duck == self.ducking:
            return
        self.ducking  = want_duck
        self.scale_y  = DUCK_H if self.ducking else STAND_H
        if self.on_ground:
            self.y = self._floor()

    # ── Grapple ────────────────────────────────────────────────────────────
    def start_grapple(self):
        if self.grappling:
            return
        best, best_d = None, GRAPPLE_RANGE
        for ent in state.helicopters + state.launch_points:
            if not ent.enabled:
                continue
            if ent.x <= self.x:
                continue
            d = math.hypot(self.x - ent.x, self.y - ent.y)
            if d < best_d:
                best_d, best = d, ent
        if best is None:
            return
        self.grapple_anchor    = best
        self.rope_length       = min(best_d, Config.GRAPPLE_SLACK_MAX)
        self.grappling         = True
        self.grapple_is_launch = best.name == 'launch_point'
        if self.grapple_is_launch:
            dx = best.x - self.x
            dy = best.y - self.y
            mag = math.hypot(dx, dy) or 1.0
            self.launch_dir = (dx / mag, dy / mag)

        if self.on_ground and self.grapple_is_launch:
            # Launch from ground: fire immediately in grapple direction
            self.vel_x     = self.launch_dir[0] * Config.LAUNCH_SPEED
            self.vel_y     = self.launch_dir[1] * Config.LAUNCH_SPEED
            self.grappling = False
            self.grapple_is_launch = False
            self.grapple_anchor    = None
        elif self.grapple_is_launch:
            # Launch from air: go taut immediately at full rope length so the fast
            # reel-in drags the player to the anchor, then fires the launch
            self.rope_length = best_d
            dx_snap = self.x - best.x
            dy_snap = self.y - best.y
            self.swing_angle = math.atan2(dy_snap, dx_snap)
            self.angular_vel = 0.0
            self.entry_vel_x = self.vel_x
            self.min_swing_y = self.y
            self.vel_x       = 0.0
            self.vel_y       = 0.0
            self.rope_taut   = True
        elif self.on_ground:
            # Skip slack phase when standing — go taut immediately so the pendulum
            # repositions the player above the floor before the ground clamp fires
            dx = self.x - best.x
            dy = self.y - best.y
            self.rope_length = best_d
            self.swing_angle = math.atan2(dy, dx)
            tang_vel   = (self.vel_x * (-math.sin(self.swing_angle)) +
                          self.vel_y *   math.cos(self.swing_angle))
            radial_vel = (self.vel_x *   math.cos(self.swing_angle) +
                          self.vel_y *   math.sin(self.swing_angle))
            tang_vel  += max(0.0, -radial_vel) * 0.4
            self.angular_vel = tang_vel / max(best_d, 0.5)
            self.entry_vel_x = self.vel_x
            self.min_swing_y = self.y
            self.vel_x       = 0.0
            self.vel_y       = 0.0
            self.rope_taut   = True
            # Nudge above floor so the ground clamp doesn't release us this frame
            self.y = max(self.y, self._floor() + 0.15)
        else:
            self.rope_taut = False   # rope starts slack; vel_x/vel_y untouched

        state.audio.play('grapple')

    def release_grapple(self):
        if not self.grappling:
            return
        if self.rope_taut:
            tang_speed  = self.angular_vel * self.rope_length
            swing_vel_x = tang_speed * (-math.sin(self.swing_angle))
            swing_vel_y = tang_speed *   math.cos(self.swing_angle)
            past_lowest = self.y > self.min_swing_y + 2.0
            if not past_lowest:
                self.vel_x = max(swing_vel_x, self.entry_vel_x)
            else:
                self.vel_x = swing_vel_x
            self.vel_y = swing_vel_y
        # if still slack, vel_x/vel_y are already correct from free flight
        self.grappling         = False
        self.rope_taut         = False
        self.grapple_anchor    = None
        self.grapple_is_launch = False

    # ── Update ─────────────────────────────────────────────────────────────
    def update(self, dt, inp):
        if not self.alive:
            return

        self._handle_duck(inp)

        if self.grappling:
            self._swing_update(dt)
        else:
            self._gravity_update(dt, inp)

        # Ground clamp
        floor = self._floor()
        if self.y <= floor:
            self.y               = floor
            self.vel_y           = 0.0
            self.on_ground       = True
            self.jumps_remaining = 2
            self.coyote_timer    = Config.COYOTE_TIME
            if self.grappling and self.rope_taut:
                self.release_grapple()
            elif self.jump_buffer > 0:
                self.jump_buffer = 0.0
                self._execute_jump(bhop=True)
        else:
            self.on_ground    = False
            self.coyote_timer = max(0.0, self.coyote_timer - dt)
            self.jump_buffer  = max(0.0, self.jump_buffer  - dt)
            if self.coyote_timer > 0 and self.jump_buffer > 0 and not self.grappling:
                self.jump_buffer  = 0.0
                self.coyote_timer = 0.0
                self._execute_jump(bhop=True)

        self._update_parry(dt)
        self._check_hits()

        # Animation
        walk_input = inp.walk if not self.grappling else 0
        if self.grappling or not self.on_ground:
            anim = 'jumping'
        elif abs(walk_input) > 0 or self.vel_x > 0.5:
            anim = 'running'
        else:
            anim = 'idle'
        self._set_anim(anim)

        self.anim_timer += dt
        if self.anim_timer >= self.anim_speed:
            self.current_frame = (self.current_frame + 1) % len(_frames[self.anim_state])
            self.anim_timer   -= self.anim_speed

    def _gravity_update(self, dt, inp):
        self.vel_y -= Config.GRAVITY * dt
        if self.vel_y < 0:
            self.vel_y -= Config.GRAVITY * (Config.FALL_MULT - 1) * dt
        self.y += self.vel_y * dt

        # Horizontal: walk input + bhop momentum
        walk_input = inp.walk
        speed      = Config.DUCK_SPEED if self.ducking else Config.WALK_SPEED
        self.x    += walk_input * speed * dt

        # Update facing direction from walk input
        if walk_input > 0:
            self.face_dir = 1
        elif walk_input < 0:
            self.face_dir = -1

        # Bhop momentum drag
        drag       = Config.GROUND_FRICTION if self.on_ground else Config.GRAPPLE_X_DRAG
        self.vel_x = max(0.0, self.vel_x - self.vel_x * drag * dt)
        self.x    += self.vel_x * dt

    def _swing_update(self, dt):
        anchor = self.grapple_anchor
        if not anchor or not anchor.enabled:
            self.release_grapple()
            return

        if not self.rope_taut:
            # Slack phase: free flight under gravity — velocity fully preserved
            self.vel_y -= Config.GRAVITY * dt
            if self.vel_y < 0:
                self.vel_y -= Config.GRAVITY * (Config.FALL_MULT - 1) * dt
            self.x += self.vel_x * dt
            self.y += self.vel_y * dt
            self.vel_x = max(0.0, self.vel_x - self.vel_x * Config.GRAPPLE_X_DRAG * dt)

            dx = self.x - anchor.x
            dy = self.y - anchor.y
            dist = math.hypot(dx, dy)
            if dist >= self.rope_length:
                # Rope snaps taut — convert velocity to angular now
                self.rope_length = dist
                self.swing_angle = math.atan2(dy, dx)
                tang_vel   = (self.vel_x * (-math.sin(self.swing_angle)) +
                              self.vel_y *   math.cos(self.swing_angle))
                radial_vel = (self.vel_x *   math.cos(self.swing_angle) +
                              self.vel_y *   math.sin(self.swing_angle))
                # Redirect 40% of any outward radial speed into the swing
                tang_vel  += max(0.0, -radial_vel) * 0.4
                self.angular_vel = tang_vel / max(self.rope_length, 0.5)
                self.entry_vel_x = self.vel_x
                self.min_swing_y = self.y
                self.vel_x       = 0.0
                self.vel_y       = 0.0
                self.rope_taut   = True
            return

        # Taut — launch point: fast reel-in, fire when player reaches anchor
        if self.grapple_is_launch:
            self.rope_length = max(Config.LAUNCH_TRIGGER_DIST,
                                   self.rope_length - Config.LAUNCH_REEL_SPEED * dt)
            self.x = anchor.x + self.rope_length * math.cos(self.swing_angle)
            self.y = anchor.y + self.rope_length * math.sin(self.swing_angle)
            if self.rope_length <= Config.LAUNCH_TRIGGER_DIST:
                self.vel_x = self.launch_dir[0] * Config.LAUNCH_SPEED
                self.vel_y = self.launch_dir[1] * Config.LAUNCH_SPEED
                self.release_grapple()
            return

        # Taut pendulum physics — reel in unless already close to the helicopter
        if self.rope_length > Config.GRAPPLE_REEL_MIN_LENGTH:
            old_L            = self.rope_length
            self.rope_length = max(Config.GRAPPLE_REEL_MIN_LENGTH,
                                   self.rope_length - Config.GRAPPLE_REEL_SPEED * dt)
            self.angular_vel *= old_L / self.rope_length

        self.min_swing_y = min(self.min_swing_y, self.y)

        alpha = -(Config.GRAVITY * Config.GRAPPLE_SWING_MULT / self.rope_length) * \
                math.sin(self.swing_angle + math.pi / 2)
        # 0.999 per tick was tuned at ~60 fps; keep the same decay per second
        self.angular_vel  = self.angular_vel * (0.999 ** (dt * 60)) + alpha * dt
        self.swing_angle += self.angular_vel * dt
        self.x = anchor.x + self.rope_length * math.cos(self.swing_angle)
        self.y = anchor.y + self.rope_length * math.sin(self.swing_angle)

    # ── Collisions ─────────────────────────────────────────────────────────
    def _check_hits(self):
        w, h = self.hit_w, self.scale_y

        for car in state.cars:
            if not car.overlaps(self.x, self.y, w, h):
                continue
            car_top = car.y + car.h / 2
            if self.vel_y <= 0 and self.y - self.scale_y / 2 >= car_top - 0.4:
                self.y               = car_top + self.scale_y / 2
                self.vel_y           = 0.0
                self.on_ground       = True
                self.jumps_remaining = 2
            else:
                state.on_death()
                return

        for proj in list(state.drone_projectiles):
            if proj.overlaps(self.x, self.y, w, h) and not self.parry_active:
                state.on_death()
                return

        for drone in state.charging_drones:
            if drone.drone_state != 'waiting' and drone.overlaps(self.x, self.y, w, h):
                state.on_death()
                return

        for coin in list(state.coins_list):
            if coin.overlaps(self.x, self.y, w, h):
                state.on_coin(coin)

    # ── Drawing ────────────────────────────────────────────────────────────
    def draw(self, surf):
        if self.grappling and self.grapple_anchor:
            ax, ay = self.grapple_anchor.x, self.grapple_anchor.y
            pygame.draw.line(surf, (60, 35, 10),
                             (render.sx(self.x), render.sy(self.y)),
                             (render.sx(ax), render.sy(ay)), max(2, round(0.3 * PPU)))

        sprite = _sprite(self.anim_state, self.current_frame, self.face_dir < 0,
                         self.ducking, self.tint)
        surf.blit(sprite, render.world_rect(self.x, self.y, SPRITE_W, self.scale_y))

        if state.show_hitboxes:
            pygame.draw.rect(surf, (0, 255, 0),
                             render.world_rect(self.x, self.y, self.hit_w, self.scale_y), 2)
