"""
Audio manager. Drop files into assets/audio/ and they are picked up:
  sfx:   jump, coin, death, grapple   (.wav / .ogg / .mp3)
  music: theme                        (.wav / .ogg / .mp3)
Missing files (or no audio device) are silently skipped.
"""
import os

import pygame

from render import asset

_EXTS = ('.wav', '.ogg', '.mp3')


def _find(name):
    for ext in _EXTS:
        path = asset('assets', 'audio', name + ext)
        if os.path.exists(path):
            return path
    return None


class AudioManager:
    def __init__(self):
        self.music_vol = 0.7
        self.sfx_vol   = 1.0
        self.sfx       = {}
        self.music     = _find('theme')
        try:
            if not pygame.mixer.get_init():
                pygame.mixer.init()
            for name in ('jump', 'coin', 'death', 'grapple'):
                path = _find(name)
                if path:
                    snd = pygame.mixer.Sound(path)
                    snd.set_volume(self.sfx_vol)
                    self.sfx[name] = snd
        except pygame.error:
            self.sfx   = {}
            self.music = None

    def play_music(self):
        if not self.music:
            return
        try:
            pygame.mixer.music.load(self.music)
            pygame.mixer.music.set_volume(self.music_vol)
            pygame.mixer.music.play(-1)
        except pygame.error:
            pass

    def stop_music(self):
        if pygame.mixer.get_init():
            pygame.mixer.music.stop()

    def play(self, name):
        snd = self.sfx.get(name)
        if snd:
            snd.play()
