"""Tiles de 16x16: pasto, pasto gastado, tierra, camino (16 bordes) y agua (16 bordes, 3 cuadros).

Camino y agua son conjuntos "blob" de 47 tiles (ver canon y BLOB): la hoja tiene 8 columnas y sigue el orden de BLOB.
"""
import random
from base import *

T = 16


def tuft(c, x, y, base_i, ramp=G):
    hl, sh = ramp[min(base_i + 1, len(ramp) - 1)], ramp[max(base_i - 1, 0)]
    for (dx, dy, col) in [(-1, -1, hl), (1, -1, hl), (0, -2, hl), (0, -1, hl), (0, 0, sh)]:
        c.put(x + dx, y + dy, col)


def grass(seed, tufts=2, flowers=0):
    rnd = random.Random(seed)
    c = Canvas(T, T)
    c.fill(np.ones((T, T), bool), G[2])
    for _ in range(tufts):
        tuft(c, rnd.randrange(2, 14), rnd.randrange(3, 15), 2)
    fl = [YEL, PINK, CREAM, LILAC]
    for _ in range(flowers):
        x, y, col = rnd.randrange(3, 12), rnd.randrange(3, 11), rnd.choice(fl)
        for (dx, dy) in [(0, 0), (2, 1), (-1, 2), (1, 3)]:
            c.put(x + dx, y + dy + 1, L[1])
            c.put(x + dx, y + dy, col)
            c.put(x + dx + 1, y + dy, col * 0.85)
    return c


def worn(seed):
    c = grass(seed, tufts=1)
    rng = np.random.default_rng(seed)
    c.fill(rng.random((T, T)) < 0.045, D[2])
    c.fill(rng.random((T, T)) < 0.012, D[1])
    return c


def dirt(seed):
    c = Canvas(T, T)
    rng = np.random.default_rng(seed)
    c.fill(np.ones((T, T), bool), D[2])
    c.fill(rng.random((T, T)) < 0.08, D[3])
    c.fill(rng.random((T, T)) < 0.05, D[1])
    rnd = random.Random(seed)
    for _ in range(2):
        x, y = rnd.randrange(1, 14), rnd.randrange(1, 14)
        c.put(x, y, D[4]); c.put(x + 1, y, D[3]); c.put(x, y + 1, D[3]); c.put(x + 1, y + 1, D[1])
    return c


# Vecinos en 8 bits: N=1, NE=2, E=4, SE=8, S=16, SO=32, O=64, NO=128.
# Una diagonal solo cuenta si sus dos lados cuentan: quedan 47 tiles distintos (el conjunto "blob").
OFFS = [(0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)]


def canon(mask):
    b = [(mask >> k) & 1 for k in range(8)]
    for d, (a, c) in {1: (0, 2), 3: (2, 4), 5: (4, 6), 7: (6, 0)}.items():
        if not (b[a] and b[c]):
            b[d] = 0
    return sum(v << k for k, v in enumerate(b))


BLOB = sorted(set(canon(m) for m in range(256)))  # 47 mascaras canonicas, en este orden en la hoja


def neighborhood(mask):
    """Mascara de 48x48 con el tile al centro y sus 8 vecinos."""
    m = np.zeros((48, 48), bool)
    m[T:2 * T, T:2 * T] = True
    for k, (dx, dy) in enumerate(OFFS):
        if (mask >> k) & 1:
            m[(1 + dy) * T:(2 + dy) * T, (1 + dx) * T:(2 + dx) * T] = True
    return m


EAT = periodic_noise(48, 3, period=T, octave=4)
RIP = np.random.default_rng(21).random((48, 48))


def path_tile(i, variant=0):
    pm = neighborhood(i)
    d0 = ndimage.distance_transform_edt(pm)
    path = pm & (d0 > EAT * 1.8)
    di = ndimage.distance_transform_edt(path)
    YY, XX = np.mgrid[0:48, 0:48]
    chk = (XX + YY) % 2 > 0
    img = np.zeros((48, 48, 3))
    img[:] = G[2]
    img[path] = D[2]
    img[path & (di <= 2) & chk] = D[1]
    img[path & (di <= 1)] = D[1]
    top = path & ~np.roll(path, 1, axis=0)
    img[top] = D[0]
    img[path & np.roll(top, 1, axis=0) & ~top] = D[1]
    img[path & (di > 2) & (RIP < 0.07)] = D[3]
    c = Canvas(T, T)
    c.fill(np.ones((T, T), bool), G[2])
    c.rgb[:] = img[T:2 * T, T:2 * T]
    rnd = random.Random(100 + i + 1000 * variant)
    for _ in range(2):
        x, y = rnd.randrange(3, 12), rnd.randrange(3, 12)
        if path[T + y, T + x] and di[T + y, T + x] > 3:
            c.put(x, y, D[4]); c.put(x + 1, y, D[3]); c.put(x, y + 1, D[3]); c.put(x + 1, y + 1, D[1])
    return c


def water_tile(i, frame, variant=0):
    pm = neighborhood(i)
    pm = ndimage.binary_opening(pm, structure=disk(5))
    d0 = ndimage.distance_transform_edt(pm)
    water = pm & (d0 > 2 + EAT * 2.2)
    shore = pm & ~water
    YY, XX = np.mgrid[0:48, 0:48]
    chk = (XX + YY) % 2 > 0
    img = np.zeros((48, 48, 3))
    img[:] = G[2]
    img[shore] = D[3]
    above = np.zeros_like(water)
    for k in range(1, 5):
        above |= np.roll(water, k, axis=0)
    img[shore & chk & above] = D[2]
    outer = pm & ~ndimage.binary_erosion(pm)
    img[outer & ~np.roll(pm, 1, axis=0)] = D[1]
    wd = ndimage.distance_transform_edt(water)
    img[water] = WA[3]
    img[water & (wd > 2 + chk)] = WA[2]
    img[water & (wd > 5 + chk)] = WA[1]
    img[water & (wd > 10 + chk)] = WA[0]
    bank = water & ~np.roll(water, 2, axis=0)
    img[bank] = D[1]
    img[water & ~bank & np.roll(bank, 1, axis=0)] = WA[1]
    c = Canvas(T, T)
    c.fill(np.ones((T, T), bool), G[2])
    c.rgb[:] = img[T:2 * T, T:2 * T]
    rnd = random.Random(200 + i + 1000 * variant)
    for _ in range(2):
        x, y, ln = rnd.randrange(2, 9), rnd.randrange(3, 13), rnd.randrange(3, 6)
        x = 2 + (x - 2 + frame * 2) % 7
        if all(water[T + y, T + x + k] and wd[T + y, T + x + k] > 3 for k in range(ln)):
            for k in range(ln):
                c.put(x + k, y, WA[4] if k % 3 else WA[3])
    return c


def disk(r):
    y, x = np.mgrid[-r:r + 1, -r:r + 1]
    return x * x + y * y <= r * r


def path_set():
    return sheet([path_tile(m) for m in BLOB], 8)


def path_centers():
    """3 variantes del tile de camino rodeado de camino (mascara 255), para elegir al azar."""
    return sheet([path_tile(255, v) for v in (1, 2, 3)], 3)


def water_centers(frame):
    """4 variantes del agua rodeada de agua (mascara 255), por cuadro."""
    return sheet([water_tile(255, frame, v) for v in (1, 2, 3, 4)], 4)


def water_sets():
    return [sheet([water_tile(m, f) for m in BLOB], 8) for f in range(3)]


def ground_set():
    """Fila de 8: pasto 0-3, pasto con flores 4-5, pasto gastado 6, tierra 7."""
    return sheet([grass(1, 2), grass(2, 3), grass(3, 1), grass(4, 4), grass(5, 1, 1), grass(6, 0, 2),
                  worn(7), dirt(8)], 8)
