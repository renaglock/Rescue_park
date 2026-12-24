"""La basura que dejan los visitantes en los caminos y las burbujas con lo que les gustó o les faltó.

    python visitantes.py lamina.png   mira los dibujos sin tocar las hojas
    python visitantes.py              escribe sprites/efectos/{basura,visitantes}.txt
"""
import sys

from lienzo import Canvas, from_text, preview, write_sheet

# Chica, clara y con contorno: se tiene que ver sobre la tierra y sobre la piedra. Va parada en el suelo, como en el bosque.
LITTER = {
    # Un vaso de papel tirado, con su bombilla
    "vaso": """
        .......w..
        ......w...
        .xxxxwx...
        xAAuuAAx..
        xBAuuABAx.
        xBBuuBBAx.
        .xxxxxxx..""",
    # Una lata aplastada
    "lata": """
        ..oooo..
        .orrrqo.
        .xwwwtx.
        .xwAwtx.
        .xwwttx.
        .oqqqpo.
        ..oooo..""",
    # Un papel arrugado
    "papel": """
        ...xxx...
        ..xAABxx.
        .xAABAABx
        xAABAABBx
        xBAAABABx
        .xBBABBx.
        ..xxxxx..""",
    # Una bolsa de papas fritas abierta
    "envoltorio": """
        .xDxDxDx.
        .xCCCCDx.
        xCCwwCDx.
        xCwAAwDx.
        xCCwwDDx.
        .xCCDDDx.
        .xDxDxDx.""",
}

BUBBLE = """
    ..xxxxxxxxxxxx..
    .xAAAAAAAAAAAAx.
    xAAAAAAAAAAAAAAx
    xAAAAAAAAAAAAAAx
    xAAAAAAAAAAAAAAx
    xAAAAAAAAAAAAAAx
    xAAAAAAAAAAAAAAx
    xAAAAAAAAAAAAAAx
    xAAAAAAAAAAAAAAx
    xAAAAAAAAAAAAABx
    .xBAAAAAAAAAABx.
    ..xxxxxAAxxxxx..
    ......xAAx......
    .......xx......."""

ICONS = {
    # Una huella: los animales
    "animales": """
        .ff..ff.
        .ff..ff.
        f......f
        ff.ff.ff
        ..ffff..
        .ffffff.
        .ffffff.
        ..f..f..""",
    "asiento": """
        ghhhhhhg
        ........
        ghhhhhhg
        g......g
        eeeeeeee
        ghhhhhhg
        e......e
        e......e""",
    # Una sopaipilla en su papel
    "comida": """
        ..DDDD..
        .DiCCiD.
        DiCCwCiD
        DCwCCCCD
        rDCCCCDr
        rrDDDDrr
        .rAAAAr.
        ..rrrr..""",
    # Un rollo de papel
    "bano": """
        .jjjjj..
        jnnnnnj.
        jnjjnnjj
        jnjjnnnj
        jnnnnnnj
        .jjjnnnj
        ...jnnnj
        ...jjjjj""",
    # Una bolsa de la tienda
    "tienda": """
        ..4444..
        .4....4.
        55555555
        57777765
        57788765
        57788765
        57777765
        55555555""",
    # La vista desde el mirador
    "vista": """
        ......CC
        ...k..CC
        ..klk...
        ..lllk..
        .klllmk5
        55lmm556
        56555665
        66666666""",
    "basurero": """
        ...oo...
        oooooooo
        oqqqqqpo
        .oqoqpo.
        .oqoqpo.
        .oqoqpo.
        .oqoqpo.
        ..oooo..""",
}

# Abajo a la derecha: si le gustó o si le faltó
HEART = """
    .w.w.
    wEwww
    wwwww
    .www.
    ..w.."""
CROSS = """
    w...w
    ww.ww
    .www.
    ww.ww
    w...w"""


def bubble(icon, mark):
    c = from_text(BUBBLE, 16, 16)
    c.stamp(1, 4, ICONS[icon])
    c.stamp(10, 6, mark)
    return c


LIKES = ["animales", "asiento", "comida", "bano", "tienda", "vista"]
MISSES = ["animales", "asiento", "comida", "bano", "basurero"]


def main():
    litter = {name: from_text(art, 16, 16) for name, art in LITTER.items()}
    bubbles = {f"gusta_{n}": bubble(n, HEART) for n in LIKES}
    bubbles.update({f"falta_{n}": bubble(n, CROSS) for n in MISSES})
    if len(sys.argv) > 1:
        path = Canvas(80, 16)
        path.rect(0, 0, 79, 15, "a")
        for i, c in enumerate(litter.values()):
            path.paste(c, i * 18, 0)
        preview([path, *litter.values(), *bubbles.values()], sys.argv[1], 8, 6)
        return
    write_sheet("efectos/basura", litter)
    write_sheet("efectos/visitantes", bubbles, 6, "centro")


main()
