# Maquetas de Rescue Ranch

Las 13 pantallas que se diseñaron el 5 y 6 de diciembre, antes de empezar el proyecto. Son la referencia visual del juego: cuando una pantalla del juego no se parezca a su maqueta, gana la maqueta, salvo que `docs/decisiones.md` diga otra cosa.

## Cómo leerlas

- Cada `.dc.html` es un tablero de un lienzo de diseño. Las versiones de PC miden 1280×720 (el juego a 320×180 escalado ×4) y las de Android 844×390 (horizontal).
- Todo está en estilos en línea: posición absoluta en px, tamaños, colores, bordes, sombras y la fuente (Pixelify Sans). Eso sirve como especificación exacta para el USS.
- `{{ d.algo }}` es un dato de ejemplo. Los valores están al final del archivo, en el `<script type="text/x-dc">` (función `renderVals`). En el juego, esos datos salen de los sistemas reales.
- `<sc-for list="..." as="x">` repite el bloque por cada elemento de la lista; `<sc-if>` lo muestra con una condición.
- Las imágenes apuntan a `arte/`. No se ven bien en un navegador, porque falta el motor del lienzo (`support.js`); léelas como código.

## Tableros

| Archivo | Pantalla | Tamaño |
| --- | --- | --- |
| `Main.dc.html` | Parque a pie, con el HUD | 1280×720 |
| `Movil.dc.html` | Parque a pie, con el HUD táctil | 844×390 |
| `Edicion.dc.html` | Modo edición: grilla, objeto que cabe (verde) y que no cabe (rojo) | 1280×720 |
| `Ficha.dc.html`, `FichaMovil.dc.html` | Ficha del animal | 1280×720 y 844×390 |
| `Diario.dc.html`, `DiarioMovil.dc.html` | Diario del santuario (animales y especies) | 1280×720 y 844×390 |
| `Recuento.dc.html`, `RecuentoMovil.dc.html` | Recuento del día, al dormir | 1280×720 y 844×390 |
| `Menu.dc.html`, `MenuMovil.dc.html` | Menú principal | 1280×720 y 844×390 |
| `Opciones.dc.html`, `OpcionesMovil.dc.html` | Opciones | 1280×720 y 844×390 |

`canvas.json` guarda cómo estaban ordenados en el lienzo.

## Arte (`arte/`)

| Archivo | Qué es |
| --- | --- |
| `parque3.png` | El parque de las maquetas, a 1280×720. **Es el aspecto que buscamos en el juego.** |
| `parque2_base.png` | Una versión anterior del parque, a su tamaño real de 320×180 |
| `parque3_edicion.png` | El mismo parque en modo edición, con la grilla |
| `titulo.png` | Fondo del menú: amanecer en Aguas Tibias, con el volcán Dormilón roncando |
| `retrato_*.png` | Retratos de los animales para la ficha y el diario (192×192). Los nombres de los archivos (Nube, Trébol, Brote...) son de ejemplo, salvo Copito |
| `bandida_marraqueta.png` | Bandida, la ardilla, comiéndose la marraqueta de Rosa (menú y recuento) |
| `carretilla_tito.png` | La carretilla de Tito con el bulto tapado (recuento: "lo que viene mañana") |
| `_control_especies.png`, `muestra_al_reves.png` | Hojas de control de los animales hechas al dibujarlos |

## Colores más usados en la UI

| Color | Uso en las maquetas |
| --- | --- |
| `#3B2A2E` | Texto principal |
| `#6B4A3A` | Texto secundario |
| `#F6E9CC` | Fondo de papel de los paneles |
| `#FBF3E1` | Fondo de las tarjetas dentro del panel |
| `#E0CCA2` | Borde interior del papel |
| `#C9B48A` | Separadores |
| `#7A4E2E` | Borde de madera |
| `#5A3822` | Sombra de la madera (sombra desplazada, sin desenfoque) |
| `#3F7D3A`, `#2B5627`, `#1F3F1C` | Botón principal: fondo, borde y sombra |
| `#6A9F45` | Barras y detalles verdes |
| `#C9902B` | Monedas y dorados |

Estados de los animales (color e icono / texto): feliz `#4E8A3E` / `#2B5627`, normal `#C99A2E` / `#6E4510`, triste `#4F6F96` / `#2F4A66`, enfermo `#B0503C` / `#7A2A1E`.

Los tamaños de letra van de 11 a 18 px en 1280×720; los más comunes son 13 a 16 px.
