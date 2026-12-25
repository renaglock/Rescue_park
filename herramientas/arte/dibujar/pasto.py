"""El pasto del parque y del bosque: una textura de 32×32 casillas que se repite sin costura, con manchas claras y oscuras como
docs/maquetas/arte/parque3.png. Encima va el suelo gastado de los recintos, transparente, en casillas sueltas.
Uso: python pasto.py [vista.png]"""
import sys

import numpy as np

from lienzo import Canvas, to_image, write_sheet

SIZE = 512


def noise(rng, scale):
    """Ruido suave que da la vuelta por los bordes, entre 0 y 1 según cuántos píxeles quedan por debajo."""
    f = np.fft.fftfreq(SIZE)
    blur = np.exp(-((f[:, None] ** 2 + f[None, :] ** 2) * (scale * np.pi) ** 2))
    field = np.fft.ifft2(np.fft.fft2(rng.standard_normal((SIZE, SIZE))) * blur).real
    return field.ravel().argsort().argsort().reshape(SIZE, SIZE) / (SIZE * SIZE)


def patches(c, field, above, tone, dither):
    """Pinta lo que pasa de ese nivel, con una trama de tablero en el borde."""
    checker = (c.xx + c.yy) % 2 == 0
    c.fill((field > above - dither) & checker, tone)
    c.fill(field > above, tone)


def scatter(rng, step):
    """Puntos repartidos sin filas ni huecos: uno al azar por cuadrado de ese lado."""
    for y in range(0, SIZE, step):
        for x in range(0, SIZE, step):
            yield x + int(rng.integers(0, step)), y + int(rng.integers(0, step))


def stamp(c, x, y, rows):
    for j, row in enumerate(rows):
        for i, char in enumerate(row):
            if char != ".":
                c.px[(y + j) % SIZE, (x + i) % SIZE] = char


def grass():
    rng = np.random.default_rng(24)
    c = Canvas(SIZE, SIZE)
    c.fill(np.ones((SIZE, SIZE), bool), "2")
    # Las formas grandes con un poco de ruido chico: bordes irregulares, no óvalos.
    light = noise(rng, 26) + 0.16 * noise(rng, 9)
    dark = noise(rng, 17) + 0.14 * noise(rng, 7)
    patches(c, light, 0.87, "3", 0.05)
    # Lejos de lo claro, pero alejándose de a poco: un corte seco dejaría bordes rectos.
    patches(c, dark - 0.9 * np.clip(light - 0.56, 0, 1), 1.02, "6", 0.04)
    for x, y in scatter(rng, 11):
        tone = c.px[y % SIZE, x % SIZE]
        kind = rng.integers(0, 4)
        if tone == "2":
            stamp(c, x, y, ((".3.", "333", ".6.") if kind < 2 else ("3.3", ".6.") if kind == 2 else ("6.", ".6")))
        elif tone == "3":
            stamp(c, x, y, ((".8.", "8.8", ".2.") if kind < 2 else ("2.2", ".2.")))
        else:
            stamp(c, x, y, ("2.2", ".2."))
    for x, y in scatter(rng, 46):
        petal, heart = (("E", "K"), ("F", "L"), ("A", "C"), ("C", "D"))[rng.integers(0, 4)]
        # Un ramito: una flor abierta, otra más chica y las hojas entre medio.
        stamp(c, x, y, (f".{petal}...", f"{petal}{heart}{petal}.{petal}", f".{petal}5{petal}{heart}", f"..6.5", f".{petal}6..")[:rng.integers(3, 6)])
    for x, y in scatter(rng, 104):
        stamp(c, x, y, ("rq", "qp") if rng.integers(0, 3) else (".w.", "wAw", ".d."))
    # Esta flor quedaba justo detrás del sol de la reja vieja (6, -3) y se leía como parte de ella.
    c.rect(320, 308, 324, 312, "2")
    return c


def worn(rng, dots, clump):
    """Una casilla de recinto: tierra que asoma entre el pasto. clump: además, un manchón pisado."""
    c = Canvas(16, 16)
    if clump:
        x, y = rng.integers(6, 10, 2)
        inside = c.ell(x, y, 5.4, 3.6)
        c.fill(inside & ((c.xx + c.yy) % 2 == 0), "b"), c.fill(c.ell(x, y, 3.6, 2.2), "b")
        c.put(x - 1, y, "c"), c.put(x + 1, y - 1, "c"), c.put(x + 2, y + 1, "a")
    for _ in range(dots):
        x, y = rng.integers(0, 15, 2)
        c.put(x, y, "b"), c.put(x + int(rng.integers(0, 2)), y, "a" if rng.integers(0, 4) == 0 else "b")
    return c


def worn_tiles():
    """La mayoría casi limpias y dos con manchón: repartidas al azar no forman filas."""
    rng = np.random.default_rng(7)
    return {f"gastado{i}": worn(rng, dots, i >= 6) for i, dots in enumerate((3, 5, 7, 9, 11, 13, 5, 7))}


if __name__ == "__main__":
    ground = grass()
    write_sheet("tiles/pasto", {"pasto": ground}, pivot="centro", note="Se repite sin costura cada 32 casillas.")
    write_sheet("tiles/gastado", worn_tiles(), pivot="centro", note="Va encima del pasto, en los recintos.")
    if len(sys.argv) > 1:
        to_image(ground, 2).save(sys.argv[1])
