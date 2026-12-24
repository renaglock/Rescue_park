"""Rosa, Ana y Tito, en 16×24 y con los mismos 18 cuadros que los visitantes.

El cuerpo que camina es el de un visitante recoloreado, para que todos anden igual; encima van la cabeza, la ropa y lo que
hace reconocible a cada persona. Todo se ancla a la fila más alta de la cabeza: así sube y baja con la respiración.

    python vecinos.py lamina.png    mira los dibujos sin tocar las hojas
    python vecinos.py               escribe sprites/personajes/{rosa,ana,tito}.txt
"""
import sys

import numpy as np

from lienzo import SPRITES, Canvas, preview, write_sheet

NAMES = [f"{side}_{pose}" for side in ("abajo", "arriba", "lado")
         for pose in ("quieto0", "quieto1", "camina0", "camina1", "camina2", "camina3")]


def base(look, swap):
    """Los cuadros de un visitante, con otros colores: {nombre: (lienzo, fila de arriba de la cabeza)}."""
    lines = (SPRITES / f"personajes/visitante_{look}.txt").read_text(encoding="utf-8").splitlines()
    px = np.array([list(line) for line in lines if not line.startswith("#")])
    frames = {}
    for i, name in enumerate(NAMES):
        c = Canvas(16, 24)
        c.px = px[i // 6 * 24:i // 6 * 24 + 24, i % 6 * 16:i % 6 * 16 + 16].copy()
        frames[name] = (c.recolor(swap), int(np.nonzero((c.px != ".").any(axis=1))[0][0]))
    return frames


def wear(c, row, text):
    """Pega filas de 16 desde row: '.' no pinta y '_' borra."""
    for j, line in enumerate(text.split()):
        if len(line) != 16:
            raise ValueError(f"Fila de {len(line)}: {line}")
        for x, char in enumerate(line):
            if char != ".":
                c.put(x, row + j, "." if char == "_" else char)


def dress(look, swap, parts, hair=None):
    """parts: {lado: [(filas bajo la cabeza, dibujo)]}. hair cambia colores solo en la cabeza, no en los zapatos."""
    frames = {}
    for name, (c, top) in base(look, swap).items():
        for a, b in (hair or {}).items():
            c.px[:top + 7][c.px[:top + 7] == a] = b
        for offset, text in parts[name.split("_")[0]]:
            wear(c, top + offset, text)
        # Al respirar, el borde de la ropa queda sobre el hueco entre las piernas: ahí se cierra con contorno.
        below = np.vstack([c.px[1:], np.full((1, c.w), "x")])
        c.fill((c.px != ".") & (below == "."), "x")
        frames[name] = c
    return frames


def rosa(vest="5", light="6", hat=("t", "w")):
    """Guardaparques: el gorro de lana y la trenza del prólogo, veinte años después; chaleco verde y la llave al cuello."""
    dark, bright = hat
    front = f"""
        ......xxxx......
        .....x{bright}{bright}{bright}{dark}x.....
        ....x{bright}{bright}{bright}{bright}{dark}{dark}x....
        ....xdcdcdcx....
        ....xqGGGGqx....
        ....xq....fx....
        ....xg....fx....
        ....xxg...fx...."""
    back = f"""
        ......xxxx......
        .....x{bright}{bright}{bright}{dark}x.....
        ....x{bright}{bright}{bright}{bright}{dark}{dark}x....
        ....xdcdcdcx....
        ....xqgfgffx....
        ....xfgfgffx....
        ....xxfgffxx....
        .....xxgfxx.....
        .......gf.......
        .......fq.......
        .......gf.......
        .......tt......."""
    side = f"""
        ......xxxx......
        .....x{bright}{bright}{bright}{dark}x.....
        ....x{bright}{bright}{bright}{bright}{dark}{dark}x....
        ....xcdcdcdx...."""
    return dress(2, {"l": light, "k": vest}, {
        "abajo": [(-1, front), (7, "......lkkgfx.... .......C.fq..... .........gf..... .........ttx....")],
        "arriba": [(-1, back)],
        "lado": [(-1, side), (3, "....xfqf........ ....xffq........ ....xfgf........ ....xgxx........ ....xfx......... ....xgx......... .....x..........")],
    })


def ana(hair=("x", "f"), shirt="l"):
    """Veterinaria: delantal blanco abierto sobre la polera, moño alto y el fonendo al cuello."""
    dark, light = hair
    bun = f".....x{light}{light}{dark}x...... .....x{light}{dark}{dark}x......"
    return dress(2, {"l": "A", "k": "B", "b": "l", "a": "k"}, {
        "abajo": [(-3, f"......xxx....... {bun}"), (7, f"....xAo{shirt}{shirt}oBx.... ......AooB...... ......A{shirt}qB...... ......A{shirt}{shirt}B...... ....xAA{shirt}BBBx....")],
        "arriba": [(-3, f"......xxx....... {bun}"), (7, "......oooo......"), (11, "....xAAzBBBx....")],
        "lado": [(-2, f"....xxx......... ...x{light}{light}{dark}x........ ...x{light}{dark}{dark}x........ ....xxx........."), (7, "........oo...... .........o......"), (11, "......xAAAx.....")],
    }, {"f": light, "e": dark})


def tito(shirt=("t", "w"), apron=("q", "r")):
    """Almacenero: boina, bigote blanco, camisa roja, delantal y la panza de quien prueba todo lo que vende."""
    dark, light = shirt
    shade, cloth = apron
    beret = "......xx........ ....xxggxxx..... ...xgggggffx.... ....xxffffxx...."
    return dress(2, {"l": light, "k": dark, "b": "p", "a": "o"}, {
        "abajo": [(-1, beret), (5, "....xAAHHABx.... .....xAABBx....."),
                  (7, f"....x{light}{cloth}{light}{light}{cloth}{dark}x.... ...xG{light}{cloth}{cloth}{cloth}{shade}{dark}Hx... ...xG{cloth}{cloth}{cloth}{cloth}{cloth}{shade}Hx... ...xx{cloth}{cloth}{cloth}{cloth}{cloth}{shade}xx... ....x{cloth}{cloth}{cloth}{cloth}{shade}{shade}x....")],
        "arriba": [(-1, beret), (4, ".....BAABA...... ....xGBABBHx...."), (9, f".....{cloth}{cloth}{shade}{cloth}{shade}{shade}..... .......{shade}{cloth}.......")],
        "lado": [(-1, beret), (4, "......H........."), (5, "........AAAx.... ......x.AAx....."), (8, f".........{cloth}{shade}x.... .........{cloth}{shade}x.... .........{cloth}{shade}x.... .........{shade}x.....")],
    }, {"f": "A", "e": "B"})


ALL = {"rosa": rosa(), "ana": ana(), "tito": tito()}

if __name__ == "__main__":
    if len(sys.argv) > 1:
        options = [rosa(), rosa("f", "g"), rosa("9", "a", ("k", "l")), ana(), ana(("f", "g")), ana(("e", "f"), "E"), tito(), tito(("j", "k")), tito(("4", "5"))]
        show = ["abajo_quieto0", "abajo_camina1", "arriba_quieto0", "lado_quieto0", "lado_camina0", "lado_camina2"]
        preview([o[n] for o in options for n in show], sys.argv[1], scale=6, columns=18)
    else:
        for person, frames in ALL.items():
            write_sheet(f"personajes/{person}", frames, columns=6, note="la dibuja dibujar/vecinos.py")
