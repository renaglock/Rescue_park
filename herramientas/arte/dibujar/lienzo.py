"""Lienzo para dibujar sprites con los caracteres de la paleta (sprites/paleta.txt) y escribir los mapas de texto.

Todo se dibuja en caracteres, no en colores: así ningún píxel puede salirse de la paleta. '.' es transparente.
"""
from pathlib import Path

import numpy as np
from PIL import Image

ARTE = Path(__file__).resolve().parent.parent
SPRITES = ARTE / "sprites"


def load_palette():
    colors = {}
    for line in (SPRITES / "paleta.txt").read_text(encoding="utf-8").splitlines():
        if line and not line.startswith("#"):
            char, color = line.split(" ")
            colors[char] = tuple(int(color[i:i + 2], 16) for i in (1, 3, 5))
    return colors


PALETTE = load_palette()


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.px = np.full((h, w), ".", dtype="<U1")
        self.yy, self.xx = np.mgrid[0:h, 0:w]

    def put(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[y, x] = c

    def rect(self, x0, y0, x1, y1, c):
        """Rectángulo lleno, con las dos esquinas incluidas."""
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.put(x, y, c)

    def frame(self, x0, y0, x1, y1, c):
        for x in range(x0, x1 + 1):
            self.put(x, y0, c), self.put(x, y1, c)
        for y in range(y0, y1 + 1):
            self.put(x0, y, c), self.put(x1, y, c)

    def ell(self, cx, cy, rx, ry):
        return ((self.xx - cx) / rx) ** 2 + ((self.yy - cy) / ry) ** 2 <= 1

    def fill(self, mask, c):
        self.px[mask] = c

    @staticmethod
    def edge(mask):
        """Los píxeles de la máscara que tocan el exterior (arriba, abajo o a los lados)."""
        p = np.pad(mask, 1)
        inner = p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:]
        return mask & ~inner

    def blob(self, mask, tones, outline):
        """Volumen con la luz de arriba a la izquierda: tones va de oscuro a claro."""
        ys, xs = np.nonzero(mask)
        cy, cx = ys.mean(), xs.mean()
        ry, rx = max(1, (ys.max() - ys.min()) / 2 + 0.5), max(1, (xs.max() - xs.min()) / 2 + 0.5)
        light = (-((self.xx - cx) / rx + (self.yy - cy) / ry) * 0.55 + 1) / 2
        index = np.clip((light * len(tones)).astype(int), 0, len(tones) - 1)
        for i, tone in enumerate(tones):
            self.fill(mask & (index == i), tone)
        if outline:
            self.fill(self.edge(mask), outline)

    def stamp(self, x, y, text):
        """Pega un dibujo escrito como texto: un carácter por píxel, '.' no pinta."""
        for j, row in enumerate(text.strip("\n").split("\n")):
            for i, c in enumerate(row.strip()):
                if c != ".":
                    self.put(x + i, y + j, c)

    def paste(self, other, x, y):
        for j in range(other.h):
            for i in range(other.w):
                if other.px[j, i] != ".":
                    self.put(x + i, y + j, other.px[j, i])

    def mirrored(self):
        copy = Canvas(self.w, self.h)
        copy.px = self.px[:, ::-1].copy()
        return copy

    def recolor(self, swap):
        copy = Canvas(self.w, self.h)
        copy.px = self.px.copy()
        for a, b in swap.items():
            copy.px[self.px == a] = b
        return copy


def from_text(text, w=None, h=None):
    """Un lienzo desde un dibujo en texto; con w y h, centrado y apoyado abajo."""
    rows = [r.strip() for r in text.strip("\n").split("\n")]
    width = max(len(r) for r in rows)
    if any(len(r) != width for r in rows):
        raise ValueError("Filas de distinto ancho: " + " ".join(f"{i}:{len(r)}" for i, r in enumerate(rows) if len(r) != width))
    canvas = Canvas(w or width, h or len(rows))
    canvas.stamp((canvas.w - width) // 2, canvas.h - len(rows), "\n".join(rows))
    return canvas


def write_sheet(name, frames, columns=None, pivot="abajo", note=""):
    """Escribe la hoja sprites/<name>.txt con los cuadros {nombre: lienzo}, todos del mismo tamaño."""
    names, canvases = list(frames), list(frames.values())
    w, h = canvases[0].w, canvases[0].h
    if any((c.w, c.h) != (w, h) for c in canvases):
        raise ValueError(f"{name}: hay cuadros de distinto tamaño")
    columns = columns or len(names)
    rows = (len(names) + columns - 1) // columns
    sheet = Canvas(w * columns, h * rows)
    for i, canvas in enumerate(canvases):
        sheet.paste(canvas, i % columns * w, i // columns * h)
    unknown = {c for c in sheet.px.flat if c != "." and c not in PALETTE}
    if unknown:
        raise ValueError(f"{name}: caracteres fuera de la paleta: {unknown}")
    header = [f"# hoja: {name}", f"# cuadro: {w}x{h}", f"# columnas: {columns}", f"# pivote: {pivot}", "# cuadros: " + " ".join(names)]
    if note:
        header.append(f"# nota: {note}")
    path = SPRITES / f"{name}.txt"
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text("\n".join(header + ["".join(r) for r in sheet.px]) + "\n", encoding="utf-8", newline="\n")


def to_image(canvas, scale=1, background="2"):
    image = Image.new("RGB", (canvas.w, canvas.h), PALETTE[background])
    for y in range(canvas.h):
        for x in range(canvas.w):
            if canvas.px[y, x] != ".":
                image.putpixel((x, y), PALETTE[canvas.px[y, x]])
    return image.resize((canvas.w * scale, canvas.h * scale), Image.NEAREST)


def preview(canvases, path, scale=6, columns=6, gap=4):
    """Una lámina para mirar los dibujos sobre pasto antes de generar el arte en Unity."""
    images = [to_image(c, scale) for c in canvases]
    rows = [images[i:i + columns] for i in range(0, len(images), columns)]
    width = max(sum(im.width + gap for im in row) for row in rows)
    height = sum(max(im.height for im in row) + gap for row in rows)
    board = Image.new("RGB", (width, height), (40, 44, 52))
    y = 0
    for row in rows:
        x, tallest = 0, max(im.height for im in row)
        for im in row:
            board.paste(im, (x, y + tallest - im.height))
            x += im.width + gap
        y += tallest + gap
    board.save(path)
