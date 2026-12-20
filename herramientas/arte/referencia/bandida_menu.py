"""Bandida con la marraqueta de Rosa: retrato de 32×32 con el almuerzo robado (se sube ×6)."""
from PIL import Image
import numpy as np

a = np.array(Image.open('art/retrato_ardilla.png'))[3::6, 3::6].copy()
def c(h): h = h.lstrip('#'); return [int(h[i:i+2], 16) for i in (0, 2, 4)] + [255]
OSC, PAN, PAN_LUZ, COSTRA, PALTA, PATA = c('#3B2A2E'), c('#D9A35A'), c('#F0CC86'), c('#A86C32'), c('#7FB04A'), c('#B0602C')
# marraqueta: dos mitades con palta al medio, sostenida a la altura del pecho
x0, x1, y0 = 10, 19, 19
for x in range(x0, x1 + 1):
    for y in range(y0, y0 + 6):
        a[y, x] = OSC
for x in range(x0 + 1, x1):
    for y in range(y0 + 1, y0 + 5):
        a[y, x] = PAN
for x in range(x0 + 1, x1):
    a[y0 + 1, x] = PAN_LUZ
    a[y0 + 3, x] = PALTA
    a[y0 + 4, x] = COSTRA
a[y0 + 1, (x0 + x1) // 2] = COSTRA            # la partidura de la marraqueta
a[y0 + 2, (x0 + x1) // 2] = COSTRA
for (x, y) in [(x0, y0), (x1, y0), (x0, y0 + 5), (x1, y0 + 5)]:
    a[y, x] = [0, 0, 0, 0]                      # esquinas redondeadas
# patitas que la sujetan
for (x, y) in [(x0 - 1, y0 + 2), (x0 - 1, y0 + 3), (x1 + 1, y0 + 2), (x1 + 1, y0 + 3)]:
    a[y, x] = PATA
# miguitas
for (x, y) in [(8, 27), (21, 26), (23, 27)]:
    a[y, x] = PAN_LUZ
img = Image.fromarray(a, 'RGBA')
img.resize((192, 192), Image.NEAREST).save('art/bandida_marraqueta.png')
prev = Image.new('RGBA', (256, 256), (207, 224, 160, 255)); prev.alpha_composite(img.resize((256, 256), Image.NEAREST)); prev.save('/tmp/bandida_prev.png')
print('ok')
