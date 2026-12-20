import random
from PIL import Image, ImageDraw

W, H, S = 320, 180, 4
random.seed(7)

C = {
    'grass': (155, 191, 90), 'grassD': (122, 163, 70), 'grassL': (181, 209, 110),
    'dirt': (217, 180, 122), 'dirtD': (194, 154, 96), 'dirtE': (178, 137, 80),
    'water': (95, 183, 201), 'waterL': (143, 211, 222), 'waterD': (62, 143, 168), 'shore': (200, 178, 122),
    'wood': (154, 106, 67), 'woodD': (110, 69, 41), 'woodL': (192, 138, 90),
    'leaf': (94, 154, 72), 'leafL': (125, 184, 88), 'leafD': (63, 110, 54), 'trunk': (122, 78, 46),
    'O': (59, 42, 46), 'shadow': (112, 146, 66),
    'roof': (201, 96, 63), 'roofD': (158, 70, 48), 'wall': (241, 221, 176), 'wallD': (214, 190, 140),
    'awn1': (232, 138, 160), 'awn2': (250, 238, 220), 'glass': (143, 200, 214),
    'rock': (160, 150, 140), 'rockL': (196, 188, 176),
    'flowerY': (242, 193, 78), 'flowerP': (232, 138, 160), 'flowerW': (252, 248, 240),
    'lamp': (74, 74, 90), 'lampL': (255, 231, 160), 'bin': (94, 122, 106), 'poop': (110, 72, 44),
    'carrot': (232, 128, 60), 'mound': (176, 140, 92), 'hole': (70, 50, 40),
}

img = Image.new('RGB', (W, H), C['grass'])
d = ImageDraw.Draw(img)

def px(x, y, c):
    if 0 <= x < W and 0 <= y < H:
        img.putpixel((x, y), c)

def rect(x, y, w, h, c):
    d.rectangle([x, y, x + w - 1, y + h - 1], fill=c)

def sprite(x, y, rows, pal):
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch != '.':
                px(x + i, y + j, pal[ch])

# grass texture
for _ in range(900):
    x, y = random.randrange(W), random.randrange(H)
    px(x, y, random.choice([C['grassD'], C['grassL'], C['grassL']]))
    if random.random() < 0.4:
        px(x, y - 1, C['grassL'])

# paths
def path(x, y, w, h):
    rect(x, y, w, h, C['dirt'])
    for _ in range(w * h // 18):
        px(random.randrange(x, x + w), random.randrange(y, y + h), random.choice([C['dirtD'], C['dirtE']]))

path(0, 100, 320, 16)
d.line([0, 100, 319, 100], fill=C['dirtE'])
d.line([0, 115, 319, 115], fill=C['dirtE'])
path(248, 78, 16, 22)
path(64, 84, 16, 16)
path(140, 80, 12, 20)

# shadows helper
def shadow(cx, cy, rx, ry):
    d.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=C['shadow'])

# fences
def fence(x0, y0, x1, y1, gap=None):
    for y in (y0, y1):
        for x in range(x0, x1 + 1):
            if gap and y == y1 and gap[0] <= x < gap[1]:
                continue
            px(x, y + 2, C['woodD']); px(x, y + 4, C['wood'])
        for x in range(x0, x1 + 1, 8):
            if gap and y == y1 and gap[0] <= x < gap[1]:
                continue
            rect(x, y, 2, 7, C['woodL']); px(x + 1, y + 6, C['woodD']); px(x, y, C['O']); px(x + 1, y, C['O'])
    for x in (x0, x1):
        for y in range(y0, y1):
            px(x, y + 3, C['wood'])
        for y in range(y0, y1, 8):
            rect(x, y, 2, 7, C['woodL'])

# rabbit enclosure
fence(24, 22, 112, 84, gap=(64, 80))
# tunnel mound
d.ellipse([30, 28, 52, 42], fill=C['mound'])
d.ellipse([36, 33, 46, 43], fill=C['hole'])
rect(30, 40, 23, 3, C['grass'])
# soft dirt patch (rasgo: excava)
d.ellipse([88, 30, 106, 42], fill=C['dirtD'])
for _ in range(20):
    px(random.randrange(90, 104), random.randrange(32, 40), C['dirtE'])
# feeder with carrots + water bowl
rect(80, 68, 12, 5, C['woodD']); rect(81, 67, 10, 2, C['wood'])
for i in range(4):
    px(82 + i * 2, 66, C['carrot']); px(82 + i * 2, 65, C['leafL'])
d.ellipse([96, 66, 106, 72], fill=C['O']); d.ellipse([97, 67, 105, 71], fill=C['water']); px(99, 68, C['waterL'])
# poop
for (x, y) in [(46, 70), (48, 71), (70, 38), (71, 39), (30, 60)]:
    px(x, y, C['poop'])

pal = {'O': C['O'], 'W': (244, 238, 230), 'P': (233, 163, 160), 'K': C['O']}
rabbit = ["..O....O..", ".OWO..OWO.", ".OPO..OPO.", "..OWWWWO..", ".OWWWWWWO.",
          "OWWKWWKWWO", "OWWWPPWWWO", ".OWWWWWWO.", "..OO..OO.."]
shadow(64, 61, 6, 2)
sprite(59, 52, rabbit, pal)

# hedgehog enclosure
fence(124, 34, 170, 80, gap=(140, 152))
d.ellipse([130, 58, 160, 72], fill=C['leafD'])
for _ in range(25):
    px(random.randrange(132, 158), random.randrange(60, 71), random.choice([C['carrot'], C['flowerY'], C['woodL']]))
hedge = ["....OOOOOO....", "..OOSDSDSDOO..", ".OSDSDSDSDSSO.", "OSDSDSDSDSFFFO",
         "OSSSSSSSSFFFNO", ".OOOOOOOOOOOO."]
hp = {'O': C['O'], 'S': (138, 90, 59), 'D': (110, 69, 41), 'F': (232, 201, 160), 'N': C['O']}
sprite(138, 56, hedge, hp)
# zzz
for (x, y) in [(153, 50), (154, 50), (155, 50), (154, 51), (153, 52), (154, 52), (155, 52),
               (158, 45), (159, 45), (159, 46), (158, 47), (159, 47)]:
    px(x, y, (250, 248, 240))

# pond + turtle on rock
d.ellipse([38, 126, 124, 174], fill=C['shore'])
d.ellipse([42, 129, 120, 171], fill=C['water'])
d.ellipse([48, 134, 114, 166], fill=C['water'])
for (x, y, l) in [(54, 140, 8), (70, 150, 10), (90, 160, 6), (60, 158, 5)]:
    d.line([x, y, x + l, y], fill=C['waterL'])
d.ellipse([96, 136, 106, 142], fill=C['leafL']); px(101, 139, C['water'])
d.ellipse([78, 148, 98, 160], fill=C['rock']); d.ellipse([81, 149, 93, 155], fill=C['rockL'])
turtle = ["...OOOOO....", "..OGHGHGO...", ".OGHGHGHGOO.", ".OGGGGGGGOLO", "..OLOOOLO.OO", "...O...O...."]
tp = {'O': C['O'], 'G': (107, 143, 58), 'H': (141, 176, 78), 'L': (169, 194, 106)}
sprite(82, 143, turtle, tp)

# souvenir shop
shadow(260, 80, 34, 3)
rect(230, 40, 60, 38, C['wall'])
rect(230, 40, 60, 2, C['wallD'])
for r in range(18):
    inset = max(0, 6 - r // 3)
    rect(226 + inset - 0, 22 + r, 68 - inset * 2, 1, C['roof'] if r % 4 else C['roofD'])
d.line([226, 40, 293, 40], fill=C['O'])
rect(250, 58, 12, 20, C['trunk']); rect(252, 60, 8, 18, C['woodD']); px(258, 68, C['flowerY'])
for wx in (236, 270):
    rect(wx, 52, 14, 12, C['O']); rect(wx + 1, 53, 12, 10, C['glass']); px(wx + 3, 55, (220, 240, 245))
    for i in range(14):
        rect(wx + i, 48, 1, 4, C['awn1'] if (i // 2) % 2 == 0 else C['awn2'])
rect(246, 43, 20, 8, C['woodL']); d.rectangle([246, 43, 265, 50], outline=C['woodD'])
for (x, y) in [(252, 46), (254, 45), (256, 45), (258, 46)]:
    px(x, y, C['O'])
rect(253, 47, 5, 2, C['O'])
d.rectangle([230, 40, 289, 77], outline=C['O'])

# trees
def tree(cx, top):
    shadow(cx, top + 26, 10, 3)
    rect(cx - 2, top + 16, 5, 10, C['trunk']); px(cx - 2, top + 25, C['O'])
    d.ellipse([cx - 12, top - 1, cx + 12, top + 21], fill=C['O'])
    d.ellipse([cx - 11, top, cx + 11, top + 20], fill=C['leafD'])
    d.ellipse([cx - 10, top, cx + 8, top + 16], fill=C['leaf'])
    d.ellipse([cx - 7, top + 2, cx + 2, top + 9], fill=C['leafL'])
    for _ in range(10):
        px(random.randrange(cx - 8, cx + 8), random.randrange(top + 3, top + 16), C['leafL'])

for (cx, top) in [(8, -6), (196, 0), (306, 118), (12, 132), (160, 138), (300, -4), (214, 140)]:
    tree(cx, top)

# flowers
for (x, y) in [(120, 22), (176, 30), (184, 66), (14, 92), (136, 124), (24, 120), (286, 92), (226, 128),
               (250, 160), (276, 150), (178, 92), (5, 60), (300, 70)]:
    c = random.choice([C['flowerY'], C['flowerP'], C['flowerW']])
    for (dx, dy) in [(0, 0), (2, 1), (-1, 2), (1, 3)]:
        px(x + dx, y + dy, c)
        px(x + dx, y + dy + 1, C['leafD'])

# bench, lamp, bin, trash
rect(176, 86, 18, 3, C['wood']); rect(176, 84, 18, 2, C['woodL']); rect(177, 89, 2, 5, C['woodD']); rect(191, 89, 2, 5, C['woodD'])
d.rectangle([176, 84, 193, 88], outline=C['O'])
rect(210, 76, 2, 22, C['lamp']); rect(207, 72, 8, 5, C['lamp']); rect(208, 73, 6, 3, C['lampL'])
rect(164, 88, 7, 9, C['bin']); rect(163, 87, 9, 2, C['O']); d.rectangle([164, 88, 170, 96], outline=C['O'])
rect(140, 108, 3, 2, (230, 230, 240)); px(141, 107, (210, 80, 80))

# characters
person = ["...OOOO...", "..OHHHHO..", ".OHHHHHHO.", ".OHSSSSHO.", ".OSESSESO.", ".OSSSSSSO.",
          "..OOSSOO..", ".OTTTTTTO.", "OSTTTTTTSO", "OSTTTTTTSO", "OOTTTTTTOO", ".OPPPPPPO.",
          ".OPPOOPPO.", ".OPO..OPO.", ".OBO..OBO.", ".OOO..OOO."]

def char(x, y, hair, shirt, pants, skin=(240, 200, 160)):
    shadow(x + 5, y + 16, 5, 1)
    sprite(x, y, person, {'O': C['O'], 'H': hair, 'S': skin, 'E': C['O'], 'T': shirt, 'P': pants, 'B': (90, 60, 40)})

char(120, 92, (90, 58, 42), (224, 122, 79), (74, 90, 138))          # jugador
char(196, 92, (230, 190, 110), (108, 143, 201), (80, 80, 96), (230, 185, 150))
char(236, 96, (60, 40, 40), (217, 164, 65), (90, 110, 80), (200, 150, 110))
char(251, 80, (150, 80, 50), (181, 111, 163), (70, 70, 90))
bubble = [".OOOOOOO.", "OWRRWRRWO", "OWRRRRRWO", "OWWRRRWWO", "OWWWRWWWO", ".OOOOOOO.", "...OO....", "....O...."]
sprite(197, 81, bubble, {'O': C['O'], 'W': (252, 248, 240), 'R': (214, 76, 92)})

img.save('/home/claude/rr-mockup/art/parque_base.png')
img.resize((W * S, H * S), Image.NEAREST).save('/home/claude/rr-mockup/art/parque.png')

# edit mode variant: grid + ghosts
ed = img.convert('RGBA')
ov = Image.new('RGBA', (W, H), (0, 0, 0, 0))
od = ImageDraw.Draw(ov)
for x in range(0, W, 16):
    od.line([x, 0, x, H], fill=(255, 255, 255, 55))
for y in range(0, H, 16):
    od.line([0, y, W, y], fill=(255, 255, 255, 55))
od.rectangle([176, 128, 207, 143], fill=(80, 200, 120, 110), outline=(40, 140, 80, 255))
od.rectangle([64, 144, 95, 159], fill=(230, 80, 80, 120), outline=(170, 40, 40, 255))
ed = Image.alpha_composite(ed, ov)
ed2 = ImageDraw.Draw(ed)
for (bx, by) in [(183, 133), (71, 149)]:
    ed2.rectangle([bx, by, bx + 17, by + 2], fill=C['woodL'])
    ed2.rectangle([bx, by + 2, bx + 17, by + 4], fill=C['wood'])
    ed2.rectangle([bx + 1, by + 5, bx + 2, by + 8], fill=C['woodD'])
    ed2.rectangle([bx + 15, by + 5, bx + 16, by + 8], fill=C['woodD'])
ed.convert('RGB').resize((W * S, H * S), Image.NEAREST).save('/home/claude/rr-mockup/art/parque_edicion.png')
print('ok')
