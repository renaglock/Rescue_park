"""Arma una escena de 320x180 con los PNG de la semilla (ya ajustados a la paleta) y la guarda a x4."""
import json
import os
import random
import sys
import numpy as np
from PIL import Image

OUT = sys.argv[1]
BLOB = json.load(open(os.path.join(OUT, 'tiles/blob.json')))['orden']
OFFS = [(0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)]


def load(rel):
    return Image.open(os.path.join(OUT, rel)).convert('RGBA')


def cell(sheet, i, w=16, h=16):
    cols = sheet.width // w
    x, y = (i % cols) * w, (i // cols) * h
    return sheet.crop((x, y, x + w, y + h))


def canon(mask):
    b = [(mask >> k) & 1 for k in range(8)]
    for d, (a, c) in {1: (0, 2), 3: (2, 4), 5: (4, 6), 7: (6, 0)}.items():
        if not (b[a] and b[c]):
            b[d] = 0
    return sum(v << k for k, v in enumerate(b))


W, H = 20, 12
kind = [['g'] * W for _ in range(H)]
for x in range(W):
    kind[7][x] = 'p'
for y in range(5, 7):
    kind[y][5] = 'p'
for y in range(3, 7):
    kind[y][12] = 'p'
for y in range(9, 12):
    for x in range(1, 6):
        kind[y][x] = 'w'
kind[10][6] = kind[11][6] = 'w'
pen = (2, 1, 8, 4)  # x0, y0, x1, y1 (cerca en el borde)
for y in range(pen[1] + 1, pen[3]):
    for x in range(pen[0] + 1, pen[2]):
        kind[y][x] = 'm'

scene = Image.new('RGBA', (W * 16, H * 16))
suelo, camino, agua, agua_c = load('tiles/suelo.png'), load('tiles/camino.png'), load('tiles/agua_0.png'), load('tiles/agua_centro_0.png')
camino_c = load('tiles/camino_centro.png')
rnd = random.Random(3)


def mask_of(x, y, k):
    m = 0
    for b, (dx, dy) in enumerate(OFFS):
        xx, yy = x + dx, y + dy
        same = not (0 <= xx < W and 0 <= yy < H) or kind[yy][xx] == k
        m |= int(same) << b
    return canon(m)


for y in range(H):
    for x in range(W):
        k = kind[y][x]
        if k == 'p':
            m = mask_of(x, y, 'p')
            t = cell(camino_c, rnd.randrange(3)) if m == 255 else cell(camino, BLOB.index(m))
        elif k == 'w':
            m = mask_of(x, y, 'w')
            t = cell(agua_c, rnd.randrange(4)) if m == 255 else cell(agua, BLOB.index(m))
        elif k == 'm':
            t = cell(suelo, 6)
        else:
            t = cell(suelo, rnd.choice([0, 0, 1, 2, 3, 3, 4, 5]))
        scene.alpha_composite(t, (x * 16, y * 16))

sprites = []  # (base_y, image, x, y)
cerca = load('tiles/cerca.png')
objetos = load('objetos/objetos.png')
fence = set()
for x in range(pen[0], pen[2] + 1):
    fence.add((x, pen[1])); fence.add((x, pen[3]))
for y in range(pen[1], pen[3] + 1):
    fence.add((pen[0], y)); fence.add((pen[2], y))
gate = (5, pen[3])
for (x, y) in fence:
    if (x, y) == gate:
        img = cell(objetos, 15)
    else:
        n = (x, y - 1) in fence
        e = (x + 1, y) in fence
        s = (x, y + 1) in fence
        w = (x - 1, y) in fence
        img = cell(cerca, n * 1 + e * 2 + s * 4 + w * 8)
    sprites.append((y * 16 + 15, img, x * 16, y * 16))


def put(img, px, py):
    """px, py: pie del sprite (abajo al centro) en pixeles de la escena."""
    sprites.append((py, img, px - img.width // 2, py - img.height + 1))


sombras = load('efectos/sombras.png')
sh_s = sombras.crop((0, 0, 16, 8))
sh_b = sombras.crop((16, 0, 48, 8))


def shadow(img, px, py):
    a = np.array(img)
    a[..., 3] = (a[..., 3] * 0.35).astype(np.uint8)
    scene.alpha_composite(Image.fromarray(a), (px - img.width // 2, py - img.height // 2))


arbol = load('objetos/arbol.png')
for (cx, cy, fr) in [(16, 30, 0), (250, 22, 1), (300, 40, 0), (292, 176, 0), (150, 172, 1), (122, 24, 0)]:
    shadow(sh_b, cx + 3, cy - 1)
    put(cell(arbol, fr, 32, 32), cx, cy)
for (i, px, py) in [(4, 56, 44), (0, 104, 42), (2, 118, 60), (7, 54, 60)]:
    put(cell(objetos, i), px, py)
for (i, px, py) in [(5, 150, 44), (6, 166, 60), (5, 236, 92), (11, 72, 140), (12, 200, 150), (13, 230, 172), (14, 120, 100)]:
    put(cell(objetos, i), px, py)
put(load('objetos/banca.png'), 232, 108)
farol = load('objetos/farol.png')
put(cell(farol, 1, 16, 32), 254, 108)
put(cell(objetos, 9), 182, 108)
put(cell(objetos, 10), 8, 108)

copito = load('animales/copito.png')
shadow(sh_s, 84, 58)
put(cell(copito, 0), 84, 59)
iconos = load('efectos/iconos.png')
sprites.append((999, cell(iconos, 3), 78, 36))
jug = load('personajes/jugador.png')
shadow(sh_s, 88, 124)
put(cell(jug, 0, 16, 24), 88, 125)
v1 = load('personajes/visitante_1.png')
img = cell(v1, 14, 16, 24)
shadow(sh_s, 196, 124)
put(img, 196, 125)
v3 = load('personajes/visitante_3.png')
shadow(sh_s, 280, 126)
put(cell(v3, 13, 16, 24).transpose(Image.FLIP_LEFT_RIGHT), 280, 127)
tortuga = load('animales/erizo_tortuga.png')
put(cell(tortuga, 1), 56, 168)

for (_, img, x, y) in sorted(sprites, key=lambda s: s[0]):
    scene.alpha_composite(img, (x, y))
scene = scene.crop((0, 0, 320, 180))
scene.resize((1280, 720), Image.NEAREST).save(os.path.join(OUT, 'vista_previa.png'))
print('ok')
