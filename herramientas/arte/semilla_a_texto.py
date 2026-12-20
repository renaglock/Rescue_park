"""Convierte la semilla de sprites (PNG) en mapas de texto y escribe la paleta del juego.

Uso: python semilla_a_texto.py            (desde cualquier carpeta)

- herramientas/arte/paleta.png: 48 colores, un píxel por color.
- herramientas/arte/paleta.json: la misma paleta para Pixelorama 1.x.
- herramientas/arte/sprites/paleta.txt: el carácter de cada color ('.' es transparente).
- herramientas/arte/sprites/<carpeta>/<hoja>.txt: un carácter por píxel, con la cabecera de la hoja (tamaño de cuadro,
  columnas, pivote y nombres de los cuadros). Cada píxel va al color más cercano de la paleta.

Después de esto la semilla ya no hace falta: los mapas de texto mandan, y el generador de Unity (Rescue Ranch/Generar arte)
los convierte en sprites. Solo vuelve a correr este script si cambia la semilla, porque pisa los mapas de texto.
"""
import json
import sys
from pathlib import Path

from PIL import Image

ARTE = Path(__file__).resolve().parent
SEMILLA = ARTE / "semilla"
SPRITES = ARTE / "sprites"
CHARS = "0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKL"
TRANSPARENT = "."


def palette():
    image = Image.open(SEMILLA / "paleta_semilla.png").convert("RGBA")
    colors = [image.getpixel((x, 0))[:3] for x in range(image.width)]
    if len(colors) > len(CHARS):
        sys.exit(f"La paleta tiene {len(colors)} colores y solo hay {len(CHARS)} caracteres")
    return colors


def nearest(rgb, colors, cache):
    if rgb not in cache:
        cache[rgb] = min(range(len(colors)), key=lambda i: sum((a - b) ** 2 for a, b in zip(rgb, colors[i])))
    return cache[rgb]


def to_text(image, colors, cache, box=None):
    image = image.convert("RGBA")
    if box:
        image = image.crop(box)
    rows = []
    for y in range(image.height):
        row = []
        for x in range(image.width):
            r, g, b, a = image.getpixel((x, y))
            row.append(TRANSPARENT if a < 128 else CHARS[nearest((r, g, b), colors, cache)])
        rows.append("".join(row))
    return rows


def write_sheet(name, rows, width, height, columns, pivot, frames, note):
    path = SPRITES / f"{name}.txt"
    path.parent.mkdir(parents=True, exist_ok=True)
    header = [
        f"# hoja: {name}",
        f"# cuadro: {width}x{height}",
        f"# columnas: {columns}",
        f"# pivote: {pivot}",
        "# cuadros: " + " ".join(f or "-" for f in frames),
    ]
    if note:
        header.append(f"# nota: {note}")
    path.write_text("\n".join(header + rows) + "\n", encoding="utf-8", newline="\n")


def main():
    colors = palette()
    SPRITES.mkdir(exist_ok=True)
    strip = Image.new("RGBA", (len(colors), 1))
    for i, c in enumerate(colors):
        strip.putpixel((i, 0), c + (255,))
    strip.save(ARTE / "paleta.png")
    pixelorama = {
        "comment": "Rescue Ranch: la paleta del juego (48 colores)",
        "colors": [{"color": f"({r / 255:.4f}, {g / 255:.4f}, {b / 255:.4f}, 1)", "index": i} for i, (r, g, b) in enumerate(colors)],
        "width": 8,
        "height": (len(colors) + 7) // 8,
    }
    (ARTE / "paleta.json").write_text(json.dumps(pixelorama, indent=1), encoding="utf-8", newline="\n")
    (SPRITES / "paleta.txt").write_text(
        "# Un carácter por color de la paleta; '.' es transparente.\n"
        + "".join(f"{CHARS[i]} #{r:02x}{g:02x}{b:02x}\n" for i, (r, g, b) in enumerate(colors)),
        encoding="utf-8", newline="\n")

    cache = {}
    for sheet in json.loads((SEMILLA / "semilla.json").read_text(encoding="utf-8")):
        source = Image.open(SEMILLA / sheet["archivo"])
        name = sheet["archivo"].removesuffix(".png")
        pivot = "abajo" if sheet.get("pivote", "").startswith("abajo") else "centro"
        if "cuadros" in sheet and sheet["cuadros"] and isinstance(sheet["cuadros"][0], dict):
            # Hojas con cuadros de distinto tamaño (las sombras): una hoja por cuadro.
            for frame in sheet["cuadros"]:
                box = (frame["x"], 0, frame["x"] + frame["ancho"], frame["alto"])
                rows = to_text(source, colors, cache, box)
                write_sheet(f"{Path(name).parent.as_posix()}/{frame['nombre']}", rows, frame["ancho"], frame["alto"], 1, pivot, [frame["nombre"]],
                            sheet.get("notas", ""))
            continue
        rows = to_text(source, colors, cache)
        write_sheet(name, rows, sheet["ancho_cuadro"], sheet["alto_cuadro"], sheet["columnas"], pivot, sheet["cuadros"], sheet.get("notas", ""))
    off = [rgb for rgb, i in cache.items() if rgb != colors[i]]
    print(f"Listo: {len(list(SPRITES.rglob('*.txt'))) - 1} hojas; {len(off)} colores de la semilla fuera de la paleta (ajustados al más cercano)")


if __name__ == "__main__":
    main()
