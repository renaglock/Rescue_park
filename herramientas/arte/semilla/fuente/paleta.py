"""Paleta de 48 colores sacada de art_head.py (el arte de las maquetas) y ajuste de cada PNG a ella."""
import os
import sys
import json
import numpy as np
from PIL import Image

PALETA = [
    # pasto (G) y hojas (L)
    '2f5f4c', '4b8549', '78a94b', 'a3c357',
    '22443e', '2f6646', '4a8c48', '76b04e', 'b2d060',
    # tierra (D) y madera (K)
    '7e4f47', 'a87355', 'cf9f68', 'e6c088', 'f4dcaa',
    '4a2b33', '7a4636', 'a8693f', 'cf9456', 'ebc27f',
    # agua (WA)
    '244a72', '30698f', '4593b3', '78c3cf', 'd2f0ea',
    # piedra (ST) y muro (WL)
    '4b4a60', '77768a', 'a3a0a8', 'cfcac0', 'dcc49c',
    # tejas y rojos (R)
    'a23e3c', 'cc6246', 'e8915c', 'd9534a',
    # contornos y ojos
    '46303f', '2e2438', '6e5a70',
    # claros, flores y pelaje
    'fdfaf2', 'd6cede', 'f2c14e', 'c99a2e', 'f4a7c0', 'b9a0e8',
    # pieles
    'f2c8a0', 'd9a77f', 'c99670', 'a87a58',
    # morados (ropa, notas)
    'b56fa3', '8c5480',
]


def rgb(h):
    return [int(h[i:i + 2], 16) for i in (0, 2, 4)]


PAL = np.array([rgb(h) for h in PALETA], float)


def nearest(px):
    # distancia con pesos de luminancia aproximados
    d = ((px[:, None, :] - PAL[None, :, :]) * np.array([0.30, 0.59, 0.11]) ** 0.5) ** 2
    return PAL[np.argmin(d.sum(-1), axis=1)]


def snap_file(path):
    im = np.array(Image.open(path).convert('RGBA'))
    m = im[..., 3] > 0
    px = im[m][:, :3].astype(float)
    im[m, :3] = nearest(px).astype(np.uint8)
    im[..., 3] = np.where(m, 255, 0)
    Image.fromarray(im, 'RGBA').save(path)


def palette_png(path):
    im = np.zeros((1, len(PALETA), 4), np.uint8)
    im[0, :, :3] = PAL.astype(np.uint8)
    im[0, :, 3] = 255
    Image.fromarray(im, 'RGBA').save(path)


def gimp_palette(path):
    """Formato GIMP (.gpl), que Pixelorama importa."""
    lines = ['GIMP Palette', 'Name: Rescue Ranch (semilla)', 'Columns: 8', '#']
    for h in PALETA:
        r, g, b = rgb(h)
        lines.append(f'{r:3d} {g:3d} {b:3d}\t{h}')
    with open(path, 'w', newline='\n') as fh:
        fh.write('\n'.join(lines) + '\n')


if __name__ == '__main__':
    out = sys.argv[1]
    assert len(PALETA) == len(set(PALETA)) == 48, len(PALETA)
    n = 0
    for root, _, files in os.walk(out):
        for f in files:
            if f.endswith('.png'):
                snap_file(os.path.join(root, f))
                n += 1
    palette_png(os.path.join(out, 'paleta_semilla.png'))
    gimp_palette(os.path.join(out, 'paleta_semilla.gpl'))
    print('ajustados', n)
