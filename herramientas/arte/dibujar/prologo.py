"""Las imágenes del prólogo «Veinte años antes» (docs/guion.md), en capas sepia para moverlas por separado.

Los fondos se dibujan en 480×240 y se guardan en 480×320. La imagen de 320×180 es su centro: lo que sobra se ve al panear
y en las pantallas alargadas (21:9) o altas (4:3).
Las piezas de la reja llevan pocos tonos para poder recolorearlas en el final del juego, que abre la misma reja.
Uso: python prologo.py [lámina.png]
"""
import sys

import numpy as np
from PIL import Image, ImageDraw

from lienzo import PALETTE, Canvas, from_text, write_sheet

W, H = 480, 240
# La rampa sepia, de oscuro a claro, con las sombras hacia el morado.
SEPIA = "yx9abcdA"
BAYER = (np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) + 0.5) / 16


def mask(canvas, draw):
    """Una máscara dibujada con PIL (polígonos y líneas) del tamaño del lienzo."""
    image = Image.new("1", (canvas.w, canvas.h))
    draw(ImageDraw.Draw(image))
    return np.array(image)


def tall(canvas, extra=40):
    """Suma extra filas arriba y abajo repitiendo las 8 del borde, el largo del dibujo que se repite en la trama y la lana."""
    c = Canvas(canvas.w, canvas.h + 2 * extra)
    c.px = np.vstack([canvas.px[:8]] * (extra // 8) + [canvas.px] + [canvas.px[-8:]] * (extra // 8))
    return c


def poly(canvas, points, tone):
    m = mask(canvas, lambda d: d.polygon(points, fill=1))
    if tone:
        canvas.fill(m, tone)
    return m


def line(canvas, points, width, tone):
    def draw(d):
        d.line(points, fill=1, width=width, joint="curve")
        if width > 2:
            r = (width - 1) / 2
            for x, y in points:
                d.ellipse((x - r, y - r, x + r, y + r), fill=1)
    m = mask(canvas, draw)
    if tone:
        canvas.fill(m, tone)
    return m


def curve(points, steps=12):
    """Puntos de una curva suave (Catmull-Rom) que pasa por todos los puntos."""
    p = [np.array(q, float) for q in [points[0], *points, points[-1]]]
    out = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        for t in np.linspace(0, 1, steps, endpoint=False):
            out.append(tuple(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    return out + [tuple(p[-1])]


def dither(canvas, value, tones, where=None):
    """Pinta value (0 a len(tones) - 1) con trama ordenada entre un tono y el siguiente."""
    level = np.clip(value, 0, len(tones) - 1)
    index = np.floor(level + BAYER[canvas.yy % 4, canvas.xx % 4]).astype(int).clip(0, len(tones) - 1)
    chars = np.array(list(tones))[index]
    where = np.ones_like(canvas.px, bool) if where is None else where
    canvas.px[where] = chars[where]


def round_ell(c, cx, cy, rx, ry):
    """Un óvalo sin el píxel suelto que deja un radio entero en cada polo."""
    return c.ell(cx, cy, rx - 0.3, ry - 0.3)


def fill_holes(m, size):
    """Tapa los huecos cerrados de hasta size píxeles: entre las ramas quedaban puntos de cielo."""
    m, seen = m.copy(), m.copy()
    for y, x in np.argwhere(~m):
        if seen[y, x]:
            continue
        hole, stack = [], [(y, x)]
        seen[y, x] = True
        while stack:
            j, i = stack.pop()
            hole.append((j, i))
            for b, a in ((j + 1, i), (j - 1, i), (j, i + 1), (j, i - 1)):
                if 0 <= b < m.shape[0] and 0 <= a < m.shape[1] and not seen[b, a]:
                    seen[b, a] = True
                    stack.append((b, a))
        if len(hole) <= size:
            m[tuple(np.transpose(hole))] = True
    return m


def rim(canvas, m, tone, dx=1, dy=-1):
    """Luz de contra: el borde de la máscara que mira hacia (dx, dy)."""
    moved = np.zeros_like(m)
    ys, xs = np.nonzero(m)
    ok = (xs - dx >= 0) & (xs - dx < canvas.w) & (ys - dy >= 0) & (ys - dy < canvas.h)
    moved[ys[ok] - dy, xs[ok] - dx] = True
    canvas.fill(m & ~moved, tone)


def sky(horizon, top="9", tones="9abcd", sun=None):
    c = Canvas(W, H)
    value = (c.yy / horizon) ** 1.25 * (len(tones) - 1)
    if sun:
        far = np.hypot((c.xx - sun[0]) / 1.5, c.yy - sun[1])
        value = value + np.clip(1 - far / 95, 0, 1) * 1.4
    dither(c, value, tones)
    return c


def clouds(c, items, tone, light):
    for x, y, w in items:
        for i, (dx, ww, hh) in enumerate([(0, w, 3), (w // 5, w // 2, 6), (w // 2, w // 3, 5)]):
            m = c.ell(x + dx + ww / 2, y - (hh if i else 0) / 2, ww / 2, hh / 2 + 0.6)
            c.fill(m, tone)
        c.rect(x + 3, y + 2, x + w - 6, y + 2, light)


def sun_sprite(r=17):
    c = Canvas(64, 64)
    d = np.hypot(c.xx - 31.5, c.yy - 31.5)
    halo = (d <= r + 8) & (BAYER[c.yy % 4, c.xx % 4] < 0.55)
    c.fill(halo, "d")
    c.fill(d <= r + 0.5, "d")
    c.fill(d <= r - 2.5, "A")
    return c


def volcano(c, cx, base, half, top, shade="9", light="a", snow="c", snow_light="d", snow_h=0.24):
    """El Dormilón, como en el menú: cono de cumbre plana, nieve en dientes y la ladera derecha con luz."""
    flat = max(6, half // 10)
    m = poly(c, [(cx - half, base), (cx - half * 0.52, base - (base - top) * 0.45), (cx - flat, top), (cx + flat, top),
                 (cx + half * 0.52, base - (base - top) * 0.45), (cx + half, base)], None)
    # La arista baja en tramos, de a un píxel
    drift = np.cumsum(np.random.default_rng(cx + 1).choice([0, 0, 1, 1, -1], c.h // 5 + 1))
    ridge = cx + (c.yy - top) * 0.05 + drift[c.yy // 5]
    c.fill(m, shade)
    c.fill(m & (c.xx > ridge), light)
    # Los dientes de la nieve bajan en punta, de anchos y largos distintos
    rng = np.random.default_rng(cx)
    teeth = np.concatenate([d - np.abs(np.linspace(-1, 1, int(w))) * d for w, d in zip(rng.integers(5, 12, c.w), rng.integers(4, 13, c.w))])[:c.w]
    limit = top + (base - top) * snow_h + np.round(teeth)[c.xx]
    cap = m & (c.yy < limit)
    c.fill(cap, snow)
    c.fill(cap & (c.xx > ridge), snow_light)
    # Quebradas que nacen en la nieve y se afinan al bajar
    for x, length in [(-0.30, 30), (-0.13, 40), (0.16, 36), (0.34, 26)]:
        x0 = int(cx + half * x)
        y0 = int(limit[0, x0]) - 1
        for i in range(length):
            y, gx = y0 + i, int(round(x0 + x * i * 0.9))
            for k in range(2 if i < length * 0.6 else 1):
                if m[y, gx + k]:
                    c.put(gx + k, y, shade if gx + k > ridge[y, gx + k] else "x")
    return m


def hills(c, base, height, seed, tone, rough=1.0):
    x = np.arange(c.w)
    y = base - height * (0.5 + 0.28 * np.sin(x / 41.0 + seed) + 0.22 * np.sin(x / 17.0 + seed * 2.3) * rough)
    m = c.yy >= np.round(y)[None, :]
    c.fill(m, tone)
    return m


def pines(c, base, seed, tone, low=10, high=20, x0=0, x1=None, light=None):
    """Una fila de coníferas con pisos, bien pegadas."""
    rng = np.random.default_rng(seed)
    x = x0
    while x < (x1 or c.w):
        h = int(rng.integers(low, high))
        for k in range(h):
            step = k % 5
            half = int((k - step) * 0.28 + step * 0.55)
            c.rect(x - half, base - h + k, x + half, base - h + k, tone)
            if light and half > 1 and step == 4:
                c.put(x + half, base - h + k, light)
        x += int(rng.integers(5, 10))
    c.rect(x0, base, (x1 or c.w) - 1, base + 1, tone)


def araucaria(c, x, base, h, tone):
    """El paraguas: tronco recto y copa ancha con ramas que suben en la punta."""
    t = Canvas(c.w, c.h)
    r, crown = h * 0.36, base - h
    for i, k in enumerate([0.55, 0.85, 1.0, 0.72]):
        y = crown + int(i * h * 0.075)
        rr = int(r * k)
        line(t, curve([(x - rr, y - h * 0.05), (x - rr * 0.55, y + h * 0.02), (x, y), (x + rr * 0.55, y + h * 0.02), (x + rr, y - h * 0.05)], 6), max(3, h // 26 + 2), tone)
        for p in np.linspace(-1, 1, 7):
            px = x + int(rr * p)
            t.rect(px, int(y - h * 0.05 * abs(p)) - 2, px, y, tone)
    m = fill_holes(t.px != ".", 6)
    c.fill(m, tone)
    w = max(1, h // 22)
    c.rect(x - w, crown + 4, x + w, base, tone)


def grass_edge(c, base, seed, tone):
    rng = np.random.default_rng(seed)
    for x in range(c.w):
        h = int(rng.integers(0, 4)) if x % 2 else int(rng.integers(0, 2))
        c.rect(x, base - h, x, base, tone)


# ---------- La reja ----------

def gate(w=74, h=86, closed=True, iron="x", light="a", gold="9"):
    """La reja de fierro de la reserva: dos postes, un arco con el sol que nace y dos hojas. Sin cerca a los lados."""
    c = Canvas(w, h)
    top = 20
    for x in (0, w - 6):
        c.rect(x, top, x + 5, h - 1, iron)
        c.rect(x, top - 2, x + 5, top - 1, iron)
        c.fill(c.ell(x + 2.5, top - 5, 2.6, 2.6), iron)
        c.rect(x + 5, top, x + 5, h - 1, light)
    # El arco con el sello: medio sol con rayos
    arc = line(c, curve([(5, top + 4), (w * 0.25, 9), (w / 2 - 0.5, 5), (w * 0.75 - 1, 9), (w - 6, top + 4)]), 3, iron)
    rim(c, arc, light, 0, -1)
    cx = (w - 1) / 2
    c.fill(c.ell(cx, top + 2, 7, 7) & (c.yy <= top + 2), iron)
    c.fill(c.ell(cx, top + 2, 5, 5) & (c.yy <= top + 2), gold)
    for dx, dy in [(-10, -1), (-8, -6), (8, -6), (10, -1)]:
        line(c, [(cx + dx * 0.85, top + 2 + dy * 0.9), (cx + dx * 1.15, top + 2 + dy * 1.35)], 1, iron)
    c.rect(6, top + 3, w - 7, top + 4, iron)
    # Las dos hojas
    mid = w // 2
    for x0, x1 in ((7, mid - 2), (mid + 1, w - 8)):
        c.frame(x0, top + 9, x1, h - 5, iron)
        c.rect(x0, top + 10, x1, top + 10, iron)
        c.rect(x0, h - 26, x1, h - 25, iron)
        for x in range(x0 + 5, x1 - 2, 6):
            c.rect(x, top + 9, x + 1, h - 5, iron)
        c.rect(x0 + 1, top + 8, x1 - 1, top + 8, light)
    if closed:
        c.rect(mid - 5, h - 42, mid + 4, h - 41, light)
        c.rect(mid - 3, h - 40, mid + 2, h - 35, gold)
        c.rect(mid - 1, h - 38, mid, h - 37, iron)
    return c


# ---------- Las dos siluetas ----------

def mother(frame=0, scale=1.0):
    """De espaldas: moño, chal, falda larga y bastón."""
    c = Canvas(40, 72)
    s = frame  # el chal se mueve 1 px con el viento
    skirt = poly(c, [(12, 40), (25, 40), (29, 67), (9, 67)], "x")
    shawl = poly(c, curve([(18, 17), (10, 22), (6, 34), (8 - s, 47), (14, 44), (19, 50), (24, 44), (30 + s, 46), (29, 33), (26, 22), (18, 17)]), "x")
    head = c.ell(18.5, 11, 5.4, 6)
    bun = c.ell(18.5, 4, 3.4, 2.8)
    c.fill(head | bun, "x")
    c.rect(16, 15, 21, 19, "x")
    shoes = np.zeros_like(head)
    shoes[67:70, 11:17] = shoes[67:70, 21:27] = True
    c.fill(shoes, "y")
    # Tejido del chal y pliegues de la falda
    for pts in ([(10, 29), (18, 33), (27, 29)], [(9, 37), (18, 41), (28, 37)]):
        c.fill(line(c, curve(pts), 1, None) & shawl, "9")
    for x in (14, 19, 24):
        c.rect(x, 51, x, 65, "y")
    c.rect(16, 6, 21, 6, "9")
    # El brazo y el bastón
    line(c, curve([(27, 26), (32, 33), (33, 40)]), 4, "x")
    c.rect(28, 30, 31, 42, "x")
    c.rect(33, 39, 34, 69, "x"), c.rect(32, 41, 32, 69, "c")
    c.rect(31, 38, 36, 39, "x"), c.rect(31, 37, 36, 37, "c")
    rim(c, skirt | shawl | head | bun, "c", -1, -1)
    return c


def daughter(frame=0):
    """De espaldas: gorro de lana, el pelo en una trenza gruesa, chaqueta y botas; las manos en los bolsillos."""
    c = Canvas(40, 72)
    legs = np.zeros((72, 40), bool)
    legs[42:66, 13:19] = legs[42:66, 21:27] = True
    c.fill(legs, "x")
    c.rect(12, 61, 19, 69, "y"), c.rect(21, 61, 28, 69, "y")
    jacket = poly(c, curve([(20, 18), (13, 20), (9, 25), (6, 36), (10, 44), (12, 48), (20, 49), (28, 48), (30, 44), (34, 36), (31, 25), (27, 20), (20, 18)]), "x")
    hair = c.ell(20, 13, 5, 4)
    c.fill(hair, "y")
    c.rect(14, 18, 26, 19, "9")
    hat = (c.ell(20, 9, 6.6, 7.2) & (c.yy <= 9)) | ((c.yy >= 9) & (c.yy <= 13) & (abs(c.xx - 20) <= 7))
    pom = c.ell(20, 1.6, 2.4, 2)
    c.fill(hat | pom, "x")
    c.rect(13, 10, 27, 10, "9")
    for x in range(14, 27, 2):
        c.rect(x, 11, x, 13, "9")
    for x in (11, 29):
        c.rect(x, 30, x, 42, "y")
    rim(c, jacket | hair | hat | pom, "c", -1, -1)
    c.fill(legs & (c.yy >= 50) & (c.yy <= 60) & ((c.xx == 13) | (c.xx == 21)), "9")
    c.put(34, 36, ".")
    # La trenza sale de la nuca y cae hacia un hombro; el viento mueve apenas la punta
    for i in range(11):
        x = 18 - min(4, i // 2) + (frame if i > 6 else 0)
        y = 15 + i * 2
        c.rect(x - 1, y, x + 4, y + 1, "y")
        c.rect(x, y, x + 3, y + 1, "9")
        c.rect(x + (i % 2) * 2, y, x + 1 + (i % 2) * 2, y, "b")
    x = 14 + frame
    c.rect(x, 37, x + 3, 37, "y"), c.rect(x + 1, 38, x + 2, 40, "9")
    return c


# ---------- 1. El camión ----------

DEER = """
.x...x............
..x.x.............
..xxx.............
.xxxx.............
xxxxx.............
...xx.............
...xxx............
....xxxxxxxxxx....
....xxxxxxxxxxx...
....xxxxxxxxxxxx..
.....xxxxxxxxxx...
.....xx.....xxx...
.....x.x....x.x...
.....x.x....x.x...
.....x.x....x.x..."""
RABBIT = """
..xx.xx.......
..xx.xx.......
..xx.xx.......
...xxxx.......
..xxxxx.......
.xxxxxx.......
.xxxxxxxxx....
..xxxxxxxxxx..
...xxxxxxxxxx.
...xxxxxxxxxxx
...xxxxxxxxxxx
..xxxx.xxxxxx."""
FOX = """
.x..x.................
.xxxx.................
xxxxxx................
.xxxxxxxxxxxx.........
...xxxxxxxxxxxxx..xx..
...xxxxxxxxxxx.xxxxxx.
...xxxxxxxxxxx..xxxxxx
...x.x.....x.x.....xx.
...x.x.....x.x........
...x.x.....x.x........"""
PARROT = """
..xxx.
.xxxxx
xxxxxx
x.xxxx
..xxxx
..xxxx
..xxxx
...xxx
...xxx
...xx.
..xxx.
...x..
...x..
...x.."""


def truck(frame):
    """El camión de lado, con jaulas y siluetas adentro. frame 0 y 1 giran las ruedas."""
    c = Canvas(136, 64)
    y = 52
    c.rect(4, y - 6, 128, y - 3, "x")
    # Cabina
    cab = poly(c, [(96, y - 5), (96, y - 36), (99, y - 39), (112, y - 39), (118, y - 24), (129, y - 21), (131, y - 17), (131, y - 5)], "9")
    rim(c, cab, "c", 1, -1)
    poly(c, [(101, y - 34), (110, y - 34), (115, y - 23), (101, y - 23)], "x")
    c.rect(102, y - 33, 104, y - 32, "b")
    line(c, [(99, y - 20), (99, y - 8)], 1, "x")
    line(c, [(117, y - 20), (117, y - 8)], 1, "x")
    c.rect(102, y - 18, 105, y - 18, "x")
    c.rect(128, y - 15, 131, y - 12, "d")
    c.rect(118, y - 13, 126, y - 12, "x")
    # Las jaulas: fondo claro, el animal en silueta y barrotes finos que no lo tapan
    def cage(x, top, w, h, animal):
        c.rect(x, top, x + w, top + h, "d")
        art = from_text(animal)
        c.paste(art, x + (w - art.w) // 2 + 1, top + h - art.h)
        for bar in range(x + 8, x + w - 3, 8):
            c.rect(bar, top, bar, top + h, "a")
        c.frame(x, top, x + w, top + h, "x")
        c.rect(x + 1, top + 1, x + w - 1, top + 1, "b")

    for x, top, w, h, animal in ((6, y - 28, 28, 21, DEER), (35, y - 28, 26, 21, RABBIT), (62, y - 28, 31, 21, FOX),
                                 (12, y - 48, 24, 19, PARROT), (38, y - 48, 30, 19, RABBIT)):
        cage(x, top, w, h, animal)
    # Ruedas
    for wx in (24, 38, 112):
        c.fill(round_ell(c, wx, y, 9, 9), "y")
        c.fill(c.ell(wx, y, 4.6, 4.6), "9")
        spokes = [(0, 4), (4, 0)] if frame == 0 else [(3, 3), (3, -3)]
        for dx, dy in spokes:
            line(c, [(wx - dx, y - dy), (wx + dx, y + dy)], 1, "x")
    c.rect(0, y - 8, 3, y - 7, "x")
    return c


def dust(frame):
    """El polvo se infla y se corre 1 px; la luz le llega de la derecha, del sol."""
    c = Canvas(56, 28)
    for tone, shrink in (("c", 0), ("d", 2)):
        for x, y, r in ((46, 21, 5), (37, 18, 7), (25, 17, 6), (14, 20, 4)):
            r += frame * 0.8
            c.fill(c.ell(x - frame + shrink / 2, y - shrink / 2, r - shrink, (r - shrink) * 0.75), tone)
    return c


def scene_truck():
    back = sky(150, sun=(330, 128))
    clouds(back, [(96, 52, 58), (292, 38, 74), (412, 66, 46)], "b", "d")
    front = Canvas(W, H)
    volcano(front, 196, 158, 150, 62)
    hills(front, 160, 26, 1.2, "9")
    front.px[162:] = "."
    pines(front, 160, 4, "x", 12, 26, light="a")
    araucaria(front, 96, 164, 56, "x"), araucaria(front, 372, 164, 66, "x"), araucaria(front, 446, 164, 50, "x")
    value = (front.yy - 160) / 80.0 * 2.2
    dither(front, 2.2 - value, "x9a", front.yy >= 160)
    # El camino de tierra, con sus dos huellas y piedras
    road = (front.yy >= 172 + 2 * np.sin(front.xx / 60)) & (front.yy <= 200 + 2 * np.sin(front.xx / 50))
    dither(front, 1.6 - (front.yy - 172) / 34.0, "abc", road)
    for y0 in (181, 192):
        for x in range(0, W):
            if (x * 7 + y0) % 23 < 17:
                front.put(x, y0 + int(round(1.6 * np.sin(x / 55))), "a")
    rng = np.random.default_rng(9)
    for _ in range(46):
        x, y = int(rng.integers(0, W - 3)), int(rng.integers(204, 238))
        front.stamp(x, y, "b.b\n.b.") if rng.random() < 0.6 else front.stamp(x, y, "ab\n99")
    grass_edge(front, 173, 3, "9")
    return back, front


# ---------- 2 y 5. Junto a la reja ----------

def scene_gate():
    back = sky(168, sun=(268, 126))
    clouds(back, [(84, 58, 66), (330, 44, 80)], "b", "d")
    front = Canvas(W, H)
    hills(front, 172, 34, 2.4, "a")
    pines(front, 172, 11, "9", 18, 36, 0, 150)
    pines(front, 172, 12, "9", 18, 36, 350, W)
    pines(front, 178, 21, "x", 22, 46, 0, 118, "a")
    pines(front, 178, 22, "x", 22, 46, 388, W, "a")
    dither(front, 1.7 - (front.yy - 172) / 60.0 * 1.7, "x9a", front.yy >= 174)
    grass_edge(front, 175, 5, "9")
    # El camino llega a la reja y se abre hacia el que mira
    half = 26 + (front.yy - 174) * 1.15
    road = (front.yy >= 175) & (abs(front.xx - 214 + (front.yy - 174) * 0.25) <= half)
    dither(front, 2.4 - (front.yy - 174) / 66.0 * 1.6, "9abc", road)
    rng = np.random.default_rng(6)
    for _ in range(40):
        x, y = int(rng.integers(0, W - 3)), int(rng.integers(182, 238))
        if not road[y, x]:
            front.stamp(x, y, "a.a\n.a.")
    return back, front


def scene_sunset():
    back = sky(160, tones="x9abc", sun=(272, 100))
    clouds(back, [(70, 60, 70), (318, 48, 84), (180, 34, 44)], "a", "c")
    front = Canvas(W, H)
    volcano(front, 240, 170, 178, 62, shade="9", light="a", snow="b", snow_light="c")
    pines(front, 168, 31, "x", 6, 13)
    # El lago, con el brillo del cielo
    lake = (front.yy >= 169) & (front.yy <= 190)
    front.fill(lake, "b")
    rng = np.random.default_rng(8)
    for y in range(171, 190, 3):
        for x in range(int(rng.integers(0, 14)), W, 19):
            front.rect(x, y, x + int(rng.integers(4, 11)), y, "a" if y % 2 else "c")
    for x, h in ((88, 76), (126, 54), (372, 60), (412, 88)):
        araucaria(front, x, 192, h, "y")
    pines(front, 192, 33, "y", 14, 30, 0, 122)
    pines(front, 192, 35, "y", 14, 30, 384, W)
    ground = front.yy >= 187 + np.round(2 * np.sin(front.xx / 60 + 1))
    front.fill(ground, "y")
    dither(front, 0.9 - (front.yy - 190) / 26.0, "yx", ground & (front.yy > 191))
    return back, front


def reflection(frame):
    """El brillo del sol en el lago, que se angosta hasta apagarse cuando el sol se esconde (cuadros 0 a 7)."""
    c = Canvas(32, 20)
    for i, y in enumerate(range(0, 16, 2)):
        half = round((12.5 - i) * (1 - frame / 8))
        c.rect(16 - half, y, 15 + half, y, "d")
    return c


def tiny():
    """Las dos siluetas pequeñas junto a la reja, a la distancia."""
    c = Canvas(56, 32)
    # Reja
    for x in (24, 50):
        c.rect(x, 6, x + 1, 30, "y")
        c.put(x, 4, "y"), c.put(x + 1, 4, "y"), c.put(x, 5, "y"), c.put(x + 1, 5, "y")
    line(c, curve([(25, 7), (32, 3), (37.5, 2), (43, 3), (50, 7)]), 1, "y")
    c.rect(26, 9, 49, 9, "y"), c.rect(26, 29, 49, 29, "y"), c.rect(26, 22, 49, 22, "y")
    for x in range(28, 50, 3):
        c.rect(x, 9, x, 29, "y")
    # La mayor con bastón y la joven con gorro
    c.stamp(3, 13, """
..yy....
..yy....
.yyyy...
.yyyy...
..yy....
.yyyyy..
yyyyyyy.
yyyyyy.y
yyyyyy.y
.yyyyy.y
.yyyy..y
.yyyy..y
yyyyyy.y
yyyyyy.y
yyyyyy.y
.yy.yy.y
.yy.yy.y""")
    c.stamp(13, 11, """
...y...
..yyy..
.yyyyy.
.yyyyy.
..yyy..
..yyy..
.yyyyy.
yyyyyyy
yyyyyyy
yyyyyyy
yyyyyyy
.yyyyy.
.yyyyy.
.yy.yy.
.yy.yy.
.yy.yy.
.yy.yy.
.yy.yy.
.yy.yy.""")
    return c


# ---------- 3. Las manos y el candado ----------

def finger(c, pts, width, tone="b", dark="9", light="d", nail=True):
    """Un dedo con volumen: sombra abajo, luz arriba, los nudillos y la uña."""
    m = line(c, curve(pts), width, tone)
    shade = m & ~line(c, [(x - 1, y - 2) for x, y in curve(pts)], width, None)
    c.fill(shade, "a")
    lit = m & ~line(c, [(x + 1, y + 2) for x, y in curve(pts)], width, None)
    c.fill(lit, light)
    c.fill(grow(m) & ~m & (c.px != "."), dark)
    if nail:
        x, y = pts[-1]
        c.fill(c.ell(x, y - 1, width * 0.24, width * 0.2), light)
    return m


def grow(m):
    p = np.pad(m, 1)
    return p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:] | m


def scene_bars():
    back = sky(200, sun=(250, 118))
    front = Canvas(W, H)
    hills(front, 184, 40, 0.7, "a"), hills(front, 212, 30, 3.1, "9")
    for x in range(-6, W, 44):
        middle = x in (214, 258)
        w = 11 if middle else 8
        c0 = x + (4 if middle else 0)
        front.rect(c0, 0, c0 + w, H - 1, "x")
        front.rect(c0 + w - 1, 0, c0 + w, H - 1, "a")
        front.rect(c0, 0, c0 + 1, H - 1, "y")
    front.rect(0, 58, W - 1, 69, "x"), front.rect(0, 58, W - 1, 59, "b"), front.rect(0, 67, W - 1, 69, "y")
    for x in range(12, W, 44):
        front.fill(front.ell(x + 12, 63.5, 2.6, 2.6), "9")
    return back, front


def chain():
    """La cadena que une las dos hojas: eslabones de frente y de canto, de barra a barra."""
    c = Canvas(W, H)
    for x0, x1 in ((130, 240), (350, 240)):
        for i in range(11):
            t = i / 10
            x, y = x0 + (x1 - x0) * t, 78 + 22 * np.sin(np.pi / 2 * t)
            face = i % 2 == 0
            outer = round_ell(c, x, y, 8 if face else 5, 5 if face else 2.6)
            inner = c.ell(x, y, 4.6 if face else 0, 2 if face else 0) if face else np.zeros_like(outer)
            c.fill(outer & ~inner, "a")
            rim(c, outer, "x", 1, 1), rim(c, outer, "x", -1, 1), rim(c, outer, "d", 0, -1)
            if face:
                c.fill(grow(inner) & ~inner & (c.yy < y), "x")
    return c


def shackle():
    """El arco del candado, que cuelga de la cadena y no se mueve."""
    c = Canvas(W, H)
    whole = round_ell(c, 240, 104, 17, 18) & ~round_ell(c, 240, 104, 10, 11) & (c.yy <= 104)
    whole |= (c.yy > 104) & (c.yy <= 122) & (abs(c.xx - 240) >= 10.5) & (abs(c.xx - 240) <= 17)
    c.fill(whole, "b"), rim(c, whole, "9", -1, 0), rim(c, whole, "d", 1, -1)
    c.fill(grow(whole) & ~whole, "x")
    return c


def lock_body():
    """El cuerpo de bronce, con el sello del sol que nace y el ojo de la llave. La mano lo empuja hacia arriba."""
    c = Canvas(W, H)
    body = (c.xx >= 212) & (c.xx <= 268) & (c.yy >= 119) & (c.yy <= 167)
    for x, y in ((212, 119), (213, 119), (212, 120), (268, 119), (267, 119), (268, 120), (212, 167), (213, 167), (212, 166), (268, 167), (267, 167), (268, 166)):
        body[y, x] = False
    c.fill(body, "a")
    c.fill(body & (c.yy <= 124), "b"), c.fill(body & (c.xx >= 263), "b")
    c.fill(body & (c.xx <= 216), "9"), c.fill(body & (c.yy >= 162), "9")
    c.fill(c.edge(body), "x")
    c.rect(215, 120, 264, 120, "d")
    c.fill(c.ell(240, 143, 9, 9) & (c.yy <= 143), "c")
    for dx, dy in ((-14, -2), (-10, -9), (0, -13), (10, -9), (14, -2)):
        line(c, [(240 + dx * 0.85, 143 + dy * 0.85), (240 + dx * 1.15, 143 + dy * 1.15)], 1, "c")
    c.rect(222, 144, 258, 144, "9")
    c.fill(c.ell(240, 151, 3.2, 3.2), "y"), c.rect(239, 152, 241, 159, "y")
    return c


def sleeve(c, points, cuff, folds):
    m = poly(c, points, "x")
    for pts in folds:
        c.fill(line(c, curve(pts), 1, None) & m, "9")
    c.fill(line(c, curve(cuff), 7, None), "9")
    c.fill(line(c, curve([(x, y - 2) for x, y in cuff]), 2, None), "a")


def right_hand_back():
    """La mano derecha sostiene el candado: la palma y los dedos quedan detrás."""
    c = Canvas(W, H)
    for i, y in enumerate((131, 140, 149, 157)):
        finger(c, [(292, y + 4), (250, y + 3), (208 + abs(i - 1) * 2, y)], 11, nail=False)
    palm = poly(c, curve([(346, 150), (322, 134), (298, 126), (280, 130), (274, 146), (276, 166), (292, 178), (318, 182), (340, 180), (346, 150)]), "b")
    c.fill(palm & (c.yy > 168 - (c.xx - 280) * 0.06), "a")
    # Una franja de sombra sobre el borde de abajo: sin ella la palma se confunde con el cerro de atrás
    c.fill(palm & ~np.roll(palm, -4, 0), "9")
    rim(c, palm, "d", 0, -1)
    c.fill(grow(palm) & ~palm & (c.yy > 164), "x")
    c.fill((c.xx >= 268) & (c.xx <= 286) & (c.yy >= 134) & (c.yy <= 164), "b")
    sleeve(c, [(338, 140), (480, 158), (480, 240), (404, 240), (334, 192)], [(338, 142), (344, 166), (336, 190)],
           [[(356, 152), (420, 176), (480, 182)], [(352, 176), (410, 204), (470, 214)], [(352, 194), (390, 220), (420, 240)]])
    return c


def right_hand_front():
    """El pulgar, por delante del candado."""
    c = Canvas(W, H)
    finger(c, [(314, 146), (290, 131), (271, 129), (258, 134)], 13)
    for x, y in ((287, 128), (290, 130), (284, 127)):
        c.rect(x, y, x, y + 3, "a")
    # La base del pulgar se funde con la palma: ahí no hay contorno, luz ni sombra
    c.px[(c.xx > 294) & (c.px != "b")] = "."
    return c


def left_hand():
    """La mano izquierda afirma la cadena, con los dedos doblados sobre ella."""
    c = Canvas(W, H)
    back = poly(c, curve([(118, 108), (136, 88), (160, 76), (182, 74), (196, 84), (192, 104), (172, 118), (146, 128), (124, 130), (118, 108)]), "b")
    c.fill(back & (c.yy > 108 - (c.xx - 130) * 0.12), "a")
    rim(c, back, "d", 0, -1), rim(c, back, "9", 0, 1)
    # Las venas del dorso
    for pts in ([(136, 104), (152, 94), (168, 90)], [(140, 112), (156, 104), (170, 101)]):
        c.fill(line(c, curve(pts), 1, None), "a")
    for i in range(4):
        x, y = 190 - i * 3, 78 + i * 10
        finger(c, [(x - 16, y - 1 + i), (x, y), (x + 9 - i, y + 5)], 10, nail=False)
        c.rect(x - 10, y - 1 + i, x - 8, y - 1 + i, "a")
    sleeve(c, [(0, 96), (122, 100), (132, 136), (70, 200), (0, 226)], [(120, 102), (130, 118), (130, 138)],
           [[(0, 124), (60, 118), (112, 112)], [(0, 156), (60, 146), (116, 126)], [(0, 194), (50, 176), (112, 142)]])
    return c


# ---------- 4. La llave ----------

def scene_key():
    back = sky(230, tones="9abc", sun=(330, 60))
    hills(back, 176, 40, 2.0, "9")
    pines(back, 206, 41, "x", 30, 64)
    back.fill(back.yy >= 206, "x")
    front = Canvas(W, H)
    c = front
    # El pecho y los hombros, de los hombros hacia abajo: la cara queda fuera del cuadro
    neck = poly(c, [(206, 0), (274, 0), (280, 62), (240, 90), (200, 62)], "a")
    c.fill(neck & (c.xx > 246 + (c.yy - 40) * 0.35), "b")
    c.fill(neck & (c.yy < 47 - ((c.xx - 244) / 9.0) ** 2), "9")
    coat = poly(c, curve([(204, 44), (168, 58), (120, 74), (92, 104), (74, 160), (62, 240)], 8) + [(418, 240)] +
                curve([(418, 240), (406, 160), (388, 104), (360, 74), (312, 58), (276, 44)], 8) + [(240, 96)], "9")
    value = 1.35 - (c.xx - 130) / 260.0 * -0.7 - (c.yy - 60) / 150.0
    dither(c, value, "x9a", coat)
    c.fill(coat & ~np.roll(np.roll(coat, 1, 0), -1, 1) & (c.xx > 240), "d")
    c.fill(c.edge(coat) & (c.xx < 240), "x")
    # La polera de lana bajo la chaqueta
    wool = poly(c, [(207, 52), (240, 88), (273, 52), (284, 240), (196, 240)], "b")
    # El punto de la lana: V de 4 píxeles, corridas una fila por medio
    column = (c.xx + (c.yy // 4 % 2) * 2) % 4
    c.fill(wool & (((c.yy % 4 == 0) & (column % 3 == 0)) | ((c.yy % 4 == 1) & (column % 3 != 0))), "a")
    c.fill(wool & (c.xx < 212), "a")
    collar = line(c, curve([(205, 50), (222, 70), (240, 78), (258, 70), (275, 50)]), 9, "c")
    c.fill(collar & (c.xx % 4 == 0), "b")
    rim(c, collar, "a", 0, 1), rim(c, collar, "d", 0, -1)
    # Solapas de la chaqueta
    for side in (-1, 1):
        def p(x, y):
            return (240 + side * x, y)
        lapel = poly(c, [p(36, 40), p(66, 62), p(62, 122), p(38, 150), p(26, 240), p(44, 240), p(46, 160), p(30, 80)], "x")
        flap = poly(c, [p(36, 40), p(68, 60), p(64, 118), p(34, 98)], "9" if side < 0 else "a")
        c.fill(c.edge(flap), "x")
        if side > 0:
            c.fill(flap & ~(np.roll(flap, -1, 1) & np.roll(flap, 1, 0)) & (c.xx > 280), "c")
        c.fill(line(c, [p(92, 118), p(100, 238)], 1, None), "x")
        for y in (170, 212):
            c.fill(c.ell(240 + side * 52, y, 4.4, 4.4), "x"), c.fill(c.ell(240 + side * 52 - 0.6, y - 0.8, 2.8, 2.8), "b")
    # La trenza cae sobre el hombro izquierdo
    for i in range(11):
        y = 6 + i * 12
        x = 186 - int(8 * np.sin(i / 3.4))
        w = 11 - (i > 7) * (i - 7) * 2
        left = poly(c, curve([(x - w, y), (x - w - 1, y + 9), (x + 2, y + 15), (x + 3, y + 5), (x - w, y)], 6), "9")
        right = poly(c, curve([(x + w, y - 5), (x + w + 1, y + 4), (x - 2, y + 11), (x - 3, y + 1), (x + w, y - 5)], 6), "a")
        rim(c, right, "c", 0, -1), rim(c, left, "x", -1, 1), rim(c, right, "x", 1, 1)
    c.rect(172, 134, 190, 138, "x")
    poly(c, [(175, 139), (188, 139), (185, 156), (178, 152)], "a")
    return back, front


def key(frame):
    """La llave del candado en su cordón. Se mece 2 px a cada lado y brilla una vez por vuelta."""
    swing = (0, 1, 0, -1)[frame % 4]
    c = Canvas(96, 160)
    cx = 48 + swing * 2
    for side in (-1, 1):
        cord = line(c, curve([(48 + side * 34, 0), (48 + side * 22, 34), (cx + side * 3, 66)]), 3, "x")
        c.fill(cord & ~np.roll(cord, -1, 1), "9")
    top = 64
    ring = round_ell(c, cx, top + 12, 13, 13) & ~round_ell(c, cx, top + 12, 7, 7)
    shaft = (abs(c.xx - (cx + swing * (c.yy - top - 24) * 0.05)) <= 3.4) & (c.yy >= top + 24) & (c.yy <= top + 68)
    band = (abs(c.xx - cx - swing) <= 6) & (c.yy >= top + 27) & (c.yy <= top + 31)
    bits = np.zeros_like(ring)
    for y0, y1, w in ((top + 50, top + 55, 15), (top + 60, top + 66, 12)):
        bits |= (c.yy >= y0) & (c.yy <= y1) & (c.xx > cx) & (c.xx <= cx + w + swing * 2)
    m = ring | shaft | band | bits
    outline = grow(m) & ~m
    c.fill(outline, "x"), c.fill(m, "c")
    rim(c, m, "a", -1, 1), rim(c, m, "A", 1, -1)
    # Sombra sobre la lana
    sh = np.roll(np.roll(m | outline, -5, 1), 4, 0) & (c.px == ".") & (c.yy > top)
    c.fill(sh, "9")
    if frame == 2:
        c.stamp(int(cx) + 7, top - 1, "...A...\n...A...\n..AAA..\nAAAAAAA\n..AAA..\n...A...\n...A...")
    return c


SHEETS = {}


def build():
    b, f = scene_truck()
    SHEETS["camion_fondo"], SHEETS["camion_suelo"] = {"0": b}, {"0": f}
    SHEETS["camion"] = {f"rueda{i}": truck(i) for i in range(2)}
    SHEETS["polvo"] = {f"polvo{i}": dust(i) for i in range(2)}
    b, f = scene_gate()
    SHEETS["reja_fondo"], SHEETS["reja_suelo"] = {"0": b}, {"0": f}
    SHEETS["sol"] = {"0": sun_sprite()}
    SHEETS["reja"] = {"cerrada": gate(), "sin_candado": gate(closed=False)}
    SHEETS["mayor"] = {f"viento{i}": mother(i) for i in range(2)}
    SHEETS["joven"] = {f"viento{i}": daughter(i) for i in range(2)}
    b, f = scene_bars()
    SHEETS["candado_fondo"], SHEETS["candado_barras"] = {"0": b}, {"0": f}
    front = chain()
    front.paste(shackle(), 0, 0)
    SHEETS["candado_cadena"] = {"0": front}
    SHEETS["mano_izquierda"] = {"0": left_hand()}
    # La mano y el candado son una sola pieza: suben juntos hasta cerrar.
    hand = right_hand_back()
    hand.paste(lock_body(), 0, 0)
    hand.paste(right_hand_front(), 0, 0)
    SHEETS["mano_derecha"] = {"0": hand}
    b, f = scene_key()
    SHEETS["llave_fondo"], SHEETS["llave_joven"] = {"0": b}, {"0": f}
    SHEETS["llave"] = {f"mece{i}": key(i) for i in range(12)}
    b, f = scene_sunset()
    SHEETS["ocaso_fondo"], SHEETS["ocaso_volcan"] = {"0": b}, {"0": f}
    SHEETS["ocaso_siluetas"] = {"0": tiny()}
    SHEETS["ocaso_reflejo"] = {f"baja{i}": reflection(i) for i in range(8)}
    for frames in SHEETS.values():
        for name, canvas in frames.items():
            if (canvas.w, canvas.h) == (W, H):
                frames[name] = tall(canvas)


# La composición de cada imagen, igual que en Datos/Historia/Prologo.asset: (hoja, cuadro, x, y) desde el centro, y hacia arriba.
PANELS = {
    "1_camion": (0, [("camion_fondo", 0, 0, 0), ("sol", 0, 92, -6), ("camion_suelo", 0, 0, 0), ("polvo", 0, -92, -66), ("camion", 0, 0, -48)]),
    "2_reja": (-22, [("reja_fondo", 0, 0, 0), ("sol", 0, 14, 12), ("reja_suelo", 0, 0, 0), ("reja", 1, -48, -14), ("mayor", 0, 40, -32), ("joven", 0, 76, -32)]),
    "3_candado": (-14, [("candado_fondo", 0, 0, 0), ("sol", 0, 62, 26), ("candado_barras", 0, 0, 0), ("candado_cadena", 0, 0, 0),
                        ("mano_izquierda", 0, 0, 0), ("mano_derecha", 0, 0, -9)]),
    "3_cerrado": (-14, [("candado_fondo", 0, 0, 0), ("sol", 0, 62, 26), ("candado_barras", 0, 0, 0), ("candado_cadena", 0, 0, 0),
                        ("mano_izquierda", 0, 0, 0), ("mano_derecha", 0, 0, 0)]),
    "4_llave": (-14, [("llave_fondo", 0, 0, 0), ("llave_joven", 0, 0, 0), ("llave", 0, 0, 0)]),
    "5_ocaso": (0, [("ocaso_fondo", 0, 0, 0), ("sol", 0, 32, 38), ("ocaso_volcan", 0, 0, 0), ("ocaso_reflejo", 0, 32, -60), ("ocaso_siluetas", 0, -4, -51)]),
}


def compose(camera, layers):
    c = Canvas(W, H)
    for name, index, x, y in layers:
        s = list(SHEETS[name].values())[index]
        # El cielo sigue a la cámara, como en el juego
        y += camera if name.endswith("_fondo") or name == "sol" else 0
        c.paste(s, W // 2 + x - s.w // 2, H // 2 - y - s.h // 2)
    return c


def image(c, scale):
    lut = {k: v for k, v in PALETTE.items()} | {".": (255, 0, 255)}
    a = np.array([[lut[p] for p in row] for row in c.px], np.uint8)
    return Image.fromarray(a).resize((c.w * scale, c.h * scale), Image.NEAREST)


if __name__ == "__main__":
    build()
    if len(sys.argv) > 1:
        for name, (camera, layers) in PANELS.items():
            im = image(compose(camera, layers), 3)
            ImageDraw.Draw(im).rectangle((80 * 3, (30 - camera) * 3, 400 * 3, (210 - camera) * 3), outline=(0, 255, 255))
            im.save(f"{sys.argv[1]}/{name}.png")
    else:
        for name, frames in SHEETS.items():
            write_sheet(f"prologo/{name}", frames, pivot="centro")
