# Semilla de sprites

Sprites sueltos con transparencia, hechos con el mismo estilo que `docs/maquetas/arte/parque3.png`: los mismos colores, contornos y sombreado. Los hizo Claude el 20 de diciembre con los scripts de `fuente/`, para que la tarea 4 de `docs/tandas/2026-12-20-3.md` no parta de cero. `vista_previa.png` los muestra juntos en una escena de 320×180 a ×4.

## Paleta

- Todo está ajustado a `paleta_semilla.png`: 48 colores, un píxel por color, sacados de las rampas de `herramientas/arte/referencia/art_head.py`.
- La misma paleta va como `paleta_semilla.gpl` (formato GIMP), que Pixelorama importa.
- Sirve directamente como la paleta de la tarea 6 de `2026-12-20-2.md`. Si hace falta un color nuevo, cambia uno que no se use, para no pasar de 48.
- Los PNG no tienen píxeles semitransparentes.

## Hojas

`semilla.json` trae cada hoja con su tamaño de cuadro, columnas, nombres de cuadros y pivote. En resumen:

| Archivo | Cuadro | Contenido |
| --- | --- | --- |
| `personajes/jugador.png` | 16×24 | 3 filas (abajo, arriba y de lado mirando a la derecha) × 6 columnas (quieto 0-1 y caminar 0-3). La izquierda es el espejo del lado |
| `personajes/jugador_cuerpo.png`, `_ropa.png`, `_pelo.png` | 16×24 | Las capas del mismo jugador, como pide el GDD para los cosméticos. Apiladas en ese orden dan `jugador.png` |
| `personajes/visitante_1.png` a `_4.png` | 16×24 | Los mismos cuadros, con los colores de los visitantes del mockup |
| `animales/copito.png` | 16×16 | Fila 1, de frente: quieto 0-1, come 0-1 y feliz 0-1. Fila 2, de lado: salto 0-3. En "feliz 0" y en el salto el cuerpo ya va levantado: la sombra se queda en el suelo |
| `animales/erizo_tortuga.png` | 16×16 | Un cuadro de cada uno, del mockup |
| `tiles/suelo.png` | 16×16 | Pasto 0-3, pasto con flores 0-1, pasto gastado (suelo de recinto) y tierra. Todos los bordes son del mismo verde, así que cualquier pasto calza con cualquier otro |
| `tiles/camino.png` | 16×16 | Camino de tierra para autotile: conjunto "blob" de 47 tiles. `tiles/blob.json` explica la máscara y el orden |
| `tiles/agua_0.png` a `_2.png` | 16×16 | Estanque, con el mismo conjunto de 47, en 3 cuadros de animación |
| `tiles/camino_centro.png`, `tiles/agua_centro_*.png` | 16×16 | Variantes para elegir al azar en la casilla rodeada por todos lados (máscara 255), para que no se note la repetición |
| `tiles/cerca.png` | 16×16 | Cerca por casilla, 16 conexiones (índice N=1, E=2, S=4, O=8). Sirve para la cerca decorativa y para los recintos |
| `objetos/objetos.png` | 16×16 | Comedero (lleno y vacío), bebedero (lleno y vacío), cama de paja, arbusto con bayas, arbusto, tierra blanda, roca para asolearse, basurero, cartel, 4 flores y las puertas del recinto (horizontal y vertical, cerrada y abierta) |
| `objetos/arbol.png` | 32×32 | Árbol y árbol frutal |
| `objetos/banca.png` | 32×16 | Banca, de 2×1 casillas |
| `objetos/farol.png` | 16×32 | Apagado y encendido |
| `efectos/iconos.png` | 16×16 | Corazón, nota, gota, burbuja con corazón, zzz, moneda, sol y luna |
| `efectos/polvo_brillo.png` | 8×8 | Polvo 0-2 y brillo 0-1 |
| `efectos/sombras.png` | 16×8 y 32×8 | Sombra chica y grande, con píxeles opacos: la transparencia la pone el SpriteRenderer (por ejemplo, alfa 0,35) |

Pivote: abajo al centro en personajes, animales y objetos; al centro en tiles, íconos y efectos.

## Lo que falta

- El sombrero del jugador (la cuarta capa del GDD), Rosa y los vecinos.
- Los demás animales: el erizo y la tortuga traen un solo cuadro.
- El camino de piedra, el arroyo, el seto y los edificios.
- La caminata del conejo de lado es simple: si se ve tiesa en las capturas, mejórala.

## Regenerar

No hace falta correr nada. Si se quiere rehacer, `fuente/` tiene los scripts (Python 3 con numpy, scipy y Pillow): `generar.py <carpeta>`, después `paleta.py <carpeta>` y al final `vista_previa.py <carpeta>`.
