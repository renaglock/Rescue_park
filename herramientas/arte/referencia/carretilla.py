"""Sprite 28×28 de la carretilla de Tito con el bulto tapado (se sube ×4)."""
import numpy as np
from PIL import Image

N = 28
img = np.zeros((N, N, 4), np.uint8)
def hx(h, a=255):
    h = h.lstrip('#'); return np.array([int(h[i:i+2], 16) for i in (0, 2, 4)] + [a], np.uint8)
OSC, TABLA, TABLA2, TABLA_LUZ = hx('#3B2A2E'), hx('#4F7F43'), hx('#355C2F'), hx('#76A862')
MADERA, MADERA2 = hx('#9A6638'), hx('#6E4524')
ROJO, ROJO2, CREMA = hx('#B5483A'), hx('#8E3328'), hx('#F0DDB6')
RUEDA, EJE, SOGA = hx('#5A5560'), hx('#A9A4B2'), hx('#D9B56E')
yy, xx = np.mgrid[0:N, 0:N]

def pintar(mask, c): img[mask] = c
def contorno(mask):
    borde = np.zeros_like(mask)
    for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
        borde |= np.roll(np.roll(mask, dy, 0), dx, 1)
    return borde & ~mask

# mangos (atrás, hacia la derecha) y pata
mango = np.zeros((N, N), bool)
for x in range(17, 27):
    y = 17 - (x - 17) * 0.45
    mango[int(round(y)), x] = True
    mango[int(round(y)) + 1, x] = True
pata = (xx >= 17) & (xx <= 18) & (yy >= 18) & (yy <= 24)
pintar(contorno(mango | pata), OSC)
pintar(mango, MADERA); pintar(mango & (np.roll(mango, -1, 0) == False), MADERA2)
pintar(pata, MADERA2)

# bulto tapado con frazada a cuadros
# un bulto ancho y plano, como un letrero tapado: rectángulo redondeado con la frazada cayendo
bulto = (xx >= 5) & (xx <= 19) & (yy >= 4) & (yy <= 13)
bulto &= ~(((xx == 5) | (xx == 19)) & (yy == 4))
bulto |= (xx >= 4) & (xx <= 20) & (yy >= 9) & (yy <= 13)
pintar(contorno(bulto), OSC)
cuadro = (((xx // 2) + (yy // 2)) % 2 == 0)
pintar(bulto & cuadro, ROJO); pintar(bulto & ~cuadro, CREMA)
pintar(bulto & ((yy % 4) == 3) & cuadro, ROJO2)
soga = bulto & (yy == 8)
pintar(soga, SOGA)

# bandeja de la carretilla
bandeja = np.zeros((N, N), bool)
for y in range(13, 19):
    t = (y - 13) / 5
    x0 = int(round(3 + t * 3)); x1 = int(round(21 - t * 2))
    bandeja[y, x0:x1 + 1] = True
pintar(contorno(bandeja) & ~bulto, OSC)
pintar(bandeja, TABLA); pintar(bandeja & (yy == 13), TABLA_LUZ); pintar(bandeja & (yy >= 17), TABLA2)

# rueda
r = np.hypot(xx - 6.5, yy - 21.5)
rueda = r <= 4.2
pintar(contorno(rueda), OSC); pintar(rueda, RUEDA); pintar(r <= 1.3, EJE)
pintar((r > 3.0) & (r <= 4.2) & (yy < 20), hx('#726C79'))

# signo de pregunta sobre el bulto
q = [(0, 0), (0, 1), (1, 2), (2, 1), (4, 1)]
for dy, dx in q:
    img[0 + dy, 21 + dx] = hx('#F3C64B')
img[img[..., 3] == 0] = 0
Image.fromarray(img, 'RGBA').resize((N * 4, N * 4), Image.NEAREST).save('art/carretilla_tito.png')
prev = Image.new('RGBA', (N * 8, N * 8), (207, 224, 160, 255))
prev.alpha_composite(Image.fromarray(img, 'RGBA').resize((N * 8, N * 8), Image.NEAREST))
prev.save('/tmp/carretilla_prev.png')
print('ok')
