"""
All UI: HUD, main menu, level select, settings, pause, death, level complete.

Immediate-mode style: each screen is a list of text items and buttons, built
by a show_* function and drawn / clicked through draw() and handle_event().
"""
import pygame

import state
from config import SCREEN_W, SCREEN_H
from level_data import LEVELS

CX = SCREEN_W // 2
CY = SCREEN_H // 2

ORANGE = (255, 140, 40)
CYAN   = (0, 255, 255)
YELLOW = (255, 230, 0)
GOLD   = (255, 200, 0)
LIME   = (50, 255, 50)
RED    = (255, 60, 60)
GREY   = (160, 160, 160)
LIGHT  = (210, 210, 210)
WHITE  = (255, 255, 255)

current = None        # the Screen being shown, or None


# ── Helpers ────────────────────────────────────────────────────────────────
def _fmt(t):
    if t is None:
        return '--:--.--'
    mins = int(t) // 60
    secs = t % 60
    return f'{mins}:{secs:05.2f}' if mins > 0 else f'{secs:.2f}'


_fonts = {}


def _font(size):
    f = _fonts.get(size)
    if f is None:
        f = _fonts[size] = pygame.font.Font(None, size)
    return f


def draw_text(surf, text, x, y, size=36, colour=WHITE, anchor='center'):
    img  = _font(size).render(text, True, colour)
    rect = img.get_rect()
    setattr(rect, anchor, (x, y))
    surf.blit(img, rect)


class Button:
    def __init__(self, label, cx, cy, w, h, on_click):
        self.label    = label
        self.rect     = pygame.Rect(0, 0, w, h)
        self.rect.center = (cx, cy)
        self.on_click = on_click

    def draw(self, surf, mouse):
        hover = self.rect.collidepoint(mouse)
        pygame.draw.rect(surf, (90, 90, 100) if hover else (55, 55, 65), self.rect, border_radius=6)
        pygame.draw.rect(surf, (150, 150, 160), self.rect, 2, border_radius=6)
        draw_text(surf, self.label, *self.rect.center, size=34)


class Screen:
    def __init__(self, backdrop=None, back=None):
        self.items    = []      # (text, x, y, size, colour)
        self.buttons  = []
        self.backdrop = backdrop    # (w, h, alpha) panel, or None for none
        self.back     = back        # called on Escape

    def text(self, s, x, y, size=36, colour=WHITE):
        self.items.append((s, x, y, size, colour))

    def button(self, label, cx, cy, w, h, fn):
        self.buttons.append(Button(label, cx, cy, w, h, fn))


def show(screen):
    global current
    current = screen


def close():
    global current
    current = None


def draw(surf):
    if current is None:
        return
    if current.backdrop:
        w, h, alpha = current.backdrop
        panel = pygame.Surface((w, h), pygame.SRCALPHA)
        panel.fill((0, 0, 0, alpha))
        surf.blit(panel, panel.get_rect(center=(CX, CY)))
    for s, x, y, size, colour in current.items:
        draw_text(surf, s, x, y, size, colour)
    mouse = pygame.mouse.get_pos()
    for b in current.buttons:
        b.draw(surf, mouse)


def handle_event(event):
    """Returns True if the event was consumed by the UI."""
    if current is None:
        return False
    if event.type == pygame.MOUSEBUTTONDOWN and event.button == 1:
        for b in list(current.buttons):
            if b.rect.collidepoint(event.pos):
                b.on_click()
                return True
        return True
    if event.type == pygame.KEYDOWN and event.key == pygame.K_ESCAPE and current.back:
        current.back()
        return True
    return False


# ── HUD ────────────────────────────────────────────────────────────────────
def draw_hud(surf):
    lvl  = LEVELS[state.current_level - 1]
    pb   = state.pbs.get(state.current_level)
    goal = lvl.get('baseline_time')

    draw_text(surf, _fmt(state.level_timer), CX, 14, 84, WHITE, 'midtop')
    draw_text(surf, lvl['name'], 20, 18, 36, ORANGE, 'topleft')
    draw_text(surf, f'PB: {_fmt(pb)}', SCREEN_W - 20, 18, 34, CYAN, 'topright')
    draw_text(surf, f'GOAL: {_fmt(goal)}', SCREEN_W - 20, 50, 34, YELLOW, 'topright')

    p = state.player
    if p.parry_active:
        text, col = 'PARRY: ACTIVE', CYAN
    elif p.parry_cooldown > 0:
        text, col = f'PARRY: {p.parry_cooldown:.1f}s', GREY
    else:
        text, col = 'PARRY: READY', LIME
    draw_text(surf, text, 20, SCREEN_H - 18, 32, col, 'bottomleft')


# ── Main menu ──────────────────────────────────────────────────────────────
def show_main_menu():
    state.in_level     = False
    state.game_running = False
    state.paused       = False

    s = Screen(backdrop=(SCREEN_W, SCREEN_H, 200))
    s.text('SPAGHETTI BANDIT', CX, 130, 130, ORANGE)
    s.text('A/D - Move   |   S - Duck   |   Space - Jump', CX, 260, 34, GREY)
    s.text('Shift - Grapple   |   F - Parry   |   R - Restart', CX, 300, 34, GREY)
    s.button('Play',     CX, 380, 300, 70, show_level_select)
    s.button('Settings', CX, 470, 300, 70, lambda: show_settings(back_fn=show_main_menu))
    s.button('Quit',     CX, 560, 300, 70, _quit)
    show(s)


def _quit():
    pygame.event.post(pygame.event.Event(pygame.QUIT))


# ── Level select ───────────────────────────────────────────────────────────
def show_level_select():
    state.in_level = False

    s = Screen(backdrop=(SCREEN_W, SCREEN_H, 200), back=show_main_menu)
    s.text('SELECT LEVEL', CX, 90, 90, ORANGE)

    cols   = 3
    col_xs = [CX - 400, CX, CX + 400]
    row_ys = [260, 460]

    for idx, lvl in enumerate(LEVELS):
        lid  = lvl['id']
        col  = idx % cols
        row  = idx // cols
        cx   = col_xs[col]
        cy   = row_ys[row] if row < len(row_ys) else row_ys[-1] + (row - len(row_ys) + 1) * 200

        def _play(level_id=lid):
            from game import start_game
            start_game(level_id)

        s.button(f'{lid}. {lvl["name"]}', cx, cy, 340, 70, _play)
        s.text(f'GOAL {_fmt(lvl.get("baseline_time"))}', cx, cy + 56, 28, YELLOW)
        s.text(f'PB  {_fmt(state.pbs.get(lid))}',        cx, cy + 86, 28, CYAN)

    s.button('Back', CX, SCREEN_H - 60, 260, 64, show_main_menu)
    show(s)


# ── Settings ───────────────────────────────────────────────────────────────
def show_settings(back_fn=None):
    def _back():
        if back_fn:
            back_fn()
        else:
            close()

    def _fullscreen():
        pygame.display.toggle_fullscreen()

    def _hitboxes():
        state.show_hitboxes = not state.show_hitboxes
        show_settings(back_fn)       # rebuild so the label updates

    s = Screen(backdrop=(700, 620, 235), back=_back)
    s.text('Settings', CX, CY - 230, 80)
    s.text('Display', CX, CY - 150, 38, LIGHT)
    s.button('Toggle Fullscreen (F11)', CX, CY - 80, 440, 66, _fullscreen)
    s.text('Debug', CX, CY + 10, 38, LIGHT)
    s.button(f'Show hitboxes (F3): {"ON" if state.show_hitboxes else "OFF"}',
             CX, CY + 80, 440, 66, _hitboxes)
    s.button('Back', CX, CY + 220, 300, 66, _back)
    show(s)


# ── Pause ──────────────────────────────────────────────────────────────────
def show_pause():
    state.paused = True

    def _resume():
        state.paused = False
        close()

    def _restart():
        from game import restart_level
        state.paused = False
        restart_level()

    def _to_menu():
        show_main_menu()

    s = Screen(backdrop=(520, 560, 180), back=_resume)
    s.text('PAUSED', CX, CY - 210, 100)
    s.button('Resume',    CX, CY - 100, 330, 72, _resume)
    s.button('Restart',   CX, CY - 10,  330, 72, _restart)
    s.button('Settings',  CX, CY + 80,  330, 72, lambda: show_settings(back_fn=show_pause))
    s.button('Main Menu', CX, CY + 170, 330, 72, _to_menu)
    show(s)


# ── Death screen ───────────────────────────────────────────────────────────
def show_death_screen():
    from game import restart_level
    lvl  = LEVELS[state.current_level - 1]
    goal = lvl.get('baseline_time')

    s = Screen(backdrop=(540, 430, 210))
    s.text('DEAD', CX, CY - 150, 150, RED)
    s.text(lvl['name'], CX, CY - 70, 44, ORANGE)
    s.text(f'Time: {_fmt(state.level_timer)}', CX, CY - 20, 52)
    if goal is not None:
        delta = state.level_timer - goal
        sign  = '+' if delta >= 0 else ''
        s.text(f'Goal: {_fmt(goal)}  ({sign}{delta:.2f}s)', CX, CY + 30, 34,
               LIME if delta < 0 else RED)
    s.button('Restart (R)', CX, CY + 100, 300, 66, restart_level)
    s.button('Main Menu',   CX, CY + 175, 300, 66, show_main_menu)
    show(s)


# ── Level complete ─────────────────────────────────────────────────────────
def show_level_complete(run_time, pb_time, is_new_pb, level_id):
    from game import start_game, restart_level
    lvl  = LEVELS[level_id - 1]
    goal = lvl.get('baseline_time')

    s = Screen(backdrop=(660, 560, 215))
    s.text('LEVEL CLEAR', CX, CY - 220, 110, GOLD)
    s.text(lvl['name'], CX, CY - 150, 44, ORANGE)
    s.text('TIME', CX, CY - 100, 32, LIGHT)
    s.text(_fmt(run_time), CX, CY - 55, 90)

    if goal is not None:
        delta = run_time - goal
        sign  = '+' if delta >= 0 else ''
        tag   = 'GOAL BEATEN!' if delta < 0 else 'goal missed'
        s.text(f'Goal: {_fmt(goal)}   {sign}{delta:.2f}s  {tag}', CX, CY + 5, 32,
               LIME if delta < 0 else RED)

    if is_new_pb:
        s.text('NEW RECORD!', CX, CY + 60, 60, YELLOW)
    else:
        s.text(f'PB  {_fmt(pb_time)}', CX, CY + 60, 42, CYAN)

    if level_id < len(LEVELS):
        s.button('Next Level', CX - 200, CY + 160, 190, 66, lambda: start_game(level_id + 1))
        s.button('Retry (R)',  CX,       CY + 160, 190, 66, restart_level)
        s.button('Menu',       CX + 200, CY + 160, 190, 66, show_main_menu)
    else:
        s.text('YOU WIN!', CX, CY + 120, 64, GOLD)
        s.button('Retry (R)',  CX - 140, CY + 200, 230, 66, restart_level)
        s.button('Main Menu',  CX + 140, CY + 200, 230, 66, show_main_menu)
    show(s)
