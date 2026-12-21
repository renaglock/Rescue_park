# Arte pendiente

Cada sprite y animación que el juego necesita según el GDD, con su tamaño, sus cuadros y la semana del plan en que hace falta. Las tablas de animales y objetos salen de `docs/datos/especies.csv` y `docs/datos/catalogo.csv`. Donde el GDD no dice algo, la celda dice "propuesta" y la duda va al reporte.

## Reglas

- Grilla de 16 px. Se importa con 16 PPU, Point y sin compresión ni mipmaps: lo aplica `Editor/ArtImportRules` a todo lo que entra a `Assets/_Proyecto/Arte/`, sea PNG o `.aseprite`, también si alguien lo cambia en el Inspector.
- Pivote abajo al centro en personajes y animales. "Lado" mira a la derecha: la izquierda es el espejo.
- Una sola paleta, `herramientas/arte/sprites/paleta.txt`, con contorno oscuro (no negro) en personajes y animales. `ArtTests` revisa la paleta, los tamaños, la transparencia y el contorno.
- Animaciones a 8–12 cuadros por segundo.
- Dos caminos para que entre un sprite: dibujarlo en texto en `herramientas/arte/sprites/` y correr **Rescue Ranch > Generar arte**, o dejar el PNG o el `.aseprite` en `Assets/_Proyecto/Arte/`.
- Un objeto puede ser más alto que su huella en la grilla (el farol ocupa 1×1 casillas y mide 16×32 px).

## Lo que ya existe

| Hoja | Cuadro (px) | Cuadros |
| --- | --- | --- |
| `animales/copito` | 16x16 | 10: frente_come, frente_feliz, frente_quieto, lado_salta |
| `animales/erizo_tortuga` | 16x16 | erizo, tortuga |
| `efectos/heces` | 8x8 | heces |
| `efectos/iconos` | 16x16 | corazon, nota, gota, burbuja_corazon, zzz, moneda, sol, luna |
| `efectos/polvo_brillo` | 8x8 | polvo0, polvo1, polvo2, brillo0, brillo1 |
| `efectos/sombra_chica` | 16x8 | sombra_chica |
| `efectos/sombra_grande` | 32x8 | sombra_grande |
| `iconos/hud` | 16x16 | sol, luna, moneda, campana |
| `objetos/arbol` | 32x32 | arbol, arbol_frutal |
| `objetos/banca` | 32x16 | banca |
| `objetos/cama` | 16x16 | cama |
| `objetos/farol` | 16x32 | apagado, encendido |
| `objetos/objetos` | 16x16 | 19: arbusto, arbusto_bayas, basurero, bebedero_lleno, bebedero_vacio, cama_de_paja, cartel, comedero_lleno, comedero_vacio, flores_amarillas, flores_blancas, flores_lilas, flores_rosadas, puerta_horizontal_abierta, puerta_horizontal_cerrada, puerta_vertical_abierta, puerta_vertical_cerrada, roca_para_asolearse, tierra_blanda |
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
| `tiles/suelo` | 16x16 | pasto0, pasto1, pasto2, pasto3, pasto_flores0, pasto_flores1, pasto_gastado, tierra |

Las estaciones del suelo, el camino y el árbol son cambios de paleta (`herramientas/arte/sprites/estaciones.txt`): no hace falta dibujarlas aparte.

## Personajes (16×24 px)

GDD: quieto 2–4 cuadros y caminar 4–6, en 4 direcciones. El jugador se dibuja en capas (cuerpo, pelo, ropa y sombrero) para que cada prenda cambie una sola capa.

| Qué | Lo que falta | Semana | Estado |
| --- | --- | --- | --- |
| Jugador | Tonos de piel (cambio de paleta de `jugador_cuerpo`), más peinados y ropa inicial para el editor de personaje, y la capa del sombrero | 5 | Cuerpo, pelo y ropa: 1 variante cada uno |
| Rosa, Ana y Tito (vecinos) | Quieto y caminar en 4 direcciones | 5 | Falta |
| Visitantes | Con gorro y sin gorro (el mono capuchino se los quita) | 10 | 4 visitantes hechos |
| Cuidador, limpiador y conserje | Quieto y caminar en 4 direcciones | 11 | Falta |

¿Cuántos tonos de piel, peinados y prendas iniciales? El GDD no lo dice: es una pregunta del reporte.

## Animales

GDD: quieto, caminar, comer y feliz. Propuesta, igual que Copito: quieto 2, comer 2 y feliz 2 de frente, y caminar 4 de lado (10 cuadros). Las crías llevan quieto y caminar, en 16×16 (propuesta). Las especies raras (panda rojo y okapi) no cambian de sprite: su marco especial va en el diario.

| Especie | Zona | Tamaño (px) | Además de lo básico | Semana | Cría | Estado |
| --- | --- | --- | --- | --- | --- | --- |
| Conejo | Bosque | 16×16 | Excavar en la tierra blanda (2–4) | 2 | 7 | Hecho: animales/copito (quieto, come, feliz y salta) |
| Erizo | Bosque | 16×16 | Dormir de día (2) e hibernar (1) | 2 | 7 | 1 cuadro: animales/erizo_tortuga |
| Ardilla | Bosque | 16×16 (decisión 19) | Esconder una nuez (2–4) | 6 | 7 | Falta |
| Tortuga | Bosque | 16×16 | Asolearse en la roca (1–2) e hibernar (1); pone huevos | 2 | 7 | 1 cuadro: animales/erizo_tortuga |
| Mapache | Bosque | 16×16 (decisión 19) | Lavar la comida junto al bebedero (4), decisión 3 | 6 | 7 | Falta |
| Zorro rojo | Bosque | 32×32 | Cavar bajo la cerca (2–4) | 2 | 7 | Falta |
| Ciervo | Bosque | 32×32 | Todos los cuadros con astas y sin astas | 6 | 7 | Falta |
| Panda rojo | Bosque | 32×32 (decisión 19) | Dormir en la plataforma alta (2) | 6 | 7 | Falta |
| Tucán | Selva | 16×16 (decisión 19) | Pone huevos | 9 | 10 | Falta |
| Capibara | Selva | 32×32 (decisión 19) | Triste cuando está sola (2) | 9 | 10 | Falta |
| Coatí | Selva | 32×32 (decisión 19) | Hurgar en el basurero (2–4) | 9 | 10 | Falta |
| Perezoso | Selva | 32×32 (decisión 19) | Colgado durmiendo (2) y estresado (1) | 9 | 10 | Falta |
| Guacamayo | Selva | 16×16 (decisión 19) | Conversar con los visitantes (2–3); pone huevos | 10 | 10 | Falta |
| Mono capuchino | Selva | 32×32 (decisión 19) | Quitar un gorro (3–4) | 10 | 10 | Falta |
| Tapir | Selva | 32×32 (decisión 19) | Revolcarse en el barro (2–4) | 10 | 10 | Falta |
| Okapi | Selva | 32×32 (decisión 19) | Esconderse en la vegetación densa (2) | 10 | 10 | Falta |

## Objetos del catálogo

La semana es la del sistema que los usa: la de su especie para juguetes y objetos de un rasgo, la 4 para servicios y negocios, la 11 para el nivel 5 y la 3 para el resto del catálogo.

| Objeto | Categoría | Nivel | Casillas | Huella (px) | Animación | Semana | Estado |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Camino de tierra | Caminos y agua | 1 | 1x1 | 16×16 | — | 3 | Hecho: tiles/camino (47 bordes) |
| Arroyo | Caminos y agua | 2 | 1x1 | 16×16 | Agua: 3 cuadros | 3 | Hecho: tiles/agua (47 bordes × 3 cuadros) |
| Estanque | Caminos y agua | 2 | 1x1 | 16×16 | Agua: 3 cuadros | 3 | Hecho: tiles/agua (47 bordes × 3 cuadros) |
| Puente de madera | Caminos y agua | 2 | 1x2 | 16×32 | — | 3 | Falta (se ve el cartel) |
| Camino de piedra | Caminos y agua | 3 | 1x1 | 16×16 | — | 3 | Falta (se ve el cartel) |
| Flores | Naturaleza | 1 | 1x1 | 16×16 | — | 3 | Hecho: objetos/objetos/flores_amarillas |
| Arbusto | Naturaleza | 1 | 1x1 | 16×16 | — | 3 | Hecho: objetos/objetos/arbusto |
| Árbol | Naturaleza | 1 | 1x1 | 16×16 | — | 3 | Hecho: objetos/arbol/arbol |
| Roca decorativa | Naturaleza | 1 | 1x1 | 16×16 | — | 3 | Provisional: usa el de `RocaParaAsolearse` |
| Seto | Naturaleza | 2 | 1x1 | 16×16 | — | 3 | Falta (se ve el cartel) |
| Tronco caído | Naturaleza | 2 | 2x1 | 32×16 | — | 3 | Falta (se ve el cartel) |
| Hongos | Naturaleza | 3 | 1x1 | 16×16 | — | 3 | Falta (se ve el cartel) |
| Árbol grande | Naturaleza | 4 | 2x2 | 32×32 | — | 3 | Hecho: objetos/arbol/arbol_frutal |
| Jardín de flores | Naturaleza | 5 | 2x2 | 32×32 | — | 11 | Provisional: objetos/objetos/flores_rosadas mide 16×16 y la huella 32×32 |
| Recinto pequeño | Recintos y cuidado | 1 | 3x3 | 48×48 | Cerca con puerta (abierta y cerrada) | 1 | Hecho: tiles/cerca |
| Comedero | Recintos y cuidado | 1 | 1x1 | 16×16 | Lleno y vacío | 1 | Hecho: objetos/objetos/comedero_lleno |
| Bebedero | Recintos y cuidado | 1 | 1x1 | 16×16 | Lleno y vacío | 1 | Hecho: objetos/objetos/bebedero_lleno |
| Tierra blanda | Recintos y cuidado | 1 | 1x1 | 16×16 | — | 2 | Hecho: objetos/objetos/tierra_blanda |
| Roca para asolearse | Recintos y cuidado | 2 | 1x1 | 16×16 | — | 2 | Hecho: objetos/objetos/roca_para_asolearse |
| Recinto mediano | Recintos y cuidado | 3 | 6x4 | 96×64 | Cerca con puerta (abierta y cerrada) | 2 | Hecho: tiles/cerca |
| Comedero grande | Recintos y cuidado | 3 | 1x1 | 16×16 | Lleno y vacío | 3 | Provisional: usa el de `Comedero` |
| Bebedero grande | Recintos y cuidado | 3 | 1x1 | 16×16 | Lleno y vacío | 3 | Provisional: usa el de `Bebedero` |
| Recinto grande | Recintos y cuidado | 4 | 8x6 | 128×96 | Cerca con puerta (abierta y cerrada) | 6 | Hecho: tiles/cerca |
| Aviario mediano | Recintos y cuidado | 4 | 5x4 | 80×64 | Cerca con puerta (abierta y cerrada) | 9 | Hecho: tiles/cerca |
| Plataforma alta | Recintos y cuidado | 4 | 1x1 | 16×16 | — | 6 | Falta (se ve el cartel) |
| Charco de barro | Recintos y cuidado | 4 | 1x1 | 16×16 | — | 10 | Falta (se ve el cartel) |
| Vegetación densa | Recintos y cuidado | 4 | 1x1 | 16×16 | — | 10 | Falta (se ve el cartel) |
| Túnel | Juguetes | 1 | 1x1 | 16×16 | — | 2 | Falta (se ve el cartel) |
| Pelota pequeña | Juguetes | 1 | 1x1 | 16×16 | — | 2 | Falta (se ve el cartel) |
| Laberinto de ramas | Juguetes | 2 | 1x1 | 16×16 | — | 6 | Falta (se ve el cartel) |
| Tronco para trepar | Juguetes | 2 | 1x1 | 16×16 | — | 2 | Falta (se ve el cartel) |
| Caja sorpresa | Juguetes | 3 | 1x1 | 16×16 | — | 6 | Falta (se ve el cartel) |
| Pelota | Juguetes | 3 | 1x1 | 16×16 | — | 2 | Falta (se ve el cartel) |
| Poste rascador | Juguetes | 4 | 1x1 | 16×16 | — | 6 | Falta (se ve el cartel) |
| Hamaca | Juguetes | 4 | 1x1 | 16×16 | — | 6 | Falta (se ve el cartel) |
| Columpio | Juguetes | 4 | 1x1 | 16×16 | — | 9 | Falta (se ve el cartel) |
| Pelota flotante | Juguetes | 4 | 1x1 | 16×16 | — | 9 | Falta (se ve el cartel) |
| Tronco hueco | Juguetes | 4 | 1x1 | 16×16 | — | 9 | Falta (se ve el cartel) |
| Cuerdas para colgarse | Juguetes | 4 | 1x1 | 16×16 | — | 9 | Falta (se ve el cartel) |
| Campanas | Juguetes | 4 | 1x1 | 16×16 | — | 10 | Falta (se ve el cartel) |
| Rompecabezas de comida | Juguetes | 4 | 1x1 | 16×16 | — | 10 | Falta (se ve el cartel) |
| Pelota grande | Juguetes | 4 | 1x1 | 16×16 | — | 10 | Falta (se ve el cartel) |
| Ramas colgantes | Juguetes | 4 | 1x1 | 16×16 | — | 10 | Falta (se ve el cartel) |
| Basurero | Servicios | 1 | 1x1 | 16×16 | — | 4 | Hecho: objetos/objetos/basurero |
| Banca | Servicios | 2 | 2x1 | 32×16 | — | 4 | Hecho: objetos/banca/banca |
| Baño | Servicios | 2 | 2x2 | 32×32 | — | 4 | Falta (se ve el cartel) |
| Mesa de pícnic | Servicios | 3 | 2x2 | 32×32 | — | 4 | Falta (se ve el cartel) |
| Mirador | Servicios | 4 | 2x2 | 32×32 | — | 4 | Falta (se ve el cartel) |
| Glorieta | Servicios | 5 | 3x3 | 48×48 | — | 11 | Falta (se ve el cartel) |
| Clínica veterinaria | Negocios | 1 | 3x3 | 48×48 | — | 2 | Falta (se ve el cartel) |
| Tienda de souvenirs | Negocios | 2 | 4x4 | 64×64 | — | 4 | Falta (se ve el cartel) |
| Puesto de comida | Negocios | 3 | 2x2 | 32×32 | — | 4 | Falta (se ve el cartel) |
| Cerca decorativa | Decoración | 1 | 1x1 | 16×16 | — | 3 | Falta (se ve el cartel) |
| Cartel de madera | Decoración | 1 | 1x1 | 16×16 | — | 3 | Hecho: objetos/objetos/cartel |
| Pajarera | Decoración | 2 | 1x1 | 16×16 | — | 3 | Falta (se ve el cartel) |
| Farol | Decoración | 3 | 1x1 | 16×16 | Apagado y encendido | 3 | Hecho: objetos/farol/apagado |
| Banderines | Decoración | 3 | 2x1 | 32×16 | — | 3 | Falta (se ve el cartel) |
| Arco de flores | Decoración | 3 | 2x1 | 32×16 | — | 3 | Falta (se ve el cartel) |
| Fuente | Decoración | 4 | 2x2 | 32×32 | — | 3 | Falta (se ve el cartel) |
| Reloj de sol | Decoración | 4 | 1x1 | 16×16 | — | 3 | Falta (se ve el cartel) |
| Cerca de piedra | Decoración | 4 | 1x1 | 16×16 | — | 3 | Falta (se ve el cartel) |
| Estatua | Decoración | 5 | 2x2 | 32×32 | — | 11 | Falta (se ve el cartel) |
| Entrada decorada | Decoración | 5 | 3x2 | 48×32 | — | 11 | Falta (se ve el cartel) |

Faltan 40 de 63 objetos.

## Tiles y mapas

| Qué | Tamaño | Cuadros | Semana | Estado |
| --- | --- | --- | --- | --- |
| Suelo del santuario (pasto, flores, gastado y tierra) | 16×16 | 8 variantes | 1 | Hecho, con las 4 estaciones por paleta |
| Camino de piedra (nivel 3) | 16×16 | 47 bordes y variantes del centro, como el de tierra | 3 | Falta |
| Agua congelada en invierno (decisión 20) | 16×16 | 47 bordes, sin animar | 8 | Falta |
| Mapa del bosque: suelo, sendero, árboles del borde, rocas, troncos y los puntos de recolección | 16×16 | Pasto y agua: 2–4 | 5 | Falta; se define con el mapa |
| Mapa de la selva: suelo, vegetación, río, lianas y los puntos de recolección | 16×16 | Agua: 2–4 | 9 | Falta; se define con el mapa |

## Efectos e íconos (16×16 px salvo que se diga otra cosa)

| Qué | Para qué | Semana | Estado |
| --- | --- | --- | --- |
| Corazón, nota, gota, burbuja, zzz, moneda, sol y luna | Reacciones del cuidado, dormir y HUD | 1 | Hecho |
| Heces (8×8), polvo y brillo (8×8), sombras | Limpieza y sensaciones | 1 | Hecho |
| Animal enfermo | Enfermedad y clínica | 2 | Falta |
| Nido con huevos (2 cuadros) | Tortuga, tucán y guacamayo mientras incuban (decisión 6) | 7 y 9 | Falta |
| Arbolito que brota | La ardilla esconde nueces y a veces brota uno | 6 | Falta |
| Astas en el suelo | El ciervo las bota al final del invierno y se venden en la tienda | 8 | Falta |
| Basura en el suelo (8×8) | Visitantes y conserje | 4 | Falta |
| Basurero volcado | El coatí da vuelta los basureros | 9 | Falta |
| Fruta echada a perder | Comedero del tucán sin cambiar | 9 | Falta |
| Gorro (8×8) | El mono capuchino se lo quita a un visitante | 10 | Falta |

## UI

| Qué | Tamaño | Semana | Estado |
| --- | --- | --- | --- |
| Íconos del HUD (sol, luna, moneda y campana) | 16×16 | 1 | Hecho (`iconos/hud`) |
| Fuente pixel con licencia libre | — | 1 | Hecho: Pixelify Sans (`UI/Fuentes`) |
| Íconos de las 7 categorías del modo edición | 16×16 | 3 | Falta |
| Necesidades del animal: comida, agua y diversión | 16×16 | 2 | Falta |
| Inventario: baya, hierba, rama, piedra y fruta | 16×16 | 5 | Falta (el arbusto con bayas está) |
| Corazones de amistad de los vecinos | 8×8 | 5 | Falta |
| Marco del diario y marco especial de las especies raras | — | 12 | Falta |
| Joystick y botones del HUD móvil | — | 12 | Falta |
| Escena en sepia de la introducción | 320×180 | 12 | Falta; el GDD no dice cuántas pantallas |
