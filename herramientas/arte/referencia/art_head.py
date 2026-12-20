import random
import numpy as np
from PIL import Image
from scipy import ndimage

W, H, S = 320, 180, 4
random.seed(11)
YY, XX = np.mgrid[0:H, 0:W]
CHK = ((XX + YY) % 2).astype(float)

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

img = np.zeros((H, W, 3))

def noise(scale, seed):
    g = np.random.default_rng(seed).random((H // scale + 4, W // scale + 4))
    z = ndimage.zoom(g, scale, order=3)[:H, :W]
    return (z - z.min()) / (z.max() - z.min())

def put(x, y, c):
    if 0 <= x < W and 0 <= y < H:
        img[y, x] = c

def ell(cx, cy, rx, ry):
    return ((XX - cx) / rx) ** 2 + ((YY - cy) / ry) ** 2 <= 1

def edge(mask):
    return mask & ~ndimage.binary_erosion(mask)

# ---------- grass ----------
v = 0.7 * noise(30, 1) + 0.3 * noise(10, 2) + (CHK - 0.5) * 0.025
gi = np.where(v < 0.24, 1, np.where(v < 0.70, 2, 3))
for i in range(5):
    img[gi == i] = G[i]
for _ in range(800):
    x, y = random.randrange(1, W - 1), random.randrange(2, H)
    t = gi[y, x]
    hl, sh = G[min(t + 1, 4)], G[max(t - 1, 0)]
    for (dx, dy, c) in [(-1, -1, hl), (1, -1, hl), (0, -2, hl), (0, -1, hl), (0, 0, sh)]:
        put(x + dx, y + dy, c)

