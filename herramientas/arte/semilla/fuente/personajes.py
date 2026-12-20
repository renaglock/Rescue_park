"""Jugador y visitantes (16x24), en 3 direcciones: quieto 2 cuadros y caminar 4. Por capas: cuerpo, ropa y pelo."""
from base import *

# Plantillas de 10x16 (la figura del mockup). Filas 0-10: cabeza y torso; 11-15: piernas.
FRONT_UP = [
    "...OOOO...",
    "..OHHHhO..",
    ".OHHHHHhO.",
    ".OHSSSShO.",
    ".OSESSEsO.",
    ".OSSSSSsO.",
    "..OOSsOO..",
    ".OTTTTTtO.",
    "OSTTTTTtsO",
    "OSTTTTTtsO",
    "OOTTTTttOO",
]
BACK_UP = [
    "...OOOO...",
    "..OHHHhO..",
    ".OHHHHHhO.",
    ".OHHHHHhO.",
    ".OHHHHHhO.",
    ".OhHHHhhO.",
    "..OOSsOO..",
    ".OTTTTTtO.",
    "OSTTTTTtsO",
    "OSTTTTTtsO",
    "OOTTTTttOO",
]
SIDE_UP = [
    "...OOOO...",
    "..OHHHHO..",
    ".OHHHHHHO.",
    ".OHHHHSSO.",
    ".OHHHSESSO",
    ".OhHHSSsO.",
    "..OhOSsO..",
    "..OTTTTtO.",
    "..OTTtTtO.",
    "..OTTtTtO.",
    "..OTTSTtO.",
]
SIDE_UP_ARM_F = [  # brazo adelante
    "...OOOO...",
    "..OHHHHO..",
    ".OHHHHHHO.",
    ".OHHHHSSO.",
    ".OHHHSESSO",
    ".OhHHSSsO.",
    "..OhOSsO..",
    "..OTTTTtO.",
    "..OTTTttO.",
    "..OTTTOtSO",
    "..OTTTtOO.",
]
SIDE_UP_ARM_B = [  # brazo atras
    "...OOOO...",
    "..OHHHHO..",
    ".OHHHHHHO.",
    ".OHHHHSSO.",
    ".OHHHSESSO",
    ".OhHHSSsO.",
    "..OhOSsO..",
    "..OTTTTtO.",
    ".OtTTTTtO.",
    "OSOtTTTtO.",
    ".OOTTTTtO.",
]
LEGS_FRONT = {
    'n': [".OPPPPppO.", ".OPPOOppO.", ".OPO..OpO.", ".OBO..OBO.", ".OOO..OOO."],
    'l': [".OPPPPppO.", ".OPPOOppO.", ".OBO..OpO.", ".OOO..OBO.", "......OOO."],
    'r': [".OPPPPppO.", ".OPPOOppO.", ".OPO..OBO.", ".OBO..OOO.", ".OOO......"],
}
LEGS_SIDE = {
    'n': ["...OPPpO..", "...OPPpO..", "...OPPpO..", "...OBBBBO.", "...OOOOOO."],
    'a': ["...OPPpO..", "..OPpOPPO.", "..OpO.OPO.", ".OBBO.OBBO", ".OOOO.OOOO"],
    'b': ["...OPPpO..", "..OPPOPpO.", "..OPO.OpO.", ".OBBO.OBBO", ".OOOO.OOOO"],
}
LAYER = {'H': 'pelo', 'h': 'pelo', 'S': 'cuerpo', 's': 'cuerpo', 'E': 'cuerpo',
         'T': 'ropa', 't': 'ropa', 'P': 'ropa', 'p': 'ropa', 'B': 'ropa'}
CAPAS = ['cuerpo', 'ropa', 'pelo']


def frame_grid(upper, legs, upper_dy, fill_gap=False):
    """Arma la figura en una grilla de 16x24 (caracter por pixel), abajo al centro."""
    g = [['.'] * 16 for _ in range(24)]
    x0, y0 = 3, 8

    def draw(rows, y):
        for j, row in enumerate(rows):
            for i, ch in enumerate(row):
                if ch != '.' and 0 <= y + j < 24:
                    g[y + j][x0 + i] = ch
    draw(legs, y0 + 11)
    if fill_gap:
        draw(legs[:1], y0 + 10)
    draw(upper, y0 + upper_dy)
    return g


def outline_layers(g):
    """Cada pixel de contorno va a la capa del vecino interior mas comun."""
    out = [[None] * 16 for _ in range(24)]
    for y in range(24):
        for x in range(16):
            ch = g[y][x]
            if ch in LAYER:
                out[y][x] = LAYER[ch]
            elif ch == 'O':
                votes = {}
                for dx, dy in [(0, 1), (1, 0), (-1, 0), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1)]:
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < 16 and 0 <= yy < 24 and g[yy][xx] in LAYER:
                        lay = LAYER[g[yy][xx]]
                        votes[lay] = votes.get(lay, 0) + (2 if dx == 0 or dy == 0 else 1)
                out[y][x] = max(votes, key=votes.get) if votes else 'ropa'
    return out


def render(g, pal, only=None):
    c = Canvas(16, 24)
    lay = outline_layers(g)
    for y in range(24):
        for x in range(16):
            ch = g[y][x]
            if ch == '.':
                continue
            if only and lay[y][x] != only:
                continue
            c.put(x, y, pal[ch])
    return c


def mirror(c):
    m = Canvas(c.w, c.h)
    m.rgb = c.rgb[:, ::-1].copy()
    m.a = c.a[:, ::-1].copy()
    return m


def palette(hair, hair_d, skin, skin_d, shirt, shirt_d, pants, pants_d, boots):
    return {'O': PLUM, 'H': hair, 'h': hair_d, 'S': skin, 's': skin_d, 'E': EYE,
            'T': shirt, 't': shirt_d, 'P': pants, 'p': pants_d, 'B': boots}


def frames_for(direction):
    """6 cuadros: quieto 0, quieto 1, caminar 0..3."""
    if direction == 'abajo':
        up, legs = FRONT_UP, LEGS_FRONT
        seq = [(up, 'n', 0, False), (up, 'n', 1, False),
               (up, 'n', 0, False), (up, 'l', -1, True), (up, 'n', 0, False), (up, 'r', -1, True)]
    elif direction == 'arriba':
        up, legs = BACK_UP, LEGS_FRONT
        seq = [(up, 'n', 0, False), (up, 'n', 1, False),
               (up, 'n', 0, False), (up, 'r', -1, True), (up, 'n', 0, False), (up, 'l', -1, True)]
    else:
        legs = LEGS_SIDE
        seq = [(SIDE_UP, 'n', 0, False), (SIDE_UP, 'n', 1, False),
               (SIDE_UP_ARM_B, 'a', 0, False), (SIDE_UP, 'n', -1, True),
               (SIDE_UP_ARM_F, 'b', 0, False), (SIDE_UP, 'n', -1, True)]
    return [frame_grid(u, legs[l], dy, fg) for (u, l, dy, fg) in seq]


DIRS = ['abajo', 'arriba', 'lado']


def build(pal):
    """Hojas de 6x3 cuadros de 16x24: filas abajo, arriba, lado (mirando a la derecha)."""
    grids = [g for d in DIRS for g in frames_for(d)]
    full = sheet([render(g, pal) for g in grids], 6)
    layers = {lay: sheet([render(g, pal, only=lay) for g in grids], 6) for lay in CAPAS}
    return full, layers


JUGADOR = palette(hair=K[1], hair_d=K[0], skin=hexc('f2c8a0'), skin_d=hexc('d9a77f'),
                  shirt=R[2], shirt_d=R[1], pants=WA[1], pants_d=WA[0], boots=hexc('5a3a2a'))
VISITANTES = [  # los colores de los visitantes del mockup
    palette(hexc('9a5032'), hexc('74391f'), hexc('f2c8a0'), hexc('d9a77f'), hexc('b56fa3'), hexc('8c5480'), hexc('4a4a62'), hexc('383848'), hexc('5a3a2a')),
    palette(hexc('6b4230'), hexc('4f2f22'), hexc('f2c8a0'), hexc('d9a77f'), hexc('3e8fa8'), hexc('2f6f84'), D[2], D[1], hexc('5a3a2a')),
    palette(hexc('e6be6e'), hexc('c49a4c'), hexc('eab996'), hexc('cf9a78'), hexc('6c8fc9'), hexc('516fa0'), hexc('585870'), hexc('424256'), hexc('5a3a2a')),
    palette(hexc('3e2a2a'), hexc('2a1c1c'), hexc('c99670'), hexc('a87a58'), hexc('d9a441'), hexc('b0832c'), hexc('5a6e50'), hexc('44543c'), hexc('5a3a2a')),
]
