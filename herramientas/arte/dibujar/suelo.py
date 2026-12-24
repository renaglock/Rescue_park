"""Camino de piedra, sombras de los edificios y la hoja del modo edición. Uso: python suelo.py [vista.png]

El camino de piedra sale del de tierra (sprites/tiles/camino.txt): mismos 47 bordes, con adoquines en vez de tierra.
"""
import sys

import numpy as np

from lienzo import SPRITES, Canvas, preview, write_sheet

DIRT = "abcd"
DIRT_EDGE = "9"
# Cuánto asoman las sombras bajo la base: lo mismo que SpriteSort.ShadowHang.
HANG = 3


def cobbles():
    """Adoquines de 16×16 que se repiten sin costura: cada piedra es la zona más cercana a su centro, dando la vuelta por los bordes."""
    # Filas corridas, como un empedrado de verdad, con piedras de distinto ancho.
    centers = [(3, 2.5), (11, 2), (7.5, 7.5), (15, 8), (2.5, 13), (10.5, 13)]
    c = Canvas(16, 16)
    for y in range(16):
        for x in range(16):
            distances = []
            for cx, cy in centers:
                dx = (x - cx + 8) % 16 - 8
                dy = (y - cy + 8) % 16 - 8
                distances.append((np.hypot(dx, dy), dx, dy))
            distances.sort()
            (near, dx, dy), (second, _, _) = distances[:2]
            c.put(x, y, "p" if second - near < 1.1 else "q")
    # Un brillo chico, solo en dos de cada tres piedras: el camino no compite con lo que va encima.
    for i, (cx, cy) in enumerate(centers):
        if i % 3 != 2:
            x, y = round(cx) - 2, round(cy) - 1
            c.put(x % 16, y % 16, "r"), c.put((x + 1) % 16, y % 16, "r"), c.put(x % 16, (y + 1) % 16, "r")
    return c


def read_sheet(name):
    lines = (SPRITES / f"{name}.txt").read_text(encoding="utf-8").splitlines()
    fields = {l[2:l.index(":")]: l[l.index(":") + 1:].strip() for l in lines if l.startswith("# ") and ":" in l}
    return fields, [l for l in lines if l and not l.startswith("#")]


def stone_path():
    """Cada borde del camino de tierra, con la tierra cambiada por el adoquín del mismo píxel."""
    fields, rows = read_sheet("tiles/camino")
    names, columns = fields["cuadros"].split(), int(fields["columnas"])
    pattern = cobbles()
    frames = {}
    for i, name in enumerate(names):
        c = Canvas(16, 16)
        x0, y0 = i % columns * 16, i // columns * 16
        for y in range(16):
            for x in range(16):
                char = rows[y0 + y][x0 + x]
                stone = pattern.px[y, x]
                # En el borde, la junta entre dos piedras deja ver el pasto: así las piedras no quedan cortadas en recto.
                edge = "." if stone == "p" else "o"
                c.put(x, y, edge if char == DIRT_EDGE else stone if char in DIRT else char)
        frames[name] = c
    return frames, columns


def stone_centers():
    """Tres variantes del centro con los mismos adoquines: limpia, con pasto entre las piedras y con una piedra clara."""
    plain, grass, light = cobbles(), cobbles(), cobbles()
    for x, y in ((3, 4), (4, 4), (11, 10), (12, 10), (12, 11)):
        grass.put(x, y, ".")
    for x, y in ((8, 7), (9, 7), (8, 8)):
        light.put(x, y, "B")
    return {"variante1": plain, "variante2": grass, "variante3": light}


def building_shadow(w, h):
    """La sombra de un edificio de w píxeles, como en docs/maquetas/arte/parque3.png: a su derecha y HANG píxeles bajo la fachada."""
    c = Canvas(w + 16, h + HANG)
    right = 8 + w + 5
    c.rect(8 + w // 2, h // 3, right, h + HANG - 1, "y"), c.rect(12, h - 1, right, h + HANG - 1, "y")
    for k in range(3):
        for j in range(3 - k):
            c.px[h // 3 + j, right - k] = "."
    return c


def base_shadow(w, *spans):
    """La sombra de lo que tiene la base recta: una franja bajo cada tramo (x0, x1), un poco corrida a la derecha."""
    c = Canvas(w + 16, 8)
    for x0, x1 in spans:
        c.rect(8 + x0 + 2, 2, 8 + x1 + 3, 6, "y"), c.rect(8 + x0 + 3, 7, 8 + x1 + 2, 7, "y")
    return c


def round_shadow(w, h):
    """La sombra de lo que tiene la base redonda y ancha (glorieta, fuente)."""
    c = Canvas(w + 16, h + HANG)
    c.fill(c.ell(8 + w / 2 + 2, h / 2 + HANG - 0.5, w / 2, h / 2), "y")
    return c


def tent_shadow():
    """La sombra de la carpa: otro triángulo, corrido a la derecha, que termina en punta a media altura."""
    c = Canvas(48, 32 + HANG)
    c.fill((c.yy >= 17) & (c.xx >= 40 - (c.yy - 17) * 1.75) & (c.xx <= 40 + (c.yy - 17) * 0.3), "y")
    return c


def shadows():
    return {
        "sombra_32": building_shadow(32, 32), "sombra_48": building_shadow(48, 48), "sombra_64": building_shadow(64, 64),
        "sombra_franja": base_shadow(32, (1, 29)), "sombra_postes": base_shadow(32, (0, 2), (29, 31)), "sombra_redonda": round_shadow(32, 14),
        "sombra_glorieta": round_shadow(48, 14), "sombra_entrada": base_shadow(64, (1, 7), (48, 54)),
        "sombra_carpa": tent_shadow(), "sombra_reja": base_shadow(48, (1, 9), (12, 36), (38, 46))}


def edit_mode():
    """El relleno de la huella, la rejilla y el borde: borde_N lleva línea en los lados N=1, E=2, S=4, O=8."""
    fill, lines = Canvas(16, 16), Canvas(16, 16)
    fill.rect(0, 0, 15, 15, "A")
    lines.rect(0, 0, 0, 15, "A"), lines.rect(0, 15, 15, 15, "A")
    # Lo que no cabe lleva rayas además del rojo: se distingue sin depender del color.
    stripes = Canvas(16, 16)
    stripes.fill((stripes.xx + stripes.yy) % 8 < 3, "A")
    frames = {"relleno": fill, "rejilla": lines, "rayas": stripes}
    sides = ((1, (0, 0, 15, 0)), (2, (15, 0, 15, 15)), (4, (0, 15, 15, 15)), (8, (0, 0, 0, 15)))
    for mask in range(1, 16):
        frames[f"borde_{mask}"] = Canvas(16, 16)
        for bit, line in sides:
            if mask & bit:
                frames[f"borde_{mask}"].rect(*line, "A")
    return frames


if __name__ == "__main__":
    frames, path_columns = stone_path()
    write_sheet("tiles/camino_de_piedra", frames, path_columns, "centro")
    write_sheet("tiles/camino_de_piedra_centro", stone_centers(), pivot="centro")
    for name, shadow in shadows().items():
        write_sheet(f"efectos/{name}", {name: shadow})
    write_sheet("efectos/edicion", edit_mode(), 8, "centro")
    if len(sys.argv) > 1:
        tiles = list(frames.values())
        field = Canvas(48, 48)
        for i, name in enumerate(("28", "124", "112", "31", "255", "241", "7", "199", "193")):
            order = [0, 1, 4, 5, 7, 16, 17, 20, 21, 23, 28, 29, 31, 64, 65, 68, 69, 71, 80, 81, 84, 85, 87, 92, 93, 95, 112, 113, 116, 117,
                     119, 124, 125, 127, 193, 197, 199, 209, 213, 215, 221, 223, 241, 245, 247, 253, 255]
            field.paste(tiles[order.index(int(name))], i % 3 * 16, i // 3 * 16)
        preview([field, *stone_centers().values(), *shadows().values()], sys.argv[1], 8, 6)
