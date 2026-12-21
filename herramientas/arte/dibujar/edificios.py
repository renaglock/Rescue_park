"""Edificios, servicios y decoraciones grandes del catálogo. Uso: python edificios.py [vista.png]"""
import sys

import numpy as np

from lienzo import Canvas, preview, write_sheet

RED_ROOF = ("e", "t", "u", "v")
BLUE_ROOF = ("j", "j", "k", "l")
GREEN_ROOF = ("4", "4", "5", "6")


def roof(c, x0, x1, y0, y1, tones, slope=3):
    """Techo de tejas en trapecio: cada fila de tejas tiene luz arriba, sombra abajo y juntas corridas."""
    outline, shade, base, light = tones
    height = y1 - y0
    for y in range(y0, y1 + 1):
        inset = round(slope * (1 - (y - y0) / height))
        row, line = divmod(y - y0 - 1, 4)
        for x in range(x0 + inset, x1 - inset + 1):
            tone = light if line == 0 else shade if line == 3 or (x + row * 3) % 6 == 0 else base
            if x > x1 - inset - 3 and tone == light:
                tone = base
            c.put(x, y, tone)
        c.put(x0 + inset, y, outline), c.put(x1 - inset, y, outline)
    for x in range(x0 + slope, x1 - slope + 1):
        c.put(x, y0, outline)
    for x in range(x0, x1 + 1):
        c.put(x, y1, outline)


def wall(c, x0, x1, y0, y1):
    """Pared de tablas crema con la sombra del alero y el lado derecho más oscuro."""
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            # Las juntas de las tablas y la franja en sombra de la derecha.
            c.put(x, y, "dcb"[((y - y0) % 4 == 3) + (x >= x1 - 3)])
        c.put(x0, y, "a"), c.put(x1, y, "9")
    for x in range(x0 + 1, x1):
        c.put(x, y0, "a"), c.put(x, y0 + 1, "b")
    for x in range(x0, x1 + 1):
        c.put(x, y1, "9")


def window(c, x, y, w=8, h=7):
    c.rect(x, y, x + w - 1, y + h - 1, "l")
    c.rect(x + 1, y + 1, x + w - 2, y + 2, "m")
    c.frame(x, y, x + w - 1, y + h - 1, "f")
    # El reflejo, un solo trazo en diagonal.
    for i in range(3):
        c.rect(x + 1 + i, y + h - 3 - i, x + 2 + i, y + h - 3 - i, "n")
    c.rect(x - 1, y + h, x + w, y + h, "e")


def door(c, x, y, w=8, h=13):
    c.rect(x, y, x + w - 1, y + h - 1, "g")
    c.rect(x + 1, y + 1, x + 2, y + h - 1, "h")
    c.frame(x, y, x + w - 1, y + h - 1, "f")
    c.rect(x + 1, y + 5, x + w - 2, y + 5, "f")
    c.put(x + w - 3, y + 7, "C")


def awning(c, x0, x1, y, colors, height=4):
    """Toldo de rayas de 2 px con el borde ondulado."""
    a, a_dark, b, b_dark = colors
    for x in range(x0, x1 + 1):
        first = (x - x0) // 2 % 2 == 0
        for j in range(height):
            c.put(x, y + j, (a_dark if first else b_dark) if j == height - 1 else (a if first else b))
        if first:
            c.put(x, y + height, a_dark)


def clinic():
    c = Canvas(48, 48)
    wall(c, 3, 44, 21, 47)
    roof(c, 0, 47, 3, 21, BLUE_ROOF, 4)
    window(c, 7, 30), window(c, 33, 30)
    door(c, 20, 34, 8, 14)
    # El cartel con la huella: aquí se cuida a los animales.
    c.rect(17, 20, 30, 31, "A")
    c.frame(17, 20, 30, 31, "e")
    c.stamp(18, 21, """
        ............
        ...kk..kk...
        ...kk..kk...
        ............
        .kk.kkkk.kk.
        .kk.kkkk.kk.
        ...kkkkkk...
        ...kkkkkk...
        ............""")
    for x in (8, 11, 13, 34, 37, 39):
        c.put(x, 38, "6"), c.put(x + 1, 38, "7")
    c.rect(18, 47, 29, 47, "p")
    return c


def souvenir_shop():
    c = Canvas(64, 64)
    wall(c, 4, 59, 27, 63)
    roof(c, 0, 63, 5, 27, RED_ROOF, 5)
    for x in (9, 43):
        window(c, x, 42, 12, 10)
        awning(c, x - 1, x + 12, 37, ("E", "K", "A", "B"))
        for i, flower in enumerate("wCEwCE"):
            c.put(x + 1 + i * 2, 51, flower), c.put(x + 2 + i * 2, 51, "6")
    # En las vitrinas, un peluche y una taza.
    c.stamp(13, 45, """
        B...B
        BBBBB
        ByByB
        BBKBB
        .BBB.""")
    c.stamp(46, 44, """
        ..A.....
        .A......
        wwwww...
        wwwwAAA.
        wwwwt.A.
        wwwwAAA.
        .wwt....""")
    door(c, 27, 47, 10, 16)
    c.rect(24, 30, 39, 42, "h")
    c.rect(25, 31, 38, 31, "i")
    c.frame(24, 30, 39, 42, "e")
    # Una bolsa de regalo con un corazón.
    c.stamp(28, 32, """
        ..eeee..
        .e....e.
        AAAAAAAB
        AwwAwwAB
        AwwwwwAB
        AAwwwAAB
        AAAwAAAB
        BBBBBBBB""")
    c.rect(25, 63, 38, 63, "p")
    return c


def food_stand():
    c = Canvas(32, 32)
    c.rect(2, 9, 3, 31, "g"), c.rect(28, 9, 29, 31, "f")
    c.rect(4, 11, 27, 18, "e")
    # Adentro: la olla con vapor y el canasto de sopaipillas.
    c.stamp(7, 12, """
        ..A...
        .A....
        ..A...
        qqqqqq
        oppppo
        opppoo""")
    c.stamp(17, 14, """
        .hCh.hC.
        hCChhCCh
        gggggggg
        gfgfgfgf""")
    c.rect(1, 19, 30, 20, "i"), c.rect(1, 21, 30, 21, "g")
    c.rect(2, 22, 29, 30, "h")
    for x in range(2, 30, 4):
        c.rect(x, 22, x, 30, "g")
    c.rect(2, 22, 29, 22, "g"), c.rect(2, 31, 29, 31, "e")
    c.rect(1, 22, 1, 31, "e"), c.rect(30, 22, 30, 31, "e")
    awning(c, 0, 31, 3, ("w", "t", "A", "B"), 7)
    c.rect(1, 2, 30, 2, "e")
    c.rect(11, 23, 20, 29, "A"), c.frame(11, 23, 20, 29, "f")
    c.stamp(13, 25, """
        .hhhh.
        hCCChh
        .hhhh.""")
    return c


def bathroom():
    c = Canvas(32, 32)
    wall(c, 2, 29, 13, 31)
    for x in (5, 19):
        door(c, x, 20, 8, 11)
        c.rect(x + 2, 21, x + 5, 23, "l"), c.put(x + 3, 22, "n"), c.put(x + 4, 21, "n")
    roof(c, 0, 31, 1, 13, GREEN_ROOF, 3)
    # El letrero con las dos figuras, colgado del alero.
    c.rect(8, 9, 23, 18, "A"), c.frame(8, 9, 23, 18, "e")
    c.stamp(9, 10, """
        AAAkkAAAAKKAAA
        AAAkkAAAAKKAAA
        AAAAAAAAAAAAAA
        AAkkkkAAKKKKAA
        AAkkkkAAKKKKAA
        AAAkkAAKKKKKKA
        AAAkkAAAKAAKAA""")
    c.rect(4, 31, 27, 31, "p")
    return c


def picnic_table():
    c = Canvas(32, 32)
    # La banca de atrás, la mesa con su mantel y la banca de adelante.
    for y, x0, x1 in ((7, 4, 27), (25, 4, 27)):
        c.rect(x0, y, x1, y, "i"), c.rect(x0, y + 1, x1, y + 1, "h"), c.rect(x0, y + 2, x1, y + 2, "f")
        for x in (x0 + 2, x1 - 3):
            c.rect(x, y + 3, x + 1, y + 6, "f"), c.put(x + 1, y + 6, "e")
    for x in (5, 25):
        c.rect(x, 20, x + 1, 27, "f"), c.rect(x + 1, 20, x + 1, 27, "e")
    c.rect(2, 12, 29, 20, "h"), c.rect(2, 12, 29, 12, "i")
    c.rect(2, 15, 29, 15, "g"), c.rect(2, 18, 29, 18, "g"), c.rect(2, 21, 29, 21, "e"), c.rect(2, 20, 29, 20, "f")
    for x in range(10, 22):
        for y in range(12, 22):
            c.put(x, y, "A" if ((x - 10) // 2 + (y - 12) // 2) % 2 else "w")
    for x in range(10, 22):
        c.put(x, 22, "t" if (x - 10) // 2 % 2 == 0 else "B")
    c.stamp(5, 13, """
        .gg.
        hChh
        .gg.""")
    c.stamp(24, 13, """
        .m.
        mnm
        .l.""")
    c.rect(4, 25, 27, 25, "i"), c.rect(4, 26, 27, 26, "h"), c.rect(4, 27, 27, 27, "f")
    return c


def lookout():
    c = Canvas(32, 48)
    roof(c, 2, 29, 1, 11, RED_ROOF, 7)
    for x in (5, 25):
        c.rect(x, 12, x, 25, "h"), c.rect(x + 1, 12, x + 1, 25, "f")
    # Los catalejos y la baranda.
    c.stamp(11, 12, """
        .......ooo
        .....ooqro
        ...ooqrqo.
        .ooqrqoo..
        oqrqoo....
        .ooop.....
        ...p.p....
        ..p...p...""")
    c.rect(3, 20, 28, 20, "i"), c.rect(3, 21, 28, 21, "f")
    for x in (9, 13, 17, 21):
        c.rect(x, 22, x, 25, "h"), c.rect(x + 1, 22, x + 1, 25, "f")
    c.rect(1, 26, 30, 26, "i"), c.rect(1, 27, 30, 28, "h"), c.rect(1, 29, 30, 29, "e")
    for x in (3, 26):
        for y in range(30, 48):
            c.put(x, y, "h"), c.put(x + 1, y, "g"), c.put(x + 2, y, "e")
    for i in range(16):
        x = 6 + round(i * 19 / 15)
        c.put(x, 31 + i, "g"), c.put(x, 32 + i, "f")
        c.put(31 - x, 31 + i, "h"), c.put(31 - x, 32 + i, "f")
    # Entre los largueros de la escalera no se ven las tablas cruzadas.
    c.px[30:48, 14:19] = "."
    c.rect(12, 26, 13, 47, "i"), c.rect(19, 26, 20, 47, "g")
    for y in range(28, 47, 3):
        c.rect(14, y, 18, y, "h"), c.rect(14, y + 1, 18, y + 1, "e")
    return c


def gazebo():
    c = Canvas(48, 48)
    c.fill(c.ell(23.5, 40, 22, 7), "p")
    c.fill(c.ell(23.5, 38.5, 22, 7), "r")
    c.fill(c.ell(23.5, 38.5, 19, 5.5), "q")
    c.fill(c.edge(c.px != "."), "o")
    for x in (10, 36):
        c.rect(x, 18, x, 34, "A"), c.rect(x + 1, 18, x + 1, 34, "B")
    c.rect(12, 29, 35, 29, "A"), c.rect(12, 30, 35, 30, "B")
    for x in range(14, 35, 3):
        c.rect(x, 31, x, 34, "B")
    c.rect(14, 35, 33, 35, "h"), c.rect(14, 36, 33, 36, "f"), c.rect(15, 37, 16, 38, "f"), c.rect(31, 37, 32, 38, "f")
    for x in (3, 43):
        c.rect(x, 20, x, 40, "A"), c.rect(x + 1, 20, x + 1, 40, "B"), c.rect(x + 2, 20, x + 2, 40, "z")
    # El techo en cono, con gajos que se abren desde la punta.
    for y in range(4, 21):
        half = 2 + (y - 4) * 21 / 16
        for x in range(48):
            d = (x - 23.5) / half
            if abs(d) <= 1:
                sector = int((d + 1) * 3.5)
                c.put(x, y, "vuvuuttt"[min(sector, 6)] if sector % 2 == 0 else "vuuuttt"[min(sector, 6)])
    c.fill(c.edge((c.px != ".") & (c.yy <= 20)) & (c.yy < 20), "e")
    for x in range(0, 48):
        if c.px[20, x] != ".":
            c.put(x, 20, "A" if x // 3 % 2 else "w"), c.put(x, 21, "B" if x // 3 % 2 else "t")
    c.rect(23, 0, 24, 3, "C"), c.put(24, 2, "D"), c.put(24, 3, "D")
    # Los peldaños de la entrada.
    c.rect(18, 43, 29, 44, "r"), c.rect(18, 45, 29, 45, "o"), c.rect(17, 46, 30, 46, "r"), c.rect(17, 47, 30, 47, "o")
    return c


def fountain():
    c = Canvas(32, 32)
    c.blob(c.ell(15.5, 22.5, 15.4, 9), ["p", "q", "r"], "o")
    c.fill(c.ell(15.5, 20.5, 12.6, 6), "o")
    c.fill(c.ell(15.5, 21, 12, 5.4), "l")
    c.fill(c.ell(14.5, 20.4, 8, 3), "m")
    c.rect(14, 9, 15, 21, "r"), c.rect(16, 9, 17, 21, "p")
    c.rect(13, 9, 13, 21, "o"), c.rect(18, 9, 18, 21, "o")
    c.blob(c.ell(15.5, 10.5, 8, 2.6), ["p", "q", "r"], "o")
    c.fill(c.ell(15.5, 10, 5.6, 1.2), "m")
    c.stamp(8, 0, """
        .......nn.......
        ......nmmn......
        ....nn.mm.nn....
        ...n.n.mm.n.n...
        ..n....mm....n..
        ..m....mm....m..
        .n.....mm.....n.
        .m.....mm.....m.
        n......mm......n
        m..............m
        n..............n
        m..............m
        .n............n.
        n..............n
        m..............m
        n..............n
        m..............m
        n..............n""")
    c.stamp(6, 19, "n.nn")
    c.stamp(22, 19, "nn.n")
    c.stamp(12, 24, "nnn")
    return c


def statue():
    c = Canvas(32, 32)
    c.rect(4, 22, 27, 31, "q"), c.rect(5, 22, 8, 31, "r"), c.rect(23, 22, 27, 31, "p")
    c.rect(3, 20, 28, 22, "r"), c.rect(24, 21, 28, 22, "q"), c.rect(2, 29, 29, 31, "q"), c.rect(2, 29, 26, 29, "r")
    c.fill(c.edge((c.px != ".")), "o")
    c.rect(4, 23, 27, 23, "p")
    c.rect(12, 25, 19, 27, "C"), c.rect(12, 27, 19, 27, "D"), c.rect(13, 26, 18, 26, "f")
    # Un conejo de piedra sentado, de lado, mirando al horizonte.
    c.stamp(7, 1, """
        ..........oo.oo...
        .........orqorqo..
        .........orqorqo..
        .........orqorpo..
        .........orqorpo..
        .........oqqoqpo..
        ........orrrrqqo..
        .......orrrrrrqpo.
        .......orrroorqpo.
        .......orrrrrrqqo.
        ....oooorrrrqqppo.
        ..oorrrrrqqqqppo..
        .orrrrrrrrqqpoo...
        .orrrrrrrrrqqpo...
        orrrrrrqqrrqqpo...
        oqrrrrqqqqrqqpo...
        ooqrrqqppqqqpppo..
        opoqqqqpppqqqppqo.
        .oooooooooooooooo.""")
    return c


def flower_arch():
    c = Canvas(32, 32)
    for x in (2, 27):
        c.rect(x, 10, x, 31, "i"), c.rect(x + 1, 10, x + 1, 31, "g"), c.rect(x + 2, 10, x + 2, 31, "e")
    arch = c.ell(15.5, 14, 15.6, 13.6) & ~c.ell(15.5, 15, 11, 9.6) & (c.yy <= 15)
    c.blob(arch, ["5", "6", "7"], "4")
    for x, y in ((0, 14), (28, 14), (1, 19), (27, 20), (1, 25), (27, 27)):
        c.stamp(x, y, """
            .67.
            5676
            4565
            .44.""")
    for i, (x, y) in enumerate(((3, 10), (6, 5), (11, 2), (17, 2), (22, 4), (26, 9), (2, 15), (28, 17), (2, 21), (28, 23))):
        light, dark = (("E", "K"), ("A", "B"), ("w", "t"), ("C", "D"))[i % 4]
        c.put(x, y, light), c.put(x + 1, y, light), c.put(x, y + 1, light), c.put(x + 1, y + 1, dark)
    return c


def bunting():
    c = Canvas(32, 32)
    for x in (0, 29):
        c.rect(x, 12, x, 31, "i"), c.rect(x + 1, 12, x + 1, 31, "g"), c.rect(x + 2, 12, x + 2, 31, "e")
        c.rect(x, 11, x + 2, 11, "C")
    # Cinco banderines colgados de la cuerda, que baja al medio.
    for i in range(26):
        x, rope = 3 + i, 12 + round(4 * (1 - ((i - 12.5) / 13) ** 2))
        c.put(x, rope, "e")
        if i == 25:
            continue
        light, dark = (("w", "t"), ("C", "D"), ("l", "k"), ("E", "K"), ("A", "B"))[i // 5]
        for j in range((3, 5, 7, 5, 3)[i % 5]):
            c.put(x, rope + 1 + j, dark if i % 5 >= 3 else light)
    return c


def decorated_entrance(sun):
    """Más ancha que su huella de 48 px: el pilar izquierdo queda fuera del parque, para que el vano caiga sobre el camino de la
    entrada, que llega por la primera casilla. El sol que nace va solo después del final (guion, "Reserva Aurora")."""
    c = Canvas(64, 48)
    if sun:
        c.stamp(18, 0, """
            .........CC.........
            ...CC....CC....CC...
            ...CCC...CC...CCC...
            ....CCC......CCC....
            .......ffffff.......
            .CC..ffCCCCCCff..CC.
            .CCCfCCCCCCCCDDfCCC.
            ...fCCddCCCCCDDDf...
            ..fCCddCCCCCCCDDDf..
            ..fCCdCCCCCCCCDDDf..""")
    # El tablero, tallado con hojas y con el nombre en surcos.
    c.rect(8, 10, 47, 20, "h"), c.rect(8, 11, 47, 11, "i"), c.rect(8, 15, 47, 15, "g"), c.rect(8, 19, 47, 19, "g")
    c.frame(8, 10, 47, 20, "e")
    for x, w in ((12, 3), (16, 5), (22, 2), (25, 4), (30, 5), (36, 3), (40, 4)):
        c.rect(x, 13, x + w - 1, 13, "f"), c.rect(x, 17, x + w - 1, 17, "f")
    for x in (1, 48):
        c.rect(x, 8, x + 6, 47, "q"), c.rect(x + 1, 8, x + 2, 47, "r"), c.rect(x + 5, 8, x + 6, 47, "p")
        for y in range(13, 47, 6):
            c.rect(x, y, x + 6, y, "o")
            c.put(x + 3 + (y // 6) % 2, y + 2, "o"), c.put(x + 3 + (y // 6) % 2, y + 3, "o")
        c.frame(x, 8, x + 6, 47, "o")
        c.rect(x - 1, 5, x + 7, 8, "r"), c.rect(x + 5, 6, x + 7, 8, "q"), c.frame(x - 1, 5, x + 7, 8, "o")
    # La enredadera sube por los pilares: hojas y flores de distinto tamaño.
    for x, y, flower in ((1, 20, "E"), (5, 25, "A"), (0, 31, "w"), (4, 37, "E"), (1, 42, "A"), (52, 18, "A"), (48, 24, "w"), (52, 31, "E"), (49, 38, "A"), (52, 43, "w")):
        if y % 2 == 0:
            c.stamp(x, y, """
                .77.
                6776
                5665
                .55.""")
        else:
            c.stamp(x, y, """
                76.
                665
                .54""")
        c.put(x + 1, y + 1, flower), c.put(x + 2, y + 1, flower)
        if y % 3 == 0:
            c.put(x + 1, y + 2, flower), c.put(x + 2, y + 2, "C")
    return c


def flower_garden():
    """Un macizo redondo con borde de piedras y las flores apretadas, en filas trabadas y de tres tamaños."""
    c = Canvas(32, 32)
    bed = c.ell(15.5, 20, 15.8, 11.4)
    inner = c.ell(15.5, 19.6, 13.4, 9.2)
    c.fill(bed, "q"), c.fill(bed & (c.xx + c.yy < 30), "r"), c.fill(bed & (c.xx + c.yy > 44), "p")
    angle = np.degrees(np.arctan2(c.yy - 20, c.xx - 15.5)) % 360
    c.fill(bed & ~inner & (angle % 24 < 4), "o"), c.fill(c.edge(bed), "o")
    c.fill(inner, "5"), c.fill(c.edge(inner), "4")
    c.fill(inner & ~c.edge(inner) & ((c.xx * 5 + c.yy * 3) % 7 < 3), "6")
    colors = (("w", "t"), ("C", "D"), ("E", "K"), ("A", "B"), ("F", "L"))
    for row, y in enumerate((11, 15, 19, 23, 27)):
        for i, x in enumerate(range(2 + row % 2 * 3, 31, 6)):
            if not (inner[y, x] and inner[y, max(0, x - 2)] and inner[y, min(31, x + 2)]):
                continue
            light, dark = colors[(row * 2 + i) % 5]
            heart = "A" if light == "C" else "C"
            big = (row + i) % 3 != 2
            c.rect(x - 1, y - 1, x + (1 if big else 0), y + (1 if big else 0), light)
            if big:
                c.put(x - 1, y - 1, "6"), c.put(x + 1, y - 1, "5"), c.put(x - 1, y + 1, "5"), c.put(x + 1, y, dark), c.put(x + 1, y + 1, "4"), c.put(x, y + 1, dark)
                c.put(x, y, heart), c.put(x, y - 2, light) if row % 2 else c.put(x - 2, y, light)
            else:
                c.put(x, y, dark)
    return c


def ice_cream_cart():
    c = Canvas(32, 32)
    awning(c, 1, 30, 2, ("E", "K", "A", "B"), 5)
    c.rect(2, 1, 29, 1, "L")
    c.rect(4, 8, 4, 17, "r"), c.rect(5, 8, 5, 17, "p"), c.rect(26, 8, 26, 17, "r"), c.rect(27, 8, 27, 17, "p")
    c.rect(2, 17, 29, 27, "A"), c.rect(2, 17, 29, 17, "m"), c.rect(2, 18, 29, 18, "l"), c.rect(27, 19, 29, 27, "B"), c.rect(2, 27, 29, 27, "B")
    c.frame(2, 16, 29, 28, "z")
    c.stamp(13, 19, """
        .EEw.
        EAEEw
        EEEEK
        hihih
        .hih.
        .ghg.
        ..g..""")
    for x in (4, 20):
        c.blob(c.ell(x + 3.5, 27.5, 4, 4), ["o", "p", "q"], "y")
        c.rect(x + 3, 27, x + 4, 28, "C")
    c.stamp(9, 11, """
        .EE.
        EEEK
        .hh.
        .gh.
        ..g.""")
    c.stamp(18, 11, """
        .AA.
        AAAB
        .hh.
        .gh.
        ..g.""")
    return c


def sheets():
    return {
        "objetos/clinica": {"clinica": clinic()},
        "objetos/tienda": {"tienda": souvenir_shop()},
        "objetos/glorieta": {"glorieta": gazebo()},
        "objetos/entrada_decorada": {"entrada_decorada": decorated_entrance(False), "entrada_con_sol": decorated_entrance(True)},
        "objetos/mirador": {"mirador": lookout()},
        "objetos/jardin_de_flores": {"jardin_de_flores": flower_garden()},
        "objetos/grandes_32": {
            "puesto_de_comida": food_stand(), "bano": bathroom(), "mesa_de_picnic": picnic_table(), "fuente": fountain(), "estatua": statue(),
            "arco_de_flores": flower_arch(), "banderines": bunting(), "carrito_de_helados": ice_cream_cart()},
    }


if __name__ == "__main__":
    all_sheets = sheets()
    for name, frames in all_sheets.items():
        write_sheet(name, frames, columns=min(len(frames), 5))
    if len(sys.argv) > 1:
        preview([f for frames in all_sheets.values() for f in frames.values()], sys.argv[1], 6, 5)
