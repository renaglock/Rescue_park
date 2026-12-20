"""Copito (conejo blanco, 16x16) y otros animales pequenos del mockup."""
from base import *

RABBIT_PAL = {'O': hexc('6e5a70'), 'W': hexc('faf6f0'), 'w': hexc('d6cede'), 'P': hexc('eca0a8'),
              'K': EYE, 'G': L[3], 'g': L[2], 'B': hexc('f2a0b0')}

FRENTE = [
    "..O.....O..",
    ".OWO...OWO.",
    ".OPO...OPO.",
    ".OWO...OwO.",
    "..OWWWWWO..",
    ".OWWWWWWwO.",
    "OWWKWWWKWwO",
    "OWWWWPWWWwO",
    ".OWWWWWWwO.",
    "..OwwOOwwO.",
    "...OO..OO..",
]
FRENTE_OREJA = [  # oreja izquierda que se mueve
    ".O......O..",
    "OWO....OWO.",
    "OPO....OPO.",
    ".OWO...OwO.",
    "..OWWWWWO..",
    ".OWWWWWWwO.",
    "OWWKWWWKWwO",
    "OWWWWPWWWwO",
    ".OWWWWWWwO.",
    "..OwwOOwwO.",
    "...OO..OO..",
]
COME_0 = [
    "...........",
    "..O.....O..",
    ".OWO...OWO.",
    ".OPO...OPO.",
    ".OWOWWWOwO.",
    ".OWWWWWWwO.",
    "OWWwWWWwWwO",
    "OWWWWPWWWwO",
    ".OWWGGGWwO.",
    "..OwgGgwwO.",
    "...OO..OO..",
]
COME_1 = [
    "...........",
    "..O.....O..",
    ".OWO...OWO.",
    ".OPO...OPO.",
    ".OWOWWWOwO.",
    ".OWWWWWWwO.",
    "OWWwWWWwWwO",
    "OWWWWPWWWwO",
    ".OWWWGWWwO.",
    "..OwwgwwwO.",
    "...OO..OO..",
]
FELIZ = [
    "..O.....O..",
    ".OWO...OWO.",
    ".OPO...OPO.",
    ".OWO...OwO.",
    "..OWWWWWO..",
    ".OWWWWWWwO.",
    "OWWOWWWOWwO",
    "OWBWWPWWBwO",
    ".OWWWWWWwO.",
    "..OwwOOwwO.",
    "...OO..OO..",
]
LADO = [
    ".......OO....",
    "......OWWO...",
    "......OWPO...",
    ".......OWO...",
    "..OOOOOOWWO..",
    ".OWWWWWWWKWO.",
    "OwWWWWWWWWWPO",
    "OwWWWWWWWWWO.",
    "OwwWWWWWWwO..",
    ".OwwOOOOwwO..",
    "..OO....OO...",
]
LADO_ESTIRADO = [
    ".......OO....",
    "......OWWO...",
    "......OWPO...",
    ".......OWO...",
    "..OOOOOOWWO..",
    ".OWWWWWWWKWO.",
    "OwWWWWWWWWWPO",
    "OwWWWWWWWWWO.",
    "OwwWWWWWWwO..",
    "OwwOOOOOOwwO.",
    "OO........OO.",
]
LADO_RECOGIDO = [
    ".......OO....",
    "......OWWO...",
    "......OWPO...",
    ".......OWO...",
    "..OOOOOOWWO..",
    ".OWWWWWWWKWO.",
    "OwWWWWWWWWWPO",
    "OwWWWWWWWWWO.",
    "OwwWWWWWWwO..",
    ".OOwwwwwwO...",
    "...OOOOOO....",
]


def draw(rows, pal, dx=0, dy=0):
    c = Canvas(16, 16)
    w, h = len(rows[0]), len(rows)
    c.sprite((16 - w + 1) // 2 + dx, 16 - h + dy, rows, pal)
    return c


def copito():
    """Hoja de 6x2: fila 1 de frente (quieto 0-1, come 0-1, feliz 0-1); fila 2 de lado mirando a la derecha (salto 0-3)."""
    p = RABBIT_PAL
    frames = [draw(FRENTE, p), draw(FRENTE_OREJA, p), draw(COME_0, p), draw(COME_1, p),
              draw(FELIZ, p, dy=-2), draw(FELIZ, p),
              draw(LADO, p), draw(LADO_ESTIRADO, p, dy=-2), draw(LADO_RECOGIDO, p, dy=-3), draw(LADO, p, dy=-1)]
    frames += [Canvas(16, 16), Canvas(16, 16)]
    return sheet(frames, 6)


HEDGE = ["....OOOOOO....", "..OOSHSHSHOO..", ".OSHSDSHSDSSO.", "OSDSHSDSHSFFFO", "OSSSDSSSSFfFNO", ".OOOOOOOOOOOO."]
HEDGE_PAL = {'O': hexc('3e2630'), 'S': hexc('8a5a3b'), 'H': hexc('b88458'), 'D': hexc('5e3a2a'),
             'F': hexc('f0d4ac'), 'f': hexc('d8b28a'), 'N': EYE}
TURTLE = ["...OOOOO....", "..OGHGHGO...", ".OGHgHgHGOO.", ".OGGgGgGGOLO", "..OLOOOLO.OO", "...O...O...."]
TURTLE_PAL = {'O': hexc('2f4a34'), 'G': hexc('6b8f3a'), 'g': hexc('557530'), 'H': hexc('9cbf5a'), 'L': hexc('b6cc72')}


def otros():
    """Erizo y tortuga del mockup, de lado, un cuadro cada uno (semilla para animarlos despues)."""
    return sheet([draw(HEDGE, HEDGE_PAL), draw(TURTLE, TURTLE_PAL)], 2)
