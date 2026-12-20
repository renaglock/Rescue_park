import random
import numpy as np
from PIL import Image
from scipy import ndimage

W, H, S = 320, 180, 4
random.seed(11)
YY, XX = np.mgrid[0:H, 0:W]
CHK = ((XX + YY) % 2).astype(float)

def hexc(h):
    h = h.lstrip('#')
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float)

G = [hexc(c) for c in ['2f5f4c', '4b8549', '78a94b', 'a3c357', 'cbd96f']]
D = [hexc(c) for c in ['7e4f47', 'a87355', 'cf9f68', 'e6c088', 'f4dcaa']]
WA = [hexc(c) for c in ['244a72', '30698f', '4593b3', '78c3cf', 'd2f0ea']]
K = [hexc(c) for c in ['4a2b33', '7a4636', 'a8693f', 'cf9456', 'ebc27f']]
L = [hexc(c) for c in ['22443e', '2f6646', '4a8c48', '76b04e', 'b2d060']]
ST = [hexc(c) for c in ['4b4a60', '77768a', 'a3a0a8', 'cfcac0']]
R = [hexc(c) for c in ['6e2834', 'a23e3c', 'cc6246', 'e8915c']]
WL = [hexc(c) for c in ['b99d7c', 'dcc49c', 'f4e4c2']]
PLUM = hexc('46303f')

img = np.zeros((H, W, 3))

def noise(scale, seed):
    g = np.random.default_rng(seed).random((H // scale + 4, W // scale + 4))
    z = ndimage.zoom(g, scale, order=3)[:H, :W]
    return (z - z.min()) / (z.max() - z.min())

def put(x, y, c):
    if 0 <= x < W and 0 <= y < H:
        img[y, x] = c

def ell(cx, cy, rx, ry):
    return ((XX - cx) / rx) ** 2 + ((YY - cy) / ry) ** 2 <= 1

def edge(mask):
    return mask & ~ndimage.binary_erosion(mask)

# ---------- grass ----------
v = 0.7 * noise(30, 1) + 0.3 * noise(10, 2) + (CHK - 0.5) * 0.025
gi = np.where(v < 0.24, 1, np.where(v < 0.70, 2, 3))
for i in range(5):
    img[gi == i] = G[i]
for _ in range(800):
    x, y = random.randrange(1, W - 1), random.randrange(2, H)
    t = gi[y, x]
    hl, sh = G[min(t + 1, 4)], G[max(t - 1, 0)]
    for (dx, dy, c) in [(-1, -1, hl), (1, -1, hl), (0, -2, hl), (0, -1, hl), (0, 0, sh)]:
        put(x + dx, y + dy, c)

# ---------- paths ----------
pm = np.zeros((H, W), bool)
for (x, y, w, h) in [(0, 100, 320, 16), (248, 76, 16, 26), (64, 82, 16, 20), (140, 78, 12, 24)]:
    pm[y:y + h, x:x + w] = True
sd = ndimage.distance_transform_edt(~pm) - ndimage.distance_transform_edt(pm)
path = sd < (noise(5, 3) * 2 - 1) * 1.7
di = ndimage.distance_transform_edt(path)
img[path] = D[2]
img[path & (di <= 2) & (CHK > 0)] = D[1]
img[path & (di <= 1)] = D[1]
top_edge = path & ~np.roll(path, 1, axis=0)
img[top_edge] = D[0]
img[path & np.roll(top_edge, 1, axis=0) & ~top_edge] = D[1]
spk = path & (di > 2) & (np.random.default_rng(4).random((H, W)) < 0.07)
img[spk] = D[3]
for _ in range(45):
    ys, xs = np.nonzero(path & (di > 3))
    i = random.randrange(len(xs)); x, y = xs[i], ys[i]
    put(x, y, D[4]); put(x + 1, y, D[3]); put(x, y + 1, D[3]); put(x + 1, y + 1, D[1])
ys, xs = np.nonzero(top_edge)
for i in range(0, len(xs), 3):
    if random.random() < 0.35:
        put(xs[i], ys[i], G[2]); put(xs[i], ys[i] - 1, G[3]); put(xs[i] + 1, ys[i], G[1])

# ---------- pond ----------
pn = noise(6, 5) * 2 - 1
water = (((XX - 81) / 41) ** 2 + ((YY - 150) / 22) ** 2) <= 1 + pn * 0.10
shore = ndimage.binary_dilation(water, iterations=2) & ~water
img[shore] = D[3]
img[shore & (CHK > 0) & (YY > 150)] = D[2]
wd = ndimage.distance_transform_edt(water)
img[water] = WA[3]
img[water & (wd > 2 + CHK)] = WA[2]
img[water & (wd > 5 + CHK)] = WA[1]
img[water & (wd > 11 + CHK)] = WA[0]
bank = water & ~np.roll(water, 2, axis=0)
img[bank] = D[1]
img[water & ~bank & np.roll(bank, 1, axis=0)] = WA[1]
for (x, y, l) in [(56, 142, 6), (70, 152, 9), (95, 164, 5), (60, 160, 4), (104, 146, 4), (76, 136, 3)]:
    for i in range(l):
        put(x + i, y, WA[4] if i % 3 else WA[3])
for (cx, cy, fl) in [(101, 140, True), (62, 148, False), (108, 158, False)]:
    m = ell(cx, cy, 3.4, 2.4)
    img[m] = L[3]
    img[m & ((XX - cx) + (YY - cy) > 1)] = L[2]
    img[edge(m)] = L[1]
    put(cx + 1, cy - 1, WA[2]); put(cx + 2, cy - 1, WA[2])
    if fl:
        put(cx - 1, cy - 1, hexc('f4a7c0')); put(cx, cy - 2, hexc('f4a7c0')); put(cx, cy - 1, hexc('fff4f0'))
for (x, h) in [(44, 8), (46, 10), (48, 7), (114, 9), (116, 7)]:
    base = 152 if x < 80 else 146
    for j in range(h):
        put(x, base - j, L[2] if j % 2 else L[1])
    put(x, base - h, K[1]); put(x, base - h - 1, K[1]); put(x, base - h + 1, K[2])

# ---------- worn pen ground ----------
pen_r = (XX > 25) & (XX < 112) & (YY > 26) & (YY < 84)
img[pen_r & (np.random.default_rng(6).random((H, W)) < 0.05)] = D[2]
soft = ell(97, 37, 9, 5) & ~(edge(ell(97, 37, 9, 5)) & (CHK > 0))
img[soft] = D[2]
img[ell(97, 37, 9, 5) & (YY < 35)] = D[1]
img[soft & (np.random.default_rng(7).random((H, W)) < 0.2)] = D[3]

# ---------- shadows (cool multiply) ----------
shade = np.ones((H, W))
def shadow(mask, k=0.68):
    shade[mask] = np.minimum(shade[mask], k)

tree_spots = [(8, -6), (196, 0), (306, 118), (12, 132), (160, 138), (300, -4), (214, 140)]
for (cx, top) in tree_spots:
    shadow(ell(cx + 4, top + 26, 12, 4))
shadow((XX >= 232) & (XX <= 296) & (YY >= 76) & (YY <= 81) & (XX - 232 >= (YY - 76)))
shadow((XX >= 290) & (XX <= 296) & (YY >= 44) & (YY <= 80))
shadow(ell(66, 63, 7, 2)); shadow(ell(146, 64, 10, 3)); shadow(ell(184, 95, 10, 2))
shadow(ell(212, 98, 4, 1)); shadow(ell(168, 98, 5, 1))
for (x, y) in [(120, 92), (196, 92), (236, 96), (251, 80)]:
    shadow(ell(x + 6, y + 16, 6, 1.6))
shadow(ell(92, 158, 11, 3), 0.75)
for (x0, y0, x1, y1) in [(24, 22, 112, 84), (124, 34, 170, 80)]:
    shadow((YY >= y0 + 8) & (YY <= y0 + 9) & (XX >= x0 + 2) & (XX <= x1 + 2), 0.8)
    shadow((YY >= y1 + 8) & (YY <= y1 + 9) & (XX >= x0 + 2) & (XX <= x1 + 2), 0.8)
sm = shade < 1
img[sm] = img[sm] * shade[sm][:, None] * np.array([0.95, 0.98, 1.08])

# ---------- helpers for objects ----------
def blob(mask, tones, outline, light_bias=0.0):
    ys, xs = np.nonzero(mask)
    if len(xs) == 0:
        return
    cy, cx = ys.mean(), xs.mean()
    ry = max(1, (ys.max() - ys.min()) / 2 + 0.5); rx = max(1, (xs.max() - xs.min()) / 2 + 0.5)
    nx, ny = (XX - cx) / rx, (YY - cy) / ry
    b = (-(nx + ny) * 0.55 + 1) / 2 + light_bias + (CHK - 0.5) * 0.08
    idx = np.clip((b * len(tones)).astype(int), 0, len(tones) - 1)
    for i, t in enumerate(tones):
        img[mask & (idx == i)] = t
    img[edge(mask)] = outline

def sprite(x, y, rows, pal):
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch != '.':
                put(x + i, y + j, pal[ch])

def tree(cx, top, fruit=False):
    lumps = [(cx, top + 10, 11), (cx - 8, top + 12, 6), (cx + 8, top + 12, 6), (cx - 4, top + 3, 6.5), (cx + 4, top + 4, 6), (cx, top + 16, 8)]
    can = np.zeros((H, W), bool); bright = np.full((H, W), -9.0)
    for (lx, ly, r) in lumps:
        m = ((XX - lx) ** 2 + (YY - ly) ** 2) <= r * r
        can |= m
        b = (-((XX - lx) + (YY - ly)) / r * 0.5 + 1) / 2
        bright = np.where(m, np.maximum(bright, b), bright)
    bright -= (YY - top) / 24 * 0.45
    bright += (CHK - 0.5) * 0.1
    # trunk first
    for yy in range(top + 18, top + 27):
        for xx, c in [(cx - 2, K[3]), (cx - 1, K[2]), (cx, K[2]), (cx + 1, K[1]), (cx + 2, K[0])]:
            put(xx, yy, c)
    put(cx - 3, top + 26, K[2]); put(cx + 3, top + 26, K[1]); put(cx - 1, top + 22, K[1])
    idx = np.clip((bright * 4 + 0.7).astype(int), 0, 3)
    tones = [L[1], L[2], L[3], L[4]]
    for i in range(4):
        img[can & (idx == i)] = tones[i]
    for (lx, ly, r) in lumps[1:]:
        dd = np.sqrt((XX - lx) ** 2 + (YY - ly) ** 2)
        img[can & (dd <= r) & (dd > r - 1.2) & (((XX - lx) + (YY - ly)) > 0.4 * r)] = L[1]
    rnd = np.random.default_rng(cx + top + 50).random((H, W))
    img[can & (idx >= 2) & (rnd < 0.07)] = L[4]
    img[can & (idx <= 1) & (rnd > 0.93)] = L[0]
    img[edge(can)] = L[0]
    if fruit:
        for (fx, fy) in [(cx - 5, top + 8), (cx + 3, top + 12), (cx - 1, top + 15), (cx + 6, top + 6)]:
            put(fx, fy, hexc('d9534a')); put(fx, fy - 1, hexc('f08a70'))

def fence(x0, y0, x1, y1, gap=None, part='top'):
    ys = [y0] if part == 'top' else [y1]
    for y in ys:
        for x in range(x0, x1 + 3):
            if gap and part == 'bottom' and gap[0] <= x < gap[1]:
                continue
            put(x, y + 2, K[3]); put(x, y + 3, K[1]); put(x, y + 5, K[3]); put(x, y + 6, K[1])
        for x in range(x0, x1 + 1, 8):
            if gap and part == 'bottom' and gap[0] - 2 <= x < gap[1]:
                continue
            for yy in range(y, y + 9):
                put(x, yy, K[3]); put(x + 1, yy, K[2]); put(x + 2, yy, K[1])
            put(x, y, K[4]); put(x + 1, y, K[3]); put(x + 2, y, K[2]); put(x + 1, y + 8, K[0])
    if part == 'top':
        for x in (x0, x1):
            for yy in range(y0 + 3, y1 + 1):
                put(x, yy, K[2]); put(x + 1, yy, K[1])
            for yy in range(y0, y1, 8):
                for k in range(8):
                    put(x, yy + k, K[3]); put(x + 1, yy + k, K[2]); put(x + 2, yy + k, K[1])
                put(x, yy, K[4])

def flowers(x, y, c):
    for (dx, dy) in [(0, 0), (2, 1), (-1, 2), (1, 3)]:
        put(x + dx, y + dy + 1, L[1]); put(x + dx, y + dy, c); put(x + dx + 1, y + dy, c * 0.85)

# ---------- objects back to front ----------
for (cx, top) in [(8, -6), (300, -4), (196, 0)]:
    tree(cx, top, fruit=(cx == 196))

for (bx, by, r) in [(180, 40, 5), (120, 28, 4), (16, 94, 4)]:
    blob(ell(bx, by, r, r * 0.8), [L[1], L[2], L[3], L[4]], L[0])
    put(bx - 1, by - 1, hexc('f2c14e')); put(bx + 2, by, hexc('f4a7c0'))

fence(24, 22, 112, 84, part='top')
fence(124, 34, 170, 80, part='top')

# tunnel mound
mm = ell(41, 36, 11, 6.5)
blob(mm, [D[1], D[2], D[3], G[3]], D[0])
img[ell(41, 34.5, 10, 4) & mm] = G[2]
img[ell(39, 33.5, 6, 2) & mm] = G[3]
hole = ell(41, 39, 4, 3) & (YY <= 40)
img[hole] = hexc('3a2630'); img[edge(hole) & (YY < 38)] = D[0]
# feeder + bowl
for yy in range(66, 72):
    for xx in range(80, 92):
        put(xx, yy, K[2] if yy < 68 else (K[1] if yy > 69 else K[2]))
for xx in range(80, 92):
    put(xx, 66, K[3]); put(xx, 71, K[0])
for i in range(5):
    put(81 + i * 2, 65, hexc('e8803c')); put(81 + i * 2, 66, hexc('c25f2c')); put(81 + i * 2, 64, L[3]); put(82 + i * 2, 63, L[2])
bowl = ell(101, 69, 5, 3)
blob(bowl, [ST[1], ST[2], ST[3]], ST[0])
img[ell(101, 68.6, 3.4, 1.6)] = WA[2]; put(99, 68, WA[4]); put(100, 68, WA[3])
for (x, y) in [(46, 70), (70, 44), (30, 60), (54, 76)]:
    put(x, y, hexc('6b4430')); put(x + 1, y, hexc('6b4430')); put(x, y - 1, hexc('8f6244'))
for (x, y) in [(36, 74), (76, 32), (104, 78)]:
    for (dx, dy) in [(0, 0), (1, -1), (-1, -1), (0, -2)]:
        put(x + dx, y + dy, hexc('f6f2e4'))
    put(x, y - 1, hexc('f2c14e'))

rabbit = ["..O.....O..", ".OWO...OWO.", ".OPO...OPO.", ".OWO...OwO.", "..OWWWWWO..", ".OWWWWWWwO.",
          "OWWKWWWKWwO", "OWWWWPWWWwO", ".OWWWWWWwO.", "..OwwOOwwO.", "...OO..OO.."]
sprite(58, 51, rabbit, {'O': hexc('6e5a70'), 'W': hexc('faf6f0'), 'w': hexc('d6cede'), 'P': hexc('eca0a8'), 'K': hexc('2e2438')})

# hedgehog pen contents
log = (XX >= 148) & (XX <= 161) & (YY >= 41) & (YY <= 45)
img[log] = K[2]; img[log & (YY == 41)] = K[3]; img[log & (YY == 45)] = K[0]
img[ell(161, 43, 1.6, 2.4)] = K[4]; put(161, 43, K[2])
leaves = ell(146, 64, 15, 7)
lr = np.random.default_rng(9).random((H, W))
img[leaves] = hexc('a85a2e')
img[leaves & (lr < 0.35)] = hexc('d8843a')
img[leaves & (lr > 0.8)] = hexc('7a3e28')
img[leaves & (lr > 0.93)] = hexc('f2c14e')
img[edge(leaves)] = hexc('5e2f24')
hedge = ["....OOOOOO....", "..OOSHSHSHOO..", ".OSHSDSHSDSSO.", "OSDSHSDSHSFFFO", "OSSSDSSSSFfFNO", ".OOOOOOOOOOOO."]
sprite(138, 57, hedge, {'O': hexc('3e2630'), 'S': hexc('8a5a3b'), 'H': hexc('b88458'), 'D': hexc('5e3a2a'),
                         'F': hexc('f0d4ac'), 'f': hexc('d8b28a'), 'N': hexc('2e2438')})
for (x, y) in [(153, 51), (154, 51), (155, 51), (155, 52), (154, 53), (153, 54), (154, 54), (155, 54),
               (158, 46), (159, 46), (159, 47), (158, 48), (159, 48)]:
    put(x, y, hexc('fdfaf2'))

fence(24, 22, 112, 84, gap=(64, 80), part='bottom')
fence(124, 34, 170, 80, gap=(140, 152), part='bottom')

# shop
for yy in range(40, 78):
    for xx in range(230, 290):
        c = WL[2] if (yy - 40) % 5 else WL[1]
        if xx > 284:
            c = WL[1] if (yy - 40) % 5 else WL[0]
        put(xx, yy, c)
for yy in range(40, 44):
    for xx in range(230, 290):
        put(xx, yy, WL[0] if yy < 42 else WL[1])
for r in range(19):
    inset = max(0, 7 - r // 3)
    y = 22 + r
    row = r % 4
    c = [R[3], R[2], R[2], R[1]][row]
    for xx in range(226 + inset, 294 - inset):
        cc = c
        if xx > 290 - inset:
            cc = R[1] if row < 3 else R[0]
        if (xx + (r // 4) * 3) % 6 == 0 and row != 0:
            cc = R[1]
        put(xx, y, cc)
    put(226 + inset, y, R[0]); put(293 - inset, y, R[0])
for xx in range(226, 294):
    put(xx, 22, R[0]); put(xx, 40, R[0]); put(xx, 41, hexc('8a5a4a'))
for (wx, wy) in [(236, 54), (270, 54)]:
    for yy in range(wy, wy + 12):
        for xx in range(wx, wx + 14):
            put(xx, yy, K[2])
    for yy in range(wy + 1, wy + 11):
        for xx in range(wx + 1, wx + 13):
            put(xx, yy, WA[3] if yy < wy + 5 else WA[2])
    for k in range(4):
        put(wx + 3 + k, wy + 7 - k, WA[4]); put(wx + 4 + k, wy + 7 - k, WA[4])
    for xx in range(wx, wx + 14):
        put(xx, wy, K[3]); put(xx, wy + 11, K[1])
    for xx in range(wx - 1, wx + 15):
        put(xx, wy + 12, K[1]); put(xx, wy + 13, K[0])
    for xx in range(wx, wx + 14, 2):
        put(xx, wy + 11, [hexc('f4a7c0'), hexc('f2c14e'), hexc('fdfaf2')][(xx // 2) % 3]); put(xx + 1, wy + 11, L[3])
    for i in range(16):
        for yy in range(wy - 6, wy - 1):
            put(wx - 1 + i, yy, hexc('e88aa0') if (i // 2) % 2 == 0 else hexc('faf0e0'))
        put(wx - 1 + i, wy - 1, hexc('c96a82') if i % 2 == 0 else hexc('faf0e0'))
        put(wx - 1 + i, wy - 6, hexc('b4566e'))
for yy in range(58, 78):
    for xx in range(250, 262):
        put(xx, yy, K[1] if xx in (250, 261) else (K[2] if (xx - 251) % 5 else K[1]))
for yy in range(60, 77, 6):
    for xx in range(252, 260):
        put(xx, yy, K[3])
put(259, 68, hexc('f2c14e')); put(259, 67, hexc('fff0b0'))
for xx in range(247, 265):
    put(xx, 78, ST[2]); put(xx, 79, ST[1])
sign = (XX >= 246) & (XX <= 265) & (YY >= 44) & (YY <= 51)
img[sign] = K[3]; img[sign & (YY >= 49)] = K[2]; img[edge(sign)] = K[0]
for (x, y) in [(252, 46), (254, 45), (256, 45), (258, 46)]:
    put(x, y, K[0])
for xx in range(253, 258):
    put(xx, 47, K[0]); put(xx, 48, K[0])
for yy in range(40, 78):
    put(229, yy, WL[0]); put(290, yy, K[0])
for xx in range(230, 291):
    put(xx, 77, WL[0])
for (bx, by) in [(224, 74), (296, 72)]:
    blob(ell(bx, by, 5, 4), [L[1], L[2], L[3], L[4]], L[0])
    put(bx, by - 2, hexc('f4a7c0')); put(bx - 2, by, hexc('fdfaf2'))

# signpost
for yy in range(84, 99):
    put(6, yy, K[2]); put(7, yy, K[1])
arrow = (XX >= 2) & (XX <= 16) & (YY >= 85) & (YY <= 90) & (XX - 12 <= 3 - abs(YY - 87.5))
img[arrow] = K[3]; img[arrow & (YY >= 89)] = K[2]; img[edge(arrow)] = K[0]

# bench, lamp, bin, trash
for xx in range(176, 194):
    put(xx, 84, K[4]); put(xx, 85, K[3]); put(xx, 86, K[2]); put(xx, 87, K[3]); put(xx, 88, K[1])
for (lx) in (177, 191):
    for yy in range(89, 95):
        put(lx, yy, K[1]); put(lx + 1, yy, K[0])
for yy in range(76, 98):
    put(210, yy, ST[1]); put(211, yy, ST[0])
for xx in range(207, 215):
    put(xx, 71, ST[0]); put(xx, 77, ST[0])
for yy in range(72, 77):
    put(207, yy, ST[0]); put(214, yy, ST[0])
    for xx in range(208, 214):
        put(xx, yy, hexc('fff3c4') if yy < 75 else hexc('f2d690'))
put(209, 73, hexc('ffffff'))
for xx in range(208, 214):
    put(xx, 98, ST[1])
for yy in range(87, 97):
    for xx in range(164, 171):
        put(xx, yy, hexc('5e8a72') if xx < 166 else (hexc('47705c') if xx < 169 else hexc('345646')))
for xx in range(163, 172):
    put(xx, 87, ST[0]); put(xx, 91, ST[1]); put(xx, 96, ST[0])
for (x, y) in [(140, 108), (141, 108), (140, 109), (141, 109), (142, 109)]:
    put(x, y, hexc('f4f0ea'))
put(141, 107, hexc('d9534a'))

# characters
person = ["...OOOO...", "..OHHHhO..", ".OHHHHHhO.", ".OHSSSShO.", ".OSESSEsO.", ".OSSSSSsO.",
          "..OOSsOO..", ".OTTTTTtO.", "OSTTTTTtsO", "OSTTTTTtsO", "OOTTTTttOO", ".OPPPPppO.",
          ".OPPOOppO.", ".OPO..OpO.", ".OBO..OBO.", ".OOO..OOO."]

def char(x, y, hair, shirt, pants, skin='f2c8a0'):
    hc, sc, tc, pc = hexc(hair), hexc(skin), hexc(shirt), hexc(pants)
    sprite(x, y, person, {'O': PLUM, 'H': hc, 'h': hc * 0.78, 'S': sc, 's': sc * 0.85, 'E': hexc('2e2438'),
                          'T': tc, 't': tc * 0.78, 'P': pc, 'p': pc * 0.78, 'B': hexc('5a3a2a')})

char(120, 92, '6b4230', 'e07a4f', '4a5a8a')
char(196, 92, 'e6be6e', '6c8fc9', '585870', 'eab996')
char(236, 96, '3e2a2a', 'd9a441', '5a6e50', 'c99670')
char(251, 80, '9a5032', 'b56fa3', '4a4a62')
bubble = [".OOOOOOO.", "OWRRWRRWO", "OWRRRRRWO", "OWWRRRWWO", "OWWWRWWWO", ".OOOOOOO.", "...OO....", "....O...."]
sprite(197, 81, bubble, {'O': PLUM, 'W': hexc('fdfaf2'), 'R': hexc('d64c5c')})

# pond rock + turtle
rock = ell(90, 154, 10, 6)
blob(rock, [ST[1], ST[2], ST[3], ST[3]], ST[0])
img[edge(ell(90, 157, 12, 4)) & ~rock & (YY > 156)] = WA[3]
turtle = ["...OOOOO....", "..OGHGHGO...", ".OGHgHgHGOO.", ".OGGgGgGGOLO", "..OLOOOLO.OO", "...O...O...."]
sprite(84, 144, turtle, {'O': hexc('2f4a34'), 'G': hexc('6b8f3a'), 'g': hexc('557530'), 'H': hexc('9cbf5a'), 'L': hexc('b6cc72')})

# front trees, mushrooms, stones, flowers
for (cx, top) in [(12, 132), (160, 138), (214, 140), (306, 118)]:
    tree(cx, top, fruit=(cx == 306))
for (x, y) in [(26, 160), (174, 166), (230, 166), (292, 152)]:
    put(x, y, hexc('f4f0ea')); put(x, y - 1, hexc('d9534a')); put(x - 1, y - 1, hexc('d9534a')); put(x + 1, y - 1, hexc('b8403a'))
    put(x, y - 2, hexc('d9534a')); put(x - 1, y - 2, hexc('fdfaf2'))
for (x, y) in [(136, 124), (186, 122), (272, 130), (300, 96), (30, 116), (120, 176), (246, 170)]:
    put(x, y, ST[3]); put(x + 1, y, ST[2]); put(x, y + 1, ST[2]); put(x + 1, y + 1, ST[1])
fl = [hexc('f2c14e'), hexc('f4a7c0'), hexc('fdfaf2'), hexc('b9a0e8')]
for (x, y) in [(176, 30), (186, 66), (14, 70), (136, 128), (26, 120), (284, 94), (228, 126), (252, 160),
               (276, 150), (5, 60), (128, 168), (196, 128), (300, 166), (60, 6), (110, 8), (150, 18)]:
    flowers(x, y, random.choice(fl))

# ---------- global light ----------
lx = (1 - (XX / W * 0.6 + YY / H * 0.4))
img = img * (0.94 + 0.10 * lx[..., None]) + np.array([255, 236, 190]) * (0.05 * lx[..., None])
vg = ((XX - W / 2) / (W / 2)) ** 2 + ((YY - H / 2) / (H / 2)) ** 2
img = img * (1 - 0.10 * np.clip(vg - 0.55, 0, 1)[..., None])
img = np.clip(img, 0, 255).astype(np.uint8)

base = Image.fromarray(img)
base.save('/home/claude/rr-mockup/art/parque2_base.png')
base.resize((W * S, H * S), Image.NEAREST).save('/home/claude/rr-mockup/art/parque2.png')

ed = base.convert('RGBA')
ov = Image.new('RGBA', (W, H), (0, 0, 0, 0))
from PIL import ImageDraw
od = ImageDraw.Draw(ov)
for x in range(0, W, 16):
    od.line([x, 0, x, H], fill=(255, 255, 255, 45))
for y in range(0, H, 16):
    od.line([0, y, W, y], fill=(255, 255, 255, 45))
od.rectangle([192, 48, 223, 63], fill=(80, 200, 120, 105), outline=(40, 140, 80, 255))
od.rectangle([48, 144, 79, 159], fill=(230, 80, 80, 115), outline=(170, 40, 40, 255))
ed = Image.alpha_composite(ed, ov)
e2 = ImageDraw.Draw(ed)
for (bx, by) in [(199, 53), (55, 149)]:
    for i, c in enumerate([(235, 194, 127), (207, 148, 86), (168, 105, 63), (207, 148, 86), (122, 70, 54)]):
        e2.line([bx, by + i, bx + 17, by + i], fill=c)
    e2.rectangle([bx + 1, by + 5, bx + 2, by + 9], fill=(122, 70, 54))
    e2.rectangle([bx + 15, by + 5, bx + 16, by + 9], fill=(122, 70, 54))
ed.convert('RGB').resize((W * S, H * S), Image.NEAREST).save('/home/claude/rr-mockup/art/parque2_edicion.png')
print('ok')
