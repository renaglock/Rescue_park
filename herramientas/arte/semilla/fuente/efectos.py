"""Sombras, iconos que saltan sobre los animales, polvo y los iconos del HUD."""
from base import *

ICON_PAL = {'O': PLUM, 'R': HEART, 'r': hexc('a8364a'), 'W': CREAM, 'Y': YEL, 'y': hexc('c99a2e'), 'B': WA[2],
            'b': WA[1], 'L': WA[4], 'N': hexc('4a2f66'), 'n': hexc('8e5bb0'), 'G': ST[3], 'g': ST[2], 'M': hexc('f3ebcb'),
            'm': hexc('dcd1ae'), 'K': K[3], 'k': K[2]}

HEART_S = [".OO.OO.", "ORROrRO", "ORWRRrO", "ORRRRrO", ".ORRrO.", "..ORO..", "...O..."]
NOTE_S = ["...OOO", "..OnnO", "..OnOO", "..On..", ".OOn..", "OnnO..", "OnnO..", ".OO..."]
DROP_S = ["..O..", ".OBO.", ".OBO.", "OBLBO", "OBBbO", "ObbbO", ".OOO."]
BUBBLE_S = [".OOOOOOO.", "OWRRWRRWO", "OWRRRRRWO", "OWWRRRWWO", "OWWWRWWWO", ".OOOOOOO.", "...OO....", "....O...."]
ZZZ_S = ["......OOOO", "........O.", ".......O..", "......OOOO", "OOOOO.....", "...O......", "..O.......", ".O........", "OOOOO....."]
COIN_S = ["....OOOOOO....", "...OYYYYYYO...", "..OYYWYYYYyO..", ".OYYWYYYYYYyO.", ".OYWYYYyyYYyO.",
          ".OYWYYyYYYYyO.", ".OYWYYyYYYYyO.", ".OYYYYYyyYYyO.", ".OYYYYYYYYYyO.", "..OYYYYYYYyO..",
          "...OyyyyyyO...", "....OOOOOO...."]
SUN_S = ["......O.......", "...O..Y..O....", "....O.Y.O.....", "......Y.......", "..O.OOOOO.O...",
         "...OYYYYYO....", "OYYOYWYYYOYYO.", "...OYYYYYO....", "...OYYYyyO....", "..O.OOOOO.O...",
         "......Y.......", "....O.Y.O.....", "...O..Y..O....", "......O......."]
MOON_S = ["....OOOO.....", "..OOMMMMO....", ".OMMMMMOO....", ".OMMmMO......", "OMMMMMO......",
          "OMMMMMO......", "OMmMMMO......", "OMMMMMMO.....", ".OMMMMMMOOO..", ".OMMmMMMMMMO.",
          "..OOMMMMMOO..", "....OOOOO...."]


def icon(rows, w=16, h=16):
    c = Canvas(w, h)
    c.sprite((w - len(rows[0])) // 2, (h - len(rows)) // 2, rows, ICON_PAL)
    return c


def shadow(w, h, rx, ry):
    c = Canvas(w, h)
    c.fill(c.ell((w - 1) / 2, (h - 1) / 2, rx, ry), PLUM)
    return c


def dust(frame):
    c = Canvas(8, 8)
    r = [2.6, 3.2, 2.2][frame]
    m = c.ell(3.5, 4.5 - frame * 0.6, r, r * 0.8)
    if frame == 2:
        m &= c.CHK > 0
    c.fill(m, D[4])
    c.fill(m & (c.YY > 4.5 - frame * 0.6), D[3])
    return c


def sparkle(frame):
    c = Canvas(8, 8)
    pts = [(3, 1), (3, 2), (1, 3), (2, 3), (4, 3), (5, 3), (3, 4), (3, 5)] if frame == 0 else [(3, 2), (2, 3), (4, 3), (3, 4)]
    for (x, y) in pts:
        c.put(x, y, CREAM)
    c.put(3, 3, YEL)
    return c


def efectos():
    """Fila de iconos de 16x16: corazon, nota, gota, burbuja con corazon, zzz; despues moneda, sol, luna."""
    return sheet([icon(HEART_S), icon(NOTE_S), icon(DROP_S), icon(BUBBLE_S), icon(ZZZ_S),
                  icon(COIN_S), icon(SUN_S), icon(MOON_S)], 8)


def chicos():
    """Polvo (3 cuadros) y brillo (2 cuadros), de 8x8."""
    return sheet([dust(0), dust(1), dust(2), sparkle(0), sparkle(1)], 5)
