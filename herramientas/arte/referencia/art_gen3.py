exec(open('/home/claude/rr-mockup/art_head.py').read())
from PIL import ImageDraw

def T(c, r):  # tile origin
    return c * 16, r * 16

# ---------- paths (tile aligned, edges only eaten inward) ----------
pm = np.zeros((H, W), bool)
for (x, y, w, h) in [(0, 96, 320, 16), (240, 80, 32, 16), (64, 80, 16, 16), (144, 80, 16, 16)]:
    pm[y:y + h, x:x + w] = True
di0 = ndimage.distance_transform_edt(pm)
path = pm & (di0 > noise(5, 3) * 1.8)
di = ndimage.distance_transform_edt(path)
img[path] = D[2]
img[path & (di <= 2) & (CHK > 0)] = D[1]
img[path & (di <= 1)] = D[1]
top_edge = path & ~np.roll(path, 1, axis=0)
img[top_edge] = D[0]
img[path & np.roll(top_edge, 1, axis=0) & ~top_edge] = D[1]
img[path & (di > 2) & (np.random.default_rng(4).random((H, W)) < 0.07)] = D[3]
ys, xs = np.nonzero(path & (di > 3))
for _ in range(45):
    i = random.randrange(len(xs)); x, y = xs[i], ys[i]
    put(x, y, D[4]); put(x + 1, y, D[3]); put(x, y + 1, D[3]); put(x + 1, y + 1, D[1])

# ---------- pond (tiles cols 2..7, rows 8..10) ----------
base = np.zeros((H, W), bool); base[128:176, 32:128] = True
rr = 12
cxl, cxr, cyt, cyb = 32 + rr, 127 - rr, 128 + rr, 175 - rr
ddx = np.maximum(np.maximum(cxl - XX, XX - cxr), 0); ddy = np.maximum(np.maximum(cyt - YY, YY - cyb), 0)
rounded = base & ((ddx ** 2 + ddy ** 2) <= rr * rr)
water = rounded & (ndimage.distance_transform_edt(rounded) > 2 + noise(6, 5) * 2.2)
shore = rounded & ~water
img[shore] = D[3]
img[shore & (CHK > 0) & (YY > 150)] = D[2]
img[edge(rounded) & (YY < 150)] = D[1]
wd = ndimage.distance_transform_edt(water)
img[water] = WA[3]
img[water & (wd > 2 + CHK)] = WA[2]
img[water & (wd > 5 + CHK)] = WA[1]
img[water & (wd > 10 + CHK)] = WA[0]
bank = water & ~np.roll(water, 2, axis=0)
img[bank] = D[1]
img[water & ~bank & np.roll(bank, 1, axis=0)] = WA[1]
for (x, y, l) in [(46, 138, 6), (60, 150, 9), (100, 166, 5), (50, 160, 4), (108, 140, 4), (70, 136, 3)]:
    for i in range(l):
        put(x + i, y, WA[4] if i % 3 else WA[3])
for (cx, cy, fl) in [(52, 141, True), (112, 151, False), (68, 166, False)]:
    m = ell(cx, cy, 3.4, 2.4)
    img[m] = L[3]
    img[m & ((XX - cx) + (YY - cy) > 1)] = L[2]
    img[edge(m)] = L[1]
    put(cx + 1, cy - 1, WA[2]); put(cx + 2, cy - 1, WA[2])
    if fl:
        put(cx - 1, cy - 1, hexc('f4a7c0')); put(cx, cy - 2, hexc('f4a7c0')); put(cx, cy - 1, hexc('fff4f0'))
for (x, h, b) in [(37, 8, 160), (39, 10, 160), (41, 7, 160), (121, 9, 148), (123, 7, 148)]:
    for j in range(h):
        put(x, b - j, L[2] if j % 2 else L[1])
    put(x, b - h, K[1]); put(x, b - h - 1, K[1]); put(x, b - h + 1, K[2])

# ---------- worn pen ground ----------
pen_r = (XX >= 19) & (XX < 109) & (YY >= 25) & (YY < 71)
img[pen_r & (np.random.default_rng(6).random((H, W)) < 0.05)] = D[2]
sp = ell(88, 38, 7, 5)
img[sp] = D[2]; img[sp & (YY < 36)] = D[1]
img[sp & (np.random.default_rng(7).random((H, W)) < 0.2)] = D[3]

# ---------- cast shadows ----------
shade = np.ones((H, W))
def shadow(mask, k=0.68):
    shade[mask] = np.minimum(shade[mask], k)

trees_back = [(0, 0), (12, 0), (18, 0)]
trees_front = [(0, 9), (10, 9), (13, 9), (19, 8)]
def tree_pos(c, r):
    return c * 16 + 8, r * 16 + 15 - 26
for (c, r) in trees_back + trees_front:
    cx, top = tree_pos(c, r)
    shadow(ell(cx + 4, top + 26, 12, 4))
shadow((XX >= 228) & (XX <= 292) & (YY >= 79) & (YY <= 83) & (XX - 228 >= (YY - 79)))
shadow((XX >= 284) & (XX <= 291) & (YY >= 40) & (YY <= 82))
shadow(ell(59, 61, 7, 2)); shadow(ell(150, 63, 10, 3)); shadow(ell(194, 95, 13, 2))
shadow(ell(218, 95, 4, 1)); shadow(ell(170, 95, 5, 1))
for (x, y) in [(118, 88), (186, 92), (230, 94), (244, 80)]:
    shadow(ell(x + 6, y + 16, 6, 1.6))
shadow(ell(90, 157, 9, 3), 0.75)
for (x0, y0, x1, y1) in [(16, 16, 112, 80), (128, 32, 176, 80)]:
    shadow((YY >= y0 + 8) & (YY <= y0 + 9) & (XX >= x0 + 2) & (XX <= x1 + 1), 0.8)
    shadow((YY >= y1) & (YY <= y1 + 1) & (XX >= x0 + 2) & (XX <= x1 + 1) & ~pm, 0.8)
sm = shade < 1
img[sm] = img[sm] * shade[sm][:, None] * np.array([0.95, 0.98, 1.08])

# ---------- object helpers ----------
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

def post(x, y):
    for yy in range(y, y + 9):
        put(x, yy, K[3]); put(x + 1, yy, K[2]); put(x + 2, yy, K[1])
    put(x, y, K[4]); put(x + 1, y, K[3]); put(x + 2, y, K[2]); put(x + 1, y + 8, K[0])

def rail(x0, x1, y, gap=None):
    for x in range(x0, x1):
        if gap and gap[0] <= x < gap[1]:
            continue
        put(x, y + 2, K[3]); put(x, y + 3, K[1]); put(x, y + 5, K[3]); put(x, y + 6, K[1])

def fence_back(x0, y0, x1, y1):
    rail(x0, x1, y0)
    for x in range(x0, x1 - 2, 8):
        post(x, y0)
    post(x1 - 3, y0)
    for x in (x0, x1 - 3):
        for yy in range(y0 + 3, y1 - 6):
            put(x, yy, K[3]); put(x + 1, yy, K[2]); put(x + 2, yy, K[1])
        for yy in range(y0 + 8, y1 - 9, 8):
            post(x, yy)

def fence_front(x0, y0, x1, y1, gap):
    yb = y1 - 9
    rail(x0, x1, yb, gap)
    xs_ = list(range(x0, x1 - 2, 8)) + [x1 - 3]
    for x in xs_:
        if gap[0] - 3 < x < gap[1]:
            continue
        post(x, yb)
    post(gap[0] - 3, yb); post(gap[1], yb)

def flowers(x, y, c):
    for (dx, dy) in [(0, 0), (2, 1), (-1, 2), (1, 3)]:
        put(x + dx, y + dy + 1, L[1]); put(x + dx, y + dy, c); put(x + dx + 1, y + dy, c * 0.85)

def bush(cx, cy, r=5):
    blob(ell(cx, cy, r, r * 0.8), [L[1], L[2], L[3], L[4]], L[0])
    put(cx - 1, cy - 1, hexc('f2c14e')); put(cx + 2, cy, hexc('f4a7c0'))

# ---------- objects, back to front ----------
for (c, r) in trees_back:
    cx, top = tree_pos(c, r)
    tree(cx, top, fruit=(c == 12))
for (cx, cy) in [(184, 40), (120, 24), (216, 56)]:
    bush(cx, cy)

fence_back(16, 16, 112, 80)
fence_back(128, 32, 176, 80)

# rabbit pen contents
mm = ell(46, 37, 11, 6.5)
blob(mm, [D[1], D[2], D[3], G[3]], D[0])
img[ell(46, 35.5, 10, 4) & mm] = G[2]
img[ell(44, 34.5, 6, 2) & mm] = G[3]
hole = ell(46, 40, 4, 3) & (YY <= 41)
img[hole] = hexc('3a2630')
for yy in range(52, 58):
    for xx in range(82, 94):
        put(xx, yy, K[2] if yy < 54 else (K[1] if yy > 55 else K[2]))
for xx in range(82, 94):
    put(xx, 52, K[3]); put(xx, 57, K[0])
for i in range(5):
    put(83 + i * 2, 51, hexc('e8803c')); put(83 + i * 2, 52, hexc('c25f2c')); put(83 + i * 2, 50, L[3]); put(84 + i * 2, 49, L[2])
bowl = ell(102, 56, 4.5, 3)
blob(bowl, [ST[1], ST[2], ST[3]], ST[0])
img[ell(102, 55.6, 3, 1.6)] = WA[2]; put(100, 55, WA[4]); put(101, 55, WA[3])
for (x, y) in [(40, 64), (70, 46), (28, 56), (62, 64)]:
    put(x, y, hexc('6b4430')); put(x + 1, y, hexc('6b4430')); put(x, y - 1, hexc('8f6244'))
for (x, y) in [(30, 66), (74, 30), (100, 40)]:
    for (dx, dy) in [(0, 0), (1, -1), (-1, -1), (0, -2)]:
        put(x + dx, y + dy, hexc('f6f2e4'))
    put(x, y - 1, hexc('f2c14e'))
rabbit = ["..O.....O..", ".OWO...OWO.", ".OPO...OPO.", ".OWO...OwO.", "..OWWWWWO..", ".OWWWWWWwO.",
          "OWWKWWWKWwO", "OWWWWPWWWwO", ".OWWWWWWwO.", "..OwwOOwwO.", "...OO..OO.."]
sprite(53, 49, rabbit, {'O': hexc('6e5a70'), 'W': hexc('faf6f0'), 'w': hexc('d6cede'), 'P': hexc('eca0a8'), 'K': hexc('2e2438')})

# hedgehog pen contents
log = (XX >= 159) & (XX <= 170) & (YY >= 40) & (YY <= 44)
img[log] = K[2]; img[log & (YY == 40)] = K[3]; img[log & (YY == 44)] = K[0]
img[ell(159, 42, 1.6, 2.4)] = K[4]; put(159, 42, K[2])
leaves = ell(150, 63, 14, 7)
lr = np.random.default_rng(9).random((H, W))
img[leaves] = hexc('a85a2e')
img[leaves & (lr < 0.35)] = hexc('d8843a')
img[leaves & (lr > 0.8)] = hexc('7a3e28')
img[leaves & (lr > 0.93)] = hexc('f2c14e')
img[edge(leaves)] = hexc('5e2f24')
hedge = ["....OOOOOO....", "..OOSHSHSHOO..", ".OSHSDSHSDSSO.", "OSDSHSDSHSFFFO", "OSSSDSSSSFfFNO", ".OOOOOOOOOOOO."]
sprite(142, 56, hedge, {'O': hexc('3e2630'), 'S': hexc('8a5a3b'), 'H': hexc('b88458'), 'D': hexc('5e3a2a'),
                         'F': hexc('f0d4ac'), 'f': hexc('d8b28a'), 'N': hexc('2e2438')})
for (x, y) in [(157, 50), (158, 50), (159, 50), (159, 51), (158, 52), (157, 53), (158, 53), (159, 53),
               (162, 45), (163, 45), (163, 46), (162, 47), (163, 47)]:
    put(x, y, hexc('fdfaf2'))

fence_front(16, 16, 112, 80, (64, 80))
fence_front(128, 32, 176, 80, (144, 160))

# shop: footprint cols 14..17, rows 1..4 (x 224..287, y 16..79)
for yy in range(38, 78):
    for xx in range(228, 284):
        c = WL[2] if (yy - 38) % 5 else WL[1]
        if xx > 279:
            c = WL[1] if (yy - 38) % 5 else WL[0]
        put(xx, yy, c)
for yy in range(38, 42):
    for xx in range(228, 284):
        put(xx, yy, WL[0] if yy < 40 else WL[1])
for r in range(20):
    inset = max(0, 7 - r // 3)
    y = 18 + r
    row = r % 4
    c = [R[3], R[2], R[2], R[1]][row]
    for xx in range(224 + inset, 288 - inset):
        cc = c
        if xx > 284 - inset:
            cc = R[1] if row < 3 else R[0]
        if (xx + (r // 4) * 3) % 6 == 0 and row != 0:
            cc = R[1]
        put(xx, y, cc)
    put(224 + inset, y, R[0]); put(287 - inset, y, R[0])
for xx in range(224, 288):
    put(xx, 18, R[0]); put(xx, 37, R[0]); put(xx, 38, hexc('8a5a4a'))
for (wx, wy) in [(233, 54), (265, 54)]:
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
for xx in range(248, 264):
    put(xx, 78, ST[2]); put(xx, 79, ST[1])
sign = (XX >= 248) & (XX <= 263) & (YY >= 41) & (YY <= 47)
img[sign] = K[3]; img[sign & (YY >= 46)] = K[2]; img[edge(sign)] = K[0]
for (x, y) in [(252, 43), (254, 42), (257, 42), (259, 43)]:
    put(x, y, K[0])
for xx in range(254, 258):
    put(xx, 44, K[0]); put(xx, 45, K[0])
for yy in range(38, 78):
    put(227, yy, WL[0]); put(284, yy, K[0])
for xx in range(228, 285):
    put(xx, 77, WL[0])
bush(296, 72)

# signpost (col 0, row 5), bush (col 1, row 5)
for yy in range(82, 95):
    put(7, yy, K[2]); put(8, yy, K[1])
arrow = (XX >= 2) & (XX <= 15) & (YY >= 82) & (YY <= 87) & (XX - 11 <= 3 - abs(YY - 84.5))
img[arrow] = K[3]; img[arrow & (YY >= 86)] = K[2]; img[edge(arrow)] = K[0]
bush(24, 88, 4)

# bench (cols 11..12, row 5), lamp (col 13), bin (col 10)
for xx in range(179, 205):
    put(xx, 84, K[4]); put(xx, 85, K[3]); put(xx, 86, K[2]); put(xx, 87, K[3]); put(xx, 88, K[1])
for lx in (180, 202):
    for yy in range(89, 95):
        put(lx, yy, K[1]); put(lx + 1, yy, K[0])
for yy in range(70, 95):
    put(215, yy, ST[1]); put(216, yy, ST[0])
for xx in range(212, 220):
    put(xx, 63, ST[0]); put(xx, 69, ST[0])
for yy in range(64, 69):
    put(212, yy, ST[0]); put(219, yy, ST[0])
    for xx in range(213, 219):
        put(xx, yy, hexc('fff3c4') if yy < 67 else hexc('f2d690'))
put(214, 65, hexc('ffffff'))
for xx in range(213, 219):
    put(xx, 95, ST[1])
for yy in range(85, 95):
    for xx in range(164, 171):
        put(xx, yy, hexc('5e8a72') if xx < 166 else (hexc('47705c') if xx < 169 else hexc('345646')))
for xx in range(163, 172):
    put(xx, 85, ST[0]); put(xx, 89, ST[1]); put(xx, 94, ST[0])
for (x, y) in [(140, 104), (141, 104), (140, 105), (141, 105), (142, 105)]:
    put(x, y, hexc('f4f0ea'))
put(141, 103, hexc('d9534a'))

# characters
person = ["...OOOO...", "..OHHHhO..", ".OHHHHHhO.", ".OHSSSShO.", ".OSESSEsO.", ".OSSSSSsO.",
          "..OOSsOO..", ".OTTTTTtO.", "OSTTTTTtsO", "OSTTTTTtsO", "OOTTTTttOO", ".OPPPPppO.",
          ".OPPOOppO.", ".OPO..OpO.", ".OBO..OBO.", ".OOO..OOO."]
def char(x, y, hair, shirt, pants, skin='f2c8a0'):
    hc, sc, tc, pc = hexc(hair), hexc(skin), hexc(shirt), hexc(pants)
    sprite(x, y, person, {'O': PLUM, 'H': hc, 'h': hc * 0.78, 'S': sc, 's': sc * 0.85, 'E': hexc('2e2438'),
                          'T': tc, 't': tc * 0.78, 'P': pc, 'p': pc * 0.78, 'B': hexc('5a3a2a')})
char(244, 80, '9a5032', 'b56fa3', '4a4a62')
char(118, 88, '6b4230', 'e07a4f', '4a5a8a')
char(186, 92, 'e6be6e', '6c8fc9', '585870', 'eab996')
char(230, 94, '3e2a2a', 'd9a441', '5a6e50', 'c99670')
bubble = [".OOOOOOO.", "OWRRWRRWO", "OWRRRRRWO", "OWWRRRWWO", "OWWWRWWWO", ".OOOOOOO.", "...OO....", "....O...."]
sprite(187, 83, bubble, {'O': PLUM, 'W': hexc('fdfaf2'), 'R': hexc('d64c5c')})

# pond rock (col 5, row 9) + turtle
rock = ell(88, 153, 8, 5)
blob(rock, [ST[1], ST[2], ST[3], ST[3]], ST[0])
img[edge(ell(88, 156, 10, 3.5)) & ~rock & (YY > 155)] = WA[3]
turtle = ["...OOOOO....", "..OGHGHGO...", ".OGHgHgHGOO.", ".OGGgGgGGOLO", "..OLOOOLO.OO", "...O...O...."]
sprite(82, 143, turtle, {'O': hexc('2f4a34'), 'G': hexc('6b8f3a'), 'g': hexc('557530'), 'H': hexc('9cbf5a'), 'L': hexc('b6cc72')})

# front trees, mushrooms, stones, flowers (all on tile centres)
for (c, r) in trees_front:
    cx, top = tree_pos(c, r)
    tree(cx, top, fruit=(c == 19))
for (x, y) in [(26, 166), (184, 168), (232, 168), (292, 154)]:
    put(x, y, hexc('f4f0ea')); put(x, y - 1, hexc('d9534a')); put(x - 1, y - 1, hexc('d9534a')); put(x + 1, y - 1, hexc('b8403a'))
    put(x, y - 2, hexc('d9534a')); put(x - 1, y - 2, hexc('fdfaf2'))
for (x, y) in [(136, 120), (184, 122), (272, 120), (296, 122), (24, 122), (136, 168)]:
    put(x, y, ST[3]); put(x + 1, y, ST[2]); put(x, y + 1, ST[2]); put(x + 1, y + 1, ST[1])
fl = [hexc('f2c14e'), hexc('f4a7c0'), hexc('fdfaf2'), hexc('b9a0e8')]
for (c, r) in [(7, 3), (11, 4), (2, 7), (9, 7), (15, 7), (17, 8), (12, 10), (15, 10), (17, 10), (3, 0), (6, 0),
               (9, 1), (15, 0), (19, 5), (5, 5), (14, 8)]:
    flowers(c * 16 + 7, r * 16 + 6, random.choice(fl))

# ---------- global light ----------
lx = (1 - (XX / W * 0.6 + YY / H * 0.4))
img = img * (0.94 + 0.10 * lx[..., None]) + np.array([255, 236, 190]) * (0.05 * lx[..., None])
vg = ((XX - W / 2) / (W / 2)) ** 2 + ((YY - H / 2) / (H / 2)) ** 2
img = img * (1 - 0.10 * np.clip(vg - 0.55, 0, 1)[..., None])
img = np.clip(img, 0, 255).astype(np.uint8)

out = Image.fromarray(img)
out.resize((W * S, H * S), Image.NEAREST).save('/home/claude/rr-mockup/art/parque3.png')

ed = out.convert('RGBA')
ov = Image.new('RGBA', (W, H), (0, 0, 0, 0))
od = ImageDraw.Draw(ov)
for x in range(0, W, 16):
    od.line([x, 0, x, H], fill=(255, 255, 255, 45))
for y in range(0, H, 16):
    od.line([0, y, W, y], fill=(255, 255, 255, 45))
od.rectangle([176, 48, 207, 63], fill=(80, 200, 120, 105), outline=(40, 140, 80, 255))
od.rectangle([32, 144, 63, 159], fill=(230, 80, 80, 115), outline=(170, 40, 40, 255))
ed = Image.alpha_composite(ed, ov)
e2 = ImageDraw.Draw(ed)
for (bx, by) in [(179, 52), (35, 148)]:
    for i, c in enumerate([(235, 194, 127), (207, 148, 86), (168, 105, 63), (207, 148, 86), (122, 70, 54)]):
        e2.line([bx, by + i, bx + 25, by + i], fill=c)
    e2.rectangle([bx + 1, by + 5, bx + 2, by + 9], fill=(122, 70, 54))
    e2.rectangle([bx + 23, by + 5, bx + 24, by + 9], fill=(122, 70, 54))
ed.convert('RGB').resize((W * S, H * S), Image.NEAREST).save('/home/claude/rr-mockup/art/parque3_edicion.png')
print('ok')
