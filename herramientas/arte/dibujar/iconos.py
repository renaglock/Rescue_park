"""Los íconos de 16×16 del modo edición: uno por objeto del catálogo y uno por categoría.

Cada ícono sale del dibujo del objeto (objetos_del_catalogo.txt): si cabe, se centra; si es más grande, se achica quedándose
con el color que más pesa en cada píxel. Los que achicados no se leen están dibujados aparte
(SPECIAL y DRAWN). Si cambia el mapa de texto de un objeto, hay que volver a correr este script.

    python iconos.py lamina.png   los mira sin tocar la hoja
    python iconos.py              escribe sprites/iconos/catalogo.txt y categorias.txt
"""
import sys
from collections import Counter

import numpy as np

from lienzo import SPRITES, Canvas, from_text, preview, write_sheet
from suelo import read_sheet

SIZE = 16
OUTLINES = "xye4zo"


def frame(sheet, name):
    fields, rows = read_sheet(sheet)
    w, h = map(int, fields["cuadro"].split("x"))
    i, columns = fields["cuadros"].split().index(name), int(fields["columnas"])
    x, y = i % columns * w, i // columns * h
    c = Canvas(w, h)
    c.px = np.array([list(row[x:x + w]) for row in rows[y:y + h]])
    return c


def trimmed(c):
    ys, xs = np.nonzero(c.px != ".")
    return c.px[ys.min():ys.max() + 1, xs.min():xs.max() + 1]


def shrink(px):
    """Achica al cuadro completo. Un color claro pesa más que el contorno, para que un edificio no quede oscuro."""
    h, w = px.shape
    scale = max(w, h) / SIZE
    if scale <= 1:
        return px
    out = np.full((round(h / scale), round(w / scale)), ".", dtype="<U1")
    for y in range(out.shape[0]):
        for x in range(out.shape[1]):
            block = px[int(y * scale):max(int(y * scale) + 1, int((y + 1) * scale)), int(x * scale):max(int(x * scale) + 1, int((x + 1) * scale))]
            if (block == ".").mean() > 0.5:
                continue
            votes = Counter()
            for char in block.flat:
                if char != ".":
                    votes[char] += 0.8 if char in OUTLINES else 1
            out[y, x] = votes.most_common(1)[0][0]
    return out


def icon(px):
    px = shrink(px)
    c = Canvas(SIZE, SIZE)
    y, x = (SIZE - px.shape[0]) // 2, (SIZE - px.shape[1]) // 2
    c.px[y:y + px.shape[0], x:x + px.shape[1]] = px
    return c


def enclosure(posts):
    """Un recinto: la cerca vista entera; con más tablas mientras más grande."""
    c = Canvas(SIZE, SIZE)
    margin = {2: 2, 3: 1, 4: 0}[posts]
    a, b = margin, SIZE - 1 - margin
    c.rect(a, a + 2, b, b - 1, "c")
    for y in (a + 1, b - 3):
        c.rect(a, y, b, y, "i"), c.rect(a, y + 1, b, y + 1, "g"), c.rect(a, y + 2, b, y + 2, "e")
    c.rect(a, a + 1, a, b, "h"), c.rect(b, a + 1, b, b, "g")
    for x in np.linspace(a, b - 1, posts).round().astype(int):
        for y in (a, b - 4):
            c.rect(x, y, x + 1, y + 4, "h"), c.rect(x, y, x + 1, y, "i"), c.rect(x, y + 4, x + 1, y + 4, "e")
    return c


def aviary():
    c = Canvas(SIZE, SIZE)
    dome = c.ell(7.5, 8, 7.5, 8) | ((c.yy >= 8) & (c.xx >= 0))
    c.fill(dome & (c.yy < 15), "n"), c.fill(dome & (c.yy < 15) & ((c.xx % 4 == 1) | (c.yy % 5 == 4)), "q")
    c.fill(c.edge(dome) & (c.yy < 15), "o"), c.rect(0, 14, 15, 15, "e"), c.rect(1, 14, 14, 14, "h")
    c.stamp(5, 7, ".www..\nwwAy..\nwwwCC.\n.lw...\n.kt...")
    return c


def tree(cx, cy, rx, ry, fruit=()):
    """Achicado del parque pierde el contorno: se dibuja a este tamaño."""
    c = Canvas(SIZE, SIZE)
    c.rect(6, int(cy + ry) - 1, 9, 15, "e"), c.rect(7, int(cy + ry) - 1, 7, 14, "h"), c.rect(8, int(cy + ry) - 1, 8, 14, "g")
    c.blob(c.ell(cx, cy, rx, ry), ["4", "5", "6", "6", "7", "8"], "4")
    for x, y in ((5, 8), (9, 5), (10, 9)):
        c.rect(x, y, x + 1, y, "5")
    for x, y in fruit:
        c.rect(x, y, x + 1, y + 1, "t"), c.put(x, y, "w")
    return c


def recolored(sheet, name, swaps):
    """El dibujo del objeto con los verdes que se perderían sobre el pasto cambiados."""
    return icon(trimmed(frame(sheet, name))).recolor(swaps)


def flowers():
    c = Canvas(SIZE, SIZE)
    for x, y in ((1, 2), (9, 1), (5, 7), (11, 9), (0, 10)):
        c.stamp(x, y, ".C..\nCDC.\n.C5.\n.45.")
    return c


def sun_rock():
    """Sin las dos puntas que sobran arriba y abajo."""
    c = icon(trimmed(frame(*ROCK)))
    c.put(7, 3, "."), c.put(7, 12, ".")
    return c


def lamp():
    """La cabeza del farol encendido de cerca: entero queda como un palo."""
    c = icon(trimmed(frame("objetos/farol", "encendido"))[:15]).recolor({"A": "C"})
    for i, row in enumerate(("oDCCCCDo", "oCCAACCo", "oCAAAACo", "oCCAACCo", "oDCCCCDo")):
        c.stamp(4, 2 + i, row)
    return c


def gate():
    """La entrada decorada: dos postes, el arco y el sol."""
    c = Canvas(SIZE, SIZE)
    ring = c.ell(7.5, 8, 8, 8) & ~c.ell(7.5, 9, 6, 6.5) & (c.yy < 8)
    c.fill(ring, "h"), c.fill(c.edge(ring), "e")
    c.fill(c.ell(7.5, 8, 3.2, 3.6) & (c.yy < 8), "C"), c.rect(4, 7, 11, 7, "D")
    for x in (0, 13):
        c.rect(x, 6, x + 2, 15, "e"), c.rect(x + 1, 6, x + 1, 14, "h"), c.put(x + 1, 6, "i")
    c.rect(3, 8, 12, 8, "e")
    return c


ROCK = ("objetos/objetos", "roca_para_asolearse")

# Los edificios que achicados no se leen
DRAWN = {
    "Bano": """
        .46666666666654.
        .55555555555555.
        .46666666666644.
        .45555555555555.
        4666eeeeeeee6654
        5555eAkAAKAe5554
        44bbekkkKKKebb44
        .addeAkAAKAeddc.
        .addeeeeeeeedcc.
        .adddddddddddcc.
        .affffddddffffc.
        .aflnfddddflnfc.
        .affffddddffffc.
        .afhgfddddfhgfc.
        .afhgfddddfhgfc.
        .pppppppppppppp.""",
    "ClinicaVeterinaria": """
        .jjjjjjjjjjjjkj.
        .jjkjkjkjkjkjkj.
        .jkjkjkjkjkjkjk.
        .kkkkkkkkkkkkkk.
        jjjjjjjjjjjjjjkj
        jjkjeeeeeeeejkjj
        .jjjeAkAAkAejjj.
        .dddeAAkkAAeddc.
        .dddeAkkkkAeddc.
        .dddeeeeeeeeddc.
        .dfmfddddddfmfc.
        .dfllddffddfllc.
        .deffddhgddffec.
        .ddddddhgdddddc.
        .ddddddhgdddddc.
        .ddddddhgddddd9.""",
    "Mirador": """
        ......vvvv......
        ....evuuuuue....
        ...euuuuuuuue...
        ...eeeeeeeeee...
        ....h.....oh....
        ....h..ooo.h....
        ....h.o.o..h....
        ...iiiiiiiiii...
        ...h.h.hh.h.h...
        ..iiiiiiiiiiii..
        ..eeeeeeeeeeee..
        ...hf.ieef.hf...
        ...hf.i..f.hf...
        ...hf.ieef.hf...
        ...hf.i..f.hf...
        ...hf.ieef.hf...""",
}

SPECIAL = {
    "Arbol": lambda: tree(7.5, 7.5, 5.3, 5), "ArbolGrande": lambda: tree(7.5, 6.5, 7.3, 6.3, ((3, 7), (9, 3), (11, 8), (6, 10))),
    "Comedero": lambda: recolored("objetos/objetos", "comedero_lleno", {"7": "5"}), "ComederoGrande": lambda: recolored("objetos/chicos", "comedero_grande", {"7": "5"}),
    "TierraBlanda": lambda: recolored("objetos/objetos", "tierra_blanda", {"2": "b", "3": "c"}), "Flores": flowers, "RocaParaAsolearse": sun_rock, "Farol": lamp, "EntradaDecorada": gate,
    "Arroyo": lambda: frame("tiles/agua_0", "mascara_68"), "Estanque": lambda: frame("tiles/agua_0", "mascara_0"),
    "RecintoPequeno": lambda: enclosure(2), "RecintoMediano": lambda: enclosure(3), "RecintoGrande": lambda: enclosure(4),
    "AviarioMediano": aviary,
}


# Cada categoría se muestra con el objeto que mejor la cuenta
CATEGORIES = {
    "PathsAndWater": "Estanque", "Nature": "ArbolGrande", "EnclosuresAndCare": "Comedero", "Toys": "PelotaGrande",
    "Services": "Banca", "Businesses": "PuestoDeComida", "Decoration": "Farol",
}


def catalog():
    icons = {}
    lines = [l.split() for l in (SPRITES / "objetos_del_catalogo.txt").read_text(encoding="utf-8").splitlines() if l and not l.startswith("#")]
    for item, sheet, name, *_ in lines:
        if name.startswith("tiles/"):
            icons[item] = frame(sheet, "mascara_0")
        else:
            icons[item] = icon(trimmed(frame(sheet, name.replace("*", "10"))))
    icons |= {item: draw() for item, draw in SPECIAL.items()}
    icons |= {item: from_text("\n".join(text.split()), SIZE, SIZE) for item, text in DRAWN.items()}
    return dict(sorted(icons.items()))


if __name__ == "__main__":
    icons = catalog()
    if len(sys.argv) > 1:
        preview(list(icons.values()), sys.argv[1], 5, 14)
        print(len(icons), " ".join(icons))
    else:
        note = "los arma dibujar/iconos.py desde el dibujo de cada objeto"
        write_sheet("iconos/catalogo", icons, 11, "centro", note)
        write_sheet("iconos/categorias", {name: icons[item] for name, item in CATEGORIES.items()}, pivot="centro", note=note)
