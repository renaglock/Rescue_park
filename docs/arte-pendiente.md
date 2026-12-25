# Arte pendiente

Cada sprite y animación que el juego necesita según el GDD, con su tamaño, sus cuadros y la semana del plan en que hace falta. Las tablas de animales y objetos salen de `docs/datos/especies.csv` y `docs/datos/catalogo.csv`. Donde el GDD no dice algo, la celda dice "propuesta" y la duda va al reporte.

## Reglas

- Grilla de 16 px. Se importa con 16 PPU, Point y sin compresión ni mipmaps: lo aplica `Editor/ArtImportRules` a todo lo que entra a `Assets/_Proyecto/Arte/`, sea PNG o `.aseprite`, también si alguien lo cambia en el Inspector.
- Pivote abajo al centro en personajes y animales. "Lado" mira a la derecha: la izquierda es el espejo.
- Una sola paleta, `herramientas/arte/sprites/paleta.txt`, con contorno oscuro (no negro) en personajes y animales. `ArtTests` revisa la paleta, los tamaños, la transparencia y el contorno.
- Animaciones a 8–12 cuadros por segundo.
- Dos caminos para que entre un sprite: dibujarlo en texto en `herramientas/arte/sprites/` (a mano o con los scripts de `herramientas/arte/dibujar/`) y correr **Rescue Ranch > Generar arte**, o dejar el PNG o el `.aseprite` en `Assets/_Proyecto/Arte/`.
- Un objeto puede ser más alto que su huella en la grilla (el farol ocupa 1×1 casillas y mide 16×32 px).

## Lo que ya existe

| Hoja | Cuadro (px) | Cuadros |
| --- | --- | --- |
| `animales/copito` | 16x16 | 10: frente_come, frente_feliz, frente_quieto, lado_salta |
| `animales/erizo_tortuga` | 16x16 | erizo, tortuga |
| `efectos/heces` | 8x8 | heces |
| `efectos/iconos` | 16x16 | corazon, nota, gota, burbuja_corazon, zzz, moneda, sol, luna y las 5 burbujas de lo que necesita un animal (`dibujar/burbujas.py`) |
| `efectos/polvo_brillo` | 8x8 | polvo0, polvo1, polvo2, brillo0, brillo1 |
| `efectos/edicion` | 16x16 | 18: relleno, rejilla, rayas, borde_1 a borde_15 |
| `efectos/sombra_chica` | 16x8 | sombra_chica |
| `efectos/sombra_grande` | 32x8 | sombra_grande |
| `efectos/sombra_*` | varios | De edificios (32, 48 y 64), franja, postes, redonda, glorieta y entrada |
| `iconos/hud` | 16x16 | sol, luna, moneda, campana |
| `prologo/*` | 480x320 los fondos | 22 hojas en capas, que dibuja `dibujar/prologo.py`. El final reutiliza `reja`, `candado_*`, las manos y las siluetas, con otros colores |
| `objetos/arbol` | 32x32 | arbol, arbol_frutal |
| `objetos/banca` | 32x16 | banca |
| `objetos/cama` | 16x16 | cama |
| `objetos/farol` | 16x32 | apagado, encendido |
| `objetos/objetos` | 16x16 | 19: arbusto, arbusto_bayas, basurero, bebedero_lleno, bebedero_vacio, cama_de_paja, cartel, comedero_lleno, comedero_vacio, flores_amarillas, flores_blancas, flores_lilas, flores_rosadas, puerta_horizontal_abierta, puerta_horizontal_cerrada, puerta_vertical_abierta, puerta_vertical_cerrada, roca_para_asolearse, tierra_blanda |
| `objetos/altos` | 16x24 | 6: pajarera, plataforma_alta, caja_sorpresa, poste_rascador, fuente_para_aves, vegetacion_densa |
| `objetos/banca_tallada` | 32x24 | banca_tallada |
| `objetos/chicos` | 16x16 | 22: hongos, reloj_de_sol, charco_de_barro, tunel, pelota_pequena, pelota, pelota_grande, laberinto_de_ramas, tronco_para_trepar, hamaca, columpio, cuerdas_para_colgarse, campanas, ramas_colgantes, pelota_flotante, tronco_hueco, rompecabezas_de_comida, roca_decorativa, comedero_grande, comedero_grande_vacio, bebedero_grande, bebedero_grande_vacio |
| `objetos/clinica` | 48x48 | clinica |
| `objetos/entrada_decorada` | 64x48 | entrada_decorada, entrada_con_sol |
| `objetos/glorieta` | 48x48 | glorieta |
| `objetos/grandes_32` | 32x32 | 8: puesto_de_comida, bano, mesa_de_picnic, fuente, estatua, arco_de_flores, banderines, carrito_de_helados |
| `objetos/jardin_de_flores` | 32x32 | jardin_de_flores |
| `objetos/mirador` | 32x48 | mirador |
| `objetos/tienda` | 64x64 | tienda |
| `objetos/tronco_caido` | 32x16 | tronco_caido |
| `personajes/jugador` | 16x24 | 18: abajo_camina, abajo_quieto, arriba_camina, arriba_quieto, lado_camina, lado_quieto |
| `personajes/jugador_cuerpo` | 16x24 | 18: abajo_camina, abajo_quieto, arriba_camina, arriba_quieto, lado_camina, lado_quieto |
| `personajes/jugador_pelo` | 16x24 | 18: abajo_camina, abajo_quieto, arriba_camina, arriba_quieto, lado_camina, lado_quieto |
| `personajes/jugador_ropa` | 16x24 | 18: abajo_camina, abajo_quieto, arriba_camina, arriba_quieto, lado_camina, lado_quieto |
| `personajes/visitante_1` | 16x24 | 18: abajo_camina, abajo_quieto, arriba_camina, arriba_quieto, lado_camina, lado_quieto |
| `personajes/visitante_2` | 16x24 | 18: abajo_camina, abajo_quieto, arriba_camina, arriba_quieto, lado_camina, lado_quieto |
| `personajes/visitante_3` | 16x24 | 18: abajo_camina, abajo_quieto, arriba_camina, arriba_quieto, lado_camina, lado_quieto |
| `personajes/visitante_4` | 16x24 | 18: abajo_camina, abajo_quieto, arriba_camina, arriba_quieto, lado_camina, lado_quieto |
| `tiles/agua_0` | 16x16 | 47 bordes |
| `tiles/agua_1` | 16x16 | 47 bordes |
| `tiles/agua_2` | 16x16 | 47 bordes |
| `tiles/agua_centro_0` | 16x16 | variante1, variante2, variante3, variante4 |
| `tiles/agua_centro_1` | 16x16 | variante1, variante2, variante3, variante4 |
| `tiles/agua_centro_2` | 16x16 | variante1, variante2, variante3, variante4 |
| `tiles/camino` | 16x16 | 47 bordes |
| `tiles/camino_centro` | 16x16 | variante1, variante2, variante3 |
| `tiles/cerca` | 16x16 | 16: conexiones_ |
| `tiles/camino_de_piedra` y `_centro` | 16x16 | 47 bordes y 3 variantes |
| `tiles/cerca_de_piedra` y `tiles/seto` | 16x16 | 16 cada una: conexiones_ |
| `tiles/puente` | 16x32 | puente |
| `tiles/pasto` | 512x512 | pasto: una textura que se repite cada 32 casillas |
| `tiles/gastado` | 16x16 | gastado0 a gastado7, transparentes, encima del pasto en los recintos |
| `objetos/carpa`, `objetos/cabana` y `objetos/reja_vieja` | 32x32, 48x48 y 48x32 | El patio de la entrada (`dibujar/campamento.py`) |
| `efectos/huellas` y `efectos/flecha` | 8x8 y 16x16 | Las pisadas en la nieve y la flecha del primer día |

Las estaciones del suelo, el camino y el árbol son cambios de paleta (`herramientas/arte/sprites/estaciones.txt`): no hace falta dibujarlas aparte.

## Personajes (16×24 px)

GDD: quieto 2–4 cuadros y caminar 4–6, en 4 direcciones. El jugador se dibuja en capas (cuerpo, pelo, ropa y sombrero) para que cada prenda cambie una sola capa.

| Qué | Lo que falta | Semana | Estado |
| --- | --- | --- | --- |
| Jugador | Tonos de piel (cambio de paleta de `jugador_cuerpo`), más peinados y ropa inicial para el editor de personaje, y la capa del sombrero | 5 | Cuerpo, pelo y ropa: 1 variante cada uno |
| Rosa, Ana y Tito (vecinos) | Quieto y caminar en 4 direcciones | 5 | Hecho: personajes/rosa, ana y tito (18 cuadros cada uno, de `dibujar/vecinos.py`) |
| Retratos de Rosa, Ana y Tito | — | 5 | Hecho: retratos/rosa, ana y tito, de 72×80. Cada cara (normal, alegre, sorpresa, enojo, pena y duda; Rosa también `llave`) tiene 3 cuadros: quieta, `_habla` y `_parpadeo` (`dibujar/retratos_vecinos.py`) |
| Visitantes | Con gorro y sin gorro (el mono capuchino se los quita) | 10 | 4 visitantes hechos |
| Cuidador, limpiador y conserje | Quieto y caminar en 4 direcciones | 11 | Falta |

¿Cuántos tonos de piel, peinados y prendas iniciales? El GDD no lo dice: es una pregunta del reporte.

## Animales

GDD: quieto, caminar, comer y feliz. Propuesta, igual que Copito: quieto 2, comer 2 y feliz 2 de frente, y caminar 4 de lado (10 cuadros). Las crías llevan quieto y caminar, en 16×16 (propuesta). Las especies raras (panda rojo y okapi) no cambian de sprite: su marco especial va en el diario.

| Especie | Zona | Tamaño (px) | Además de lo básico | Semana | Cría | Estado |
| --- | --- | --- | --- | --- | --- | --- |
| Conejo | Bosque | 16×16 | Excavar en la tierra blanda (2–4) | 2 | 7 | Hecho: animales/copito (quieto, come, feliz y salta) y copito_cria |
| Erizo | Bosque | 16×16 | Dormir de día (2) e hibernar (1) | 2 | 7 | Lo básico y la cría: animales/erizo y _cria. Falta «además de lo básico» |
| Ardilla | Bosque | 16×16 (decisión 19) | Esconder una nuez (2–4) | 6 | 7 | Lo básico y la cría: animales/ardilla y _cria. Falta «además de lo básico» |
| Tortuga | Bosque | 16×16 | Asolearse en la roca (1–2) e hibernar (1); pone huevos | 2 | 7 | Lo básico y la cría: animales/tortuga y _cria. Falta «además de lo básico» |
| Mapache | Bosque | 16×16 (decisión 19) | Lavar la comida junto al bebedero (4), decisión 3 | 6 | 7 | Lo básico y la cría: animales/mapache y _cria. Falta «además de lo básico» |
| Zorro rojo | Bosque | 32×32 | Cavar bajo la cerca (2–4) | 2 | 7 | Lo básico y la cría: animales/zorro y _cria. Falta «además de lo básico» |
| Ciervo | Bosque | 32×32 | Todos los cuadros con astas y sin astas | 6 | 7 | Lo básico y la cría: animales/ciervo y _cria. Falta «además de lo básico» (hoy va con astas) |
| Panda rojo | Bosque | 32×32 (decisión 19) | Dormir en la plataforma alta (2) | 6 | 7 | Lo básico y la cría: animales/panda_rojo y _cria. Falta «además de lo básico» |
| Tucán | Selva | 16×16 (decisión 19) | Pone huevos | 9 | 10 | Lo básico y la cría: animales/tucan y _cria. Falta «además de lo básico» |
| Capibara | Selva | 32×32 (decisión 19) | Triste cuando está sola (2) | 9 | 10 | Lo básico y la cría: animales/capibara y _cria. Falta «además de lo básico» |
| Coatí | Selva | 32×32 (decisión 19) | Hurgar en el basurero (2–4) | 9 | 10 | Lo básico y la cría: animales/coati y _cria. Falta «además de lo básico» |
| Perezoso | Selva | 32×32 (decisión 19) | Colgado durmiendo (2) y estresado (1) | 9 | 10 | Lo básico y la cría: animales/perezoso y _cria. Falta «además de lo básico» |
| Guacamayo | Selva | 16×16 (decisión 19) | Conversar con los visitantes (2–3); pone huevos | 10 | 10 | Lo básico y la cría: animales/guacamayo y _cria. Falta «además de lo básico» |
| Mono capuchino | Selva | 32×32 (decisión 19) | Quitar un gorro (3–4) | 10 | 10 | Lo básico y la cría: animales/mono_capuchino y _cria. Falta «además de lo básico» |
| Tapir | Selva | 32×32 (decisión 19) | Revolcarse en el barro (2–4) | 10 | 10 | Lo básico y la cría: animales/tapir y _cria. Falta «además de lo básico» |
| Okapi | Selva | 32×32 (decisión 19) | Esconderse en la vegetación densa (2) | 10 | 10 | Lo básico y la cría: animales/okapi y _cria. Falta «además de lo básico» |

## Objetos del catálogo

La semana es la del sistema que los usa: la de su especie para juguetes y objetos de un rasgo, la 4 para servicios y negocios, la 11 para el nivel 5 y la 3 para el resto del catálogo.

| Objeto | Categoría | Nivel | Casillas | Huella (px) | Animación | Semana | Estado |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Camino de tierra | Caminos y agua | 1 | 1x1 | 16×16 | — | 3 | Hecho: tiles/camino (47 bordes) |
| Arroyo | Caminos y agua | 2 | 1x1 | 16×16 | Agua: 3 cuadros | 3 | Hecho: tiles/agua (47 bordes × 3 cuadros) |
| Estanque | Caminos y agua | 2 | 1x1 | 16×16 | Agua: 3 cuadros | 3 | Hecho: tiles/agua (47 bordes × 3 cuadros) |
| Puente de madera | Caminos y agua | 2 | 1x2 | 16×32 | — | 3 | Hecho: tiles/puente (puente, cuadro de 16×32) |
| Camino de piedra | Caminos y agua | 3 | 1x1 | 16×16 | — | 3 | Hecho: tiles/camino_de_piedra (47 bordes y centros, cuadro de 16×16) |
| Flores | Naturaleza | 1 | 1x1 | 16×16 | — | 3 | Hecho: objetos/objetos/flores_amarillas |
| Arbusto | Naturaleza | 1 | 1x1 | 16×16 | — | 3 | Hecho: objetos/objetos/arbusto |
| Árbol | Naturaleza | 1 | 1x1 | 16×16 | — | 3 | Hecho: objetos/arbol/arbol |
| Roca decorativa | Naturaleza | 1 | 1x1 | 16×16 | — | 3 | Hecho: objetos/chicos (roca_decorativa, cuadro de 16×16) |
| Seto | Naturaleza | 2 | 1x1 | 16×16 | — | 3 | Hecho: tiles/seto (16 piezas que se unen, cuadro de 16×16) |
| Tronco caído | Naturaleza | 2 | 2x1 | 32×16 | — | 3 | Hecho: objetos/tronco_caido (tronco_caido, cuadro de 32×16) |
| Hongos | Naturaleza | 3 | 1x1 | 16×16 | — | 3 | Hecho: objetos/chicos (hongos, cuadro de 16×16) |
| Árbol grande | Naturaleza | 4 | 2x2 | 32×32 | — | 3 | Hecho: objetos/arbol/arbol_frutal |
| Jardín de flores | Naturaleza | 5 | 2x2 | 32×32 | — | 11 | Hecho: objetos/jardin_de_flores (jardin_de_flores, cuadro de 32×32; con sus estaciones) |
| Recinto pequeño | Recintos y cuidado | 1 | 3x3 | 48×48 | Cerca con puerta (abierta y cerrada) | 1 | Hecho: tiles/cerca |
| Comedero | Recintos y cuidado | 1 | 1x1 | 16×16 | Lleno y vacío | 1 | Hecho: objetos/objetos/comedero_lleno |
| Bebedero | Recintos y cuidado | 1 | 1x1 | 16×16 | Lleno y vacío | 1 | Hecho: objetos/objetos/bebedero_lleno |
| Tierra blanda | Recintos y cuidado | 1 | 1x1 | 16×16 | — | 2 | Hecho: objetos/objetos/tierra_blanda |
| Roca para asolearse | Recintos y cuidado | 2 | 1x1 | 16×16 | — | 2 | Hecho: objetos/objetos/roca_para_asolearse |
| Recinto mediano | Recintos y cuidado | 3 | 6x4 | 96×64 | Cerca con puerta (abierta y cerrada) | 2 | Hecho: tiles/cerca |
| Comedero grande | Recintos y cuidado | 3 | 1x1 | 16×16 | Lleno y vacío | 3 | Hecho: objetos/chicos (comedero_grande, cuadro de 16×16) |
| Bebedero grande | Recintos y cuidado | 3 | 1x1 | 16×16 | Lleno y vacío | 3 | Hecho: objetos/chicos (bebedero_grande, cuadro de 16×16) |
| Recinto grande | Recintos y cuidado | 4 | 8x6 | 128×96 | Cerca con puerta (abierta y cerrada) | 6 | Hecho: tiles/cerca |
| Aviario mediano | Recintos y cuidado | 4 | 5x4 | 80×64 | Cerca con puerta (abierta y cerrada) | 9 | Hecho: tiles/cerca |
| Plataforma alta | Recintos y cuidado | 4 | 1x1 | 16×16 | — | 6 | Hecho: objetos/altos (plataforma_alta, cuadro de 16×24) |
| Charco de barro | Recintos y cuidado | 4 | 1x1 | 16×16 | — | 10 | Hecho: objetos/chicos (charco_de_barro, cuadro de 16×16) |
| Vegetación densa | Recintos y cuidado | 4 | 1x1 | 16×16 | — | 10 | Hecho: objetos/altos (vegetacion_densa, cuadro de 16×24) |
| Túnel | Juguetes | 1 | 1x1 | 16×16 | — | 2 | Hecho: objetos/chicos (tunel, cuadro de 16×16) |
| Pelota pequeña | Juguetes | 1 | 1x1 | 16×16 | — | 2 | Hecho: objetos/chicos (pelota_pequena, cuadro de 16×16) |
| Laberinto de ramas | Juguetes | 2 | 1x1 | 16×16 | — | 6 | Hecho: objetos/chicos (laberinto_de_ramas, cuadro de 16×16) |
| Tronco para trepar | Juguetes | 2 | 1x1 | 16×16 | — | 2 | Hecho: objetos/chicos (tronco_para_trepar, cuadro de 16×16) |
| Caja sorpresa | Juguetes | 3 | 1x1 | 16×16 | — | 6 | Hecho: objetos/altos (caja_sorpresa, cuadro de 16×24) |
| Pelota | Juguetes | 3 | 1x1 | 16×16 | — | 2 | Hecho: objetos/chicos (pelota, cuadro de 16×16) |
| Poste rascador | Juguetes | 4 | 1x1 | 16×16 | — | 6 | Hecho: objetos/altos (poste_rascador, cuadro de 16×24) |
| Hamaca | Juguetes | 4 | 1x1 | 16×16 | — | 6 | Hecho: objetos/chicos (hamaca, cuadro de 16×16) |
| Columpio | Juguetes | 4 | 1x1 | 16×16 | — | 9 | Hecho: objetos/chicos (columpio, cuadro de 16×16) |
| Pelota flotante | Juguetes | 4 | 1x1 | 16×16 | — | 9 | Hecho: objetos/chicos (pelota_flotante, cuadro de 16×16) |
| Tronco hueco | Juguetes | 4 | 1x1 | 16×16 | — | 9 | Hecho: objetos/chicos (tronco_hueco, cuadro de 16×16) |
| Cuerdas para colgarse | Juguetes | 4 | 1x1 | 16×16 | — | 9 | Hecho: objetos/chicos (cuerdas_para_colgarse, cuadro de 16×16) |
| Campanas | Juguetes | 4 | 1x1 | 16×16 | — | 10 | Hecho: objetos/chicos (campanas, cuadro de 16×16) |
| Rompecabezas de comida | Juguetes | 4 | 1x1 | 16×16 | — | 10 | Hecho: objetos/chicos (rompecabezas_de_comida, cuadro de 16×16) |
| Pelota grande | Juguetes | 4 | 1x1 | 16×16 | — | 10 | Hecho: objetos/chicos (pelota_grande, cuadro de 16×16) |
| Ramas colgantes | Juguetes | 4 | 1x1 | 16×16 | — | 10 | Hecho: objetos/chicos (ramas_colgantes, cuadro de 16×16) |
| Basurero | Servicios | 1 | 1x1 | 16×16 | — | 4 | Hecho: objetos/objetos/basurero |
| Banca | Servicios | 2 | 2x1 | 32×16 | — | 4 | Hecho: objetos/banca/banca |
| Baño | Servicios | 2 | 2x2 | 32×32 | — | 4 | Hecho: objetos/grandes_32 (bano, cuadro de 32×32) |
| Mesa de pícnic | Servicios | 3 | 2x2 | 32×32 | — | 4 | Hecho: objetos/grandes_32 (mesa_de_picnic, cuadro de 32×32) |
| Mirador | Servicios | 4 | 2x2 | 32×32 | — | 4 | Hecho: objetos/mirador (mirador, cuadro de 32×48) |
| Glorieta | Servicios | 5 | 3x3 | 48×48 | — | 11 | Hecho: objetos/glorieta (glorieta, cuadro de 48×48) |
| Clínica veterinaria | Negocios | 1 | 3x3 | 48×48 | — | 2 | Hecho: objetos/clinica (clinica, cuadro de 48×48) |
| Tienda de souvenirs | Negocios | 2 | 4x4 | 64×64 | — | 4 | Hecho: objetos/tienda (tienda, cuadro de 64×64) |
| Puesto de comida | Negocios | 3 | 2x2 | 32×32 | — | 4 | Hecho: objetos/grandes_32 (puesto_de_comida, cuadro de 32×32) |
| Cerca decorativa | Decoración | 1 | 1x1 | 16×16 | — | 3 | Hecho: tiles/cerca (16 piezas que se unen, cuadro de 16×16) |
| Cartel de madera | Decoración | 1 | 1x1 | 16×16 | — | 3 | Hecho: objetos/objetos/cartel |
| Pajarera | Decoración | 2 | 1x1 | 16×16 | — | 3 | Hecho: objetos/altos (pajarera, cuadro de 16×24) |
| Farol | Decoración | 3 | 1x1 | 16×16 | Apagado y encendido | 3 | Hecho: objetos/farol/apagado |
| Banderines | Decoración | 3 | 2x1 | 32×16 | — | 3 | Hecho: objetos/grandes_32 (banderines, cuadro de 32×32) |
| Arco de flores | Decoración | 3 | 2x1 | 32×16 | — | 3 | Hecho: objetos/grandes_32 (arco_de_flores, cuadro de 32×32) |
| Fuente | Decoración | 4 | 2x2 | 32×32 | — | 3 | Hecho: objetos/grandes_32 (fuente, cuadro de 32×32) |
| Reloj de sol | Decoración | 4 | 1x1 | 16×16 | — | 3 | Hecho: objetos/chicos (reloj_de_sol, cuadro de 16×16) |
| Cerca de piedra | Decoración | 4 | 1x1 | 16×16 | — | 3 | Hecho: tiles/cerca_de_piedra (16 piezas que se unen, cuadro de 16×16) |
| Estatua | Decoración | 5 | 2x2 | 32×32 | — | 11 | Hecho: objetos/grandes_32 (estatua, cuadro de 32×32) |
| Entrada decorada | Decoración | 5 | 3x2 | 48×32 | — | 11 | Hecho: objetos/entrada_decorada (entrada_decorada, cuadro de 64×48) |

Los 63 objetos tienen su dibujo, y también los 3 regalos de amistad (banca tallada, carrito de helados y fuente para aves). `ItemSpritesTests` avisa si uno nuevo queda sin arte. La entrada decorada tiene dos cuadros: el juego usa `entrada_decorada`, y `entrada_con_sol` es para después del final (guion, "Reserva Aurora"): falta conectarlo cuando exista el final.

## Tiles y mapas

| Qué | Tamaño | Cuadros | Semana | Estado |
| --- | --- | --- | --- | --- |
| Suelo del santuario (pasto, flores, gastado y tierra) | 16×16 | 8 variantes | 1 | Hecho, con las 4 estaciones por paleta |
| Camino de piedra (nivel 3) | 16×16 | 47 bordes y variantes del centro, como el de tierra | 3 | Hecho (`tiles/camino_de_piedra`): sale del de tierra con `dibujar/suelo.py` |
| Agua congelada en invierno (decisión 20) | 16×16 | 47 bordes, sin animar | 8 | Hecho: cambio de paleta de `tiles/agua_0` y su centro |
| Mapa del bosque: suelo, sendero, árboles del borde, rocas, troncos y los puntos de recolección | 16×16 | Pasto y agua: 2–4 | 5 | Hecho, con su invierno: el sendero y la laguna se dibujan enteros desde `Datos/Mapas/Bosque.txt` (`tiles/bosque_sendero` y `bosque_laguna`, con `dibujar/bosque.py`: se vuelve a correr si cambia el mapa), `tiles/sotobosque`, `objetos/bosque_altos` (32×48), `matorral` y `bosque_chicos` (`dibujar/mapas.py`) |
| Rescates: red (16×16 y 32×32), bolsa, botellas, ramas de la tormenta, caja de transporte, letrero del sendero e invernadero en ruinas (96×72) | varios | 1 | 5 | Hecho: `objetos/rescate`, `letrero`, `red_32` e `invernadero` (`dibujar/rescate.py`), con las notas en `docs/reportes/2026-12-24.md` |
| Mapa de la selva: suelo, vegetación, río, lianas y los puntos de recolección | 16×16 | Agua: 2–4 | 9 | Hecho: paleta `_selva` de suelo, camino y agua, `objetos/selva_altos` (32×48, la ceiba con lianas), `objetos/selva_chicos` y `objetos/bambu`. Falta el mapa armado |

## Efectos e íconos (16×16 px salvo que se diga otra cosa)

| Qué | Para qué | Semana | Estado |
| --- | --- | --- | --- |
| Corazón, nota, gota, burbuja, zzz, moneda, sol y luna | Reacciones del cuidado, dormir y HUD | 1 | Hecho |
| Heces (8×8), polvo y brillo (8×8), sombras | Limpieza y sensaciones | 1 | Hecho |
| Animal enfermo | Enfermedad y clínica | 2 | Falta |
| Nido con huevos (2 cuadros) | Tortuga, tucán y guacamayo mientras incuban (decisión 6) | 7 y 9 | Falta |
| Arbolito que brota | La ardilla esconde nueces y a veces brota uno | 6 | Falta |
| Astas en el suelo | El ciervo las bota al final del invierno y se venden en la tienda | 8 | Falta |
| Basura en el suelo: vaso, lata, papel y envoltorio (hasta 12×9) | Visitantes y conserje | 4 | Hecho: `efectos/basura` (`dibujar/visitantes.py`) |
| Burbujas de los visitantes: 6 de lo que les gustó y 5 de lo que les faltó (16×16) | Visitantes | 4 | Hecho: `efectos/visitantes` (`dibujar/visitantes.py`) |
| Basurero volcado | El coatí da vuelta los basureros | 9 | Falta |
| Fruta echada a perder | Comedero del tucán sin cambiar | 9 | Falta |
| Gorro (8×8) | El mono capuchino se lo quita a un visitante | 10 | Falta |

## UI

| Qué | Tamaño | Semana | Estado |
| --- | --- | --- | --- |
| Íconos del HUD (sol, luna, moneda y campana) | 16×16 | 1 | Hecho (`iconos/hud`) |
| Fuente pixel con licencia libre | — | 1 | Hecho: Jersey 10 para leer y Pixelify Sans para el logo (`UI/Fuentes`) |
| Íconos de las 7 categorías y de los 66 objetos del modo edición | 16×16 | 3 | Hecho: iconos/categorias e iconos/catalogo (`dibujar/iconos.py`); falta la pantalla que los use |
| Necesidades del animal: comida, agua y diversión | 16×16 | 2 | Falta |
| Inventario: baya, hierba, rama, piedra y fruta | 16×16 | 5 | Hecho: iconos/inventario; falta la pantalla que los use |
| Corazones de amistad de los vecinos | 8×8 | 5 | Falta |
| Marco del diario y marco especial de las especies raras | — | 12 | Falta |
| Joystick y botones del HUD móvil | — | 12 | Falta |
