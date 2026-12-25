"""Lo de los rescates en el bosque: la red, la basura, las ramas de la tormenta, la caja de transporte y las ruinas del invernadero.

    python rescate.py lamina.png   mira los dibujos sin tocar las hojas
    python rescate.py              escribe sprites/objetos/{rescate,letrero,red_32,invernadero}.txt
"""
import sys

import numpy as np

from lienzo import Canvas, preview, write_sheet
from mapas import small

SMALL = {
    # Una bolsa negra de basura, amarrada, con una lata y un papel que se salieron
    "bolsa": """
        ......oo.oo.....
        ......oqoqo.....
        .......oxo......
        ......oqpo......
        ....ooqqqpoo....
        ...oqrqpqppppo..
        ..oqrrqqpqpppo..
        ..oqrqqpppqppo..
        .oqqrqppqpppppo.
        .oqqqpppppqpppo.
        .oqqppqpppppppo.
        .opqpppqpppppoo.
        ..oppppppppppo..
        ...oooooooooo...""",
    # Una botella de vidrio parada, otra tirada y una lata
    "botellas": """
        ....jj..........
        ....jj..........
        ....kk..........
        ...jmlj.........
        ..jmmllj........
        ..jnmllj........
        ..jAAAAj........
        ..jAuuBj...ooo..
        ..jAAABj..orrqo.
        ..jmmlkj..oqqpo.
        ..jmllkj..twutt.
        ..jmllkj..twutt.
        ..jllkkj..oqqpo.
        ...jjjj....ooo..""",
    "letrero": """
        ................
        ..eeeeeeeeeeeee.
        .eihhhhhhhhhhhge
        .ehgggggdgggggge
        .ehggggdddggggge
        .ehgggdddddgggge
        .ehggggdddggggge
        .ehggdddddddggge
        .ehgggggeggggfge
        .egffffffffffffe
        ..eeeeehfeeeeee.
        ......ehfe......
        ......ehfe......
        ......ehfe......
        .....4ehfe4.....
        ....464hf464....
        ....44444444....""",
    # Lo que botó la tormenta y corta el paso: una rama gruesa con sus hojas y una piedra
    "ramas_caidas": """
        ..........444...
        ..444....476444.
        .476444.47766654
        4776665446766554
        46766554.4665544
        .4665544eh44444.
        ..44444ehggfe...
        ...4764hgffe....
        ...46654fee.....
        ...e444fe.......
        ..ehggfe...ooo..
        .ehgffe...orrqo.
        eigfee...orrqqpo
        eife.....oqqqppo
        efe......oqpppoo
        .e........ooooo.""",
    # La caja de transporte: tapa de madera con manilla, reja al frente y paja adentro
    "caja": """
        .....eeeeee.....
        ....eihhhhge....
        ....ee....ee....
        ..eeeeeeeeeeee..
        .eiiiiiiihhhhge.
        eihhhhhhhhhhggge
        eeeeeeeeeeeeeeee
        ehgyryyryyqyyqge
        ehgyryyryyqyyqge
        ehgyryyryyqyyqge
        ehgdrsdrdsqsdqge
        ehgsrssrssqssqge
        eeeeeeeeeeeeeeee
        ehhhhhhhhhhhhgge
        eeeeeeeeeeeeeeee
        .ee..........ee.""",
}


def net(size):
    """Una red de pesca tirada encima: rombos parejos de cuerda fina, el borde y sus flotadores."""
    c = Canvas(size, size)
    big = size > 16
    middle = (size - 1) / 2
    # Un paño que cayó: ancho y de lomo plano, no una campana
    dome = (np.abs(c.xx - middle) / (size / 2)) ** 2.4 + (np.abs(c.yy - (size - 2)) / (size * (0.74 if big else 0.84))) ** 2 <= 1
    dome &= c.yy <= size - 2
    down, up = (5, 2) if big else (1, 1)
    ropes = dome & (((c.xx + c.yy) % 8 == down) | ((c.xx - c.yy) % 8 == up))
    if not big:
        # Las cuerdas que taparían los ojos de las especies chicas
        for x, y in ((5, 4), (6, 11), (7, 10), (10, 9)):
            ropes[y, x] = False
    c.fill(ropes, "g"), c.fill(ropes & (c.xx < size * 0.5), "h")
    c.fill(c.edge(dome), "f")
    # La cuerda del borde, con sus flotadores
    c.fill(dome & (c.yy == size - 2), "e")
    for x in range(1, size - 2, 6 if big else 4):
        c.rect(x, size - 2, x + 1, size - 1, "u"), c.put(x, size - 2, "v"), c.put(x + 1, size - 1, "t")
    return c


def greenhouse(snow=False):
    """Un invernadero grande de fierro oxidado: techo a dos aguas con vidrios rotos, tomado por el bambú y la enredadera."""
    w, h = 96, 72
    c = Canvas(w, h)
    roof = (c.yy >= 6 + np.abs(c.xx - 47.5) * 0.52) & (c.yy < 34) & (c.xx > 1) & (c.xx < 94)
    wall = (c.yy >= 34) & (c.yy < 70) & (c.xx > 4) & (c.xx < 91)
    c.fill(wall, "5"), c.fill(roof, "6")
    # Los vidrios que quedan, con el reflejo en diagonal
    for x0 in range(5, 90, 11):
        for y0, y1, part in ((35, 50, wall), (52, 67, wall), (8, 32, roof)):
            n = (x0 * 7 + y0 * 3) % 10
            pane = part & (c.xx >= x0) & (c.xx < x0 + 11) & (c.yy >= y0) & (c.yy <= y1)
            if n < 4:
                # Roto: quedan puntas pegadas al marco
                shard = pane & (((c.xx - x0) + (c.yy - y0) < 7) | ((x0 + 10 - c.xx) + (y1 - c.yy) < 5))
                c.fill(pane, "4"), c.fill(shard, "m")
                continue
            c.fill(pane, "l" if n < 7 else "m")
            c.fill(pane & ((c.xx + c.yy) % 23 < 2), "n")
            # La mugre de los años, abajo de cada vidrio
            if n % 3:
                grime = y1 - 2 - np.array([0, 0, 1, 2, 2, 1, 0, 1, 1, 3, 2])[(c.xx - x0 + n) % 11]
                c.fill(pane & (c.yy > grime), "k" if n < 7 else "l")
    # El fierro
    for x in range(4, 92, 11):
        for y in range(6, 70):
            if (roof | wall)[y, x]:
                c.put(x, y, "g" if (y * 5 + x) % 9 < 3 else "f"), c.put(x + 1, y, "e")
    for y in (34, 51, 68):
        c.rect(3, y, 92, y, "h"), c.rect(3, y + 1, 92, y + 1, "e")
    for x in range(0, 96):
        y = int(5 + abs(x - 47.5) * 0.52)
        c.rect(x, y, x, y + 1, "g"), c.put(x, y + 2, "e"), c.put(x, y - 1, "e")
    c.rect(3, 35, 3, 69, "e"), c.rect(92, 35, 92, 69, "e")
    c.rect(2, 70, 93, 71, "o"), c.rect(2, 70, 93, 70, "q")
    # La puerta, abierta y oscura
    c.rect(38, 44, 57, 71, "e"), c.rect(40, 46, 55, 71, "y"), c.rect(41, 47, 46, 71, "4")
    c.rect(38, 44, 57, 44, "h")
    # El sello de la reserva sobre la puerta, en su tablero: un sol que nace
    c.rect(36, 34, 59, 43, "e"), c.rect(37, 35, 58, 42, "f"), c.rect(37, 35, 58, 35, "g")
    sun = c.ell(47.5, 42, 5, 5) & (c.yy <= 41)
    c.fill(sun, "C")
    for x0, y0, dx, dy in ((41, 41, -1, 0), (42, 38, -1, -1), (47, 35, 0, 0), (53, 38, 1, -1), (54, 41, 1, 0)):
        c.put(x0, y0, "C"), c.put(x0 + dx, y0 + dy, "D"), c.put(x0 + 2 * dx, y0 + 2 * dy, "D")
    # Bambú que sale por el techo
    for x, top, bottom in ((14, 6, 33), (19, 1, 31), (76, 3, 32), (82, 9, 35)):
        c.rect(x - 1, top, x + 2, bottom, "4"), c.rect(x, top, x + 1, bottom, "6"), c.rect(x, top, x, bottom, "8")
        for y in range(top + 4, bottom, 7):
            c.rect(x - 1, y, x + 2, y, "4")
            side = 1 if y % 2 else -1
            for i in range(4):
                c.put(x + (2 if side > 0 else -1) + side * i, y - i // 2, "7"), c.put(x + (2 if side > 0 else -1) + side * i, y - i // 2 + 1, "5")
    # Enredadera en las esquinas
    rng = np.random.default_rng(4)
    for cx, y0, y1 in ((6, 36, 70), (12, 50, 70), (88, 38, 70), (81, 55, 70), (66, 60, 70), (28, 62, 70)):
        for y in range(y0, y1, 3):
            x = cx + int(rng.integers(-2, 3))
            leaf = c.ell(x, y, 3.2, 2.4)
            c.fill(leaf, "5"), c.fill(leaf & (c.xx + c.yy < x + y), "6"), c.put(x - 1, y - 1, "7"), c.fill(c.edge(leaf) & (c.yy > y), "4")
    if snow:
        # En el techo, los travesaños y el cartel
        for y, x0, x1 in ((34, 14, 35), (34, 60, 82), (51, 14, 37), (51, 58, 82)):
            c.rect(x0, y - 1, x1, y - 1, "A"), c.rect(x0, y, x1, y, "0")
        c.rect(35, 32, 60, 32, "p"), c.rect(35, 33, 60, 33, "A"), c.rect(36, 34, 59, 34, "0"), c.rect(37, 43, 58, 43, "0")
        for x in range(0, 96):
            y = int(4 + abs(x - 47.5) * 0.52)
            c.put(x, y - 3, "p"), c.rect(x, y - 2, x, y, "A" if x < 48 else "0"), c.put(x, y + 1, "1")
    return c


def sheets():
    return {
        "objetos/rescate": {**{name: small(SMALL[name]) for name in ("bolsa", "botellas", "ramas_caidas", "caja")}, "red": net(16)},
        # Aparte, porque es lo único de aquí que está siempre afuera y se nieva
        "objetos/letrero": {"letrero": small(SMALL["letrero"])},
        "objetos/red_32": {"red": net(32)},
        "objetos/invernadero": {"invernadero": greenhouse()},
        "objetos/invernadero_invierno": {"invernadero": greenhouse(True)},
    }


if __name__ == "__main__":
    if len(sys.argv) > 1:
        preview([c for frames in sheets().values() for c in frames.values()], sys.argv[1], 7, 8)
    else:
        for name, frames in sheets().items():
            write_sheet(name, frames, note="lo dibuja dibujar/rescate.py")
