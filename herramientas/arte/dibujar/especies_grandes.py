"""Las especies de 32×32 (docs/arte.md, "Especies").

half: la mitad izquierda del frente, pegada al centro; la derecha es su espejo, con el borde en sombra (shade).
tail: cola del frente, detrás del cuerpo: (columna, fila, dibujo).
De lado, el cuerpo es un óvalo (body) con sus tonos de oscuro a claro, un cuello opcional (neck: base, punta y grosor), la
cabeza a mano (head) y las patas (legs: cadera trasera y delantera, grosor, tono cercano, tono lejano y pie).
"""


def rows(text):
    return text.split()


BERRY = [["etwe", "ettt", ".ee."], ["etwe", ".ee."]]
LEAVES = [[".78.7", "77877", ".565."], ["78.", "565"]]

SPECIES = {
    "zorro": dict(half=rows("""
        .e........
        eue.......
        euue......
        eyuuee....
        eyuuuueeee
        euuuuuuuuu
        euvvuuuuuu
        euvvvuuuvv
        euv@@vvvvv
        eAv@@vvvvA
        eAAAAAAAAA
        .eAAAAAAyy
        ..eeAAAAAy
        ....eeAAAA
        .....euAAA
        ....euuAAA
        ...euuvAAA
        ...euuvvAA
        ...euuvvAA
        ...euuvvvA
        ...eyuuvue
        ...eyyuuye
        ...eyyyyye
        ....eeeee."""), shade={"u": "t", "v": "u"},
        tail=(22, 14, rows("...eee. ..euuue ..euvue .euuvue euuuuue euuuuAe euuAAAe .eAAAe. ..eee..")),
        body=(14, 23, 8, 5), tones="tuuv", belly="A", legs=(9, 19, 2, "y", "x", "y"),
        head=(17, 12, rows("""
        ..ee.........
        .eyue..ee....
        .eyuueeeue...
        .euuuuuuuue..
        .euuuuuuuuue.
        .euuvv@@vvue.
        .eAvvv@@vvvee
        ..eAAAAvvvvyy
        ..eAAAAAAAAye
        ...eeAAAAee..
        .....eeee....""")), side_tail=(0, 18, rows("..eeee.... .eAAuuee.. eAAAuuuuee eAAuuvuuuu .eAuuuuuuu ..eeuuuuee ....eeee..")),
        outline="e", cut=16, mouth=(14, 13), food=BERRY),

    "ciervo": dict(half=rows("""
        ..e...e.....
        .ehe.ehe....
        .ehheehe....
        ..ehhhe.....
        ...eehhe....
        .....ehe....
        eee..ehe.eee
        ecceeeggeggg
        .eccfggggggg
        ..eeggggggii
        ....eg@@gggg
        ....eg@@gggg
        ....efgggccc
        .....efgccyy
        .....efgcccy
        ......egccyy
        .......eeccc
        ......efgccc
        .....efggccc
        .....efgggcc
        .....efggggc
        .....efggggg
        .....efgffgg
        .....efgefee
        .....efge...
        .....efge...
        .....eyye...
        .....eeee..."""), shade={"g": "f", "h": "g"}, tail=None,
        body=(12, 18, 9, 5), tones="fggh", belly="c", neck=((18, 17), (20, 9), 5), legs=(6, 18, 2, "g", "f", "y"),
        head=(16, 1, rows("""
        .e..e..e.......
        .ehe.eh.eh.....
        ..ehhehhe......
        ...eehhe.......
        .....ehe.......
        .eee.ehe.......
        .ecceggggee....
        ..eefgggggge...
        ....eg@@gggge..
        ....eg@@ggccye.
        ....efggggccyye
        ....eefgccccee.
        ......eeeeee...""")), side_tail=(0, 14, rows(".eee effe eAAe eAAe .ee.")),
        outline="e", cut=19, mouth=(14, 16), food=LEAVES),

    "panda_rojo": dict(half=rows("""
        .eee.......
        eAAAe......
        eAuuAe.....
        eAuuuueeeee
        eAuuuuuuuuu
        euuuuuuuuuu
        euAAuuuuuuu
        euuAAAuuuuA
        eAAu@@AuuAA
        eAAu@@AAAAA
        eAAAuuAAAAA
        .eAAuuAAAyy
        ..eeAAAAAAy
        ...eeeAAAAA
        ..euuueeeee
        ..euuuyyyyy
        .euuuyyyyyy
        .euuuyyyyyy
        .euuyyyyyyy
        .eyyyeyyyyy
        .eyyyeyyyyy
        ..eyyyeeyyy
        ...eeee.eee"""), shade={"u": "t"},
        tail=(23, 13, rows("...eee. ..ehhhe ..ettte ..ettte .ehhhhe .ettte. ettttte ehhhhe. etttte. eeeee..")),
        body=(15, 23, 8, 5), tones="ttuu", belly="y", legs=(9, 19, 3, "y", "x", "y"),
        head=(18, 12, rows("""
        .eee..ee.....
        eAAAeeAAe....
        eAuuuuuAAe...
        eAuuuuuuuue..
        euuuAAAuuuue.
        euuAu@@uAuue.
        eAAAu@@uAAAee
        .eAAuuAAAAAyy
        ..eAuuAAAAAye
        ...eeAAAAAee.
        .....eeeee...""")), side_tail=(0, 19, rows("..eeeeeeeee. .ehttthhttthh ehhttthhttthh ehhttthhttthh .ehttthhttee. ..eeeeeeee...")),
        outline="e", cut=17, mouth=(14, 13), food=LEAVES),

    "capibara": dict(half=rows("""
        .ee........
        egfeeeeeeee
        efhhhhhhggg
        .ehhhgggggg
        .eg@@gggggg
        .eg@@gggggg
        .egggggfaaa
        .eggggfaaaa
        .egggfaayya
        .efggfaaaaa
        .eefggfaaaa
        ..eefggfyyy
        .eggeffffff
        eggggeeeeee
        ehhhggggggg
        eggggggaaaa
        egggggaaaaa
        efggggaaaaa
        effgggggaaa
        .effffggggg
        .efffeeeeee
        .eyyye.....
        .eeeee....."""), shade={"g": "f"}, tail=None,
        body=(12, 22, 11, 7), tones="fggh", belly="a", legs=(6, 18, 4, "g", "f", "y"),
        head=(17, 11, rows("""
        ..ee...........
        .egfeeeeee.....
        .efgggggggee...
        eggg@@ggggggee.
        eggg@@ggggggaae
        eggggggggfaayye
        egggggggffaaaye
        egggggggffaaaae
        .eggggggfffyyye
        ..eeggggffffee.
        ....eeeeeeee...""")), side_tail=None,
        outline="e", cut=15, mouth=(14, 11), food=LEAVES),

    "coati": dict(half=rows("""
        .ee......
        eAAe.....
        efgeeeeee
        .egffffff
        .egAAffff
        .ef@@Affg
        .ef@@Affg
        .efAAfggd
        ..effggdd
        ...effgdd
        ....efddd
        ....eecyy
        .....eeyy
        ...eeeeee
        ..eggfddd
        .eggfdddd
        .eggfdddd
        .egffdddd
        .egfffddd
        .eyffffff
        .eyyeffff
        .eyyeeeee
        .eeee...."""), shade={"g": "f"},
        tail=(23, 6, rows(".eeee ehhhe effe. effe. ehhe. effe. effe. ehhe. effe. .effe .ehhe .effe .effe .ehhe .effe effe. effe. eee..")),
        body=(12, 24, 8, 4), tones="fggg", belly="d", legs=(7, 16, 2, "f", "e", "y"),
        head=(15, 15, rows("""
        ..ee............
        .eAAe...........
        .efgeeee........
        .egggffgee......
        .egffA@@Ageee...
        .eggff@@ggdddee.
        ..egffAAggddddyy
        ...eegggggdddeye
        .....eeeeeeeee..""")), side_tail=(1, 5, rows(".eeee. ehhhhe effee. effe.. ehhe.. effe.. effe.. ehhe.. effe.. .effe. .ehhe. .effe. .effe. ..ehhe ..effe ..effe ...effe ...ehhe")),
        outline="e", cut=16, mouth=(14, 14), food=BERRY),

    "perezoso": dict(half=rows("""
        ....eeeeee
        ..eeaaaaaa
        .eaabbbbbb
        .eabcccccc
        eabccccccc
        eabfffcccc
        eabf@@fccc
        eabff@@cyy
        eabcccccyy
        eaabcccccc
        .eabcfcccc
        .eaabcffff
        ..eeaabbbb
        .eabeaabbb
        eaabeabbbb
        eaabeabbbc
        eaabeabbcc
        eaabeabbcc
        eaabeabbbc
        eaabeaabbb
        eaabeaaaab
        eaaeaaaaaa
        eiaieaaeee
        .e.eeeee.."""), shade={"b": "a", "c": "b"}, tail=None,
        body=(12, 23, 9, 5), tones="aabb", belly="b", legs=(5, 18, 4, "b", "a", "i"),
        head=(17, 14, rows("""
        ...eeeeee...
        .eeaabbbbee.
        .eabcccccce.
        eabcfffcccce
        eabcf@@fccye
        eabccf@@ccye
        eabcccccccce
        .eabccffffe.
        ..eeaabbbe..
        ....eeeeee..""")), side_tail=None,
        outline="e", cut=16, mouth=(14, 13), food=LEAVES, slow=True),

    "mono_capuchino": dict(half=rows("""
        .....yyyyy
        ...yyxxxxx
        ..yxxxxxxx
        ..yxxxxxxx
        ..yxddxxxx
        .yyddddxxd
        ydyd@@dddd
        ydyd@@dddd
        .yyddddddd
        ..yddddGzz
        ..yyddGGGG
        ...yydGHHH
        ....yyyddd
        ..yydddddd
        .yxxdddddd
        .yxxyddddx
        .yxxyxddxx
        .yxxyxxxxx
        .yxxyxxxxx
        .yxxyxxxxx
        .yddyxxxxx
        ..yyxxxxxx
        ...yxxxyyy
        ...yxxxy..
        ...ydddy..
        ...yyyyy.."""), shade={"d": "c"},
        tail=(22, 12, rows("..yyyy. .yxxxxy .yxyyxy .yxxyxy ..yy.xy ....yxy ....yxy ....yxy ...yxxy ..yxxy. yyxxy.. xxxy... yyy....")),
        body=(12, 22, 8, 4), tones="xxxz", belly=None, chest="d", legs=(6, 17, 3, "x", "y", "d"),
        head=(15, 11, rows("""
        ...yyyyyy....
        .yyxxxxxxy...
        .yxxxxxxxxy..
        yxxxxxxddddy.
        yxxdxdd@@ddy.
        yxdGddd@@dddy
        yxxddddddGGzy
        .yxxdddddGGGy
        ..yyxdddddHy.
        ....yyyyyyy..""")), side_tail=(3, 8, rows("..yyyy.. .yxxxxy. .yxyyxy. .yxxyxy. ..yyyxy. ....yxy. ....yxy. ....yxy. ....yxxy .....yxxy .....yxxy ......yxxy ......yxxxx .......yyxx")),
        outline="y", cut=18, mouth=(14, 13), food=BERRY),

    "tapir": dict(half=rows("""
        .yyy.......
        yAAAy......
        yAopyyyyyyy
        .ypoppppppp
        .yoppppppqq
        .yop@@ppppq
        .yop@@ppppq
        ..yopppppqq
        ..yopppppqq
        ...yoppppqq
        ....yopppqq
        .....yopqqq
        ..yyyyyoqqq
        .yoppppyoqx
        .yoppppyooq
        yoppppppyyy
        yoppppppppp
        yoppppppppp
        yoopppppppp
        yoooppppppp
        .yoooyooooo
        .yoooyyyyyy
        .yxxxy.....
        .yyyyy....."""), shade={"p": "o", "q": "p"}, tail=None,
        body=(12, 18, 11, 7), tones="oopp", belly="o", legs=(6, 18, 4, "p", "o", "x"),
        head=(15, 9, rows("""
        ..yy.............
        .yAAy............
        .yopyyyyy........
        .yopppppppyy.....
        yopppp@@ppppyy...
        yopppp@@ppppppyy.
        yooppppppppppqqpy
        .yoppppppppppyqpy
        .yooppppppyyyyopy
        ..yyooooyy...yyy.
        ....yyyy.........""")), side_tail=None,
        outline="y", cut=17, mouth=(14, 15), food=LEAVES),

    "okapi": dict(half=rows("""
        ......ee...
        .ee...efe..
        eddee.efe..
        eEddfeeffee
        .eEdfffffff
        ..eeeffffff
        ....edcccff
        ....ed@@ccf
        ....ed@@ccc
        ....eddcccc
        .....edcccc
        .....edxxxx
        ......exxyx
        ......exxxx
        .......eeee
        ......effff
        .....effffg
        ....efffggg
        ....efffggg
        ....efffggg
        ....effffgg
        ....eAAAeff
        ....efffeee
        ....eAAAe..
        ....efffe..
        ....eAAAe..
        ....eAAAe..
        ....exxxe..
        ....eeeee.."""), shade={"d": "c", "c": "b"}, tail=None,
        body=(11, 18, 9, 5), tones="ffgg", belly="f", neck=((17, 17), (20, 8), 6), legs=(5, 17, 3, "A", "f", "x"), stripes=True,
        head=(16, 1, rows("""
        ....e..........
        ...efe.........
        ee.efe.........
        eEdeffeee......
        .eEdfffffee....
        ..eedd@@cccee..
        ...edd@@cccxxee
        ...eddccccxxxye
        ....eddcccxxxxe
        .....eeeeeeeee.""")), side_tail=(0, 15, rows(".ee efe efe exe .e.")),
        outline="e", cut=18, mouth=(14, 14), food=LEAVES),
}
