"""La flecha que muestra a dónde ir el primer día. Uso: python flecha.py [vista.png]"""
import sys

from lienzo import from_text, preview, write_sheet


def arrow():
    """Apunta hacia abajo; el juego la gira en cuartos de vuelta, así que es simétrica."""
    return from_text("""
        ...yyyyyy...
        ...yCAACy...
        ...yCCCDy...
        ...yCCCDy...
        yyyyCCCDyyyy
        yCACCCCCCCDy
        .yCCCCCCCDy.
        ..yCCCCCDy..
        ...yCCCDy...
        ....yCDy....
        .....yy.....
""", 16, 16)


if __name__ == "__main__":
    write_sheet("efectos/flecha", {"flecha": arrow()}, pivot="centro")
    if len(sys.argv) > 1:
        preview([arrow()], sys.argv[1], 10, 1)
