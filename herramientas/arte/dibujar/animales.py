"""Los animales, con los 10 cuadros de docs/arte.md: quieto 2, comer 2 y feliz 2 de frente, y caminar 4 de lado.

De cada especie se dibujan a mano el frente, el cuerpo de lado y sus patas; los demás cuadros salen de ahí, así que un
retoque del dibujo llega solo a toda la animación. En los dibujos, '@' es el ojo.

    python animales.py lamina.png   mira todos sin tocar las hojas
    python animales.py              escribe sprites/animales/<especie>.txt
"""
import sys

import numpy as np

import especies_chicas
import especies_grandes
from crias import CUBS
from lienzo import Canvas, preview, write_sheet

OUTLINES = "xye4z"


def draw(rows, size, outline, dy=0):
    """Las filas apoyadas en el suelo del cuadro, o dy píxeles más arriba, con el contorno cerrado."""
    c = Canvas(size, size)
    for j, row in enumerate(rows):
        if len(row) != size:
            raise ValueError(f"Fila {j} de {len(row)}: {row}")
        for x, char in enumerate(row):
            if char != ".":
                c.put(x, size - len(rows) - dy + j, char)
    return seal(c, outline)


def seal(c, outline):
    c.fill(c.edge(c.px != ".") & ~np.isin(c.px, list(OUTLINES)), outline)
    return c


def eyes(rows, char):
    return [row.replace("@", char) for row in rows]


def front_frames(front, happy, size, species):
    """Los 6 cuadros de frente, con el ojo abierto (front) y cerrado (happy)."""
    outline, cut = species["outline"], species["cut"]
    # Al respirar baja todo lo que está sobre la fila cut
    low = front[:cut] + front[cut + 1:]
    x, y = species["mouth"]
    up = size - len(front)

    def eat(rows, food, drop):
        c = draw(rows, size, outline)
        for j, row in enumerate(food):
            for i, char in enumerate(row):
                if char != ".":
                    c.put(x + i, up + y + drop + j, char)
        return c

    return {
        "frente_quieto0": draw(front, size, outline), "frente_quieto1": draw(low, size, outline),
        "frente_come0": eat(front, species["food"][0], 0), "frente_come1": eat(low, species["food"][1], 1),
        "frente_feliz0": draw(happy, size, outline, min(2, up)), "frente_feliz1": draw(happy, size, outline),
    }


def closed(half):
    """Los ojos de 2×2, felices: la fila de arriba toma el pelaje de al lado y la de abajo queda como una línea."""
    rows, first = [], True
    for row in half:
        if "@@" in row:
            row = row.replace("@@", row[row.index("@@") + 2] * 2 if first else "yy")
            first = False
        rows.append(row)
    return rows


def small(species):
    size = 16
    frames = front_frames(eyes(species["front"], species["eye"]), eyes(species["front"], species["lid"]), size, species)
    side = eyes(species["side"], species["eye"])
    # En la pasada el cuerpo sube 1 px y las patas se estiran: los pies no dejan el suelo
    steps = [side + legs[:1] * extra + legs for legs, extra in zip(species["legs"], (0, species.get("bob", 1), 0))]
    for i, k in enumerate((0, 1, 2, 1)):
        frames[f"lado_camina{i}"] = draw(steps[k], size, species["outline"])
    return frames


def whole(species, happy):
    """El frente completo: la mitad dibujada, su espejo con el borde en sombra y la cola detrás."""
    half = np.array([list(row.rjust(16, ".")) for row in (closed(species["half"]) if happy else eyes(species["half"], "y"))])
    right = half[:, ::-1].copy()
    outside = right == "."
    near = np.roll(outside, -2, 1) | np.roll(outside, -3, 1)
    for a, b in species["shade"].items():
        right[near & (half[:, ::-1] == a)] = b
    c = Canvas(32, len(half))
    c.px = np.hstack([half, right])
    if species["tail"]:
        x, y, tail = species["tail"]
        behind = Canvas(32, len(half))
        behind.stamp(x, y, "\n".join(tail))
        c.fill((c.px == ".") & (behind.px != "."), "?")
        c.px[c.px == "?"] = behind.px[c.px == "?"]
    return ["".join(row) for row in c.px]


def leg(c, x, top, dx, spec, tone):
    _, _, width, _, _, foot = spec
    for y in range(top, 32):
        shift = round(dx * (y - top) / (31 - top))
        c.rect(x + shift, y, x + shift + width, y, foot if y > 28 else tone)
        c.put(x + shift, y, "?"), c.put(x + shift + width + 1, y, "?")


def side_of(species, step):
    """El cuerpo de lado. step: 0 y 2 son los pasos largos, contrarios; 1 es la pasada, con el cuerpo 1 px más arriba."""
    c = Canvas(32, 32)
    stride, bob = {0: (2, 0), 1: (0, 1), 2: (-2, 0)}[step]
    if species.get("slow"):
        bob = 0
    cx, cy, rx, ry = species["body"]
    back, front, _, near, far, _ = species["legs"]
    top = cy + 1 - bob
    outline = species["outline"]
    leg(c, back + 3, top, stride, species["legs"], far), leg(c, front + 2, top, -stride, species["legs"], far)
    if species["side_tail"]:
        x, y, tail = species["side_tail"]
        # La cola llega un cuadro tarde: baja cuando el cuerpo sube
        c.stamp(x, y - (0 if bob or species.get("slow") else 1), "\n".join(tail))
    mask = c.ell(cx, cy - bob, rx + 0.4, ry + 0.4)
    mask |= c.ell(cx - rx * 0.35, cy - bob, rx * 0.65, ry + 0.4)
    if "neck" in species:
        (x0, y0), (x1, y1), w = species["neck"]
        for t in np.linspace(0, 1, 40):
            mask |= c.ell(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t - bob, w / 2 + (1 - t), w / 2)
    c.blob(mask, species["tones"], None)
    if species["belly"]:
        c.fill(mask & (c.yy >= cy + ry - 1 - bob), species["belly"])
    if "chest" in species:
        c.fill(mask & (c.xx > cx + rx * 0.45), species["chest"])
    c.fill(c.edge(mask), outline)
    leg(c, back, top + 1, -stride, species["legs"], near), leg(c, front, top + 1, stride, species["legs"], near)
    # Donde la pata sale del cuerpo no hay contorno, solo en su borde de abajo
    c.fill((c.px == "?") & mask & (c.yy < cy + ry - 2 - bob), species["tones"][1])
    c.fill(c.px == "?", outline)
    if species.get("stripes"):
        # Franjas parejas en el anca y en la pata trasera cercana, que se mueven con el cuerpo y no cambian entre pasos
        near_leg = (c.yy > cy + 2 - bob) & (c.yy < 29) & (c.px == near) & (c.xx < back + 7)
        hind = ((c.xx < back + 4) & (c.yy > cy - 1 - bob) & mask & (c.px != outline)) | near_leg
        c.fill(hind, "f"), c.fill(hind & ((c.yy + bob) % 3 == 0), "A")
        # La pata delantera lleva franjas arriba y la media blanca abajo
        fore = (c.px == "A") & (c.xx >= back + 7) & (c.yy + bob < 27)
        c.fill(fore & ((c.yy + bob) % 3 == 2), "f")
    x, y, head = species["head"]
    c.stamp(x, y - bob, "\n".join(eyes(head, "y")))
    return seal(c, outline)


def center(c, shift):
    c.px = np.roll(c.px, shift, 1)
    return c


def big(species):
    frames = front_frames(whole(species, False), whole(species, True), 32, species)
    steps = [side_of(species, i) for i in range(3)]
    used = np.nonzero((steps[1].px != ".").any(axis=0))[0]
    shift = (31 - used[-1] - used[0]) // 2
    for i, k in enumerate((0, 1, 2, 1)):
        c = Canvas(32, 32)
        c.px = steps[k].px.copy()
        frames[f"lado_camina{i}"] = center(c, shift)
    return frames


def cub(name):
    """Una cría: quieta 2 de frente y caminando 4 de lado."""
    species = CUBS[name]
    outline = species["outline"]
    rows = []
    for row in eyes(species["half"], species.get("eye", "y")):
        rows.append(row.rjust(8, ".") + row.rjust(8, ".")[::-1])
    if "tail" in species:
        x, y, tail = species["tail"]
        c = Canvas(16, len(rows))
        c.stamp(x, y, "\n".join(tail)), c.stamp(0, 0, "\n".join(rows))
        rows = ["".join(row) for row in c.px]
    cut = species.get("cut", len(rows) - 3)
    frames = {"frente_quieto0": draw(rows, 16, outline), "frente_quieto1": draw(rows[:cut] + rows[cut + 1:], 16, outline)}

    side = eyes(species["side"], species.get("eye", "y"))
    back, front, height, core = species["legs"]
    margin = (16 - max(len(row) for row in side)) // 2
    for i, (a, b, bob) in enumerate(((0, 0, 0), (1, -1, 1), (1, 0, 0), (1, -1, 1))):
        c = Canvas(16, 16)
        bob = 0 if height == 1 or len(side) + height >= 16 else bob
        for x in (back + a, front + b):
            c.rect(margin + x, (14 if core else 15) - height, margin + x + (2 if core else 1), 15, outline)
            if core:
                c.rect(margin + x + 1, 14 - height, margin + x + 1, 14, core)
        c.stamp(margin, 16 - height - bob - len(side), "\n".join(side))
        frames[f"lado_camina{i}"] = seal(c, outline)
    return frames


if __name__ == "__main__":
    sheets = {name: small(species) for name, species in especies_chicas.SPECIES.items()}
    sheets |= {name: big(species) for name, species in especies_grandes.SPECIES.items()}
    sheets |= {f"{name}_cria": cub(name) for name in CUBS}
    if len(sys.argv) > 1:
        wanted = [n for n in sheets if len(sys.argv) < 3 or n in sys.argv[2:]]
        preview([c for n in wanted for c in list(sheets[n].values())[:9]], sys.argv[1], scale=5, columns=9)
    else:
        for name, frames in sheets.items():
            write_sheet(f"animales/{name}", frames, columns=6, note="lo dibuja dibujar/animales.py; \"lado\" mira a la derecha")
