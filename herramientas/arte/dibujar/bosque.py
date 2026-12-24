"""El suelo del bosque: los senderos y la laguna salen enteros del mapa (Datos/Mapas/Bosque.txt), con las orillas en curva, y el
suelo sombrío que va bajo cada árbol. Si cambia el mapa, se vuelve a correr y después se genera el arte: ArtTests avisa si no calzan.

    python bosque.py vista.png   mira los dibujos sin tocar las hojas
    python bosque.py             escribe sprites/tiles/{bosque_sendero,bosque_laguna,sotobosque}.txt
"""
import sys

import numpy as np

from lienzo import ARTE, Canvas, to_image, write_sheet

MAP = ARTE.parent.parent / "Rescue_park/Assets/_Proyecto/Datos/Mapas/Bosque.txt"
TILE = 16
# Casillas de sendero que siguen a la izquierda de la entrada: lo mismo que FieldMapView.PathLead.
LEAD = 14


def read_map():
    return np.array([list(l) for l in MAP.read_text(encoding="utf-8").splitlines() if l and l[0] != ";"])


def blur(field, sigma):
    """Desenfoque con el borde repetido, para que lo que sale del mapa no se adelgace."""
    r = int(sigma * 3)
    k = np.exp(-0.5 * (np.arange(-r, r + 1) / sigma) ** 2)
    k /= k.sum()
    for axis in (0, 1):
        pad = [(r, r) if a == axis else (0, 0) for a in (0, 1)]
        field = np.apply_along_axis(lambda v: np.convolve(v, k, "valid"), axis, np.pad(field, pad, mode="edge"))
    return field


def shape(cells, rng, sigma, level):
    """Las casillas como una mancha de orillas curvas: se desenfocan y se cortan, con un poco de ruido para que no queden lisas."""
    big = np.kron(cells, np.ones((TILE, TILE)))
    wobble = blur(rng.standard_normal(big.shape), 5)
    return blur(big, sigma) + 0.05 * wobble / wobble.std() > level


def shift(mask, dx, dy):
    """La máscara corrida; lo que entra por el borde queda como el borde."""
    h, w = mask.shape
    return mask[np.clip(np.arange(h) - dy, 0, h - 1)][:, np.clip(np.arange(w) - dx, 0, w - 1)]


def depth(mask, most):
    """A cuántos píxeles de la orilla está cada uno, hasta most."""
    result, inside = np.zeros(mask.shape, int), mask.copy()
    for i in range(most):
        result[inside] = i + 1
        near = inside & shift(inside, 1, 0) & shift(inside, -1, 0) & shift(inside, 0, 1) & shift(inside, 0, -1)
        # Un octógono: alternar con las diagonales evita las puntas de rombo.
        inside = near & shift(inside, 1, 1) & shift(inside, -1, 1) & shift(inside, 1, -1) & shift(inside, -1, -1) if i % 2 else near
    return result


def trail(snow=False):
    """El sendero en la paleta sombría del bosque, con el borde de arriba hundido y piedritas. snow: pisado entre la nieve."""
    m, rng = read_map(), np.random.default_rng(11)
    # Bajo el árbol caído sigue el sendero, por la columna de la izquierda
    under = (m == "T") & ~shift(m == "T", 1, 0)
    cells = (np.isin(m, list("=I")) | under).astype(float)
    entry = np.zeros((cells.shape[0], LEAD))
    row, column = (int(v[0]) for v in np.nonzero(m == "I"))
    entry[row], cells[row, :column] = 1, 1
    path = shape(np.hstack([entry, cells]), rng, 7.0, 0.42)
    c = Canvas(path.shape[1], path.shape[0])
    c.fill(path, "a")
    checker = (c.xx + c.yy) % 2 == 0
    for y in range(3, c.h - 3, 5):
        for x in range(3, c.w - 3, 5):
            i, j = x + rng.integers(-2, 3), y + rng.integers(-2, 3)
            kind = rng.integers(0, 6)
            if not path[j - 2:j + 3, i - 2:i + 3].all():
                continue
            if kind < 2:
                c.put(i, j, "b"), c.put(i + 1, j, "b")
            elif kind == 2:
                c.put(i, j, "c"), c.put(i + 1, j, "b"), c.put(i, j + 1, "9")
            elif kind == 3:
                c.put(i, j, "9")
    # El borde: hundido arriba, iluminado abajo y con pasto que se mete en los lados.
    top = path & ~shift(path, 0, 1)
    bites = np.repeat(rng.random(c.w // 4 + 1) < 0.45, 4)[:c.w]
    c.fill(shift(top, 0, 1) & path & bites[None, :], "9"), c.fill(top, "9")
    bottom = path & ~shift(path, 0, -1)
    c.fill(bottom & ~top, "b")
    side = path & (~shift(path, 1, 0) | ~shift(path, -1, 0)) & ~top & ~bottom
    c.fill(side & checker, ".")
    # Matas del pasto que asoman por la orilla
    ys, xs = np.nonzero(bottom)
    for k in range(0, len(xs), 13):
        x, y = xs[k], ys[k]
        c.put(x, y, "2"), c.put(x, y - 1, "2"), c.put(x + 1, y, "6")
    if snow:
        c = c.recolor({"9": "1", "2": "0", "6": "0"})
        # La nieve entra desde las orillas y queda en manchones; al medio, la huella de los que pasan
        drifts = blur(rng.standard_normal(path.shape), 9)
        far = depth(path, 9) + 2.2 * drifts / drifts.std()
        c.fill(path & (far < 5) & checker, "0"), c.fill(path & (far < 3), "0"), c.fill(path & (far < 1.5) & checker, "1")
        c.fill(top, "1")
    return c


def pond_box(m):
    """La laguna en casillas (izquierda, arriba, ancho, alto), con una casilla de orilla."""
    ys, xs = np.nonzero(m == "~")
    return xs.min() - 1, ys.min() - 1, xs.max() - xs.min() + 3, ys.max() - ys.min() + 3


def pond(frame):
    """La laguna: playa de arena, orilla alta arriba, agua que se oscurece hacia el centro, juncos y nenúfares."""
    m = read_map()
    x0, y0, w, h = pond_box(m)
    water = shape((m == "~").astype(float)[y0:y0 + h, x0:x0 + w], np.random.default_rng(3), 7.0, 0.44)
    c = Canvas(water.shape[1], water.shape[0])
    checker = (c.xx + c.yy) % 2 == 0
    sand = 4 - depth(~water, 4)
    beach = ~water & (depth(~water, 4) < 4)
    c.fill(beach, "b"), c.fill(beach & (sand > 1), "c"), c.fill(beach & (sand == 1) & ~shift(water, 0, -3), "b")
    d = depth(water, 24)
    c.fill(water, "m")
    for level, tone in ((4, "l"), (9, "k"), (16, "j")):
        c.fill((d == level - 1) & checker, tone), c.fill(d >= level, tone)
    # La orilla de arriba es un escalón de tierra que se refleja
    for k, tone in enumerate("aa9"):
        c.fill(water & ~shift(water, 0, k + 1) & (shift(water, 0, k) if k else water), tone)
    c.fill(water & ~shift(water, 0, 4) & shift(water, 0, 3), "k")
    # La espuma va y viene en la orilla de abajo
    foam = water & (d == 2 + frame % 2) & shift(~water, 0, -3 - frame % 2)
    c.fill(foam & ((c.xx // 3 + frame) % 3 != 0), "n")
    rng = np.random.default_rng(8)
    for k in range(26):
        x, y = rng.integers(8, c.w - 10), rng.integers(8, c.h - 8)
        x += (0, 1, 2)[(frame + k) % 3]
        length = (3, 5, 2)[(frame + k) % 3]
        if d[y, max(0, x - 1):x + length + 1].min() >= 6:
            c.rect(x, y, x + length - 1, y, "n" if k % 3 else "m")
    for x, y in ((40, 62), (50, 68), (92, 34), (30, 58)):
        if d[y, x] > 7:
            pad = c.ell(x, y, 3.6, 2.4)
            c.fill(pad, "6"), c.fill(pad & (c.xx + c.yy < x + y - 1), "7"), c.fill(c.edge(pad) & (c.yy > y), "4"), c.put(x + 2, y - 1, "l"), c.put(x + 3, y - 1, "l")
    # Una piedra que asoma, con su aro de agua
    cy, cx = np.unravel_index(np.argmax(np.where((c.xx > c.w * 0.45) & (c.xx < c.w * 0.7), d, 0)), d.shape)
    c.fill(c.edge(c.ell(cx, cy + 2, 12, 5)), "m")
    rock = c.ell(cx, cy - 1, 9, 5.5) & (c.yy <= cy + 2)
    c.blob(rock, ["p", "q", "r"], "o")
    lily = next(((x, y) for x, y in ((50, 68), (40, 62)) if d[y, x] > 7), None)
    if lily:
        c.stamp(lily[0] - 1, lily[1] - 3, ".E.\nEAE\n.E.")
    reeds = 0
    for x in range(6, c.w - 6):
        column = np.nonzero(water[:, x])[0]
        if x % 3 or not len(column) or not (x < c.w * 0.3 or x > c.w * 0.8) or rng.integers(0, 3) == 0:
            continue
        y, tall = column[-1], 7 + int(rng.integers(0, 5))
        sway = 1 if (frame + reeds) % 3 == 1 else 0
        c.rect(x, y - tall + 3, x, y, "5"), c.rect(x + 1, y - tall + 6, x + 1, y, "7")
        c.rect(x + sway, y - tall, x + sway, y - tall + 3, "f"), c.put(x + sway, y - tall, "h")
        reeds += 1
    return c


def undergrowth(seed):
    """La sombra del bosque bajo un árbol: varias juntas se funden en un suelo oscuro de orilla irregular, con hojas caídas."""
    c, rng = Canvas(48, 32), np.random.default_rng(seed)
    a = np.arctan2(c.yy - 15.5, c.xx - 23.5)
    r = np.hypot((c.xx - 23.5) / 22, (c.yy - 15.5) / 14) + 0.07 * np.sin(3 * a + seed) + 0.05 * np.sin(7 * a + 2 * seed)
    checker = (c.xx + c.yy) % 2 == 0
    c.fill((r < 0.97) & checker, "5"), c.fill(r < 0.86, "5")
    for _ in range(9):
        x, y = int(rng.integers(6, 42)), int(rng.integers(5, 27))
        if r[y, x] < 0.7:
            kind = rng.integers(0, 3)
            c.stamp(x, y, ("6.6\n.6.", "4..\n.44", "f")[kind])
    return c


def sheets():
    return {
        "tiles/bosque_sendero": {"sendero": trail()},
        "tiles/bosque_sendero_invierno": {"sendero": trail(True)},
        "tiles/bosque_laguna": {f"agua{i}": pond(i) for i in range(3)},
        "tiles/sotobosque": {f"suelo{i}": undergrowth(i + 1) for i in range(3)},
    }


if __name__ == "__main__":
    drawn = sheets()
    if len(sys.argv) > 1:
        path = drawn["tiles/bosque_sendero"]["sendero"]
        x0, y0, _, _ = pond_box(read_map())
        path.paste(drawn["tiles/bosque_laguna"]["agua0"], (x0 + LEAD) * TILE, y0 * TILE)
        to_image(path, 2, "6").save(sys.argv[1])
    else:
        for name, frames in drawn.items():
            write_sheet(name, frames, columns=1, pivot="centro", note="lo dibuja dibujar/bosque.py")
