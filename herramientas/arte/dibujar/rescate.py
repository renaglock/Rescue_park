"""Lo de los rescates en el bosque: la red, la basura, las ramas de la tormenta, la caja de transporte y las ruinas del invernadero.

    python rescate.py lamina.png   mira los dibujos sin tocar las hojas
    python rescate.py              escribe sprites/objetos/{rescate,red_32,invernadero}.txt
"""
import sys

import numpy as np

from lienzo import Canvas, preview, write_sheet
from mapas import small

SMALL = {
    "bolsa": """
        .....oo..oo.....
        .....oqooqo.....
        ......oqqo......
        .....opAqpo.....
        ....oqArrqpo....
        ...oqArrrqqpo...
        ..oqArrqqrqqpo..
        ..oqrrqqrrqppo..
        ..oqrqqrrqqppo..
        ..opqqrrqqpppo..
        ...oppqqpppoo...
        ....ooooooo.....""",
    "botellas": """
        ................
        ......jj........
        .....jttj.......
        .....jmkj.......
        ....jmmlkj......
        ....jAmlkj......
        ....jAwwkj......
        ....jmwwkj..oo..
        ....jmmlkj.orqo.
        ....jmllkjorttqo
        ....jllkkjoqttpo
        .....jjjj..oooo.""",
    "ramas_caidas": """
        ............44..
        ..ee.......4764.
        .ehge.ee..47664.
        .eghgehge.4664e.
        ..eeghhgee.44ehe
        .44.eeghhge.ehge
        4774.ehgghgehge.
        46764ehgeghhge..
        .4664hge.eghhge.
        ..eehge.ooeeghhe
        .ehhge.orqpo.ege
        .egge.orqqppo.ee
        ..ee..oqqpppo...
        .......ooooo....""",
    "letrero": """
        ................
        ....44...44.....
        ...4764.4764....
        ..eeeeeeeeeeeee.
        .eihhhhhhhhhhhge
        .ehggg5gggggggge
        .ehgg565gg55ggge
        .ehg56665g555gge
        .ehgg5g5ggggggge
        .egffffffffffffe
        ..eeeeegfeeeeee.
        ......ehfe......
        ......ehfe......
        ......ehfe......
        .5....ehfe..5...
        565.4eehfee565..
        .4...eeeeee.4...""",
    "caja": """
        ................
        ....eeeeeeee....
        ....ehhhhhhe....
        .eeeeeeeeeeeeee.
        eihhhhhhhhhhhhge
        ehggggggggggggge
        eeeeeeeeeeeeeeee
        ehexxexxexxexxhe
        ehexxexxexxexxge
        ehexxexxexxexxge
        ehexxexxexxexxge
        eeeeeeeeeeeeeeee
        ehhhggggggggggge
        eeeeeeeeeeeeeeee""",
}


def net(size):
    """Una malla en rombos con el borde caído; deja ver al animal por los hoyos."""
    c = Canvas(size, size)
    step = 5 if size == 16 else 7
    dome = c.ell(size / 2 - 0.5, size - 1, size / 2 - 0.5, size * 0.74) & (c.yy < size)
    c.fill(dome & (((c.xx + c.yy) % step == 0) | ((c.xx - c.yy) % step == 0)), "c")
    c.fill(c.edge(dome) & (c.yy < size - 1), "f")
    knots = dome & ((c.xx + c.yy) % step == 0) & ((c.xx - c.yy) % step == 0)
    c.fill(knots, "f")
    for x in range(1, size - 1, 4):
        c.put(x, size - 1, "f"), c.put(x + 1, size - 1, "g")
    return c


def greenhouse():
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
            if n < 3:
                # Roto: quedan puntas pegadas al marco
                shard = pane & (((c.xx - x0) + (c.yy - y0) < 7) | ((x0 + 10 - c.xx) + (y1 - c.yy) < 5))
                c.fill(pane, "4"), c.fill(shard, "m")
                continue
            c.fill(pane, "l" if n < 7 else "m")
            c.fill(pane & ((c.xx + c.yy) % 23 < 3), "n")
            c.fill(pane & ((c.xx + c.yy) % 23 == 6), "n")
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
    # El sello de la reserva sobre la puerta: un sol que nace
    sun = c.ell(47.5, 41, 6, 6) & (c.yy <= 41)
    c.fill(sun, "C"), c.fill(c.edge(sun), "D")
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
    return c


def sheets():
    return {
        "objetos/rescate": {**{name: small(text) for name, text in SMALL.items()}, "red": net(16)},
        "objetos/red_32": {"red": net(32)},
        "objetos/invernadero": {"invernadero": greenhouse()},
    }


if __name__ == "__main__":
    if len(sys.argv) > 1:
        preview([c for frames in sheets().values() for c in frames.values()], sys.argv[1], 7, 8)
    else:
        for name, frames in sheets().items():
            write_sheet(name, frames, note="lo dibuja dibujar/rescate.py")
