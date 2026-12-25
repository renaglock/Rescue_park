"""La basura que dejan los visitantes en los caminos y las burbujas con lo que les gustó o les faltó.

    python visitantes.py lamina.png   mira los dibujos sin tocar las hojas
    python visitantes.py              escribe sprites/efectos/{basura,visitantes}.txt
"""
import sys

from lienzo import Canvas, from_text, preview, write_sheet

# Chica, clara y con contorno: se tiene que ver sobre la tierra y sobre la piedra. Va parada en el suelo, como en el bosque.
LITTER = {
    # Un vaso de papel parado, con su tapa y su bombilla
    "vaso": """
        ....ww.
        ....w..
        xxxxwxx
        xBBBBBx
        .xAABx.
        .xwwtx.
        .xwwtx.
        .xAABx.
        ..xxx..""",
    # Una lata abierta, con su franja blanca
    "lata": """
        .oooo.
        orooqo
        oqqqpo
        xwwwtx
        xAAwtx
        xwwAAx
        xwwttx
        oqqqpo
        .oooo.""",
    # Una hoja con dos líneas de texto, tirada de lado
    "papel": """
        ...xxxxxxx
        ..xAAAAAAx
        ..xAqqqqAx
        .xAAAAAAx.
        .xAqqqABx.
        xAAAAABBx.
        xAAAAxBx..
        xxxxxxx...""",
    # Un envoltorio de dulce tirado: las puntas en zigzag y una franja cruzada
    "envoltorio": """
        xx........xx
        xCxxxxxxxxCx
        .xCCCwwtCDx.
        xCCCwwtCCDDx
        .xCwwtCCDDx.
        xDxxxxxxxxDx
        xx........xx""",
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
        hhhhhhhg
        eeeeeeee
        hhhhhhhg
        .e....e.
        hhhhhhhg
        eeeeeeee
        .e....e.
        .e....e.""",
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
    # Las dos figuras del letrero del baño
    "bano": """
        .kk..KK.
        .kk..KK.
        ........
        kkkk.KK.
        kkkk.KK.
        .kk.KKKK
        .kk.KKKK
        .kk..KK.""",
    # Una bolsa de la tienda
    "tienda": """
        ..hhhh..
        .h....h.
        55555555
        5AA77AA5
        5AAAAAA5
        57AAAA75
        577AA765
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
    ww.ww
    .www.
    ..w..
    .www.
    ww.ww"""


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
