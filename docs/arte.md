# Biblia del arte

Cómo se dibuja todo en Rescue Ranch. Junta la "Guía de pixel art" del GDD, las maquetas (`docs/maquetas/arte/parque3.png`) y la semilla de sprites (`herramientas/arte/semilla/`). Las medidas salen de los sprites que ya existen. Lo que falta dibujar está en `docs/arte-pendiente.md`, y la rúbrica con que se revisa cada sprite, en `docs/calidad.md` ("Arte y música").

## Paleta

48 colores en `herramientas/arte/sprites/paleta.txt`: un carácter por color, y `.` es transparente. **Rescue Ranch > Retocar en Pixelorama** la copia a Pixelorama con el nombre «Rescue Ranch». No se agregan colores: si hace falta uno, se cambia uno que no se use.

Cada material tiene su rampa, de oscuro a claro. Un material usa 3 o 4 tonos de su rampa, y el más oscuro es también su contorno.

| Rampa | Caracteres (oscuro → claro) | Para qué |
| --- | --- | --- |
| Pasto | `6` `2` `3` | Suelo: `2` de base, manchas claras en `3` y oscuras en `6`, con trama en el borde |
| Nieve | `1` `0` `A` | Invierno: `0` de base, sombra fría en `1` y luz en `A`. No se usa en nada que no sea nieve |
| Hojas | `4` `5` `6` `7` `8` | Copas de árboles, arbustos, setos, tortuga y loros verdes |
| Tierra | `9` `a` `b` `c` `d` | Caminos, tierra blanda, pelajes marrones claros y la cara clara de muchos animales |
| Madera | `e` `f` `g` `h` `i` | Troncos, cercas, bancas, carteles, ardilla, ciervo, capibara y coatí |
| Agua | `j` `k` `l` `m` `n` | Estanques, arroyos, bebederos y el azul de las aves |
| Piedra | `o` `p` `q` `r` | Rocas, faroles, basureros, mapache, tapir y perezoso |
| Rojo | `t` `u` `v` `w` | Techos, frutas, zorro, panda rojo y guacamayo |
| Paja y arena | `s` | Camas de paja y arena seca |
| Contorno y sombra | `y` `x` `z` | `y` es el más oscuro (sombras proyectadas y pelaje negro), `x` el contorno de las personas y `z` el contorno de los animales blancos |
| Blancos | `B` `A` | Nieve, pelaje blanco y el brillo más alto. `A` casi blanco, nunca blanco puro |
| Amarillo | `D` `C` | Flores, monedas, luz de los faroles y picos |
| Rosados y lilas | `L` `K` `E` `F` | Flores, corazones, orejas por dentro y narices |
| Piel | `J` `I` `H` `G` | Los tonos de piel de las personas, de oscuro a claro |

**Sepia** (el prólogo): `y` `x` `9` `a` `b` `c` `d` y `A` solo para el sol y el brillo de la llave. A contraluz manda el sol de cada imagen: la luz viene de donde está, no de arriba a la izquierda.

Las estaciones no son colores nuevos: cambian unos caracteres por otros (`herramientas/arte/sprites/estaciones.txt`). El verano aclara el pasto, el otoño lo lleva a la madera y el invierno a la nieve. En ese archivo, `nieve=N` pone N píxeles de nieve sobre cada parte de arriba del dibujo (techos, cercas, copas), con contorno para que no se pierda sobre el suelo nevado: no hay que dibujar la versión nevada. El pasto es una sola textura de 512×512 que se repite (`dibujar/pasto.py`); los caminos, el agua y el suelo gastado van encima con el borde transparente.

## Luz y sombra

- **La luz viene de arriba a la izquierda,** igual en todos los sprites. El lado de arriba y el izquierdo llevan los tonos claros; el de abajo y el derecho, los oscuros.
- **De 3 a 4 tonos por material:** base, sombra, luz y, si hace falta, un brillo de 1 o 2 píxeles.
- **Las sombras se corren hacia el morado o el azul, y las luces hacia lo cálido.** Una sombra profunda usa `x`, `y`, `z` u `o`, nunca un gris neutro ni el negro. Un brillo usa `d`, `i`, `c` o `C`.
- **Nada de sombreado de almohada:** la sombra no rodea el contorno por todos lados. Sale del volumen y de la luz de arriba a la izquierda.
- **La trama (dithering) solo va en superficies grandes,** como el pasto o el agua, y nunca en personajes ni animales.
- **La sombra en el suelo** cae hacia abajo a la derecha: la ovalada se corre 1 px (chica) o 2 px (grande), y la de una base recta o de un edificio tiene su propia hoja, que asoma 3 px bajo la base (cuarta columna de `objetos_del_catalogo.txt`). Es un sprite aparte (`efectos/sombra_chica` y `sombra_grande`), con píxeles opacos; el SpriteRenderer la deja semitransparente. Cuando el cuerpo salta, la sombra se queda en el suelo.

## Contornos

- **Personas:** `x` (ciruela), en todo el borde.
- **Animales:** el tono más oscuro de su pelaje, nunca negro. Copito, que es blanco, usa `z`; el erizo, `e`; la tortuga, `4`.
- **Objetos:** el tono más oscuro de su rampa. La madera usa `e`, la piedra `o` y las hojas `4`.
- El contorno es de 1 píxel y va cerrado: no queda ningún hueco por donde se vea el fondo entre dos partes del mismo cuerpo.
- Sin píxeles sueltos ni dientes. Una diagonal avanza en escalones parejos (1-1, 2-2), no 1-3-1.

## Escala

Una casilla mide 16×16 px. La persona es la medida: 16 px de alto. Los animales chicos se agrandan para que se lean, y los grandes no pasan del doble de una persona (la tabla de abajo tiene el alto de cada especie). De frente, los animales van sentados o con la cabeza grande, para que se les lea la cara: por eso miden más que de lado.

| Qué | Cuadro | Cuerpo dentro del cuadro | De dónde sale |
| --- | --- | --- | --- |
| Jugador y visitantes | 16×24 | 10×16 | Medido en `personajes/jugador` |
| Árbol | 32×32 | 29×30 | Medido en `objetos/arbol` |
| Farol | 16×32 | 8×26 | Medido en `objetos/farol` |
| Banca | 32×16 | 28×11 | Medido en `objetos/banca` |
| Clínica y tienda | 48×48 y 64×64 | Todo el ancho de su huella; una puerta mide 8 a 10 de ancho y 14 a 16 de alto | Medido en `objetos/clinica` y `objetos/tienda` |
| Ruinas del invernadero | 96×72 | Solo en el bosque: ocupan 6×3 casillas del mapa | `objetos/invernadero` |
| Carpa y cabaña (donde se duerme) | 32×32 y 48×48 | Todo el ancho; la puerta de la cabaña, como la de la clínica | `dibujar/campamento.py` |
| Reja vieja | 48×32 | 46×29, más alta que una persona | `dibujar/campamento.py` |
| Baño y puesto de comida | 32×32 | Todo el ancho de su huella | Medido en `objetos/grandes_32` |
| Comedero | 16×16 | 14×9 | Medido en `objetos/objetos` |
| Íconos de reacción | 16×16 | 5 a 7 de lado | Medido en `efectos/iconos` |

**Cada especie al lado de una persona** (tanda del 24 de diciembre). El lienzo sigue como dice la decisión 19; lo que cambia es cuánto ocupa el dibujo. Medidas en píxeles, ancho × alto, tomadas de `animales/`; «Frente a la persona» compara el alto de frente con sus 16 px.

| Especie | Cuadro | De frente | De lado | Frente a la persona | Cría, de frente |
| --- | --- | --- | --- | --- | --- |
| Tortuga | 16×16 | 14×10 | 16×10 | 6 px más bajo | 10×7 |
| Erizo | 16×16 | 14×11 | 15×8 | 5 px más bajo | 10×7 |
| Conejo | 16×16 | 11×11 | 13×11 | 5 px más bajo | 8×8 |
| Ardilla | 16×16 | 15×13 | 16×12 | 3 px más bajo | 11×8 |
| Mapache | 16×16 | 15×13 | 16×12 | 3 px más bajo | 10×10 |
| Tucán | 16×16 | 12×14 | 16×13 | 2 px más bajo | 10×8 |
| Mono capuchino | 32×32 | 20×14 | 22×15 | 2 px más bajo | 12×10 |
| Guacamayo | 16×16 | 12×15 | 15×14 | 1 px más bajo | 10×9 |
| Zorro rojo | 32×32 | 20×15 | 27×16 | 1 px más bajo | 12×10 |
| Panda rojo | 32×32 | 20×15 | 27×14 | 1 px más bajo | 12×10 |
| Coatí | 32×32 | 19×15 | 26×22 con la cola | 1 px más bajo | 11×9 |
| Perezoso | 32×32 | 16×15 | 23×15 | 1 px más bajo | 12×10 |
| Capibara | 32×32 | 22×16 | 27×17 | Igual | 12×9 |
| Tapir | 32×32 | 18×19 | 29×19 | 3 px más alto | 12×11 |
| Ciervo | 32×32 | 24×28 con las astas | 31×31 | 12 px más alto | 12×13 |
| Okapi | 32×32 | 22×29 | 31×31 | 13 px más alto | 12×13 |

Las crías van siempre en 16×16, entre la mitad y dos tercios del alto del adulto y con la cabeza más grande. `ArtLibrary.DrawnSize` guarda estas medidas al generar el arte: de ahí salen la distancia entre animales, la altura de la burbuja y el tamaño de la sombra.

## Retratos

Los bustos del cuadro de diálogo miden 72×80 y se ven con el mismo tamaño de píxel que el mundo. La muestra está en `docs/maquetas/arte/retratos-en-el-juego.png`, y los dibuja `herramientas/arte/dibujar/retratos_vecinos.py`.

- **La luz:** cada parte (cara, gorro, pelo, solapa) es un volumen iluminado desde arriba a la izquierda, con la función `shade`. Encima van las sombras que una parte proyecta sobre otra: el gorro y el pelo sobre la frente, la mandíbula sobre el cuello. Nada de una franja oscura pegada a un lado.
- **El cuello** nace detrás de la mandíbula, se angosta y se abre en curva hacia los hombros (función `bust`). Nunca es un rectángulo.
- **Las caras** solo cambian cejas, ojos y boca: normal, alegre, sorpresa, enojo, pena y duda. Rosa suma `llave`: se toca la llave y mira a otro lado, cada vez que algo le recuerda la reserva.
- **Al hablar y al parpadear** no se mueve nada más: cada cara tiene su cuadro `_habla` y su cuadro `_parpadeo`.

## Animación

| Acción | Cuadros | Velocidad | Ya en el juego |
| --- | --- | --- | --- |
| Persona quieta (respira) | 2 | 2 por segundo | `CharacterView`: el cuadro 1 baja 1 px |
| Persona caminando | 4 por dirección (abajo, arriba y lado) | 10 por segundo | `CharacterView` |
| Animal quieto | 2 | 2 por segundo | `AnimalView` |
| Animal comiendo | 2 | 4 por segundo | `AnimalView` |
| Animal feliz | 2 | 4 por segundo | `AnimalView` |
| Animal caminando o saltando | 4 de lado | 8 por segundo | `AnimalView` |
| Agua | 3 | 1 cada 0,35 s | `ParkGroundView` |

Reglas:

- **Pies en la misma fila en todos los cuadros.** Hoy todos los personajes y animales apoyan en la última fila del cuadro. Si el cuerpo salta, sube el cuerpo y la sombra se queda.
- **Estirar y aplastar de 1 px:** al aterrizar, el cuerpo se ensancha 1 px y baja 1 px durante un cuadro.
- **Anticipación:** antes de un salto, un cuadro agachado (1 px más bajo).
- **Movimiento secundario:** orejas y colas siguen al cuerpo con un cuadro de retraso.
- **Nada de temblor:** entre dos cuadros seguidos solo cambia lo que se mueve. Un píxel que aparece y desaparece en una parte quieta es un error.
- **"Lado" mira a la derecha.** La izquierda es el espejo, así que el dibujo no lleva nada que cambie de lado al espejarse, como una letra o un reloj en una sola muñeca.

## Especies

Proporciones y colores de cada animal real, llevados a la paleta. Lo que hace reconocible a la especie se dibuja aunque sea de 1 píxel; el resto se simplifica.

| Especie | Lo que la hace reconocible | Colores |
| --- | --- | --- |
| Conejo | Orejas largas (un tercio del alto), cuerpo de pera y cola de pompón | Blanco `A` `B`, contorno `z` y orejas por dentro `E` |
| Erizo | Bajo y ancho, púas en abanico hacia atrás y hocico en punta | Púas `e` `f` `g` con puntas `i`, cara `c` `d` y nariz `x` |
| Ardilla | Cola tupida tan alta como el cuerpo, curvada hacia arriba, y orejas con penacho | Rojizo `g` `h`, vientre `d` y contorno `e` |
| Tortuga | Caparazón en domo con placas, cabeza y patas cortas | Caparazón `4` `5` `6`, piel `3` con sombra `1` (el `2` es el color del pasto y desaparece) |
| Mapache | Antifaz oscuro, cola con 4 o 5 anillos y patas oscuras | Gris `p` `q`, antifaz y anillos `o` `y`, borde de las orejas `A` |
| Zorro rojo | Orejas grandes en triángulo, patas negras como medias, punta de la cola blanca y pecho blanco | Naranja `u` `v` `h`, patas `y`, punta y pecho `A` |
| Ciervo | Patas largas y finas (la mitad del alto), cuello largo y cola corta con blanco debajo; astas que bota al final del invierno | Café `f` `g`, vientre `c`, astas `h` `i`; la cría con manchas `A` |
| Panda rojo | Cara blanca con "lágrimas" rojizas, orejas con borde blanco, patas y vientre negros, cola anillada | Rojo ladrillo `t` `u`, cara `A`, patas `y`, anillos `u` `h` |
| Tucán | Pico enorme (un tercio del largo) y anillo de color alrededor del ojo | Cuerpo `y` `x`, pico `C` `v` con punta `t`, garganta `A` o `C`, anillo `l` |
| Capibara | Barril sin cola, cabeza grande y cuadrada, orejas chicas, y ojos y nariz altos | Café `f` `g` `a` |
| Coatí | Hocico largo y móvil, cola anillada larga y levantada | Café rojizo `g` `f`, hocico `c` `d`, anillos `h` `f` |
| Perezoso | Brazos largos con garras curvas, antifaz en los ojos y sonrisa; cuelga de las ramas | Gris café `p` `a` `b`, cara `c` `d`, antifaz `f` |
| Guacamayo | Cola tan larga como el cuerpo, cara blanca sin plumas y pico curvo | Rojo `w` `t`, alas `C` y `k` `l`, cara `A` |
| Mono capuchino | Gorro oscuro en la coronilla, cara y hombros claros, cola larga enroscada en la punta | Cuerpo `y` `x`, cara y hombros `d` `G` |
| Tapir | Cuerpo redondo y pesado, patas cortas, trompa corta que cae y orejas con borde blanco; la cría con rayas y manchas blancas | Café oscuro `9` `f` `a`, contorno `y`, borde `A`, cría con rayas `A` sobre `f` |
| Okapi | Patas traseras con rayas blancas de cebra, cuello largo, cabeza clara y orejas grandes | Café chocolate `e` `f`, rayas `A`, cabeza `c` `d` |

Las proporciones y los colores salen de cómo es cada animal de verdad. Antes de dibujar una especie se miran fotos de referencia en la web: se miran, no se copian.
