"""Las crías de las 16 especies, en 16×16: la mitad del alto del adulto y la cabeza más grande.

half: la mitad izquierda del frente; tail: cola detrás (columna, fila, dibujo). side: el cuerpo de lado, sin patas.
legs: patas trasera y delantera (columnas del dibujo), su alto y su color por dentro ('' si son de 2 px, puro contorno).
cut: la fila que se aplasta al respirar; si falta, la tercera desde abajo.
"""


def rows(text):
    return text.split()


CUBS = {
    "copito": dict(cut=3, half=rows(".zz. zEz. zAzz zAAA z@AA zAAE .zBA .zzz"), outline="z", lid="B",
        side=rows(".....zz.. ....zEAz. .zzzzAzz. zAAAAA@Az zBAAAAAAE .zBBAABz."), legs=(1, 6, 1, "")),
    "erizo": dict(cut=2, half=rows("..eee .egif egeee ed@dd efddy .eedd ..eee"), outline="e", lid="a",
        side=rows("...eeee.... ..egifgee.. .egfigfgdee .efgfgfd@dy ..eeeeeddee"), legs=(3, 7, 1, "")),
    "ardilla": dict(cut=2, half=rows(".e.. egee ehhh e@hh eddy .edd .ehd .eee"), outline="e", lid="f",
        tail=(11, 2, rows(".ee. ehhe ehge .ege .ege .ee.")),
        side=rows(".ee....e.. ehhe.eehe. ehge.ehhhe .egeeh@hhy .eggghhdde ..eghhhde. ..eeggge.."), legs=(2, 6, 1, "")),
    "tortuga": dict(cut=2, half=rows("..444 .4565 .4666 44444 .43@3 .4333 .4444"), outline="4", lid="1",
        side=rows("..4444.... .465664... 4566466444 44444443@4 .433333334"), legs=(1, 6, 1, "")),
    "mapache": dict(half=rows("xx... xAxxx xqqqA xAAqq xy@yA .xAAy .xxxx .xqrr .xqrr .xyxx"), outline="x", lid="x", eye="A",
        side=rows("......x.x. x....xAxAx xqx..xqqqx xyqxxxyy@yx .xqqqqxAAAy ..xqqqqxxx. ..xprrpx..."), legs=(2, 6, 1, "")),
    "zorro": dict(half=rows(".e.... eue... euueee euuuuu euvvuu ev@vvv eAAAAA .eAAAy ..eeAA ..euAA ..euvA ..eyey ..eeee"), outline="e", lid="t",
        side=rows("......e..e.. .....eueeue. .....euuuuue ee...euuv@vue eAue.eAAvvvAy .euueeeAAAee. ..euuuuuee.. ..euuuuue... ..eeAAAee..."), legs=(2, 6, 2, "y")),
    "ciervo": dict(half=rows("ee.eee eceggg .eeggg ..e@gg ..eggc ..eecy ...egc ..egAg ..eggg ..egAg ..ege. ..eye. ..eee."), outline="e", lid="f",
        side=rows("......ee.ee.. ......eceege. ......egg@gge .......eggccy .eeeeeeggeee. egAgAgAgge... egggAgggge... .eeggggee...."), legs=(1, 6, 4, "g")),
    "panda_rojo": dict(half=rows(".ee... eAAeee eAuuuu euuuuu eA@uuA eAuAAA .eAAAy ..eeee .euuyy .euyyy .eyyyy ..eeee"), outline="e", lid="t",
        side=rows("......ee.ee.. .....eAAeAAe. eeee.euuuuue. ehthheAAu@Aue .etthheAuAAAy ..eeuueeAAee. ...euuuueee.. ...eyyyyye..."), legs=(3, 7, 2, "y")),
    "capibara": dict(half=rows(".ee... egfeee ehhhgg eg@ggg eggfaa eggfay .eegff .egeee .ehhgg .efggg .eyeee"), outline="e", lid="f",
        side=rows("......ee..... .....egfeee.. .....egg@ggge .eeeeegggggay ehhhgegggffay egggggeeggee. egggggggge... .effgggge...."), legs=(1, 6, 2, "g")),
    "coati": dict(half=rows("ee... eAeee egfff eA@fg .effd ..edd ..edy .eeee .egdd .egdd .eyee"), outline="e", lid="g",
        tail=(11, 3, rows("ee. ehe efe ehe efe ehe efe ee.")),
        side=rows("ee......e...... ehe....eAeee... efe....egA@gee. .ehe...egfggddy .efeeeeeefgddee ..eggggggeee... ..effgggge....."), legs=(2, 7, 2, "f")),
    "perezoso": dict(half=rows("..eeee .eabbb eabccc eff@cc eacccy eabccc .eabff .eeaab eabeab eabebb eaieaa .eeeee"), outline="e", lid="f",
        side=rows("......eeeee.. .....eabbbbe. .eeeeabcccce. eabbbeaff@cye eabbbbeacccce eaabbbbeeeee. .eaabbbae...."), legs=(1, 6, 2, "b")),
    "mono_capuchino": dict(half=rows(".yyyy yxxxx yxdxx yd@dd yyddd .ydGz ..yyd .yxdd .yxxd .yxxx .ydyy .yyyy"), outline="y", lid="H",
        tail=(11, 6, rows("yyy. yxxy .yxy yxxy yyy.")),
        side=rows(".yy....yyyy.. yxxy..yxxxxy. yyxy..yxdd@dy ..yxy.yxdddGy ..yxyyyydddy. ...yxxxxxyy.. ...yxxxxxy..."), legs=(3, 7, 2, "x")),
    "tapir": dict(half=rows("ee.... eAfeee effAff ef@fff effAfg .efffg ..effg .eeeeg .efAff effAff .eyeee"), outline="e", lid="g",
        side=rows("......ee...... .....eAfeee... .eeeeeff@ffee. eAfAfefffffffe effAfAeeffeege eAfAfffffe.ee. .effAfAfe..... ..eeeeee......"), legs=(1, 6, 2, "f")),
    "okapi": dict(half=rows("ee.... eEeeee .eefff ..e@cf ..edcc ...exx ...eex ..efff ..effg ..eAfe ..efe. ..eAe. ..eee."), outline="e", lid="b",
        side=rows(".......e..... .....eeffee.. .....eEff@cee .......efcccx .......effcxx .eeeeeefffeee efffgggfffe.. eAffffffffe.. .eAffeefffe.."), legs=(1, 8, 3, "A")),
    "tucan": dict(cut=1, half=rows("..yyy .yxxx yl@lC yxAvv yxAAv yxxxx .yxxx ..zz."), outline="y", lid="k",
        side=rows("..yyyy.... .yxxlyyyy. .yxl@CCCvy yxxAAvvyty yxxAAyy.yy .yxxxxyy.. ..yyyyyy.."), legs=(2, 6, 1, "")),
    "guacamayo": dict(cut=5, half=rows("..eee .ewww eA@Ay eAAAy ewwwy eCwww elCww .ekww ..eee"), outline="e", lid="p",
        side=rows("...eeee... ..ewwwwee. ..ewA@Ayye ..ewAAAye. .eCwwwwe.. .elCwwwe.. .eklwwe... eke.ee...."), legs=(3, 5, 1, "")),
}
