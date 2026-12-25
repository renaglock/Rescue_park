"""Lo que hay en el terreno el primer día: la carpa donde se duerme, la cabaña que viene después, la reja vieja con su candado y
las huellas en la nieve. Uso: python campamento.py [vista.png]"""
import sys

import numpy as np

from edificios import roof, wall, window
from lienzo import Canvas, preview, write_sheet


def tent():
    """Una carpa de lona a dos aguas, con la entrada abierta: adentro se ven la cama y un farol."""
    c = Canvas(32, 32)
    for y in range(5, 31):
        half = 1 + (y - 5) * 0.56
        left, right = round(15.5 - half), round(15.5 + half)
        for x in range(left, right + 1):
            # La lona: la caída izquierda recibe la luz, y las costuras bajan desde la punta.
            seam = abs(abs(x - 15.5) - half * 0.62) < 0.5
            c.put(x, y, ("c" if seam else "d") if x < 16 else ("a" if seam else "b" if x < right - 2 else "a"))
        c.put(left, y, "9"), c.put(right, y, "9")
    c.rect(1, 31, 30, 31, "9")
    # La punta, con el palo que asoma
    c.rect(15, 2, 16, 5, "g"), c.rect(14, 2, 14, 3, "e"), c.rect(17, 2, 17, 3, "e"), c.put(15, 1, "e"), c.put(16, 1, "e"), c.put(14, 4, "9"), c.put(17, 4, "9")
    # La entrada: oscura, con las solapas recogidas
    for y in range(12, 31):
        half = (y - 11) * 0.42
        for x in range(round(15.5 - half), round(15.5 + half) + 1):
            c.put(x, y, "x" if y < 20 else "e")
        c.put(round(15.5 - half) - 1, y, "A" if y < 24 else "c"), c.put(round(15.5 + half) + 1, y, "c" if y < 24 else "a")
    # Adentro: el farol colgado y la cama con su frazada
    c.stamp(14, 15, """
        .CC.
        CAAC
        .DD.""")
    c.stamp(10, 24, """
        .AAAAAAAAAA.
        AAAAAAAAAAAB
        wwwwwwwwwwwt
        wAwwAwwAwwAt
        wwwwwwwwwwwt
        tttttttttttt
        f..........f""")
    # Las estacas y sus cuerdas
    for x in (0, 31):
        c.rect(x, 29, x, 30, "g"), c.put(x, 31, "e")
    return c


def cabin():
    """La cabaña chica de los niveles altos: tejas verdes, chimenea y un farol junto a la puerta."""
    c = Canvas(48, 48)
    c.rect(35, 1, 40, 12, "q"), c.frame(35, 1, 40, 12, "o"), c.rect(34, 1, 41, 2, "p"), c.rect(36, 5, 37, 5, "r"), c.rect(38, 8, 39, 8, "p")
    wall(c, 4, 43, 22, 47)
    roof(c, 1, 46, 6, 22, ("4", "5", "6", "7"), 5)
    window(c, 9, 30, 9, 7), window(c, 33, 30, 7, 7)
    # Una jardinera bajo la ventana grande
    for i, flower in enumerate("wCEwC"):
        c.put(9 + i * 2, 37, flower), c.put(10 + i * 2, 37, "6")
    c.rect(20, 31, 29, 47, "g"), c.rect(21, 32, 21, 47, "h"), c.frame(20, 31, 29, 47, "e")
    c.rect(23, 32, 23, 47, "f"), c.rect(26, 32, 26, 47, "f"), c.rect(27, 40, 27, 41, "C")
    # El farol junto a la puerta
    c.stamp(30, 31, """
        ooo
        oCo
        oAo
        oCo
        .o.""")
    c.rect(18, 47, 31, 47, "p")
    return c


def old_gate():
    """La reja del guion: dos hojas de fierro oxidado entre postes de piedra, cerradas con cadena y candado, sin cerca a los lados."""
    c = Canvas(48, 32)
    for x in (2, 39):
        c.rect(x, 6, x + 6, 31, "q"), c.rect(x + 1, 7, x + 2, 30, "r"), c.rect(x + 5, 7, x + 5, 30, "p"), c.frame(x, 6, x + 6, 31, "o")
        c.rect(x - 1, 4, x + 7, 6, "q"), c.rect(x - 1, 4, x + 6, 4, "r"), c.frame(x - 1, 3, x + 7, 6, "o")
        for y in (13, 20, 26):
            c.rect(x + 1, y, x + 5, y, "p")
    # El arco con el medio sol, como en el prólogo: barrotes finos de fierro con óxido
    arch = c.ell(23.5, 12, 15, 10) & ~c.ell(23.5, 12, 13.4, 8.4) & (c.yy <= 12)
    c.fill(arch, "x"), c.fill(arch & ~np.roll(arch, 1, 0), "a"), c.fill(arch & ~np.roll(arch, 1, 0) & (c.xx > 28), "9")
    # La curva se aplana arriba: sin esta fila el centro quedaría de 1 px y se vería abierto
    c.rect(17, 4, 30, 4, "x")
    # El sol descansa en el travesaño, con sus cuatro rayos, como en el prólogo
    c.stamp(20, 8, """
        ..9999..
        .9aaag9.
        9aaaagg9
        9aaaggg9""")
    for x, y in ((17, 7), (18, 8), (30, 7), (29, 8), (15, 10), (16, 10), (31, 10), (32, 10)):
        c.put(x, y, "x")
    for left in (9, 24):
        for x in range(left, left + 15, 3):
            for y in range(12, 30):
                # El óxido se junta bajo los travesaños, en algunos barrotes
                c.put(x, y, "a" if y in (14, 15, 21, 22) and (x + y // 7) % 4 == 1 else "x")
        for y in (12, 20, 29):
            c.rect(left, y, left + 14, y, "x")
        c.rect(left + 1, 13, left + 13, 13, "9")
        c.rect(left + 14, 12, left + 14, 29, "x")
    # La cadena, de barrote a barrote, y el candado
    for i, x in enumerate(range(15, 33, 3)):
        c.rect(x, 17, x + 2, 18, "q" if i % 2 else "p"), c.put(x + 1, 17 + i % 2, "o")
    c.stamp(20, 17, """
        ..oooo..
        ..oq.qo.
        .eeqeqe.
        eCCCCCDe
        eCAooCDe
        eCCooCDe
        eCCCoCDe
        .eeeeee.""")
    # Pasto y enredadera al pie
    c.stamp(1, 28, """
        ..5....
        .565.5.
        5676565""")
    c.stamp(38, 25, """
        ....56..
        ...567..
        ..5665..
        .567565.
        56665665""")
    return c


def footprints():
    """Una pisada por cuadro: caminando hacia el lado o hacia arriba y abajo, con el pie izquierdo o el derecho."""
    side, front = Canvas(8, 8), Canvas(8, 8)
    # Un hoyo alargado en el sentido de la marcha, con la luz solo en la pared de abajo a la derecha
    side.stamp(2, 3, """
        1111
        111A""")
    front.stamp(3, 2, """
        11
        11
        11
        1A""")
    return {"lado": side, "frente": front}


if __name__ == "__main__":
    write_sheet("objetos/carpa", {"carpa": tent()})
    write_sheet("objetos/cabana", {"cabana": cabin()})
    write_sheet("objetos/reja_vieja", {"reja_vieja": old_gate()})
    write_sheet("efectos/huellas", footprints(), pivot="centro")
    if len(sys.argv) > 1:
        preview([tent(), cabin(), old_gate(), *footprints().values()], sys.argv[1], 10, 3)
