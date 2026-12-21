"""Objetos de una casilla (y el tronco caído), setos, cercas y puente. Uso: python objetos_chicos.py [vista.png]"""
import sys

from lienzo import Canvas, from_text, preview, write_sheet

MUSHROOMS = """
    .....tttt.......
    ...ttwwwwtt.....
    ..twwAwwwwut....
    ..twwwwwAwut....
    .twAwwwwwwuut...
    .ttttttttttttt..
    ...sddddcs......
    ....sdddc..ttt..
    ....sdddc.twwut.
    ....sdddctwAwwut
    ....sdddcttttttt
    .5..sdddc..sdc..
    565.sdddcs.sdc.5
    .56sssccss5sdc56"""

BIRDHOUSE = """
    .......ee.......
    ......evue......
    .....evuuue.....
    ....evuuuute....
    ...evuuuuuute...
    ..evuuuuuuutte..
    .eeeeeeeeeeeeee.
    ...eiihhhhhge...
    ...eihheehhge...
    ...eiheyyehge...
    ...eiheyyehge...
    ...eihheehhge...
    ...eihhiihhge...
    ...eihhhhhgge...
    ...eeeeeeeeee...
    ......ehge......
    ......ehge......
    ......ehge......
    ......ehge......
    ......ehge......
    ......ehge......
    ......ehge......
    .....5ehge5.....
    ....56ehge65...."""

SUNDIAL = """
    .........e......
    ........eCe.....
    .......eCDe.....
    ......eCCDe.....
    ..ooooeCDDeooo..
    .orrreCCDDerrqo.
    orqreeeeeeepprqo
    orrrrrrrrrpprqqo
    .oqrrrqrrpprqqo.
    ..oooooooooooo..
    ....orrqqqpo....
    ....orrqqqpo....
    ...orrrqqqqpo...
    ..orrrrqqqqppo..
    ..oooooooooooo.."""

PLATFORM = """
    ............44..
    ..........44764.
    .........4776654
    ..........466554
    eeeeeeeeeeeeeee4
    eiddsddsddsddie.
    ehsssbssbsssbge.
    eeeeeeeeeeeeeee.
    efggfggfggfggfe.
    eeeeeeeeeeeeeee.
    .ehge.....ehge..
    .ehgee...eehge..
    .ehgege.egehge..
    .ehge.egge.hge..
    .ehge.egge.hge..
    .ehgege.egehge..
    .ehgee...eehge..
    .ehge.....ehge..
    eehge....eehge.."""

MUD = """
    ......9999......
    ..999999aa999...
    .9ffffffffffa99.
    9ffeeqqeeeeeffa9
    9feeeeeeeeqreefa
    9ffeeeeeeeeeefa9
    .9afffeeeeffaa9.
    ...99affffa99...
    .....999999..9.."""

TUNNEL = """
    ......4444......
    ....44677644....
    ...4677777664...
    ..467aaaaaa664..
    .467a999999a664.
    .46a99eeee99a64.
    467a9eyyyye9a654
    467a9eyyyye9a654
    46a99yyyyyy99a54
    46a9eyyyyyye9a54
    46a9eyyyyyye9a54
    46a9eyyyyyye9a54
    4abbbcccccbbba44"""

SMALL_BALL = """
    ...tttt...
    .ttwwwwtt.
    .twAAwwut.
    twAAwwwwut
    tAAAAAABBt
    tBAAAAABBt
    twwwwwwuut
    .twwwwuut.
    .ttuuuutt.
    ...tttt..."""

BALL = """
    ....jjjjj....
    ..jjllAAAjj..
    .jllnnAAABkj.
    .jlnnlAAABkj.
    jllnllAAABkkj
    jCCllAAABkkDj
    jCCCCCCCDDDDj
    jlCCCCCCDDDkj
    jllllCCCDBkkj
    .jlllkAABkkj.
    .jllkkAABkkj.
    ..jjkkAABjj..
    ....jjjjj...."""

BIG_BALL = """
    .....eeeeee.....
    ...eeCCCvvuee...
    ..eCCdCCvvvuue..
    .eCCddCCCvvvuue.
    .eCdddCCCvvvuue.
    eCCddCCCCvvvvuue
    eCCCCCCCCvvvvuue
    eAAAAAAAAAAABBBe
    eAAAAAAAAAAABBBe
    ekkkklllllllkkke
    ekkkkllllllkkkke
    .ekkkklllllkkke.
    .ejkkkllllkkkje.
    ..ejkkkkkkkkje..
    ...eejjkkjjee...
    .....eeeeee....."""

BRANCH_MAZE = """
    .eeeeeeeeeeeeee.
    eiiiiiiiiiiiiige
    ehffffffffffffge
    eh9999h999999hge
    eh9hh9h9hhhh9hge
    eh9hf9f9hfff9fge
    eh9h9999h9999hge
    eh9hhhhhh9hh9hge
    eh9ffffff9hf9hge
    eh99999999h99hge
    ehhhhh9hhhh9hhge
    ehffff9ffff9fhge
    eh99999999999hge
    eihhhhhhhh99hhge
    eggggggggg99ggge
    .eeeeeeeeeaaeee."""

CLIMB_LOG = """
    .............ee.
    ..........eeehge
    .......eeehhihge
    ....eeehhiihhhge
    ..eehhiihhhgggfe
    .eehiihhhggggfe.
    edddeehggggfeoo.
    edccddegggfeorqo
    ecdaacdeffe.orqq
    edcaaddee..orrqp
    .edccde....oqqpp
    ..eeee......ooo."""

SURPRISE_BOX = """
    .....eeeeee.....
    ....eCCddCCe....
    ....eCyddyCe....
    ....eCCddCDe....
    ....eCwwwwDe....
    .....eeeeee.....
    ......orro......
    .......oqqo.....
    ......orro......
    .eeeeeeeeeeeeee.
    .eiiiiiwwiiiiie.
    .eeeeeewweeeeee.
    ..ehhhhwthhhge..
    ..ehCChwthCCge..
    ..ehCChwthCCge..
    ..ehhhhwthhhge..
    ..ehhhhwthhhge..
    ..eggggttggfge..
    ..eeeeeeeeeeee.."""

SCRATCH_POST = """
    ....eeeeeeee....
    ...eihhhhhhge...
    ...ehhhhhhgfe...
    ...eeeeeeeeee...
    .....edccse.....
    .....edccse.....
    .....eabbae.....
    .....edccse.....
    .....edccse.....
    .....eabbae.....
    .....edccse..w..
    .....edccse.ewt.
    .....eabbae.et..
    .....edccse.e...
    .....edccse.e...
    .....eabbaeee...
    ..eeeeeeeeeeee..
    .eihhhhhhhhhgge.
    .ehggggggggggfe.
    .eeeeeeeeeeeeee."""

HAMMOCK = """
    .ee..........ee.
    ehge........ehge
    ehge........ehge
    ehgee......eehge
    ehgwee....eewhge
    ehgAwweeeewwAtge
    ehgewAAwwAAwtege
    ehgeewwAAwwteege
    ehge.eettttee.ge
    ehge...eeee..hge
    ehge........ehge
    ehge........ehge
    ehge........ehge
    eeee........eeee"""

SWING = """
    eeeeeeeeeeeeeeee
    eiihhhhhhhhhhgge
    eeeeeeeeeeeeeeee
    ehe..d....d..ehe
    ehe..d....d..ehe
    ehe..d....d..ehe
    ehe..d....d..ehe
    ehe..d....d..ehe
    ehe..d....d..ehe
    ehe..d....d..ehe
    ehe.eeeeeeee.ehe
    ehe.etwwwwte.ehe
    ehe.eeeeeeee.ehe
    ehe..........ehe
    ehe..........ehe
    eee..........eee"""

FLOATING_BALL = """
    .....eeeeee.....
    ....eCCCwwwe....
    ...eCdCCwwwte...
    ...eCCCCwwwte...
    ...eAAACkkkke...
    .oooeABAkkkeooo.
    orlmmeeeeeemmlqo
    orllnnmmmmnnllpo
    oqrrllllllllqppo
    .oqqrrqqqqqppo..
    ..ooqqqqppppoo..
    ....oooooooo...."""

HOLLOW_LOG = """
    ...eeeeeeeeeee..
    ..ehhiihhhiihge.
    .eciihhhhhhhhgge
    ecddchggghhhhgge
    edeeechhhhhhhgfe
    ceyyedhhhhggggfe
    eyyyydhhhhhhhgfe
    eyyyyehhgggghgfe
    eyyyyehhhhhhggfe
    ceyyedgghhggggfe
    ecddcggggggggffe
    .eeeeeeeeeeeeee.
    ..5..6...5..65.."""

HANGING_ROPES = """
    eeeeeeeeeeeeeeee
    eiihhhhhhhhhhgge
    eeeeeeeeeeeeeeee
    ehe.da...da..ehe
    ehe.da...da..ehe
    ehe.da...da..ehe
    ehe.da...da..ehe
    ehe.da..dbba.ehe
    ehe.da..baa9.ehe
    ehe.da...da..ehe
    ehedbba..da..ehe
    ehebaa9..da..ehe
    ehe.da...da..ehe
    ehe.da..dbba.ehe
    ehe.99..baa9.ehe
    eee..........eee"""

BELLS = """
    eeeeeeeeeeeeeeee
    eiihhhhhhhhhhgge
    eeeeeeeeeeeeeeee
    ehe...eeee...ehe
    ehe...eCDe...ehe
    ehe..eCCDDe..ehe
    ehe..edCDDe..ehe
    ehe..edCDDe..ehe
    ehe..eCCDDe..ehe
    ehe.eCCCDDDe.ehe
    ehe.eeeeeeee.ehe
    ehe....DD....ehe
    ehe....ee....ehe
    ehe..........ehe
    ehe..........ehe
    eee..........eee"""

FOOD_PUZZLE = """
    .eeeeeeeeeeeeee.
    eiiiiiiiiiiiigge
    ehfffffhhfffffge
    ehfewweehfCCeefe
    ehfwwwtehfCCDefe
    ehfewtteefeDDefe
    ehhfffhhhhfffhge
    eihhhhhhhhhhhhge
    ehfffffhhfffffge
    ehfe77eehfEEeefe
    ehf7765ehfEEKefe
    ehfe655eefeKKefe
    ehhfffhhhhfffhge
    eggggggggggggffe
    .eeeeeeeeeeeeee."""

HANGING_BRANCHES = """
    eeeeeeeeeeeeeeee
    eiihhhhhhhhhhgge
    eeeeeeeeeeeeeeee
    ehe4444444444ehe
    ehe4877687764ehe
    ehe4776477644ehe
    ehe4664.4664.ehe
    ehe474..4764.ehe
    ehe4864.4874.ehe
    ehe4764.4664.ehe
    ehe.464..474.ehe
    ehe..4...4764ehe
    ehe.......44.ehe
    ehe..........ehe
    ehe..........ehe
    eee..........eee"""

DECOR_ROCK = """
    ......oooo......
    ....oorrrqoo....
    ...orrrrrqqpo...
    ..orrrrrqqqqpo..
    ..orrrqqqpqqpo..
    .orrrrqqpoqqppo.
    .orrqqqqpqqqppo.
    orrrqqqqqqqqpppo
    orrqqqqqqqqppppo
    oqqqqqqqqpppppo.
    5oppppppppppooo5
    565ooooooooo5655"""

FALLEN_LOG = """
    ......................ee........
    .....................ehge.77....
    ...eeeeeeeeeeeeeeeeeeehge676e...
    ..ehhiiihhhhiiiihhhhhhhhhe66hge.
    .eciihhhhhhhhhhhhhhhiiihhheehgge
    ecddchhhhggggghhhhhhhhhhhhhhhgfe
    ecdadchhhhhhhhhhhhgggghhhhhhggfe
    edaeadhhhhhhhhhhhhhhhhhhhhhhggfe
    edacadhhggghhhhhgggghhhhggghggfe
    ecdadcghhhhhhhhhhhhhhhhhhhhhggfe
    ecddcggggghhhggggghhhggggggggffe
    .eeccgggggggggggggggggggggggffe.
    ..5eeeeeeeeeeeeeeeeeeeeeeeeeee..
    .565..5....565......5....65.56.."""

STONE_WALL = """
    oooooooooooooooo
    rrrrorrrrrorrrrr
    qqqqoqqqqqoqqqqp
    oooooooooooooooo
    rrorrrrorrrrrorr
    qqoqqqqoqqqqqoqq
    ppoppppopppppopp
    oooooooooooooooo
    rrrrorrrrrorrrrr
    qqqpoqqqqpoqqqqp
    oooooooooooooooo"""

BIRD_BATH = """
    ......eee.......
    .....evvvve.....
    ..ee.euuvyuC....
    ..eueuuuuu......
    ...eutuuudd.....
    ....etttde......
    ooooffffoooooooo
    orrmmnnmmmmmmmqo
    oqrmmmmmmnnmmqpo
    .oqrrrrrrrrrqpo.
    ..ooqqqqqqqpoo..
    ....oorqqpoo....
    ......rqpo......
    .....orqpo......
    .....orqpo......
    .....orqpo......
    ....orrqqpo.....
    ...orrrqqqpo....
    ..orrrrqqqqpo...
    ..ooooooooooo..."""


def dense_vegetation():
    """Un matorral más alto que ancho: masas de hojas de atrás hacia adelante, con la luz de los árboles del parque."""
    c = Canvas(16, 24)
    masses = [(8, 5, 3.6, 4.4), (11.5, 9, 3.6, 4), (4, 10, 3.8, 4.2), (9, 13.5, 4.4, 4), (12.5, 18, 3, 4), (3.5, 18, 3.4, 4.4), (8.5, 19.5, 4.6, 4)]
    for cx, cy, rx, ry in masses:
        mass = c.ell(cx, cy, rx, ry)
        c.blob(mass, ["4", "5", "6", "6", "7"], None)
        c.fill(c.edge(mass) & (c.xx - cx + c.yy - cy > 1), "4")
        # Dos hojas que toman la luz.
        x, y = round(cx - rx / 2), round(cy - ry / 2)
        c.put(x, y, "8"), c.put(x + 1, y, "8"), c.put(x, y + 1, "8"), c.put(x + 2, y + 3, "7"), c.put(x + 3, y + 3, "7")
    c.fill(c.edge(c.px != "."), "4")
    # La punta que se escapa de la copa, y la base ancha que llega al suelo.
    c.put(7, 0, "5"), c.put(7, 1, "6")
    c.stamp(0, 20, """
        .466666666555454
        .466556667755544
        .445566655555544
        ..4444444444444.""")
    return c


def big_feeder(full):
    c = Canvas(16, 16)
    c.rect(0, 6, 15, 14, "g"), c.rect(0, 6, 15, 6, "i"), c.rect(1, 7, 14, 7, "h"), c.rect(0, 12, 15, 13, "f")
    c.rect(0, 10, 15, 10, "f")
    c.frame(0, 5, 15, 15, "e")
    c.rect(2, 6, 13, 8, "e")
    c.put(4, 11, "p"), c.put(11, 11, "p"), c.put(4, 13, "p"), c.put(11, 13, "p")
    if full:
        c.stamp(1, 1, """
            ...6..6..6....
            ..67.67.67.6..
            .vuvvuCdvuv7..
            .uvCdvuCCvuvu.
            vuvCCuvvuvCdvu
            uvuvuvCduvCCuv
            vuCduvCCvuvuvu""")
    return c


def big_drinker(full):
    c = Canvas(16, 16)
    c.blob(c.ell(7.5, 10.5, 7.9, 5), ["p", "q", "r"], "o")
    inner = c.ell(7.5, 9.4, 6, 2.9)
    c.fill(inner, "l" if full else "p")
    if full:
        c.fill(c.ell(6.5, 8.8, 3.6, 1.4), "m")
        c.rect(4, 8, 6, 8, "n"), c.put(10, 10, "n"), c.put(11, 10, "n")
    else:
        c.fill(c.ell(7.5, 10.4, 5, 1.6), "q")
    c.fill(c.edge(inner) & (c.yy < 9), "o")
    return c


def carved_bench():
    c = Canvas(32, 24)
    # El respaldo de madera con dos hojas y un corazón tallados; Tito la hizo a mano.
    c.rect(3, 8, 28, 15, "h"), c.fill(c.ell(15.5, 9, 8, 3.6) & (c.yy < 12), "h"), c.fill(c.edge(c.px != "."), "e")
    c.rect(4, 9, 8, 9, "i"), c.rect(11, 7, 18, 7, "i"), c.rect(4, 14, 27, 14, "g")
    c.stamp(13, 9, """
        ff.ff.
        fffffi
        .fffi.
        ..fi..""")
    c.stamp(6, 10, """
        .fff.
        fgggf
        ifffi""")
    c.stamp(21, 10, """
        .fff.
        fgggf
        ifffi""")
    c.rect(2, 15, 29, 15, "i"), c.rect(2, 16, 29, 18, "h"), c.rect(2, 17, 29, 17, "g"), c.rect(2, 19, 29, 19, "e"), c.rect(2, 18, 29, 18, "h")
    for x in (1, 28):
        c.rect(x, 12, x + 2, 13, "i"), c.rect(x, 14, x + 2, 23, "g"), c.rect(x + 2, 13, x + 2, 23, "e"), c.rect(x, 12, x, 23, "h")
    return c


def bridge():
    c = Canvas(16, 32)
    for y in range(32):
        c.rect(2, y, 12, y, "ihhf"[y % 4])
        if y % 4 == 1:
            c.put(4, y, "g"), c.put(10, y, "g")
    # La sombra del borde sobre el agua.
    c.rect(15, 0, 15, 31, "y")
    for x in (0, 12):
        c.rect(x, 0, x, 31, "i"), c.rect(x + 1, 0, x + 1, 31, "h"), c.rect(x + 2, 0, x + 2, 31, "f")
        for y in (0, 14, 28):
            c.rect(x, y, x + 2, y + 3, "h"), c.rect(x, y, x + 2, y, "d"), c.rect(x, y + 3, x + 2, y + 3, "e"), c.rect(x + 2, y + 1, x + 2, y + 2, "f")
    return c


def hedge(i):
    """Seto que se une con sus vecinos: n = 1, e = 2, s = 4, o = 8, el mismo orden de tiles/cerca."""
    n, e, s, w = bool(i & 1), bool(i & 2), bool(i & 4), bool(i & 8)
    c = Canvas(16, 16)
    x0, x1 = 0 if w else 1, 15 if e else 14
    y0, y1 = 0 if n else 2, 15
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            front = not s and y >= 9
            leaf = ((x * 5 + y * 7) % 11 < 3) ^ ((x * 3 + y) % 7 == 0)
            c.put(x, y, ("6" if leaf else "5") if front else ("8" if leaf and (x + y) % 3 == 0 else "7" if leaf else "6"))
    for x in range(x0, x1 + 1):
        if not n:
            c.put(x, y0, "4"), c.put(x, y0 + 1, "8" if x % 3 else "7")
        if not s:
            c.put(x, 9, "7" if x % 4 else "6"), c.put(x, 14, "5"), c.put(x, 15, "4")
    for y in range(y0, y1 + 1):
        if not w:
            c.put(x0, y, "4")
        if not e:
            c.put(x1, y, "4"), c.put(x1 - 1, y, "5")
    for cx, cy, free in ((x0, y0, not n and not w), (x1, y0, not n and not e), (x0, y1, not s and not w), (x1, y1, not s and not e)):
        if free:
            c.put(cx, cy, ".")
            c.px[cy, cx] = "."
    return c


def stone_fence(i):
    """Muro bajo de piedra que se une con sus vecinos, con el mismo orden de tiles/cerca. El pilar va solo en las puntas, las
    esquinas y los cruces: en un tramo recto el muro sigue de largo."""
    n, e, s, w = bool(i & 1), bool(i & 2), bool(i & 4), bool(i & 8)
    c = Canvas(16, 16)
    for side, y0, y1 in ((n, 0, 7), (s, 8, 15)):
        if side:
            c.rect(4, y0, 11, y1, "q"), c.rect(5, y0, 6, y1, "r"), c.rect(10, y0, 10, y1, "p")
            c.rect(4, y0, 4, y1, "o"), c.rect(11, y0, 11, y1, "o")
            for y in range(y0, y1 + 1):
                if y % 4 == 3:
                    c.rect(5, y, 10, y, "o")
                elif y % 8 < 4:
                    c.put(8, y, "o")
    wall_rows = STONE_WALL.strip().split()
    for side, x0, x1 in ((w, 0, 7), (e, 8, 15)):
        if side:
            for y, row in enumerate(wall_rows):
                for x in range(x0, x1 + 1):
                    c.put(x, 4 + y, row[x])
    if i in (5, 10):
        return c
    c.rect(4, 3, 11, 14, "q"), c.rect(4, 3, 6, 14, "r"), c.rect(10, 3, 11, 14, "p")
    c.rect(4, 7, 11, 7, "o"), c.rect(4, 11, 11, 11, "o"), c.rect(8, 4, 8, 6, "o"), c.rect(6, 8, 6, 10, "o"), c.rect(9, 12, 9, 14, "o")
    c.frame(3, 1, 12, 15, "o"), c.rect(4, 2, 11, 2, "r"), c.rect(4, 3, 11, 3, "p")
    return c


def sheets():
    small = {
        "hongos": MUSHROOMS, "reloj_de_sol": SUNDIAL, "charco_de_barro": MUD, "tunel": TUNNEL, "pelota_pequena": SMALL_BALL, "pelota": BALL,
        "pelota_grande": BIG_BALL, "laberinto_de_ramas": BRANCH_MAZE, "tronco_para_trepar": CLIMB_LOG, "hamaca": HAMMOCK, "columpio": SWING,
        "cuerdas_para_colgarse": HANGING_ROPES, "campanas": BELLS, "ramas_colgantes": HANGING_BRANCHES,
        "pelota_flotante": FLOATING_BALL, "tronco_hueco": HOLLOW_LOG, "rompecabezas_de_comida": FOOD_PUZZLE, "roca_decorativa": DECOR_ROCK}
    tall = {"pajarera": BIRDHOUSE, "plataforma_alta": PLATFORM, "caja_sorpresa": SURPRISE_BOX, "poste_rascador": SCRATCH_POST, "fuente_para_aves": BIRD_BATH}
    frames = {name: from_text(text, 16, 16) for name, text in small.items()}
    frames.update({"comedero_grande": big_feeder(True), "comedero_grande_vacio": big_feeder(False), "bebedero_grande": big_drinker(True),
                   "bebedero_grande_vacio": big_drinker(False)})
    tall_frames = {name: from_text(text, 16, 24) for name, text in tall.items()}
    tall_frames["vegetacion_densa"] = dense_vegetation()
    return {
        "objetos/chicos": frames,
        "objetos/altos": tall_frames,
        "objetos/tronco_caido": {"tronco_caido": from_text(FALLEN_LOG, 32, 16)},
        "objetos/banca_tallada": {"banca_tallada": carved_bench()},
        "tiles/puente": {"puente": bridge()},
        "tiles/seto": {f"conexiones_{i}": hedge(i) for i in range(16)},
        "tiles/cerca_de_piedra": {f"conexiones_{i}": stone_fence(i) for i in range(16)},
    }


if __name__ == "__main__":
    all_sheets = sheets()
    for name, frames in all_sheets.items():
        write_sheet(name, frames, columns=min(len(frames), 8), pivot="centro" if name.startswith("tiles/") else "abajo")
    if len(sys.argv) > 1:
        preview([f for frames in all_sheets.values() for f in frames.values()], sys.argv[1], 6, 12)
