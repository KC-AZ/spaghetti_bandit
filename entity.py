"""Minimal base class for everything that lives in the world."""


class Entity:
    name = ''

    def __init__(self, x, y, w, h):
        self.x = x
        self.y = y
        self.w = w
        self.h = h
        self.enabled = True

    def overlaps(self, cx, cy, w, h):
        """AABB overlap against a box given by centre and size."""
        return (abs(self.x - cx) < (self.w + w) / 2 and
                abs(self.y - cy) < (self.h + h) / 2)

    def update(self, dt):
        pass

    def draw(self, surf):
        pass
