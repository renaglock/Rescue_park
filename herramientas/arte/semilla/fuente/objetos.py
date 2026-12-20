"""Objetos del parque y del recinto, con el estilo del mockup."""
from base import *

T = 16


def post(c, x, y, h=9):
    for yy in range(y, y + h):
        c.put(x, yy, K[3]); c.put(x + 1, yy, K[2]); c.put(x + 2, yy, K[1])
    c.put(x, y, K[4]); c.put(x + 1, y, K[3]); c.put(x + 2, y, K[2]); c.put(x + 1, y + h - 1, K[0])


def rails(c, x0, x1, y):
    for x in range(x0, x1):
        c.put(x, y + 2, K[3]); c.put(x, y + 3, K[1]); c.put(x, y + 5, K[3]); c.put(x, y + 6, K[1])


def vbar(c, x, y0, y1):
    for yy in range(y0, y1):
        c.put(x, yy, K[3]); c.put(x + 1, yy, K[2]); c.put(x + 2, yy, K[1])


def fence_tile(i):
    """Cerca por casilla, con el indice de 4 bits n*1 + e*2 + s*4 + w*8 (hacia donde sigue la cerca)."""
    n, e, s, w = bool(i & 1), bool(i & 2), bool(i & 4), bool(i & 8)
    c = Canvas(T, T)
    py = 5
    if n:
        vbar(c, 6, 0, py + 1)
    if s:
        vbar(c, 6, py + 8, T)
    if w:
        rails(c, 0, 6, py)
    if e:
        rails(c, 9, T, py)
    post(c, 6, py)
    return c


def fence_set():
    return sheet([fence_tile(i) for i in range(16)], 4)


def gate(horizontal, open_):
    c = Canvas(T, T)
    py = 5
    if horizontal:
        post(c, 0, py); post(c, 13, py)
        if open_:
            for yy in range(py + 1, py + 8):
                c.put(3, yy, K[4] if yy % 3 else K[2]); c.put(4, yy, K[2])
        else:
            for x in range(3, 13):
                for yy in range(py + 1, py + 8):
                    c.put(x, yy, K[4] if (x - 3) % 3 == 0 else (K[3] if yy < py + 7 else K[1]))
                c.put(x, py + 1, K[4])
            for x in range(3, 13):
                c.put(x, py + 4, K[2])
    else:
        vbar(c, 6, 0, 2); vbar(c, 6, 14, T)
        post(c, 6, 0, 3)
        post(c, 6, 13, 3)
        if not open_:
            for yy in range(3, 13):
                c.put(6, yy, K[4]); c.put(7, yy, K[3] if yy % 3 else K[2]); c.put(8, yy, K[1])
    return c


def feeder(full):
    c = Canvas(T, T)
    y0 = 8
    for yy in range(y0, y0 + 6):
        for xx in range(2, 14):
            c.put(xx, yy, K[2] if yy < y0 + 2 else (K[1] if yy > y0 + 3 else K[2]))
    for xx in range(2, 14):
        c.put(xx, y0, K[3]); c.put(xx, y0 + 5, K[0])
    c.put(1, y0 + 1, K[0]); c.put(14, y0 + 1, K[0])
    for yy in range(y0, y0 + 6):
        c.put(1, yy, K[0]); c.put(14, yy, K[0])
    if full:
        for i in range(5):
            c.put(3 + i * 2, y0 - 1, CARROT); c.put(3 + i * 2, y0, CARROT_D); c.put(3 + i * 2, y0 - 2, L[3]); c.put(4 + i * 2, y0 - 3, L[2])
    return c


def bowl(full):
    c = Canvas(T, T)
    m = c.ell(8, 11, 5.5, 3.5)
    c.blob(m, [ST[1], ST[2], ST[3]], ST[0])
    inner = c.ell(8, 10.6, 3.6, 1.8)
    if full:
        c.fill(inner, WA[2]); c.put(6, 10, WA[4]); c.put(7, 10, WA[3])
    else:
        c.fill(inner, ST[1])
    return c


def hay_bed():
    c = Canvas(T, T)
    m = c.ell(8, 10.5, 7, 4.5)
    rng = np.random.default_rng(31)
    r = rng.random((T, T))
    c.fill(m, K[4])
    c.fill(m & (r < 0.35), YEL)
    c.fill(m & (r > 0.75), K[3])
    c.fill(m & c.ell(8, 11, 4, 2), K[3])
    c.fill(m & c.ell(8, 11.3, 2.6, 1.2), K[2])
    c.fill(Canvas.edge(m), K[1])
    for (x, y) in [(2, 8), (13, 9), (4, 14), (11, 14)]:
        c.put(x, y, YEL)
    return c


def bush(berries, r=5.2):
    c = Canvas(T, T)
    m = c.ell(8, 9.5, r + 0.6, r * 0.85)
    c.blob(m, [L[1], L[2], L[3], L[4]], L[0])
    if berries:
        for (x, y) in [(5, 8), (9, 7), (11, 10), (6, 11), (8, 12)]:
            c.put(x, y, RED); c.put(x, y - 1, RED_L)
    return c


def tree(fruit):
    c = Canvas(32, 32)
    cx, top = 16, 4
    XX, YY = c.XX, c.YY
    lumps = [(cx, top + 10, 11), (cx - 8, top + 12, 6), (cx + 8, top + 12, 6), (cx - 4, top + 3, 6.5),
             (cx + 4, top + 4, 6), (cx, top + 16, 8)]
    can = np.zeros((32, 32), bool)
    bright = np.full((32, 32), -9.0)
    for (lx, ly, r) in lumps:
        m = ((XX - lx) ** 2 + (YY - ly) ** 2) <= r * r
        can |= m
        b = (-((XX - lx) + (YY - ly)) / r * 0.5 + 1) / 2
        bright = np.where(m, np.maximum(bright, b), bright)
    bright -= (YY - top) / 24 * 0.45
    bright += (c.CHK - 0.5) * 0.1
    for yy in range(top + 18, top + 27):
        for xx, col in [(cx - 2, K[3]), (cx - 1, K[2]), (cx, K[2]), (cx + 1, K[1]), (cx + 2, K[0])]:
            c.put(xx, yy, col)
    c.put(cx - 3, top + 26, K[2]); c.put(cx + 3, top + 26, K[1]); c.put(cx - 1, top + 22, K[1])
    idx = np.clip((bright * 4 + 0.7).astype(int), 0, 3)
    tones = [L[1], L[2], L[3], L[4]]
    for i in range(4):
        c.fill(can & (idx == i), tones[i])
    for (lx, ly, r) in lumps[1:]:
        dd = np.sqrt((XX - lx) ** 2 + (YY - ly) ** 2)
        c.fill(can & (dd <= r) & (dd > r - 1.2) & (((XX - lx) + (YY - ly)) > 0.4 * r), L[1])
    rnd = np.random.default_rng(77 + fruit).random((32, 32))
    c.fill(can & (idx >= 2) & (rnd < 0.07), L[4])
    c.fill(can & (idx <= 1) & (rnd > 0.93), L[0])
    c.fill(Canvas.edge(can), L[0])
    if fruit:
        for (fx, fy) in [(cx - 5, top + 8), (cx + 3, top + 12), (cx - 1, top + 15), (cx + 6, top + 6)]:
            c.put(fx, fy, RED); c.put(fx, fy - 1, RED_L)
    return c


def bench():
    c = Canvas(32, 16)
    x0, y0 = 3, 5
    for xx in range(x0, x0 + 26):
        c.put(xx, y0, K[4]); c.put(xx, y0 + 1, K[3]); c.put(xx, y0 + 2, K[2]); c.put(xx, y0 + 3, K[3]); c.put(xx, y0 + 4, K[1])
    for lx in (x0 + 1, x0 + 23):
        for yy in range(y0 + 5, y0 + 11):
            c.put(lx, yy, K[1]); c.put(lx + 1, yy, K[0])
    c.put(x0 - 1, y0 + 1, K[1]); c.put(x0 + 26, y0 + 1, K[1])
    return c


def lamp(lit):
    c = Canvas(T, 32)
    for yy in range(14, 31):
        c.put(7, yy, ST[1]); c.put(8, yy, ST[0])
    for xx in range(4, 12):
        c.put(xx, 7, ST[0]); c.put(xx, 13, ST[0])
    for yy in range(8, 13):
        c.put(4, yy, ST[0]); c.put(11, yy, ST[0])
        for xx in range(5, 11):
            if lit:
                c.put(xx, yy, hexc('fff3c4') if yy < 11 else hexc('f2d690'))
            else:
                c.put(xx, yy, ST[3] if yy < 11 else ST[2])
    if lit:
        c.put(6, 9, hexc('ffffff'))
    for xx in range(6, 10):
        c.put(xx, 6, ST[0])
    for xx in range(6, 10):
        c.put(xx, 31, ST[1])
    return c


def trash_bin():
    c = Canvas(T, T)
    for yy in range(6, 15):
        for xx in range(4, 11):
            c.put(xx, yy, hexc('5e8a72') if xx < 6 else (hexc('47705c') if xx < 9 else hexc('345646')))
    for xx in range(3, 12):
        c.put(xx, 6, ST[0]); c.put(xx, 10, ST[1]); c.put(xx, 15, ST[0])
    return c


def sign():
    c = Canvas(T, T)
    for yy in range(4, 16):
        c.put(7, yy, K[2]); c.put(8, yy, K[1])
    m = (c.XX >= 1) & (c.XX <= 14) & (c.YY >= 3) & (c.YY <= 8) & (c.XX - 10 <= 4 - np.abs(c.YY - 5.5))
    c.fill(m, K[3]); c.fill(m & (c.YY >= 7), K[2]); c.fill(Canvas.edge(m), K[0])
    for xx in range(4, 9):
        c.put(xx, 5, K[1])
    return c


def flowers(col):
    c = Canvas(T, T)
    for (x, y) in [(4, 6), (10, 9)]:
        for (dx, dy) in [(0, 0), (2, 1), (-1, 2), (1, 3)]:
            c.put(x + dx, y + dy + 1, L[1]); c.put(x + dx, y + dy, col); c.put(x + dx + 1, y + dy, col * 0.85)
    return c


def soft_dirt():
    """Tierra blanda para que el conejo excave: monticulo con hoyo."""
    c = Canvas(T, T)
    m = c.ell(8, 10, 7, 4.5)
    c.blob(m, [D[1], D[2], D[3], D[3]], D[0])
    c.fill(c.ell(8, 9, 6, 2.2) & m, G[2])
    c.fill(c.ell(7, 8.5, 3.5, 1.2) & m, G[3])
    c.fill(c.ell(8, 11.5, 2.6, 1.8) & (c.YY <= 12), HOLE)
    return c


def sun_rock():
    c = Canvas(T, T)
    m = c.ell(8, 10.5, 7, 4.5)
    c.blob(m, [ST[1], ST[2], ST[3], ST[3]], ST[0])
    return c


def objetos():
    """Hoja de objetos de 16x16 (ver LEEME) y piezas mas grandes aparte."""
    small = [feeder(True), feeder(False), bowl(True), bowl(False), hay_bed(), bush(True), bush(False), soft_dirt(),
             sun_rock(), trash_bin(), sign(), flowers(YEL), flowers(PINK), flowers(CREAM), flowers(LILAC),
             gate(True, False), gate(True, True), gate(False, False), gate(False, True)]
    return sheet(small, 8)
