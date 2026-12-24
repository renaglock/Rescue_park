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
        .e......
        eue.....
        eyue....
        eyuueeee
        euuuuuuu
        euvvuuuu
        euv@@uvv
        eAv@@vvv
        eAAAAAAA
        .eAAAAAy
        ..eeAAAA
        .euueAAA
        .euuuAAA
        .euuuyyA
        ..eeeeee"""), shade={"u": "t", "v": "u"},
        tail=(22, 6, rows("..eee. .eAAAe eAAAAe euAAue euuuue euuue. eeee..")),
        body=(13, 25, 6, 3), tones="tuuv", belly="A", legs=(8, 16, 2, "u", "t", "y"),
        head=(15, 16, rows("""
        ..e...e.....
        .eue.eue....
        .euueeuue...
        .euuuuuuue..
        .euuv@@vue..
        .eAvv@@vvvee
        ..eAAAAvvvyy
        ..eeAAAAAee.
        ....eeeee...""")), side_tail=(0, 21, rows("..eeee... eeAAuuee. eAAAuuuuu .eeuuuuuu ...eeeeee")),
        outline="e", cut=11, mouth=(14, 10), food=BERRY),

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
        .ee.....
        eAAe.eee
        eAuueuuu
        .euuuuuu
        euuAAuuu
        eAu@@uuA
        eAu@@AAA
        eAuuAAAy
        .eAuAAAA
        ..eeeeee
        .euuyyyy
        .euxyyyy
        .exxeyyy
        .exxxeyy
        ..eeeeee"""), shade={"u": "t"},
        tail=(22, 5, rows(".eeee. ehhhhe etttte ehhhhe etttte ehhhhe .ettte ..eee.")),
        body=(14, 25, 6, 3), tones="ttuu", belly="y", legs=(9, 17, 2, "y", "x", "y"),
        head=(16, 18, rows("""
        ..ee..ee...
        .eAAeeAAe..
        .eAuuuuue..
        eAuAAuuuue.
        euuu@@uAue.
        eAAu@@AAAee
        .eAAuuAAAyy
        ..eeAAAAAe.
        ....eeeee..""")), side_tail=(0, 21, rows("..eeeeeeee ehhtthhtth ehhtthhtth ..eeeeeeee")),
        outline="e", cut=11, mouth=(14, 8), food=LEAVES),

    "capibara": dict(half=rows("""
        ....ee.....
        ...efheeeee
        ...ehhhhhhh
        ...ehhggggg
        ...eg@@gggg
        ...eg@@gggg
        ...eggggggg
        ..eeggggfff
        .eheggggfyf
        .ehheggaaff
        .egggegaaaa
        .egggffffff
        .eggegggaaa
        .effeggaaaa
        .eyyeffffff
        .eeeeeeeeee"""), shade={"g": "f", "h": "g"}, tail=None,
        body=(12, 24, 9, 5), tones="fggh", belly="a", legs=(6, 16, 3, "g", "f", "y"),
        head=(17, 15, rows("""
        ..ee.........
        .egfeeeee....
        .efgggggee...
        eggg@@ggggee.
        eggg@@gggfaae
        eggggggggfaye
        .egggggfaaaye
        ..eegggfffye.
        ....eeeeeee..""")), side_tail=None,
        outline="e", cut=13, mouth=(14, 10), food=LEAVES),

    "coati": dict(half=rows("""
        .ee.....
        eAAe....
        eAffeeee
        .efggggg
        .egAAggg
        .ef@@fgd
        .ef@@fdd
        .eggfgdd
        ..eefgdd
        .egeefdd
        .egggedy
        .eggdeee
        .effggdd
        .effeedd
        ..eeeeee"""), shade={"g": "f"},
        tail=(22, 2, rows("...ee.. ..ehhe. ..effe. ...ehhe ...effe ...ehhe ...effe ...ehhe ..effe. .ehhe.. effe... ehe.... ee.....")),
        body=(13, 26, 6, 3), tones="fggg", belly="d", legs=(8, 16, 2, "g", "f", "y"),
        head=(15, 18, rows("""
        ..ee..........
        .eAAe.........
        .efgeeee......
        .egffAAgee....
        .egff@@fdgee..
        .egff@@dddddyy
        ..egfAAddddeye
        ...eeeeeeeee..""")), side_tail=(3, 10, rows(".eee. ehhhe effe. ehhe. effe. .ehhe .effe .ehhe .effe .ehhe .efffe ..effff ...efff ...efff ...efff")),
        outline="e", cut=12, mouth=(14, 11), food=BERRY),

    "perezoso": dict(half=rows("""
        ...eeeee
        ..eabbbb
        .eabcccc
        ebbcffcc
        ebbf@@cc
        ebbf@@cy
        ebbccccc
        .eabcfcc
        .eeabcff
        eabeabbb
        eabeabbc
        eabeabcc
        eabeaabb
        eiieaaee
        .eeeeee."""), shade={"b": "a", "c": "b"}, tail=None,
        body=(13, 26, 7, 4), tones="aabb", belly="b", legs=(7, 17, 3, "b", "a", "i"),
        head=(18, 17, rows("""
        ..eeeeee..
        .eabbbbbe.
        eabccccce.
        eabcffcce.
        eabcf@@cce
        eabff@@cye
        eabfccccce
        .eabccffe.
        ..eeeeee..""")), side_tail=None,
        outline="e", cut=11, mouth=(14, 7), food=LEAVES, slow=True),

    "mono_capuchino": dict(half=rows("""
        ...yyyyy
        ..yzzxxx
        .yzxxxxx
        .yxdddxx
        yyd@@ddd
        ydd@@ddd
        yyddddGz
        .yyddGGG
        ...yyyyy
        ..yxdddd
        .yxxxddd
        .ydyxyyy
        ..yddy..
        ..yyyy.."""), shade={"d": "c", "z": "x"},
        tail=(22, 4, rows("....yyyy. ...yxxxxy ...yxyyxy ....y.yxy ......yxy .....yxxy yyyyyxxy. xxxxxxy.. yyyyyy...")),
        body=(13, 25, 6, 3), tones="xxxzz", belly=None, chest="d", legs=(8, 16, 2, "x", "y", "d"),
        head=(15, 18, rows("""
        ...yyyyy...
        ..yxxxxxy..
        .yxxxxdddy.
        .yxxd@@ddy.
        .ydxd@@dddy
        .yxxddddGzy
        ..yxxddGGy.
        ...yyyyyy..""")), side_tail=(3, 17, rows("..yyyy. .yxxxxy .yxyyxy ..yy.xy ....yxy ....yxy ...yxxy ...yxxy ....yxxy .....yxx")),
        outline="y", cut=10, mouth=(14, 7), food=BERRY),

    "tapir": dict(half=rows("""
        ....yy....
        ...yAAy...
        ...yA9yyyy
        ....y99999
        ....y9999a
        ....y9@@9a
        ....y9@@9a
        ...yy999aa
        ..yayb99aa
        .yaaybb9aa
        .ya99yyfaa
        .y99999yaa
        .y99999yya
        .y999999yy
        .yf9999999
        .yff999999
        ..yfffffff
        ..yxxxyyyy
        ..yyyyy..."""), shade={"9": "f", "a": "9"}, tail=None,
        body=(12, 23, 10, 6), tones="f99a", belly="f", legs=(5, 16, 3, "9", "f", "x"),
        head=(17, 13, rows("""
        ..yy..........
        .yAAy.........
        .yA9yyyy......
        .y999999yy....
        y9999@@999yy..
        y9999@@99999y.
        y9b9999999aa9y
        .ybbb99999yyay
        .yybbbyyyy.yy.
        ...yyyy.......""")), side_tail=None,
        outline="y", cut=14, mouth=(14, 12), food=LEAVES),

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
        body=(11, 18, 9, 5), tones="ffgg", belly="f", neck=((17, 17), (20, 8), 6), legs=(4, 17, 3, "A", "f", "x"), stripes=True,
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
