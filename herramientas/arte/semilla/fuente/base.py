"""Comun para la semilla de sprites: paleta del mockup (art_head.py) y un lienzo con transparencia."""
import numpy as np
from PIL import Image
from scipy import ndimage


def hexc(h):
    h = h.lstrip('#')
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float)


G = [hexc(c) for c in ['2f5f4c', '4b8549', '78a94b', 'a3c357', 'cbd96f']]
D = [hexc(c) for c in ['7e4f47', 'a87355', 'cf9f68', 'e6c088', 'f4dcaa']]
WA = [hexc(c) for c in ['244a72', '30698f', '4593b3', '78c3cf', 'd2f0ea']]
K = [hexc(c) for c in ['4a2b33', '7a4636', 'a8693f', 'cf9456', 'ebc27f']]
L = [hexc(c) for c in ['22443e', '2f6646', '4a8c48', '76b04e', 'b2d060']]
ST = [hexc(c) for c in ['4b4a60', '77768a', 'a3a0a8', 'cfcac0']]
R = [hexc(c) for c in ['6e2834', 'a23e3c', 'cc6246', 'e8915c']]
WL = [hexc(c) for c in ['b99d7c', 'dcc49c', 'f4e4c2']]
PLUM = hexc('46303f')
EYE = hexc('2e2438')
CREAM = hexc('fdfaf2')
YEL = hexc('f2c14e')
PINK = hexc('f4a7c0')
LILAC = hexc('b9a0e8')
RED = hexc('d9534a')
RED_L = hexc('f08a70')
HEART = hexc('d64c5c')
CARROT = hexc('e8803c')
CARROT_D = hexc('c25f2c')
HOLE = hexc('3a2630')


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.rgb = np.zeros((h, w, 3))
        self.a = np.zeros((h, w), bool)
        self.YY, self.XX = np.mgrid[0:h, 0:w]
        self.CHK = ((self.XX + self.YY) % 2).astype(float)

    def put(self, x, y, c):
        x, y = int(x), int(y)
        if 0 <= x < self.w and 0 <= y < self.h:
            self.rgb[y, x] = c
            self.a[y, x] = True

    def fill(self, m, c):
        self.rgb[m] = c
        self.a[m] = True

    def ell(self, cx, cy, rx, ry):
        return ((self.XX - cx) / rx) ** 2 + ((self.YY - cy) / ry) ** 2 <= 1

    @staticmethod
    def edge(m):
        return m & ~ndimage.binary_erosion(m)

    def blob(self, mask, tones, outline, light_bias=0.0):
        ys, xs = np.nonzero(mask)
        if len(xs) == 0:
            return
        cy, cx = ys.mean(), xs.mean()
        ry = max(1, (ys.max() - ys.min()) / 2 + 0.5)
        rx = max(1, (xs.max() - xs.min()) / 2 + 0.5)
        nx, ny = (self.XX - cx) / rx, (self.YY - cy) / ry
        b = (-(nx + ny) * 0.55 + 1) / 2 + light_bias + (self.CHK - 0.5) * 0.08
        idx = np.clip((b * len(tones)).astype(int), 0, len(tones) - 1)
        for i, t in enumerate(tones):
            self.fill(mask & (idx == i), t)
        self.fill(self.edge(mask), outline)

    def sprite(self, x, y, rows, pal):
        for j, row in enumerate(rows):
            for i, ch in enumerate(row):
                if ch != '.' and ch != ' ':
                    self.put(x + i, y + j, pal[ch])

    def paste(self, other, x, y):
        for j in range(other.h):
            for i in range(other.w):
                if other.a[j, i]:
                    self.put(x + i, y + j, other.rgb[j, i])

    def image(self):
        rgba = np.zeros((self.h, self.w, 4), np.uint8)
        rgba[..., :3] = np.clip(np.round(self.rgb), 0, 255)
        rgba[..., 3] = self.a * 255
        return Image.fromarray(rgba, 'RGBA')


def sheet(frames, cols):
    """Une lienzos del mismo tamano en una hoja, por filas."""
    fw, fh = frames[0].w, frames[0].h
    rows = (len(frames) + cols - 1) // cols
    s = Canvas(fw * cols, fh * rows)
    for k, f in enumerate(frames):
        s.paste(f, (k % cols) * fw, (k // cols) * fh)
    return s


def periodic_noise(n, seed, period=16, octave=4):
    """Ruido suave y periodico (se repite cada `period`), para que los tiles calcen en cualquier orden."""
    rng = np.random.default_rng(seed)
    g = rng.random((period // octave, period // octave))
    big = np.tile(g, (3, 3))
    z = ndimage.zoom(big, octave, order=3, mode='grid-wrap')
    z = z[period:2 * period, period:2 * period]
    z = (z - z.min()) / (z.max() - z.min() + 1e-9)
    return np.tile(z, (n // period + 1, n // period + 1))[:n, :n]
