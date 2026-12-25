"""Retratos de busto de los vecinos para el cuadro de diálogo, de 72×80, con sus expresiones.

Cómo se sombrea: cada parte es un volumen (un elipsoide) iluminado desde arriba a la izquierda, y el resultado se reparte
en los tonos de su rampa. Encima van las sombras que una parte proyecta sobre otra: el gorro y el pelo sobre la frente, la
mandíbula sobre el cuello, la solapa sobre la polera. Al final se limpian los píxeles sueltos para que quede pixel art.

Las expresiones solo cambian cejas, ojos y boca: parpadear o hablar no mueve nada más. Cada una tiene tres cuadros: quieta
(alegre), con la boca a medio hablar (alegre_habla) y con los ojos cerrados (alegre_parpadeo).

    python retratos_vecinos.py lamina.png    mira los dibujos sin tocar las hojas
    python retratos_vecinos.py               escribe sprites/retratos/{rosa,ana,tito}.txt
"""
import sys

import numpy as np
from PIL import Image, ImageDraw

from lienzo import Canvas, preview, write_sheet

W, H = 72, 80
YY, XX = np.mgrid[0:H, 0:W]
FINE = 8                                   # las curvas se dibujan 8 veces más grandes y se reducen: escalones parejos
LIGHT = np.array([-0.52, -0.62, 0.59])     # arriba, a la izquierda y un poco de frente


# ---------------------------------------------------------------- formas

def reduce(image):
    return np.array(image, float).reshape(H, FINE, W, FINE).mean(axis=(1, 3)) > 127


def curve(points, closed=True, steps=14):
    """Pasa una curva suave (Catmull-Rom) por los puntos."""
    p = [np.array(q, float) for q in points]
    p = [p[-1]] + p + p[:2] if closed else [p[0]] + p + [p[-1]]
    out = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        for t in np.linspace(0, 1, steps, endpoint=False):
            out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    if not closed:
        out.append(p[-1])
    return [((x + 0.5) * FINE, (y + 0.5) * FINE) for x, y in out]


def blob(*points):
    im = Image.new("L", (W * FINE, H * FINE))
    ImageDraw.Draw(im).polygon(curve(points), fill=255)
    return reduce(im)


def poly(*points):
    im = Image.new("L", (W * FINE, H * FINE))
    ImageDraw.Draw(im).polygon([((x + 0.5) * FINE, (y + 0.5) * FINE) for x, y in points], fill=255)
    return reduce(im)


def stroke(points, width=1.0):
    im = Image.new("L", (W * FINE, H * FINE))
    d = ImageDraw.Draw(im)
    pts = curve(points, closed=False)
    d.line(pts, fill=255, width=round(width * FINE), joint="curve")
    return reduce(im)


def thin(points):
    """Línea de 1 píxel exacto, sin engordar en las esquinas."""
    im = Image.new("1", (W, H))
    pts = [(round(x / FINE - 0.5), round(y / FINE - 0.5)) for x, y in curve(points, closed=False)]
    ImageDraw.Draw(im).line(pts, fill=1)
    m = np.array(im, bool)
    for y in range(1, H - 1):                   # quita las esquinas en L
        for x in range(1, W - 1):
            if m[y, x] and (m[y - 1, x] ^ m[y + 1, x]) and (m[y, x - 1] ^ m[y, x + 1]):
                m[y, x] = False
    return m


def oval(cx, cy, rx, ry, turn=0.0):
    x, y = XX - cx, YY - cy
    c, s = np.cos(turn), np.sin(turn)
    return ((c * x + s * y) / rx) ** 2 + ((-s * x + c * y) / ry) ** 2 <= 1


def shift(mask, dx, dy):
    out = np.zeros_like(mask)
    ys, xs = np.nonzero(mask)
    ys, xs = ys + dy, xs + dx
    ok = (ys >= 0) & (ys < H) & (xs >= 0) & (xs < W)
    out[ys[ok], xs[ok]] = True
    return out


# ---------------------------------------------------------------- luz

def lit(cx, cy, rx, ry, turn=0.0):
    """Cuánta luz recibe cada píxel si la parte fuera un elipsoide: de −1 a 1."""
    x, y = XX - cx, YY - cy
    c, s = np.cos(turn), np.sin(turn)
    u, v = (c * x + s * y) / rx, (-s * x + c * y) / ry
    r = np.sqrt(u * u + v * v)
    k = np.where(r > 0.98, 0.98 / np.maximum(r, 1e-6), 1)
    u, v = u * k, v * k
    z = np.sqrt(np.maximum(0, 1 - u * u - v * v))
    nx, ny = c * u - s * v, s * u + c * v
    return nx * LIGHT[0] + ny * LIGHT[1] + z * LIGHT[2]


def tidy(index, mask):
    """Un píxel que no tiene ningún vecino de su tono toma el de la mayoría."""
    for _ in range(2):
        for y, x in zip(*np.nonzero(mask)):
            near = [index[j, i] for j, i in ((y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1))
                    if 0 <= j < H and 0 <= i < W and mask[j, i]]
            if near and near.count(index[y, x]) == 0:
                index[y, x] = max(set(near), key=near.count)
    return index


def shade(c, mask, ramp, light, cuts, outline=None, casts=(), glow=()):
    """Reparte la luz en la rampa (de oscuro a claro) según los cortes. Cada máscara de casts oscurece un tono; glow aclara."""
    index = np.searchsorted(np.array(cuts), light)
    for cast in casts:
        index = index - cast.astype(int)
    for bright in glow:
        index = index + bright.astype(int)
    index = tidy(np.clip(index, 0, len(ramp) - 1), mask)
    for i, tone in enumerate(ramp):
        c.fill(mask & (index == i), tone)
    if outline:
        c.fill(mask & c.edge(mask), outline)


def touch(c, *spots):
    """Los últimos retoques, píxel a píxel: contornos cortados y puntos sueltos."""
    for tone, points in spots:
        for x, y in points:
            c.put(x, y, tone)


def stamp(c, x, y, text):
    for j, row in enumerate(text.split()):
        for i, ch in enumerate(row):
            if ch != ".":
                c.put(x + i, y + j, ch)


# ---------------------------------------------------------------- rasgos

EYES = {
    # 8×7, el de la izquierda; el otro es su espejo. i e I: iris oscuro y claro
    "abiertos": "..xxxxx. .xxxxxxx xxByyyBx x.AyyyA. ..AiyiA. ..AiIiA. ...HHH..",
    "grandes": "..xxxxx. .xAAAAAx .xAyyyAx .xAyyyAx .xAiyiAx .xAiIiAx ..xAAAx.",
    "cerrados": "........ ........ ........ x......x xx....xx .xxxxxx. ...HH...",
    "felices": "........ ...xxx.. ..xxxxx. .xx...xx .x.....x ........ ........",
    "bajos": "........ ........ ...xxxxx .xxxxxxx xxAyyyA. ..AiIiA. ...HHH..",
    "fijos": "........ .xxx.... ..xxxxx. ..AyyxxA ..AyyyA. ..AiIiA. ...HHH..",
    "llave": "........ ..xxxxx. .xxxxxxx x.yyyAA. ..yyyAA. ..iIiAA. ...HHH..",
}
PLAIN = {   # sin pestañas, para Tito
    "abiertos": "........ ..xxxxx. .xByyyBx ..AyyyA. ..AiyiA. ..AiIiA. ...HHH..",
    "bajos": "........ ........ ..xxxxx. .xxxxxxx ..AyyyA. ..AiIiA. ...HHH..",
}
MOUTHS = {
    # 11 de ancho. l y L: labio de arriba y de abajo
    "sonrisa": "........... 9.........9 .99lllll99. ...99999... ....LLL.... ........... ....HHH....",
    "habla": "........... ...9lll9... ..9ttttt9.. ..9twwwt9.. ...9LLL9... ........... ....HHH....",
    "abierta": "9.........9 .999999999. .9AAAAAAA9. ..9ttttt9.. ..9twwwt9.. ...9LLL9... ....HHH....",
    "seria": "........... ........... ...lllll... ..9999999.. ....LLL.... ........... ....HHH....",
    "torcida": "........... ........99. ...llll9... .99999..... ...LLL..... ........... ...HHH.....",
    "triste": "........... ...lllll... ..9999999.. .9.......9. ....LLL.... ........... ....HHH....",
    "oh": "....999.... ...9lll9... ...9ttt9... ...9ttt9... ...9twt9... ....999.... ....HHH....",
    "grito": ".999999999. .9AAAAAAA9. .9ttttttt9. .9ttttttt9. ..9twwwt9.. ...9LLL9... ....HHH....",
    # La misma boca, mientras habla.
    "abierta_habla": "9.........9 .999999999. .9AAAAAAA9. ..9twwwt9.. ...9LLL9... ........... ....HHH....",
    "seria_habla": "........... ...9lll9... ..9ttttt9.. ..9twwwt9.. ...9LLL9... ........... ....HHH....",
    "torcida_habla": "........... ...9lll99.. ..9ttttt9.. ..9twwt9... ...9LL9.... ........... ...HHH.....",
    "triste_habla": "........... ...9lll9... ..9ttttt9.. .99twwwt99. .9..999..9. ........... ....HHH....",
    "oh_habla": "...99999... ..9lllll9.. ..9ttttt9.. ..9ttttt9.. ..9twwwt9.. ...99999... ....HHH....",
    "grito_habla": ".999999999. .9AAAAAAA9. .9ttttttt9. ..9twwwt9.. ...9LLL9... ........... ....HHH....",
}
LOOKS = {
    # nombre: (ojos, boca, cuánto bajan las cejas adentro y afuera)
    "normal": ("abiertos", "sonrisa", 0, 1),
    "alegre": ("felices", "abierta", -1, 0),
    "sorpresa": ("grandes", "oh", -2, -1),
    "enojo": ("fijos", "grito", 3, 0),
    "pena": ("bajos", "triste", -1, 2),
    "duda": ("abiertos", "torcida", -1, 1),
}
# Solo Rosa: se toca la llave y mira a otro lado.
KEY = {"llave": ("llave", "seria", -1, 1)}


def features(c, look, eye_y, brow_y, mouth_y, iris, brow, lips, gap=8, cx=36, thick=1, lashes=True):
    name, _, moment = look.partition("_")
    kind, mouth, inner, outer = {**LOOKS, **KEY}[name]
    if moment == "habla":
        mouth = "habla" if mouth == "sonrisa" else mouth + "_habla"
    elif moment == "parpadeo" and kind != "felices":
        kind, inner, outer = "cerrados", inner + 1, outer + 1
    rows = (EYES if lashes else {**EYES, **PLAIN})[kind].replace("i", iris[0]).replace("I", iris[1]).split()
    stamp(c, cx - gap - 4, eye_y, " ".join(rows))
    # Al mirar a un lado, los dos ojos miran al mismo: ese no se espeja.
    right = rows if kind == "llave" else [r[::-1] for r in rows]
    stamp(c, cx + gap - 3, eye_y, " ".join(right))
    if kind not in ("cerrados", "felices"):
        for x0 in (cx - gap - 4, cx + gap - 3):     # el brillo, arriba a la izquierda en los dos
            spots = [(x, y) for y in range(eye_y + 2, eye_y + 5) for x in range(x0, x0 + 8) if c.px[y, x] == "y"]
            rows_y = [y for _, y in spots]
            row = max(sorted(set(rows_y)), key=rows_y.count)   # en la fila donde la pupila se ve entera
            c.put(min(x for x, y in spots if y == row), row, "A")
    for side in (-1, 1):
        a, m, b = (cx + side * (gap + 5), brow_y + outer + 1), (cx + side * (gap + 1), brow_y + (inner + outer) / 2 - 0.6), (cx + side * (gap - 4), brow_y + inner)
        arch = thin([a, m, b])
        hairs = np.zeros_like(arch)
        for t in range(thick):
            hairs |= shift(arch, 0, t) & (np.abs(XX - cx) < gap + 5 - (t > 0))
        c.fill(hairs, brow)
        if not lashes:                              # las cejas blancas se pierden en la piel: llevan su sombra
            c.fill(shift(hairs, 0, 1) & ~hairs & np.isin(c.px, list("GH")), "J")
    stamp(c, cx - 5, mouth_y, MOUTHS[mouth].replace("l", lips[0]).replace("L", lips[1]))


SKIN = "JIHGd"


def bust(c, jaw, top_shadow, face, neck_half=5.6, chest=(24, 48, 74)):
    """Cuello y cara. El cuello nace detrás de la mandíbula, se angosta y se abre hacia los hombros."""
    cx, n = 36, neck_half
    left, right, low = chest
    neck = blob((cx - n - 0.6, 44), (cx - n, 50), (cx - n + 0.3, 55), (cx - n - 1.2, 60), (cx - n - 6, 63.5), (left, 66), (cx - 5, low), (cx, low + 2),
                (cx + 5, low), (right, 66), (cx + n + 6, 63.5), (cx + n + 1.2, 60), (cx + n - 0.3, 55), (cx + n, 50), (cx + n + 0.6, 44))
    column = lit(cx - 1.5, 57, n + 4.5, 40)
    flat = lit(cx - 6, 62, 30, 22)
    light = np.where(YY < 60, column, np.maximum(column * 0.35 + flat * 0.65, flat - 0.1))
    under = shift(jaw, 1, 6) | shift(jaw, 2, 5)               # la mandíbula proyecta su propia curva
    deep = shift(jaw, 1, 3)
    shade(c, neck, SKIN, light, (-0.6, -0.3, 0.32, 0.93), None, casts=(under, deep))
    side = neck & c.edge(neck) & (YY < 62)
    c.fill(side, "9")
    # tendones y clavículas, apenas
    c.fill(thin([(cx - 3, 61), (cx - 1.5, 65), (cx - 1, 67)]) & neck, "H")
    c.fill(thin([(cx + 4, 60), (cx + 2, 65), (cx + 1, 67)]) & neck, "H")
    c.fill((thin([(cx - 12, 65.6), (cx - 7, 66.4), (cx - 3, 68)]) | thin([(cx + 12, 65.6), (cx + 7, 66.4), (cx + 3, 68)])) & neck, "H")
    fx, fy, rx, ry = face
    light = lit(fx, fy, rx, ry)
    # pómulo izquierdo y frente toman luz; bajo el pómulo derecho cae la sombra propia
    shade(c, jaw, SKIN, light, (-0.75, -0.3, 0.06, 0.975), None, casts=(top_shadow,))
    rim = jaw & c.edge(jaw)
    c.fill(rim, "9")
    c.fill(rim & (YY > 52) & (np.abs(XX - cx) < 6), "J")       # bajo el mentón la línea es más suave: ya está la sombra


def nose(c, y, cx=36):
    stamp(c, cx - 2, y, "..H.. ..H.. .dGH. .GGHI .I9I.")


def cheeks(c, y, tone, gap=10, cx=36):
    for x in (cx - gap, cx + gap):
        free = np.isin(c.px, list("GHd"))
        c.fill(oval(x, y, 3.6, 1.6) & free, "H")
        c.fill(((YY == y) & (np.abs(XX - x) <= 2) | (YY == y - 1) & (np.abs(XX - x - 0.5) <= 1)) & free, tone)


# ---------------------------------------------------------------- personas

def rosa(look):
    """Guardaparques, unos 50: gorro de lana roja, trenza que ya encanece, chaleco verde y la llave al cuello."""
    c = Canvas(W, H)
    hair, grey = "yefgh", "q"
    # pelo que cae por detrás del cuello
    back = blob((20, 24), (18.4, 32), (18.8, 39), (21.6, 44), (27, 47), (40, 50), (47, 50), (51.4, 46), (53.6, 39), (54, 30), (52, 24), (36, 18))
    shade(c, back, hair, lit(33, 34, 21, 24) - 0.35, (-0.5, 0.0, 0.5, 0.9), "y")
    jaw = blob((21.5, 24), (21, 33), (21.8, 40), (24.2, 46.5), (29, 52.2), (33.4, 55), (36, 55.5), (38.6, 55), (43, 52.2), (47.8, 46.5), (50.2, 40), (51, 33), (50.5, 24), (36, 17))
    locks = [blob((19, 22), (31, 22), (29, 27), (25, 31.4), (22.4, 37), (21.4, 42.6), (19.4, 38), (18.6, 30)),
             blob((53.5, 22), (34, 22), (40, 26), (46, 30), (49.6, 36), (50, 41), (50.6, 45.4), (53.4, 40), (54.6, 31))]
    fringe = locks[0] | locks[1]
    cuff = blob((16.4, 18.6), (24, 16.6), (36, 16), (48, 16.6), (55.6, 18.6), (56, 23.4), (48, 25), (36, 25.4), (24, 25), (16, 23.4))
    bust(c, jaw, (shift(cuff, 1, 3) | shift(fringe, 2, 2)) & (YY < 44), (31, 38, 23, 40), 5.8)
    # polera y chaleco
    shirt = blob((11, 82), (12.4, 72), (16, 66.6), (23, 63.6), (28.6, 61.6), (30.6, 66), (36, 73), (41.4, 66), (43.4, 61.6), (49, 63.6), (56, 66.6), (59.6, 72), (61, 82))
    shade(c, shirt, "abcdA", lit(33, 78, 32, 20), (-0.6, -0.2, 0.3, 0.86), "9", casts=(shift(jaw, 2, 9),))
    for side in (-1, 1):
        x = lambda v: 36 + side * v
        vest = blob((x(21), 82), (x(20.6), 73), (x(17.6), 66), (x(12), 62.8), (x(8.6), 62), (x(7.4), 66), (x(4.4), 73), (x(2.6), 82))
        shade(c, vest, "45677", lit(28 if side < 0 else 46, 72, 14, 20) - (0.12 if side > 0 else 0), (-0.3, 0.5, 0.9, 1.5), "4")
        c.fill(stroke([(x(8.4), 63), (x(6.4), 68), (x(3.6), 77)], 1) & vest, "6" if side < 0 else "5")
    stamp(c, 20, 72, "444444444 477777664 466666554 444444444 466655554 466555554 466555554 444444444")
    stamp(c, 44, 71, ".DDD. DCACD DCCDD .DCD. ..D..")
    # cordel y llave
    holding = look.startswith("llave")
    top = 67 if holding else 70                               # al tomarla en la mano, la sube
    c.fill(thin([(29.6, 62), (31.4, 66 if holding else 67), (34.4, top + 1)]) | thin([(42.4, 62), (40.6, 66 if holding else 67), (36, top + 1)]), "f")
    stamp(c, 33, top, ".eee. eCADe eCeDe eCDDe .eCe. .eCe. .eCDe .eCe. .eCDe ..ee.")
    # orejas
    for x in (20.4, 51.6):
        ear = oval(x, 39, 2.3, 3.8) & ~jaw
        c.fill(ear, "H" if x < 36 else "I"), c.fill(ear & c.edge(ear | jaw), "9")
    # mechones
    for lock, dx in zip(locks, (0, -0.25)):
        shade(c, lock, "eefgh", lit(33, 34, 24, 28) + dx, (-0.6, -0.1, 0.52, 0.9), "e", casts=(shift(cuff, 0, 2),))
    for pts in ([(28, 26), (23.6, 30.6), (21.6, 37)], [(24.6, 25.4), (21, 29.4), (20.2, 33)], [(42.6, 26), (48.6, 30.6), (51.6, 38)], [(47.6, 25.6), (52, 30), (53.6, 36)]):
        c.fill(thin(pts) & fringe & ~c.edge(fringe), grey)
    for pts in ([(24, 25), (20.6, 30), (20, 37)], [(50, 25), (53, 31), (53, 39)], [(46, 25), (51.6, 30), (52, 36)]):
        c.fill(thin(pts) & fringe & ~c.edge(fringe) & (c.px != grey), "e")
    c.fill(thin([(38, 26.4), (46, 31), (49.8, 37)]) & fringe & ~c.edge(fringe), "e")
    # gorro
    dome = blob((18.6, 20), (18.4, 14), (21.6, 8), (27.6, 4), (36, 2.6), (44.4, 4), (50.4, 8), (53.6, 14), (53.4, 20), (36, 22))
    shade(c, dome, "xtwv", lit(35, 18, 20.5, 18), (-0.5, 0.1, 0.915), "x")
    c.fill(shift(cuff, 0, -1) & dome & ~cuff & ~c.edge(dome), "t")      # el pliegue sobre el doblez
    inner = dome & ~c.edge(dome)
    for row, y in enumerate(range(7, 15, 4)):                  # punto de lana: pequeñas V que siguen la curva
        for x in range(21 + 3 * (row % 2), 52, 6):
            bend = round(((x + 1 - 36) / 18) ** 2 * 3)
            for px, py in ((x, y + bend), (x + 1, y + 1 + bend), (x + 2, y + bend)):
                if inner[py, px]:
                    c.put(px, py, {"v": "w", "w": "t", "t": "x"}.get(c.px[py, px], c.px[py, px]))
    pom = oval(36, 3, 5, 3.6)
    shade(c, pom, "bcdA", lit(35, 2.6, 5.6, 4.4), (-0.1, 0.35, 0.75), "9")
    shade(c, cuff, "bcdA", lit(33, 21, 27, 7), (-0.12, 0.3, 0.86), "x")
    for x in range(19, 55, 3):
        rib = (XX == x) & cuff & ~c.edge(cuff)
        tones = {"A": "c", "d": "c", "c": "b", "b": "9"}
        for y in np.nonzero(rib.any(axis=1))[0]:
            c.put(x, y, tones.get(c.px[y, x], c.px[y, x]))
    # trenza: nace en la nuca, se apoya en el hombro y se afina hasta la punta
    path = curve([(44.6, 47), (47.4, 52), (50, 57.4), (51.6, 63), (51.8, 69), (51, 74)], closed=False)
    lobes = []
    for i in range(13):
        x, y = (v / FINE - 0.5 for v in path[round(i * (len(path) - 1) / 12)])
        side, size = (-1 if i % 2 == 0 else 1) * (0.85 - i * 0.03), 2.05 - i * 0.05
        lobes.append((x + side, y, size, 0.75 if side < 0 else -0.75))
    free = ~jaw & (XX > 41)
    braid = np.zeros((H, W), bool)
    for x, y, size, turn in lobes:
        braid |= oval(x, y, size, 1.55, turn) & free
    ring = (shift(braid, 1, 0) | shift(braid, -1, 0) | shift(braid, 0, 1) | shift(braid, 0, -1)) & ~braid & free
    whole = braid | ring
    c.fill((shift(whole, 1, 1) | shift(whole, 2, 1)) & np.isin(c.px, list("567")) & ~whole, "4")
    c.fill(ring, "e")
    for i, (x, y, size, turn) in reversed(list(enumerate(lobes))):   # cada gajo tapa la punta del que sigue
        lobe = oval(x, y, size, 1.55, turn) & free
        c.fill(lobe, "f"), c.fill(lobe & ~shift(lobe, 0, -1), "e")
        if i < 8:
            c.fill(lobe & ~shift(lobe, 1, 1) & ~shift(lobe, 0, 1) & shift(lobe, 0, -1), "g")
    stamp(c, 49, 74, ".xwtx. .xwtx. ..efe. ..efe. ...e..")
    # cara
    nose(c, 38)
    cheeks(c, 44, "v")
    for s in (-1, 1):                                          # la edad: patas de gallo y surcos al reír, suaves
        c.fill(thin([(36 + s * 13.4, 38.4), (36 + s * 12.4, 38)]) & jaw & ~c.edge(jaw), "I")
        c.fill(thin([(36 + s * 7, 44), (36 + s * 8, 46.4), (36 + s * 7.6, 49)]) & jaw, "I")
        c.fill(thin([(36 + s * 5, 41.4), (36 + s * 7, 42)]) & jaw, "H")
    features(c, look, 33, 30, 45, ("f", "h"), "f", ("u", "u"), thick=2)
    touch(c, ("b", [(52, 23)]), ("A", [(28, 64)]), ("d", [(44, 64)]))
    if holding:                                               # la mano entra desde abajo y la llave queda encima, entera
        stamp(c, 16, 67, "...........9999.9....... .........99dGGGGG....... .......99dGGGGGGG....... ......9dGGGGGGGHH....... .....9dGGGGG99999....99. "
                         "....69GGGGGGdGGGGG...I.c ...999GGGGGGGGGGHH....9c ..9AA9GGGGGH999999...99c .9AAdc9GGGGHdGGGHH....9c "
                         ".9Addc9GGGHHGGHHHHH..I9. 9AAddcc9HHHHH9999999999. 9Addccb9HHHHHIGHHHHII9c. 9999999999999999999.....")
    return c


def ana(look):
    """Veterinaria, unos 30: moño alto que se desarma, delantal blanco, polera celeste y el fonendo."""
    c = Canvas(W, H)
    hair = "yxefg"
    jaw = blob((21.8, 24), (21.6, 32), (22.4, 39), (24.6, 45), (29, 50.8), (33.4, 54.2), (36, 54.9), (38.6, 54.2), (43, 50.8), (47.4, 45), (49.6, 39), (50.4, 32), (50.2, 24), (36, 15))
    back = blob((18.6, 30), (19, 20), (25, 12), (36, 9), (47, 12), (53, 20), (53.4, 30), (52.4, 38), (49.6, 43), (36, 40), (22.4, 43), (19.6, 38))
    shade(c, back, hair, lit(33, 26, 21, 22) - 0.4, (-0.4, 0.1, 0.6, 1.2), "y")
    fringe = blob((18.4, 34), (18.4, 22), (24, 13), (35, 9.6), (47, 12.4), (53.4, 21), (53.8, 34), (52, 38), (50.2, 33), (47.6, 27), (43, 22.4), (38.4, 25.6), (31, 28.4), (25, 29.6), (22.4, 33), (20.6, 38))
    bust(c, jaw, shift(fringe, 2, 2) & (YY < 42), (31, 37, 22.5, 40), 5.2)
    # polera, con la sombra de las solapas
    lapels = [poly((30.4, 60), (26, 62), (22.6, 67.4), (27, 68.4), (25.6, 70.6), (33, 83), (36, 83), (32.4, 71)),
              poly((41.6, 60), (46, 62), (49.4, 67.4), (45, 68.4), (46.4, 70.6), (39, 83), (36, 83), (39.6, 71))]
    shirt = poly((29, 65), (36, 72.5), (43, 65), (45, 82), (27, 82))
    shade(c, shirt, "jklmn", lit(34, 76, 11, 14), (-0.1, 0.35, 0.8, 1.2), None, casts=(shift(lapels[0], 2, 1), shift(lapels[1], -1, 1)))
    c.fill(thin([(29.6, 65.6), (33, 70), (36, 72), (39, 70), (42.4, 65.6)]), "j")
    # delantal
    coat = blob((10.6, 82), (12, 72.4), (15.6, 66.8), (23, 63.4), (29.4, 60.8), (31, 66), (33, 74), (34, 83)) | blob((61.4, 82), (60, 72.4), (56.4, 66.8), (49, 63.4), (42.6, 60.8), (41, 66), (39, 74), (38, 83))
    shade(c, coat, "p1BAA", lit(33, 78, 33, 21), (-0.62, -0.2, 0.24, 1.2), "o", casts=(shift(lapels[0], 2, 2), shift(lapels[1], 2, 2)))
    for pts, tone in (([(17, 72), (18.6, 76), (18, 80)], "B"), ([(54.6, 70), (53.4, 75), (54.6, 80)], "1")):
        c.fill(thin(pts) & coat, tone)                         # pliegues de la manga
    for lapel, dim in zip(lapels, (0, 0.2)):
        shade(c, lapel, "p1BA", lit(30 if not dim else 42, 70, 13, 18) - dim, (-0.7, -0.25, 0.2), "p")
    # fonendo: rodea el cuello por encima del cuello del delantal
    tube = stroke([(29.4, 60.4), (25.4, 64), (24.4, 69), (26.4, 74)], 2) | stroke([(42.6, 60.4), (46.6, 64), (47.4, 68), (45, 72)], 2)
    c.fill(shift(tube, 1, 1) & coat & ~tube, "1")
    c.fill(tube, "o"), c.fill(tube & ~shift(tube, 1, 0) & ~shift(tube, 0, 1), "p")
    disc = oval(26.8, 75.4, 3.7, 3.5)
    c.fill(shift(disc, 1, 1) & coat, "1")
    shade(c, disc, "opqrA", lit(26.6, 75.2, 4.2, 4), (-0.1, 0.3, 0.62, 0.93), "o")
    # bolsillo con la lupa
    stamp(c, 48, 65, ".eeee.. eCCCDe. eCnnmDe eCnAmDe eCmmlDe .eDDDe. ..eeee. ...ehge ...ehge")
    stamp(c, 47, 74, "pppppppppp pAAAAAABBp pAAAAABB1p pAAAABBB1p pAAAABB11p pAAAABB11p")
    for x in (20.9, 51.1):
        ear = oval(x, 37.6, 2.2, 3.5) & ~jaw
        c.fill(ear, "H" if x < 36 else "I"), c.fill(ear & c.edge(ear | jaw), "9")
    # moño y cinta
    bun = blob((27.6, 6), (30, 1.4), (37, -0.6), (44, 1.4), (46.6, 6), (44, 10.8), (37, 12.4), (30, 10.8))
    shade(c, bun, hair, lit(36, 5.4, 11, 8), (-0.2, 0.3, 0.72, 0.95), "y")
    for pts in ([(30, 8), (33, 3.6), (39, 1.8)], [(34, 10), (38, 6), (43.4, 5)], [(38.6, 10.8), (42, 8.6), (45, 7.6)]):
        c.fill(thin(pts) & bun & ~c.edge(bun), "x")
    shade(c, fringe, hair, lit(33, 25, 21, 18), (-0.1, 0.42, 0.86, 1.2), "y")
    # brillo del pelo: una banda que sigue la curva de la cabeza
    band = (stroke([(22.6, 23), (27, 17.4), (34, 14.6)], 1.7) | stroke([(41, 14.8), (46, 17.6), (49.4, 22)], 1.2)) & fringe
    c.fill(band, "f"), c.fill(thin([(24.4, 20.6), (28, 17), (32.6, 15)]) & fringe, "g")
    for pts in ([(38, 12), (31, 19), (22, 27)], [(40, 12), (36, 20), (28, 27)], [(42, 13), (48, 20), (51.4, 30)]):
        c.fill(thin(pts) & fringe & ~c.edge(fringe) & (c.px != "g"), "x")
    ribbon = blob((30, 10.4), (37, 11.8), (44, 10.4), (44.6, 12.6), (37, 14.2), (29.4, 12.6))
    shade(c, ribbon, "jklm", lit(35, 12, 9, 3), (-0.1, 0.3, 0.8), None)
    for pts in ([(19.6, 34), (17.6, 39), (18.6, 44)], [(52.6, 34), (54.8, 40), (53.4, 46), (54, 48)], [(45, 3), (48, 1.6), (49.6, 2.6)], [(29, 9), (26, 8), (24.6, 9)]):
        c.fill(thin(pts), "x")                                 # mechones sueltos: siempre anda apurada
    c.put(20, 42, "m"), c.put(20, 43, "l"), c.put(52, 42, "l"), c.put(52, 43, "k")
    nose(c, 37)
    cheeks(c, 43, "E")
    features(c, look, 32, 29, 44, ("k", "m"), "x", ("w", "w"))
    touch(c, ("G", [(35, 54), (37, 54)]), ("J", [(35, 55), (37, 55)]), ("A", [(24, 65), (23, 67), (27, 69)]), ("o", [(18, 79)] + [(x, 79) for x in range(26, 31)]))
    return c


def tito(look):
    """Almacenero, unos 65: boina, bigote blanco, camisa roja, delantal y mejillas de quien prueba todo lo que vende."""
    c = Canvas(W, H)
    jaw = blob((19.4, 24), (18.8, 34), (19.4, 42), (21.6, 49.4), (25.6, 55), (31, 58), (36, 58.6), (41, 58), (46.4, 55), (50.4, 49.4), (52.6, 42), (53.2, 34), (52.6, 24), (36, 17))
    for x, d in ((18.4, 0), (53.6, 0.35)):
        tuft = blob((x - 3.6, 28), (x, 24), (x + 3.6, 28), (x + 3.6, 38), (x, 42), (x - 4.2, 37))
        shade(c, tuft, "p1BA", lit(x + 1, 34, 6, 10) - d, (-0.3, 0.1, 0.4), "p")
    band = blob((16.4, 20), (36, 18.6), (55.6, 20), (55, 24.4), (36, 25.4), (17, 24.4))
    bust(c, jaw, shift(band, 1, 3), (31, 39, 26, 42), 8)
    shirt = blob((4, 82), (6, 73), (11, 66.4), (20, 62.4), (28, 60), (31, 66), (36, 71), (41, 66), (44, 60), (52, 62.4), (61, 66.4), (66, 73), (68, 82))
    shade(c, shirt, "xtwv", lit(32, 80, 38, 23), (-0.7, -0.12, 0.9), "x", casts=(shift(jaw, 2, 9),))
    for x in (12, 19, 53, 60):
        line = thin([(x + (36 - x) * 0.12, 61), (x, 72), (x - (36 - x) * 0.03, 80)]) & shirt & ~c.edge(shirt)
        for y, i in zip(*np.nonzero(line)):
            c.put(i, y, {"v": "w", "w": "t", "t": "x"}.get(c.px[y, i], c.px[y, i]))
    for y0 in (68, 75):
        line = thin([(5, y0 + 3), (18, y0), (36, y0 - 1), (54, y0), (67, y0 + 3)]) & shirt & ~c.edge(shirt)
        for y, i in zip(*np.nonzero(line)):
            c.put(i, y, {"v": "w", "w": "t", "t": "x"}.get(c.px[y, i], c.px[y, i]))
    straps = [stroke([(22, 61.6), (23.4, 66), (24.4, 72)], 3), stroke([(50, 61.6), (48.6, 66), (47.6, 72)], 3)]
    apron = blob((20, 84), (21.4, 75), (23, 70.4), (36, 69.8), (49, 70.4), (50.6, 75), (52, 84))
    for s in straps:
        c.fill(shift(s, 1, 1) & shirt, "t"), c.fill(s, "r"), c.fill(s & c.edge(s), "p"), c.fill(s & ~shift(s, 2, 0) & ~c.edge(s), "A")
    c.fill((shift(apron, 2, 0) | shift(apron, 0, -1)) & shirt & ~apron, "t")
    shade(c, apron, "pqrA", lit(33, 80, 22, 16), (-0.5, -0.05, 0.92), "p")
    stamp(c, 30, 73, "ffffffffffff fdAdAdAdAddf fddddddddccf fdc9c9c9cccf fdddddccccbf ffffffffffff")
    for side, dim in ((-1, 0), (1, 0.25)):
        x = lambda v: 36 + side * v
        collar = poly((x(9), 57), (x(4), 62), (x(0.4), 65), (x(5.6), 71), (x(14.6), 63), (x(12), 58.6))
        c.fill(shift(collar, 1, 1) & (shirt | apron), "t")
        shade(c, collar, "xtwv", lit(x(7) + 1, 66, 11, 10) - dim, (-0.6, -0.02, 0.88), "x")
    for x in (17.6, 54.4):
        ear = oval(x, 39.6, 2.9, 4.4) & ~jaw
        shade(c, ear, "JIHG", lit(x, 39, 3.6, 5) - (0.3 if x > 36 else 0), (-0.2, 0.2, 0.6), None), c.fill(ear & c.edge(ear | jaw), "9")
    beret = blob((15.4, 21), (12, 17), (14, 11.4), (22, 6.4), (34, 4.2), (47, 5.4), (57, 10), (61.4, 16), (59.6, 21), (54, 22.6), (36, 22), (18, 22.6))
    shade(c, band, "yxef", lit(33, 21, 24, 6), (-0.2, 0.3, 0.8), "x")
    shade(c, beret, "yefgh", lit(33, 15, 27, 13), (-0.28, 0.12, 0.7, 0.955), "x")
    c.fill(thin([(17, 19), (30, 20.4), (46, 20.2), (57, 18.6)]) & beret & ~c.edge(beret), "e")
    stamp(c, 34, 2, ".xx. xhfx xgfx .fe.")
    # nariz con volumen y su sombra a la derecha
    ball = oval(36, 41.4, 4.6, 4)
    c.fill(shift(ball, 2, 1) & jaw, "H")
    shade(c, ball, "IHGd", lit(35.6, 41, 5.2, 4.6), (0.05, 0.36, 0.93), None)
    c.fill(ball & c.edge(ball) & ((YY > 42) | (XX > 39)), "J")
    c.fill(stroke([(33.6, 33), (34, 37)], 1), "H"), c.fill(stroke([(38.6, 33), (38.4, 37)], 1), "H")
    cheeks(c, 42, "v", 12)
    for s in (-1, 1):
        c.fill(thin([(36 + s * 14.6, 35.6), (36 + s * 13.4, 35)]) | thin([(36 + s * 14.8, 37.6), (36 + s * 13.4, 37.6)]), "I")
    # Bajo el bigote, la boca solo se nota al hablar si además baja.
    features(c, look, 32, 27, 48 + (look in ("normal_habla", "pena_habla", "duda_habla")), ("f", "h"), "B", ("t", "u"), lashes=False, thick=3)
    stache = blob((36, 44.6), (41, 43.6), (47, 45), (51.6, 48.6), (54, 52.4), (49, 52.8), (43, 51.4), (36, 49.4), (29, 51.4), (23, 52.8), (18, 52.4), (20.4, 48.6), (25, 45), (31, 43.6))
    c.fill(shift(stache, 1, 2) & jaw & ~stache & np.isin(c.px, list("GHd")), "H")
    shade(c, stache, "p1BA", lit(34, 48, 24, 8.5), (-0.8, -0.3, 0.12), "p")
    for pts in ([(35, 46), (29, 48), (22, 51.6)], [(34, 48), (28, 50)], [(37, 46), (43, 48), (50, 51.6)], [(38, 48), (44, 50)]):
        c.fill(thin(pts) & stache & ~c.edge(stache), "1" if pts[-1][0] > 36 else "B")
    c.fill(thin([(36, 45), (36, 49)]), "p")
    touch(c, ("G", [(32, 43)]), ("A", [(18, 27), (18, 28), (54, 27), (54, 28)]), ("9", [(19, 27), (19, 28), (53, 27), (53, 28)]),
          ("x", [(21, 62), (51, 62), (52, 63), (53, 79), (54, 79)]))
    return c


PEOPLE = {"rosa": (rosa, {**LOOKS, **KEY}), "ana": (ana, LOOKS), "tito": (tito, LOOKS)}


def frames(draw, looks):
    """Los tres cuadros de cada expresión."""
    return {look + moment: draw(look + moment) for look in looks for moment in ("", "_habla", "_parpadeo")}


if __name__ == "__main__":
    if len(sys.argv) > 1:
        preview([draw(k) for draw, _ in PEOPLE.values() for k in {**LOOKS, **KEY}], sys.argv[1], scale=4, columns=len(LOOKS) + 1)
    else:
        for person, (draw, looks) in PEOPLE.items():
            write_sheet(f"retratos/{person}", frames(draw, looks), columns=6, note="lo dibuja dibujar/retratos_vecinos.py")
