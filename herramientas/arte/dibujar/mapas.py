"""Lo propio del bosque y de la selva: árboles altos, plantas y lo que se recolecta, con su ícono del inventario.

El suelo, los senderos y el agua de cada mapa no se dibujan: son cambios de paleta de los del parque (estaciones.txt).

    python mapas.py lamina.png   mira los dibujos sin tocar las hojas
    python mapas.py              escribe sprites/objetos/{bosque,selva}_*.txt e iconos/inventario.txt
"""
import sys

import numpy as np

from lienzo import Canvas, from_text, preview, write_sheet

LEAVES = ["4", "5", "6", "6", "7"]


def trunk(c, x0, x1, top, bottom, roots=True):
    c.rect(x0, top, x1, bottom, "g")
    c.rect(x0, top, x0, bottom, "h"), c.rect(x1 - 1, top, x1, bottom, "f")
    c.rect(x0 - 1, top, x0 - 1, bottom, "e"), c.rect(x1 + 1, top, x1 + 1, bottom, "e")
    for y in range(top + 3, bottom - 1, 5):
        c.put(x0 + 1, y, "f"), c.put(x0 + 2, y + 1, "f")
    if roots:
        c.rect(x0 - 2, bottom - 1, x1 + 2, bottom, "e"), c.rect(x0 - 1, bottom - 1, x1, bottom - 1, "g")


PINE = ((24, 18, 15), (15, 17, 12), (7, 15, 9), (0, 13, 6))
SLIM_PINE = ((29, 14, 11), (21, 14, 9.5), (13, 14, 8), (6, 13, 6), (0, 11, 4))
YOUNG_PINE = ((34, 11, 10), (26, 12, 7.5), (19, 11, 5))


def pine(tiers=PINE, snow=False):
    """Pisos de ramas (arriba, alto y medio ancho) que se ensanchan hacia abajo, con el borde en dientes de 2 px."""
    c = Canvas(32, 48)
    trunk(c, 14, 17, 38, 47)
    for top, height, half in tiers:
        rows = np.clip((c.yy - top) / (height - 1), 0, 1)
        teeth = np.where((c.xx // 2) % 2 == 0, 0, 2)
        tier = (np.abs(c.xx - 15.5) <= rows * half + 0.5) & (c.yy >= top) & (c.yy < top + height - teeth)
        c.fill(tier, "5")
        # El corte entre la luz y la sombra baja en diagonal, distinto en cada piso
        c.fill(tier & (c.xx - 15.5 < 1.5 + top % 2 - rows * half * 0.42), "6")
        c.fill(tier & (c.xx - 15.5 < -rows * half * 0.55) & (c.yy < top + height - 4), "7")
        c.fill(tier & (c.xx - 15.5 > rows * half * 0.55), "4")
        c.fill(c.edge(tier), "4")
        if snow:
            # La nieve se junta en la pendiente de cada piso, más gruesa del lado de la luz, y cuelga en puntas.
            down = c.yy - top - np.maximum(np.abs(c.xx - 15.5) - 0.5, 0) / half * (height - 1)
            deep = np.where(c.xx < 16, 6, 3) + np.array([0, 1, 1, 0, -1, -1])[c.xx % 6]
            cap = tier & (down < deep) & (c.yy < top + height - 3)
            c.fill(cap, "0"), c.fill(cap & (c.xx < 15) & (down < deep - 2), "A"), c.fill(cap & (down >= deep - 1), "1")
            c.fill(cap & (c.xx > 17), "1"), c.fill(cap & (c.xx > 17) & (down < 2), "0"), c.fill(cap & c.edge(tier), "p")
            c.fill(cap & (c.yy < top + 2) & (np.abs(c.xx - 15.5) < 1), "A" if top == tiers[-1][0] else "0")
    # Los dientes dejan píxeles sin ningún vecino
    full = np.pad(c.px != ".", 1)
    near = sum(np.roll(full, (dy, dx), (0, 1)) for dy in (-1, 0, 1) for dx in (-1, 0, 1) if dy or dx)
    c.fill((near == 0)[1:-1, 1:-1], ".")
    return c


def araucaria(snow=False):
    """El árbol del sur: tronco recto y una sola copa de paraguas, con ramas que suben en la punta."""
    c = Canvas(32, 48)
    trunk(c, 14, 17, 14, 47)
    u = np.abs(c.xx - 15.5) / 15.5
    top, base = 10 - 6 * (1 - u ** 2), 17 - 8 * u ** 2
    crown = (c.yy >= top) & (c.yy <= base) & (u < 0.95)
    for d in (2, 6, 10, 14):
        for x in (15 - d, 16 + d):
            y = round(10 - 6 * (1 - (d / 15.5) ** 2))
            crown |= (np.abs(c.xx - x) <= 1) & (c.yy >= y - 1) & (c.yy <= y + 2) | (c.xx == x) & (c.yy >= y - 3) & (c.yy <= y)
    c.fill(crown, "5"), c.fill(crown & (c.xx < 19) & (c.yy < base - 1), "6"), c.fill(crown & (c.xx < 13) & (c.yy < top + 3), "7")
    for drop, half in ((4, 0.8), (8, 0.6)):
        fold = crown & (np.abs(c.yy - top - drop - 2 * (1 - u / half)) < 0.55) & (u < half)
        c.fill(fold, "4"), c.fill(np.roll(fold, 1, 0) & crown & (c.xx < 17), "7")
    # Las ramas que se ven dentro de la copa
    for x0, dx in ((8, -1), (13, -1), (19, 1), (24, 1)):
        for k in range(4):
            x = x0 + dx * (k // 2)
            if crown[9 - k + 1, x]:
                c.put(x, 9 - k + 1, "4")
                if x < 16:
                    c.put(x - 1, 9 - k + 1, "7")
    c.fill(c.edge(crown), "4")
    if snow:
        # Sobre la copa, más gruesa del lado de la luz
        down = c.yy - np.where(crown.any(0), crown.argmax(0), 99)[None, :]
        cap = crown & (down < 4 + np.array([0, 1, 1, 0, -1])[c.xx // 2 % 5]) & (c.yy < base - 1)
        c.fill(cap, "0"), c.fill(cap & (c.xx < 18), "A"), c.fill(cap & ~np.roll(cap, -1, 0), "1"), c.fill(cap & (down == 0), "p")
    return c


def thicket():
    """Un matorral bajo que cierra el paso sin tapar lo que hay detrás: mide poco más que una casilla."""
    c = Canvas(32, 24)
    for cx, cy, rx, ry in ((22, 15.5, 7.5, 6.5), (9, 16, 8, 6), (15.5, 17, 9, 6)):
        mass = c.ell(cx, cy, rx, ry) & (c.yy < 23)
        c.blob(mass, ["4", "5", "6", "6", "7"], None)
        c.fill(c.edge(mass) & (c.xx - cx + c.yy - cy > -2), "4")
        # La luz junta en lo alto de cada lomo, y dos hojas en la sombra
        x, y = round(cx - rx * 0.45), round(cy - ry * 0.55)
        c.stamp(x, y, ".88.\n8877\n877.\n.7..")
        c.stamp(round(cx + rx * 0.2), round(cy), "66.\n.66")
    c.fill(c.edge(c.px != ".") & (c.yy > 9), "4"), c.fill(c.edge(c.px != ".") & (c.yy <= 11) & (c.xx < 24), "5")
    c.rect(5, 22, 26, 22, "4")
    return c


def forest_trees(snow=False):
    return {"pino": pine(PINE, snow), "pino_alto": pine(SLIM_PINE, snow), "pino_joven": pine(YOUNG_PINE, snow), "araucaria": araucaria(snow)}


def palm():
    """Tronco curvo con anillos y siete hojas que caen."""
    c = Canvas(32, 48)
    for y in range(14, 48):
        x = 14 + round(3 * np.sin((47 - y) / 34 * 1.6))
        c.rect(x - 1, y, x + 4, y, "e"), c.rect(x, y, x + 3, y, "g"), c.put(x, y, "h"), c.put(x + 3, y, "f")
        if y % 4 == 0:
            c.rect(x, y, x + 3, y, "f")
    c.rect(12, 47, 20, 47, "e")
    leaves = Canvas(32, 48)
    for (ex, ey), lift in (((1, 22), 9), ((30, 22), 9), ((2, 11), 7), ((29, 11), 7), ((9, 27), 5), ((24, 27), 5), ((16, 1), 0)):
        leaf = np.zeros_like(c.px, dtype=bool)
        for t in np.linspace(0, 1, 40):
            x, y = 17 + (ex - 17) * t, 11 + (ey - 11) * t - lift * np.sin(np.pi * t)
            leaf |= c.ell(x, y, 2.4 * (1 - t * 0.7) + 0.4, 2.2 * (1 - t * 0.6) + 0.4)
        leaf &= (c.xx >= 1) & (c.xx <= 30)
        leaves.fill(leaf, "6" if ex < 17 else "5")
        leaves.fill(leaf & ~np.roll(leaf, 1, 0) & (c.yy > 0), "7" if ex < 24 else "6")
        leaves.fill(leaf & ~np.roll(leaf, -1, 0), "4")
    leaves.fill(leaves.edge(leaves.px != "."), "4")
    c.paste(leaves, 0, 0)
    for x, y in ((16, 15), (20, 16)):
        c.fill(c.ell(x, y, 1.6, 1.6), "f"), c.put(x - 1, y - 1, "h")
    return c


def ceiba():
    """El gigante de la selva: copa en masas, raíces en tabla y lianas."""
    c = Canvas(32, 48)
    trunk(c, 12, 18, 20, 47, False)
    for side, x in ((-1, 11), (1, 20)):
        for i in range(12):
            w = i // 2
            a, b = sorted((x, x + side * w))
            c.rect(a, 36 + i, b, 36 + i, "g" if side < 0 else "f"), c.put(x + side * (w + 1), 36 + i, "e")
    c.rect(4, 47, 27, 47, "e")
    for cx, cy, rx, ry in ((16, 7, 10, 7), (8, 14, 7.5, 7), (24, 14, 7, 7), (16, 18, 9, 6)):
        mass = c.ell(cx, cy, rx - 0.3, ry - 0.3)
        c.blob(mass, LEAVES, None)
        c.fill(c.edge(mass) & (c.xx - cx + c.yy - cy > 2), "4")
        for x, y in ((cx - rx * 0.5, cy - ry * 0.5), (cx, cy - ry * 0.6), (cx - rx * 0.2, cy)):
            x, y = round(x), round(y)
            c.rect(x, y, x + 2, y, "7"), c.put(x, y + 1, "7"), c.put(x, y, "8")
    for x, y0, y1 in ((6, 20, 33), (25, 20, 30), (22, 22, 36)):
        c.rect(x, y0, x, y1, "5"), c.rect(x + 1, y0, x + 1, y1, "4")
        for y in range(y0 + 2, y1, 4):
            c.put(x - 1, y, "6"), c.put(x - 1, y + 1, "4")
        c.put(x, y1 + 1, "4")
    # El borde de la copa, sin tocar el tronco ni las raíces
    c.fill(c.edge(c.px != ".") & (c.yy < 26), "4")
    return c


def bamboo():
    """Tres cañas separadas, con los nudos a distinta altura."""
    c = Canvas(16, 32)
    for x, top, offset in ((7, 1, 0), (2, 6, 3), (12, 9, 1)):
        c.rect(x - 1, top, x + 2, 31, "4"), c.rect(x, top + 1, x + 1, 31, "6"), c.rect(x, top + 1, x, 31, "8")
        for y in range(top + 5 + offset, 31, 7):
            c.rect(x - 1, y, x + 2, y, "4"), c.rect(x, y + 1, x + 1, y + 1, "7")
    for x, y, side in ((9, 4, 1), (5, 10, -1), (10, 13, 1), (5, 19, -1), (10, 22, 1)):
        for i, width in enumerate((1, 2, 1)):
            c.rect(x + side * i, y + i // 2, x + side * i, y + i // 2 + width - 1, "7"), c.put(x + side * i, y + i // 2 + width, "4")
    return c


SMALL = {
    "helecho": """
        .......44.......
        ..44..4784..44..
        .4784.4764.4674.
        .47784476446764.
        ..477747647664..
        44.4777767664.44
        4784477866644674
        4778478764466674
        4447777766664444
        4774477866446664
        4744447765444464
        ....44444444....""",
    "hierba_medicinal": """
        ......FF........
        .....FAAF..FF...
        ..FF..FF..FAAF..
        .FAAF.45...FF...
        ..FF..45...45...
        ..45..465.45....
        ..4654465445.44.
        .44664466545674.
        4776.46765566 4.
        .4466467666 44..
        ...4446665 4....
        .....44444......""",
    "rama": """
        ............ee..
        ..ee.......ehe..
        .ehe......ehe...
        ..ehe...eehee...
        ...ehe.ehhgee74.
        ....ehehhgee674.
        ...eehhhgeee44..
        .eehhhggee......
        ehhhggeegee.....
        eiggee..ehge....
        .eee.....eee....""",
    "piedra": """
        ....ooooo.......
        ..ooqqrrqoo.....
        .oqrrrqqqqpo....
        .oqrrqqqqppo....
        oqrqqqqqpppo....
        oqqqqqqppppoooo.
        opqqqpppppooqrqo
        .oppppppppoqqqpo
        ..oooooooooppppo
        ...........oooo.""",
    "hongos_del_bosque": """
        .....tttt.......
        ...ttwwAwtt.....
        ..twAwwwwwut....
        ..twwwwAwwut.tt.
        ..ttttttttttwAut
        ....edcce..twwwt
        ....edcce..ettte
        ....edcce...edce
        ...4edcce4.4ede.
        ....eeeee...eee.""",
    "monstera": """
        ...444....444...
        ..478744447664..
        .4787744776664..
        .47744786766644.
        4778777866446664
        4777778666666654
        .444777864666444
        .47777786666654.
        .47774786446654.
        ..444778666444..
        ...4777866554...
        ....44786544....
        ......4844......
        .......44.......""",
    "flor_tropical": """
        ....tt....tt....
        ...twwt..twwt...
        ...twvwttwvwt...
        ....twvwwvwt....
        ..tttwwCCwwttt..
        .twwvwCDDCwvwwt.
        ..tttwwCCwwttt..
        ....twvwwvwt....
        .44.twwttwwt.44.
        4774.tt44tt.4774
        .4667.4664.7664.
        ..44664554664 4.
        ....44444444....""",
    "fruta_tropical": """
        ......44.44.....
        ....4467 6744...
        ......4674......
        .....eeeeee.....
        ....eCCiuuue....
        ...eCAiiiuuue...
        ...eCiiiuuute...
        ...eiiiuuutte...
        ...eiiuuuutte...
        ....eiuuutte....
        .....eeeeee.....""",
}

INVENTORY = {
    "baya": """
        .......44.......
        ......4774.44...
        .....4e4447764..
        ...ttte...444...
        ..twwtte.ttt....
        .twAwwuttwwtt...
        .twwwuuttAwwut..
        .twwuuutwwwuut..
        ..tuuuttwwuuut..
        ...ttt.ttuuut...
        ..........ttt...""",
    "hierba": SMALL["hierba_medicinal"], "rama": SMALL["rama"], "piedra": SMALL["piedra"], "fruta": SMALL["fruta_tropical"],
}


def small(text):
    """Un dibujo de 16 de ancho; los espacios y lo que falta a la derecha son transparentes."""
    lines = [line.strip().replace(" ", ".") for line in text.strip("\n").split("\n")]
    return from_text("\n".join(line.ljust(16, ".")[:16] for line in lines), 16, 16)


def centered(c):
    """El mismo dibujo al medio del cuadro: un ícono no se apoya en el suelo."""
    rows = np.nonzero((c.px != ".").any(1))[0]
    c.px = np.roll(c.px, (c.h - 1 - rows[-1] - rows[0]) // 2, 0)
    return c


def sheets():
    group = lambda *names: {name: small(SMALL[name]) for name in names}
    return {
        "objetos/bosque_altos": forest_trees(),
        "objetos/bosque_altos_invierno": forest_trees(True),
        "objetos/matorral": {"matorral": thicket()},
        "objetos/selva_altos": {"palmera": palm(), "ceiba": ceiba()},
        "objetos/bosque_chicos": group("helecho", "hierba_medicinal", "rama", "piedra", "hongos_del_bosque"),
        "objetos/selva_chicos": group("monstera", "flor_tropical", "fruta_tropical"),
        "objetos/bambu": {"bambu": bamboo()},
        "iconos/inventario": {name: centered(small(text)) for name, text in INVENTORY.items()},
    }


if __name__ == "__main__":
    if len(sys.argv) > 1:
        preview([c for frames in sheets().values() for c in frames.values()], sys.argv[1], 7, 8)
    else:
        for name, frames in sheets().items():
            write_sheet(name, frames, pivot="centro" if name.startswith("iconos") else "abajo", note="lo dibuja dibujar/mapas.py")
