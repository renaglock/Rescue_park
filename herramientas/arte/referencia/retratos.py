"""Retratos pixel art (32×32, escalados ×6) de las especies del bosque para el diario."""
import numpy as np
from PIL import Image
from scipy import ndimage

N = 32
YY, XX = np.mgrid[0:N, 0:N]
CHK = ((XX + YY) % 2).astype(float)
OUT = '/home/claude/rr-mockup/art/'


def hexc(h):
    h = h.lstrip('#')
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)] + [255], float)


def ell(cx, cy, rx, ry, rot=0.0):
    x, y = XX + 0.5 - cx, YY + 0.5 - cy
    c, s = np.cos(rot), np.sin(rot)
    u, v = c * x + s * y, -s * x + c * y
    return (u / rx) ** 2 + (v / ry) ** 2 <= 1


def edge(m):
    return m & ~ndimage.binary_erosion(m)


class Lienzo:
    def __init__(self):
        self.img = np.zeros((N, N, 4))
        self.img[ell(16, 29.6, 10.5, 2.2)] = hexc('3d6b3a')     # sombra en el pasto

    def parte(self, mask, tonos, linea, luz=(0.8, 1.0)):
        """Rellena con sombreado (luz arriba a la izquierda) y dibuja su contorno."""
        tonos = [hexc(t) for t in tonos]
        nx, ny = (XX - 16) / 10, (YY - 16) / 14
        b = (-(nx * luz[0] + ny * luz[1]) * 0.55 + 1) / 2 + (CHK - 0.5) * 0.06
        idx = np.clip((b * len(tonos)).astype(int), 0, len(tonos) - 1)
        for i, t in enumerate(tonos):
            self.img[mask & (idx == i)] = t
        if linea:
            self.img[edge(mask)] = hexc(linea)

    def plano(self, mask, color):
        self.img[mask] = hexc(color)

    def px(self, pts, color):
        for (x, y) in pts:
            self.img[y, x] = hexc(color)

    def ojos(self, izq, der, color='2e2438', brillo=True):
        for (x0, y0) in (izq, der):
            self.px([(x0, y0), (x0 + 1, y0), (x0, y0 + 1), (x0 + 1, y0 + 1)], color)
            if brillo:
                self.px([(x0, y0)], 'ffffff')

    def guardar(self, nombre):
        Image.fromarray(self.img.astype(np.uint8), 'RGBA').resize((N * 6, N * 6), Image.NEAREST).save(OUT + nombre + '.png')


def conejo(nombre, tonos, panza, rosa, linea, suave, nariz, mejilla, escala=1.0):
    L = Lienzo()
    k = escala
    cy0 = 16 + (1 - k) * 12
    oi = ell(16 - 4.2 * k, cy0 - 8.8 * k, 2.6 * k, 6.8 * k, -0.18)
    od = ell(16 + 4.2 * k, cy0 - 8.8 * k, 2.6 * k, 6.8 * k, 0.18)
    cab = ell(16, cy0 - 1.4 * k, 7.6 * k, 6.4 * k)
    cue = ell(16, cy0 + 7.2 * k, 8.6 * k, 6.6 * k) | ell(16 - 4.8 * k, cy0 + 12.2 * k, 3.2 * k, 1.7 * k) | ell(16 + 4.8 * k, cy0 + 12.2 * k, 3.2 * k, 1.7 * k)
    L.parte(oi | od, tonos, linea)
    L.plano(ell(16 - 4.1 * k, cy0 - 8.2 * k, 1.15 * k, 4.6 * k, -0.18) & oi, rosa)
    L.plano(ell(16 + 4.1 * k, cy0 - 8.2 * k, 1.15 * k, 4.6 * k, 0.18) & od, rosa)
    L.parte(cue, tonos, linea)
    L.plano(ell(16, cy0 + 8.4 * k, 4.6 * k, 4.2 * k) & cue & ~edge(cue), panza)
    L.parte(cab, tonos, linea)
    ey = int(round(cy0 - 2 * k))
    L.ojos((int(round(16 - 3.8 * k)), ey), (int(round(16 + 2.8 * k)), ey))
    ny = int(round(cy0 + 1 * k))
    L.px([(15, ny), (16, ny)], nariz)
    L.px([(15, ny + 1), (16, ny + 1)], suave)
    L.px([(int(16 - 6 * k), ny), (int(16 + 5 * k), ny)], mejilla)
    L.guardar(nombre)


def erizo():
    L = Lienzo()
    puas = ell(16, 17.5, 12.2, 10.5)
    # púas que sobresalen del borde superior
    for ang in np.linspace(np.pi * 1.05, np.pi * 1.95, 13):
        x = int(round(16 + 12.6 * np.cos(ang)))
        y = int(round(17.5 + 10.9 * np.sin(ang)))
        if 0 <= x < N and 0 <= y < N:
            puas[y, x] = True
            if y - 1 >= 0:
                puas[y - 1, x] = True
    L.parte(puas, ['3e2a20', '5a3e2c', '7a573c', '9a7650'], '2a1c16')
    # puntas claras de las púas
    r = np.random.default_rng(4).random((N, N))
    L.plano(puas & ~edge(puas) & (r < 0.14) & (YY < 22), 'cdb08a')
    cara = ell(16, 21.2, 7, 6)
    L.parte(cara, ['c49a6c', 'd8b48a', 'e8cca6', 'f3dfc0'], '6a4a34')
    L.parte(ell(10.2, 28, 2.6, 1.5) | ell(21.8, 28, 2.6, 1.5), ['c49a6c', 'd8b48a'], '6a4a34')
    L.ojos((12, 19), (18, 19), brillo=True)
    L.px([(15, 24), (16, 24), (15, 25), (16, 25)], '2a1c16')
    L.px([(10, 22), (21, 22)], 'e8a0a0')
    L.guardar('retrato_erizo')


def ardilla():
    L = Lienzo()
    cola = ell(23.5, 15.5, 5.6, 11.5, 0.15)
    L.parte(cola, ['8a3a1c', 'a84a24', 'c4602e', 'd97a3c'], '4a2014')
    L.parte(ell(16, 23, 6.8, 6.6) | ell(12.2, 28.2, 2.6, 1.6) | ell(19.4, 28.2, 2.6, 1.6), ['a84a24', 'c4602e', 'd97a3c', 'e8964e'], '4a2014')
    L.plano(ell(15.6, 24, 3.6, 4.4) & ~edge(ell(16, 23, 6.8, 6.6)), 'f4e6c8')
    oi, od = ell(11.4, 7.2, 1.7, 3.6, -0.3), ell(20.6, 7.2, 1.7, 3.6, 0.3)
    L.parte(oi | od, ['a84a24', 'c4602e', 'd97a3c'], '4a2014')
    L.px([(10, 3), (11, 3), (21, 3), (22, 3)], '4a2014')
    cab = ell(16, 13.2, 6.4, 5.6)
    L.parte(cab, ['a84a24', 'c4602e', 'd97a3c', 'e8964e'], '4a2014')
    L.plano(ell(16, 15.8, 3.2, 2.2) & cab & ~edge(cab), 'f4e6c8')
    L.ojos((12, 12), (18, 12))
    L.px([(15, 15), (16, 15)], '5a2a1e')
    L.guardar('retrato_ardilla')


def tortuga():
    L = Lienzo()
    piel = ['5e6e30', '7a8a40', '96a650', 'b0be68']
    L.parte(ell(8.5, 26.5, 3, 2.2) | ell(23.5, 26.5, 3, 2.2), piel, '323c18')
    L.parte(ell(16, 12.2, 4.6, 4.2) | ell(16, 15.5, 3, 3), piel, '323c18')
    caparazon = ell(16, 21, 12.2, 7.8)
    L.parte(caparazon, ['4a3a22', '6a5430', '8a7040', 'a88c52'], '2a2014')
    # placas del caparazón
    for (cx, cy) in [(16, 19), (10.5, 21.5), (21.5, 21.5), (16, 24.8)]:
        L.plano(edge(ell(cx, cy, 3.2, 2.4)) & caparazon & ~edge(caparazon), '3a2c18')
    L.plano(ell(16, 27.6, 10.5, 1.3) & caparazon, 'c8b070')
    L.ojos((13, 11), (18, 11))
    L.px([(15, 14), (16, 14), (17, 14)], '323c18')
    L.guardar('retrato_tortuga')


def mapache():
    L = Lienzo()
    gris = ['5e5a62', '7c7880', '9a96a0', 'b8b4bc']
    cola = ell(24.2, 23.5, 3.4, 6.8, 0.35)
    L.parte(cola, gris, '2e2a32')
    for yy in (19, 22, 25, 28):
        L.plano(cola & ~edge(cola) & (YY >= yy) & (YY <= yy + 1), '3a363e')
    L.parte(ell(16, 23.4, 8, 6.4) | ell(11.4, 28.4, 2.8, 1.6) | ell(20.6, 28.4, 2.8, 1.6), gris, '2e2a32')
    L.plano(ell(16, 24.4, 4, 4) & ~edge(ell(16, 23.4, 8, 6.4)), 'cfcbd2')
    oi, od = ell(10.4, 7.6, 2.6, 2.8, -0.4), ell(21.6, 7.6, 2.6, 2.8, 0.4)
    L.parte(oi | od, gris, '2e2a32')
    L.plano(ell(10.6, 8, 1.1, 1.3) | ell(21.4, 8, 1.1, 1.3), '3a363e')
    cab = ell(16, 13.4, 7.6, 6.2)
    L.parte(cab, gris, '2e2a32')
    L.plano(ell(16, 12.6, 7.2, 2.1) & cab & ~edge(cab), '2a262e')      # antifaz
    L.plano(ell(16, 9.6, 2.2, 1.6) & cab, 'e6e2e8')
    L.plano(ell(16, 16.2, 3.6, 2.4) & cab & ~edge(cab), 'eeeaf0')
    L.ojos((12, 12), (18, 12), color='121014')
    L.px([(15, 15), (16, 15)], '2a262e')
    L.guardar('retrato_mapache')


def zorro():
    L = Lienzo()
    nar = ['b04e1e', 'd0662a', 'e8823a', 'f4a050']
    cola = ell(24.2, 23.6, 4.2, 7, 0.4)
    L.parte(cola, nar, '4a2010')
    L.plano(ell(26.6, 28.2, 2.4, 2) & cola, 'f6efe4')
    L.parte(ell(16, 23.2, 7.6, 6.6) | ell(12, 28.4, 2.6, 1.6) | ell(20, 28.4, 2.6, 1.6), nar, '4a2010')
    L.plano(ell(16, 24, 3.4, 4.8) & ~edge(ell(16, 23.2, 7.6, 6.6)), 'f6efe4')
    L.plano(ell(12, 28.4, 2.2, 1.2) | ell(20, 28.4, 2.2, 1.2), '3a2018')
    oi, od = ell(10.6, 6.6, 2.2, 4.6, -0.38), ell(21.4, 6.6, 2.2, 4.6, 0.38)
    L.parte(oi | od, nar, '4a2010')
    L.plano(ell(9.6, 3.6, 1.4, 1.8) & oi, '3a2018')
    L.plano(ell(22.4, 3.6, 1.4, 1.8) & od, '3a2018')
    cab = ell(16, 13.6, 7.2, 5.8)
    L.parte(cab, nar, '4a2010')
    L.plano((ell(12.2, 16, 3.4, 2.6) | ell(19.8, 16, 3.4, 2.6) | ell(16, 17, 2.6, 2.2)) & cab & ~edge(cab), 'f6efe4')
    L.ojos((12, 12), (18, 12))
    L.px([(15, 17), (16, 17), (15, 18), (16, 18)], '2a1410')
    L.guardar('retrato_zorro')


def ciervo():
    L = Lienzo()
    cafe = ['7a4a2a', '9a6036', 'b47a46', 'c99458']
    # astas
    asta = np.zeros((N, N), bool)
    for (x, y) in [(13, 9), (12, 8), (12, 7), (11, 6), (11, 5), (10, 4), (10, 3), (9, 2), (12, 5), (13, 4), (14, 3), (10, 6), (9, 6), (8, 5)]:
        asta[y, x] = True
        asta[y, 31 - x] = True
    L.plano(ndimage.binary_dilation(asta) & ~asta, '4a3424')
    L.plano(asta, 'e2cfa6')
    L.parte(ell(16, 25, 7.4, 5.8) | ell(16, 21, 3.6, 4), cafe, '3a2214')
    L.plano(ell(16, 23.4, 2.6, 3.4) & ~edge(ell(16, 25, 7.4, 5.8)), 'efe0c4')
    oi, od = ell(9.4, 12.6, 3.2, 1.7, 0.35), ell(22.6, 12.6, 3.2, 1.7, -0.35)
    L.parte(oi | od, cafe, '3a2214')
    L.plano(ell(9.8, 12.8, 1.6, 0.8, 0.35) | ell(22.2, 12.8, 1.6, 0.8, -0.35), 'e8b8a8')
    cab = ell(16, 14.6, 5.6, 5.6)
    L.parte(cab, cafe, '3a2214')
    L.plano(ell(16, 18.2, 3.2, 2.4) & cab & ~edge(cab), 'efe0c4')
    L.ojos((13, 13), (17, 13))
    L.px([(15, 19), (16, 19)], '2a1810')
    L.guardar('retrato_ciervo')


def panda_rojo():
    L = Lienzo()
    rojo = ['8e3a1c', 'b04c22', 'c8602c', 'dc7a3a']
    cola = ell(24.4, 23, 3.6, 7.2, 0.35)
    L.parte(cola, rojo, '3a1810')
    for yy in (18, 21, 24, 27):
        L.plano(cola & ~edge(cola) & (YY >= yy) & (YY <= yy + 1), 'eab070')
    L.parte(ell(16, 23.4, 7.8, 6.4) | ell(11.6, 28.4, 2.8, 1.6) | ell(20.4, 28.4, 2.8, 1.6), ['3a1a14', '4e2418', '6a3020'], '22100c')
    oi, od = ell(10, 7.8, 3, 3, -0.3), ell(22, 7.8, 3, 3, 0.3)
    L.parte(oi | od, ['f2e6d8', 'fff8f0'], '3a1810')
    L.plano(ell(10.3, 8.3, 1.6, 1.6) | ell(21.7, 8.3, 1.6, 1.6), '6a3020')
    cab = ell(16, 13.6, 7.8, 6)
    L.parte(cab, rojo, '3a1810')
    L.plano((ell(11, 15.4, 2.6, 2.2) | ell(21, 15.4, 2.6, 2.2) | ell(16, 16.6, 3.2, 2.3)) & cab & ~edge(cab), 'fff8f0')
    L.plano((ell(12.6, 9.6, 1.3, 0.9) | ell(19.4, 9.6, 1.3, 0.9)) & cab, 'fff8f0')
    L.ojos((12, 12), (18, 12))
    L.px([(12, 14), (19, 14)], '6a2a18')
    L.px([(15, 16), (16, 16)], '22100c')
    L.guardar('retrato_panda_rojo')


ROSA = dict(rosa='eca0a8', nariz='e07b8c', mejilla='f2b8c0')

if __name__ == '__main__':
    conejo('retrato_trebol', ['6e6a72', '8a868e', 'a6a2aa', 'c2bec6'], 'e6e2ea', linea='3a3640', suave='5a5662', **ROSA)
    conejo('retrato_brote', ['8a6a52', 'a8846a', 'c3a083', 'd8bb9c'], 'efe0c8', linea='4a3428', suave='7a5a46',
           rosa='e8a0a0', nariz='c86e78', mejilla='e6a8a0', escala=0.72)
    erizo(); ardilla(); tortuga(); mapache(); zorro(); ciervo(); panda_rojo()
    nombres = ['retrato_copito', 'retrato_nube', 'retrato_trebol', 'retrato_brote', 'retrato_erizo', 'retrato_ardilla',
               'retrato_tortuga', 'retrato_mapache', 'retrato_zorro', 'retrato_ciervo', 'retrato_panda_rojo']
    hoja = Image.new('RGBA', (6 * (N * 4 + 8) + 8, 2 * (N * 4 + 8) + 8), (207, 224, 160, 255))
    for i, n in enumerate(nombres):
        im = Image.open(OUT + n + '.png').resize((N * 4, N * 4), Image.NEAREST)
        hoja.alpha_composite(im, (8 + (i % 6) * (N * 4 + 8), 8 + (i // 6) * (N * 4 + 8)))
    hoja.save(OUT + '_control_especies.png')
    print('ok')
