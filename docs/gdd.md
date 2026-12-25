# Santuario Pixel — Documento de diseño y requerimientos

Dec 5, 2026 · @Renato

## Visión

Rescue Ranch (nombre provisional) es un juego cozy y gratuito de gestión en pixel art 2D, con vista cenital: el jugador rescata animales en misiones tipo RPG, los cuida para siempre en su santuario y lo convierte en un parque que recibe visitantes.

**Fantasía del jugador:** rescatar, sanar y darle un hogar a cada animal.

**Pilares**

1. **Cuidado:** cada animal necesita comer, beber, jugar y un recinto limpio para ser feliz, y se queda en el santuario para siempre; cada especie tiene además un rasgo propio que cambia cómo se cuida.
2. **Exploración y rescate:** zonas por descubrir, misiones con objetivos claros y obstáculos sin violencia (trampas, basura, clima).
3. **Crecimiento:** diseñar libremente el parque (caminos, arroyos, estanques, árboles, decoraciones y negocios) y desbloquear objetos de más valor al subir de nivel.

**Público:** jugadores casual y cozy, 10+ años.

**Referencias:** Stardew Valley (vista y ritmo de días), Moonstone Island (rescate y colección), Spiritfarer (tono cálido).

**Plataformas:** Android, PC y Web desde un solo proyecto de Unity.

**Idiomas:** español al lanzar; inglés y chino después.

**Modelo de negocio:** gratis. Las compras con dinero real solo cambian el aspecto (ropa del personaje y versiones exclusivas de estatuas, fuentes, puentes, lagunas y otras decoraciones). Un objeto pagado suma el mismo atractivo, cumple la misma función y se coloca pagando las mismas monedas que su equivalente gratis, y nunca da monedas, visitantes ni velocidad: sin pay-to-win. Los cosméticos se compran con una moneda premium, y una parte se regala jugando.

**Arte:** propio, hecho a mano para el juego.

## Loop de juego

Afuera se rescata; adentro, los animales felices atraen visitantes que pagan entrada y compran en la tienda de souvenirs, y ese dinero paga el parque y el siguiente rescate.

_(Diagrama «loop principal · 6 pasos entre el mundo y el santuario»: ver la versión en línea del documento.)_

- **Loop corto (minutos):** caminar, alimentar, limpiar recintos, recoger basura, recolectar.
- **Loop del día:** cuidar, decorar, atender a los visitantes y salir a misiones, sin límite de acciones; al dormir se guarda la partida y se cierra la caja del día.
- **Loop largo (semanas de juego):** subir de nivel el parque para desbloquear decoraciones, negocios, especies y zonas.

## Flujo del juego

El parque es el centro: desde ahí se sale al bosque, se aleja la cámara para gestionar y se duerme para cerrar el día.

_(Diagrama «flujo de pantallas y modos · 7 estados»: ver la versión en línea del documento.)_

La pausa (opciones, guardar y salir al menú) se abre desde cualquier pantalla.

### Controles por modo

| Modo | PC | Mando | Móvil |
| --- | --- | --- | --- |
| A pie (parque y bosque) | WASD; E para interactuar, B para construir, J para el diario y Esc o P para la pausa | Stick izquierdo o cruceta; A para interactuar, Y para construir, X para el diario, Menú para la pausa y B para volver | Joystick virtual y botón de acción |
| Vista de gestión | Rueda del mouse para alejar; arrastrar para mover la cámara | Gatillos LT y RT para alejar y acercar; stick derecho para mover la cámara | Pellizcar para alejar; arrastrar para mover la cámara |
| Modo edición | Clic para colocar, clic derecho para quitar, arrastrar para pintar caminos y agua, Ctrl+Z para deshacer | Stick izquierdo para el cursor; A coloca y, mantenida, pinta; X quita, Y deshace, LB y RB cambian de categoría y B sale | Tocar el catálogo, arrastrar para colocar o pintar, botón para quitar y otro para deshacer |

Los botones del mando se nombran como en uno de Xbox. Con un mando de PlayStation, el juego muestra sus símbolos: Cruz por A, Círculo por B, Cuadrado por X, Triángulo por Y, L1 y R1 por LB y RB, y L2 y R2 por LT y RT.

### Primera sesión (unos 15 minutos)

1. Una escena corta en sepia, de hace 20 años, abre la partida. Después creas tu personaje (nombre, piel, pelo y ropa) y llegas a un terreno vacío junto al bosque; Rosa, la guardaparques, te cuenta que hay animales heridos.
2. Aprendes a moverte y entras al bosque con ella.
3. Primera misión: encuentras un conejo atrapado en una red y lo liberas.
4. De vuelta, ella te regala un recinto pequeño, un comedero y un bebedero; aprendes el modo edición colocándolos.
5. Alimentas al conejo, le das agua, juegas con él y limpias su recinto hasta ver corazones.
6. Llegan los primeros 3 visitantes y pagan entrada.
7. Duermes: el recuento del día muestra ingresos y la barra de nivel. El tutorial termina y el parque queda abierto.

Después de esta introducción no hay más tutorial cerrado: cada mecánica se explica con un consejo corto la primera vez que aparece (primer animal enfermo, primera basura, primera cría, primer empleado).

## Características por sistema

Cada sistema es simple por sí solo; la profundidad sale de cómo se conectan: animales felices dan atractivo, el atractivo trae visitantes y los visitantes pagan el parque. Los números son un punto de partida para ajustar en las pruebas.

| Sistema | Cómo funciona |
| --- | --- |
| Necesidades | Cada animal tiene 3 barras de 0 a 100: comida, agua y diversión. Bajan con el tiempo, cada especie a su ritmo. Además, cada especie tiene un rasgo único (ver Especies del MVP). |
| Limpieza | Los animales dejan caquitas en su recinto cada cierto tiempo. El jugador las recoge a pie con una pala como parte del cuidado diario; un recinto sucio baja la felicidad de sus animales y el atractivo del parque. |
| Felicidad | Sale de las 3 barras y de la limpieza del recinto, más un extra si el recinto tiene su decoración favorita, que cambia de un animal a otro. Ícono sobre el animal: feliz, normal, triste o enfermo. |
| Cuidado | Comida y agua van en comederos y bebederos que el jugador rellena. La diversión sube al jugar con el animal (acción de 2 a 3 s) o con juguetes del recinto. Todo el cuidado se hace a pie. Desde el nivel 3 hay comederos y bebederos grandes que duran 3 días. |
| Enfermedad | Si la comida o el agua se quedan en 0 por medio día, el animal se enferma: está triste, no suma atractivo y preocupa a los visitantes. Se lleva a la clínica veterinaria y se cura en 1 día; con hierbas del bosque, en medio día. Nunca empeora ni muere. |
| Recintos | 3 tamaños con cerca y puerta incluidas: pequeño (3×3 casillas), mediano (6×4) y grande (8×6), más un aviario de 5×4 para aves. Cada especie pide un tamaño mínimo (en uno más grande caben más animales) y algunas necesitan agua dentro (la tortuga, un estanque). Con la caja de transporte se puede mover un animal a otro recinto de su especie. |
| Editor del parque | Grilla de tiles de 16 px. Caminos, arroyos y estanques se pintan y se conectan solos; árboles, decoraciones, recintos y negocios se colocan como objetos. Quitar un objeto devuelve el 100 % de su costo, para que experimentar no cueste. Los objetos se ajustan solos a la grilla, muestran una vista previa verde (cabe) o roja (no cabe) antes de colocarlos, y toda acción se puede deshacer. El tiempo se pausa mientras se edita. |
| Atractivo | Cada objeto y cada animal feliz suma puntos; una especie rara feliz suma el doble; un animal triste o enfermo no suma, y la basura y los recintos sucios restan. El total decide cuántos visitantes llegan al día. |
| Visitantes | Entran por la puerta, pagan entrada, caminan solo por los caminos y se detienen frente a los recintos. Muestran burbujas con lo que les gustó o les faltó. |
| Necesidades de visitantes | Descanso (bancas), hambre (puesto de comida), baño (baños) y basura: sin basurero cerca, la tiran al suelo y hay que recogerla. Se activan por nivel: basura en el 1, descanso y baño en el 2, comida en el 3. Un visitante satisfecho compra más y cuenta para subir de nivel. |
| Negocios | Tienda de souvenirs: productos de las especies del parque (peluche de conejo, taza de zorro); las especies raras tienen souvenirs exclusivos. Puesto de comida: snacks para visitantes con hambre. |
| Economía | Una sola moneda, que solo se gana jugando. Ingresos: entradas, souvenirs, snacks, premios y astas. Gastos: objetos, comida de los animales y, en la Reserva, sueldos y áreas extra. El detalle y su validación están en la sección Economía. |
| Niveles | Cada nivel pide metas concretas: animales rescatados, visitantes satisfechos y días sin animales enfermos. Cada nivel desbloquea objetos y especies. |
| Exploración | El bosque y la selva son mapas fijos de 2 a 3 pantallas cada uno; la selva se abre en el nivel 4. Se recolectan bayas (comida gratis), hierbas medicinales, ramas y piedras (para los encargos de los vecinos; los objetos solo cuestan monedas). |
| Misiones | La guardaparques (NPC) da 3 misiones de historia por zona (encontrar, liberar y traer al animal); la última de cada zona desbloquea su especie rara. Además, cada día aparecen 1 o 2 animales para rescatar en el bosque o la selva, según las especies desbloqueadas; primero aparecen las que el parque aún no tiene. Si no hay recinto compatible, el animal espera en una caja de transporte en la entrada. |
| Día y noche | Un día dura 15 minutos reales, y el tiempo se pausa en el modo edición. Los visitantes llegan solo de día. Se puede dormir cuando se quiera y no hay castigo por no dormir. |
| Cámara mixta | A pie, la cámara sigue al personaje. Al alejarla se pasa a la vista de gestión: íconos de necesidades sobre cada recinto y acceso al modo edición. |
| Diario | Reúne las fichas de todos los animales del santuario (ver Ficha y reproducción de cada animal). Las especies raras llevan un marco especial. |
| Cosméticos (post-MVP) | Ropa del personaje y versiones exclusivas de estatuas, fuentes, puentes, lagunas y otras decoraciones. Cada una es solo un aspecto: suma el mismo atractivo, cumple la misma función y se coloca pagando las mismas monedas que su equivalente gratis. Se compran con moneda premium; una parte se regala al subir de nivel. La moneda se compra con Google Play en Android, con códigos de itch.io en PC y Web, y con Steam cuando el juego llegue ahí. |
| Empleados (nivel 5) | Desde la Reserva se contratan 3 tipos: cuidador (comida, agua y juego), limpiador (heces de los recintos) y conserje (basura de los caminos). Cada uno atiende una zona del parque y cobra un sueldo diario, así un parque grande no se vuelve tedioso. |

### Editor sin fallos

El modo edición es el corazón del juego y no puede llegar con errores: cada regla vive en un solo lugar y se prueba de forma automática desde la semana 1.

| Regla | Cómo se garantiza |
| --- | --- |
| Una sola validación | La misma función decide si un objeto cabe en la vista previa, al colocarlo y al cargar la partida; nunca hay dos versiones de la regla. |
| La grilla manda | Cada celda sabe qué tiene encima (suelo, agua, camino, objeto). Nada se coloca fuera de la grilla ni encima de otra cosa. |
| La vista previa no miente | Verde solo si se puede colocar; rojo siempre con el motivo ("hay agua", "no alcanzan las monedas", "bloquea el camino"). |
| Nunca se bloquea el parque | Antes de confirmar se revisa que los visitantes sigan llegando a la tienda, a los negocios y a la puerta de cada recinto. |
| Recintos con animales | Un recinto con animales no se puede quitar; se puede mover entero, con sus animales dentro. |
| Deshacer exacto | Cada acción (colocar, mover, quitar, pintar) se guarda como un paso reversible; deshacer devuelve el parque y las monedas exactamente como estaban. |
| Cobro seguro | Las monedas se descuentan solo cuando el objeto queda colocado, y quitarlo devuelve el 100 % de su costo. |
| Guardado confiable | Se guarda al salir del modo edición; al cargar, la partida se valida con las mismas reglas y se repara si algo no cuadra. |
| Táctil preciso | En móvil la vista previa aparece un poco arriba del dedo para que se vea, y se coloca con un botón de confirmar. |

**Pruebas automáticas (Unity Test Framework):** pruebas de cada regla de la grilla y una prueba de estrés que hace miles de acciones al azar (colocar, mover, quitar, deshacer) y revisa después de cada una que no haya objetos superpuestos ni fuera de la grilla, que las monedas cuadren, que el parque siga conectado y que guardar y cargar deje todo igual. Corren cada vez que se cambia el código del editor.

### Personaje e historia

| Sistema | Cómo funciona |
| --- | --- |
| Editor de personaje | Al empezar: nombre, tono de piel, pelo y ropa inicial. El personaje se dibuja en capas, así que cada prenda cosmética cambia una sola capa. |
| Vecinos del pueblo | 3 vecinos de Aguas Tibias, el pueblo junto al parque, lo visitan; en el MVP no hay mapa de pueblo. Son Rosa, la guardaparques (misiones); Ana, la veterinaria (clínica), y Tito, el comerciante (comida para animales). |
| Historias cortas | Cada vecino tiene una historia breve y un nivel de amistad que sube al conversar y cumplir sus encargos. Sus escenas se desbloquean con el nivel del parque y la amistad, y recuerdan lo que hiciste por ellos. |

### Vecinos

Tres vecinos con historias emotivas y con humor, unidas por un misterio suave: por qué el bosque está lleno de animales heridos. La respuesta llega al convertir el parque en Reserva.

| Vecino | Rol en el juego | Personalidad | Lado cómico | Reto personal |
| --- | --- | --- | --- | --- |
| Rosa, la guardaparques (unos 50 años) | Da las misiones de rescate | Práctica y mandona con cariño; les habla a los animales como a personas | Tiene una guerra diaria con una ardilla que le roba el almuerzo | Carga con la culpa de no haber salvado la reserva de su madre; aprende a pedir ayuda |
| Ana, la veterinaria (unos 30 años) | Atiende la clínica | Brillante en su trabajo y torpe fuera de él | Les tiene pánico a las gallinas del pueblo | Dejó la ciudad después de dudar de sí misma; recupera la confianza en el parque |
| Tito, el comerciante (unos 65 años) | Vende la comida para animales | Charlatán y generoso; regatea por deporte | Exagera todo: "el mejor heno del hemisferio" | Viudo; iba con su esposa a la antigua reserva y vuelve a abrirse con los demás |

### El misterio de la Reserva Aurora

| Nivel del parque | Qué se descubre |
| --- | --- |
| 1 | Rosa te pide ayuda: el bosque está lleno de redes y cercas viejas, pero nadie dice de dónde salieron. |
| 2 | Ana encuentra en la clínica fichas antiguas con el sello de la "Reserva Aurora". |
| 3 | Tito muestra su colección de entradas de la Reserva Aurora y cuenta que cerró de un día para otro hace 20 años. |
| 4 | En el fondo del bosque, cerca del pueblo, aparecen las ruinas del gran invernadero de la antigua reserva y, detrás, el camino a la selva: sus animales tropicales descienden de los que escaparon del invernadero. |
| 5 | Rosa revela que su madre fundó la Reserva Aurora y tuvo que cerrarla al enfermar; las cercas cayeron y los animales quedaron sueltos. Tu parque recupera el nombre de la reserva en una escena final con los 3 vecinos y una carta de la fundadora. |

### Misiones de historia

Rosa da 6 misiones, 3 por zona. Cada una tiene tres pasos (encontrar, liberar y traer), estrena un tipo de rescate que después aparece en los rescates diarios y deja una pista del misterio. Duran de 5 a 10 minutos, no tienen tiempo límite y no se pueden fallar: si el animal se asusta, se aleja un poco y se vuelve a intentar. Rosa avisa por carta la mañana en que una misión queda disponible, y espera sin apuro.

Todas las escenas, cartas y diálogos de la historia, incluidas las escenas de amistad, los encargos y los textos de los rescates diarios, están escritos en [Rescue Ranch — Guion de la historia](https://claude.ai/artifact/64kt3hmV7AxwMa3pFRxxkk).

| Misión | Aparece | Animal | Recompensa |
| --- | --- | --- | --- |
| 1. La red del sendero | Día 1, en el tutorial | Conejo (Copito) | Recinto pequeño, comedero y bebedero |
| 2. La laguna de los plásticos | Al llegar al nivel 2 | Tortuga (Placa) | 300 monedas |
| 3. El invernadero | Al llegar al nivel 4 | Panda rojo (Brasa), rara | 800 monedas y el camino a la selva |
| 4. Más allá del vapor | Al terminar la misión 3 | Coatí (Tarro) | 600 monedas; tucán, capibara y aviario |
| 5. El gorro de Rosa | Con 3 animales de la selva | Mono capuchino (Gorro) | 900 monedas; perezoso y guacamayo |
| 6. La niebla | Con 6 animales de la selva | Okapi (Niebla), rara | 1.500 monedas y el tapir |

**1. La red del sendero** (bosque, día 1)

- Encontrar: Rosa te lleva por el sendero hasta un conejo enredado en una red vieja.
- Liberar: mantienes el botón de acción 2 a 3 segundos para soltar la red sin asustarlo.
- Traer: lo llevas en la caja de transporte al recinto que te regala Rosa.
- Pista: la red tiene una etiqueta desteñida con una "A". Rosa la guarda sin decir nada.
- Estrena el rescate de red o cerca.

**2. La laguna de los plásticos** (bosque, nivel 2)

- Encontrar: Rosa oye chapoteos en una laguna llena de basura.
- Liberar: recoges 5 basuras de la orilla y sacas a la tortuga, enredada entre bolsas.
- Traer: necesita un recinto con estanque y una roca al sol; Rosa te recuerda armarlo antes de volver.
- Pista: el caparazón lleva una placa con las letras "R. A.". Ana encuentra en la clínica fichas antiguas con el mismo sello: Reserva Aurora.
- Estrena el rescate de basura.

**3. El invernadero** (bosque, nivel 4)

- Encontrar: tras una tormenta, un árbol caído corta el sendero del fondo del bosque; despejas el paso moviendo ramas y piedras.
- Liberar: detrás aparecen las ruinas del gran invernadero, cubiertas de bambú silvestre. Un panda rojo tirita en una viga alta: acercas una escalera vieja y lo llamas con un brote de bambú.
- Traer: necesita un recinto mediano con árboles y plataforma alta.
- Pista: Tito reconoce el invernadero, donde se sacó la última foto con su esposa. Desde el fondo sube vapor: hay un camino hacia un valle tibio.
- Estrena el rescate por tormenta. Desbloquea el panda rojo, que desde ahí aparece en 1 de cada 10 rescates del bosque.

**4. Más allá del vapor** (selva, después de la misión 3)

- Encontrar: el camino baja a un valle con termas, donde las plantas del invernadero se volvieron selva. Un coatí corre en círculos.
- Liberar: tiene el hocico atrapado en un tarro viejo; lo calmas con fruta y huevo, y se lo sacas.
- Traer: Rosa te enseña el aviario, y la selva queda abierta para los rescates diarios.
- Pista: entre la maleza hay letreros de la reserva que dicen "Zona tropical": los animales de la selva descienden de los que escaparon del invernadero.
- Estrena el mapa de la selva. Desbloquea tucán, capibara, coatí y el aviario.

**5. El gorro de Rosa** (selva, con 3 animales de la selva)

- Encontrar: un mono capuchino le roba el gorro a Rosa y huye por las copas. Sigues sus huellas y lo que va botando, mientras Rosa jura que es amigo de la ardilla.
- Liberar: lo encuentras colgando de una cuerda vieja del invernadero, enredado con el gorro. Lo sueltas y te devuelve el gorro, más o menos.
- Traer: necesita un recinto mediano con árboles y un rompecabezas de comida.
- Pista: en una cabaña de cuidadores hay una foto borrosa de una mujer con una niña. Rosa dice que no las reconoce.
- Estrena el rescate siguiendo huellas. Desbloquea perezoso, guacamayo y mono.

**6. La niebla** (selva, con 6 animales de la selva)

- Encontrar: al amanecer, una niebla espesa cubre la selva y aparece un okapi muy tímido; solo puedes avanzar cuando no te mira.
- Liberar: tiene una pata enredada en alambre viejo. Ana llega con su maletín, duda, y con tus hierbas lo cura ahí mismo: es su primer rescate fuera de la clínica.
- Traer: el okapi te sigue hasta un recinto grande con vegetación densa.
- Pista: en la estación de la selva aparece una libreta con dibujos de cada especie, firmada "A.". Rosa se la guarda: "Cuando el parque esté listo, les cuento".
- Estrena el rescate de animal tímido. Desbloquea el tapir y el okapi, que desde ahí aparece en 1 de cada 10 rescates de la selva.

Al llegar a la Reserva, Rosa cumple su palabra: la libreta era de su madre, Aurora, la fundadora. Es la escena final del misterio, con los 3 vecinos y la carta.

**Tipos de rescate diario**

| Tipo | Qué se hace | Lo estrena |
| --- | --- | --- |
| Red o cerca | Mantener el botón para soltarla | Misión 1 |
| Basura | Recoger 3 a 5 basuras alrededor del animal | Misión 2 |
| Tormenta | Despejar el paso moviendo ramas o piedras | Misión 3 |
| Huellas | Seguir el rastro hasta el animal | Misión 5 |
| Animal tímido | Acercarse solo cuando no mira | Misión 6 |

Cada rescate diario usa uno de estos tipos, dura de 1 a 3 minutos y tampoco se puede fallar. Un tipo aparece en los rescates diarios solo después de su misión.

### Amistad

Cada vecino tiene de 0 a 5 corazones, que suben al conversar con él una vez al día y al cumplir sus encargos. Cada corazón da una sola recompensa, que llega al día siguiente por carta o con una visita, nunca varias de golpe.

| Corazones | Rosa | Ana | Tito |
| --- | --- | --- | --- |
| 1 | Carta de bienvenida | Carta de bienvenida | Carta de bienvenida |
| 2 | Escena: la guerra con la ardilla | Escena: el ataque de las gallinas | Escena: la historia de su esposa |
| 3 | Marca en el mapa dónde hay rescates ese día | Las curas en la clínica tardan menos | La comida para animales cuesta 20 % menos |
| 4 | Banca tallada por su madre (exclusiva) | Fuente para aves (exclusiva) | Carrito de helados antiguo de la reserva (exclusivo) |
| 5 | Escena: el álbum de fotos de su madre | Escena: por qué dejó la ciudad | Escena: la entrada que nunca usó |
| Después del 5 | De vez en cuando rellena un comedero | De vez en cuando revisa a un animal enfermo | De vez en cuando recoge la basura de un camino |

### Encargos de los vecinos

Cada vecino pide un encargo a la vez y, al cumplirlo, trae el siguiente a la mañana siguiente. Los encargos dan amistad y nunca monedas, así la economía validada no cambia. No vencen, se pueden saltar sin castigo y usan lo que se recolecta afuera: cada mañana el bosque repone unas 8 ramas, 6 piedras, 4 hierbas y 8 bayas, y la selva suma frutas, ramas y hierbas.

| Acción | Amistad |
| --- | --- |
| Conversar con el vecino, una vez al día | +1 punto |
| Cumplir un encargo | +3 puntos |
| Corazones 1 a 5 | Con 5, 12, 21, 32 y 45 puntos en total |

Con un encargo cada 2 días, el jugador típico llega a 3 corazones cerca del día 9, a 4 cerca del 13 y a 5 cerca del 18, el ritmo que supone la simulación. Las escenas de 5 corazones esperan su momento en la historia: la de Tito, al nivel 3, cuando ya mostró sus entradas, y la de Rosa, a la Reserva, justo después de la revelación.

| # | Rosa (sendero y bosque) | Ana (salud) | Tito (tienda y pueblo) |
| --- | --- | --- | --- |
| 1 | Traer 5 ramas para arreglar el letrero del sendero | Traer 3 hierbas para el botiquín | Traer 4 bayas para "la mejor mermelada del hemisferio" |
| 2 | Sacar 3 basuras del arroyo del bosque | Llenar todos los bebederos antes del mediodía | Buscar 4 piedras lisas para su mostrador |
| 3 | Encontrar su almuerzo: la ardilla lo escondió en uno de 3 escondites | Limpiar 3 recintos seguidos | Alimentar a 3 animales distintos con su comida favorita |
| 4 | Jugar con un animal hasta verlo feliz | Sacar a las gallinas de la clínica, porque ella no se atreve | Llevar un pedido de heno a la clínica de Ana |
| 5 | Traer 4 piedras para marcar un sendero nuevo | Revisar con su lupa las barras de 3 animales | Plantar 3 flores cerca de la entrada |
| 6 | Acompañarla a revisar las cercas viejas del bosque | Llevar 3 animales pequeños al pesaje | Regatear con él el precio de su sombrero, solo por deporte |

Después del sexto, los encargos se repiten con otras cantidades y otros animales.

### Crecimiento a largo plazo

| Sistema | Cómo funciona |
| --- | --- |
| Terreno | El parque empieza pequeño y cada nivel abre una franja nueva de terreno: 192, 336, 504, 1.250 y 1.700 casillas. |
| Áreas extra (nivel 5) | Desde la Reserva se pueden comprar 7 áreas extra de 12×12 casillas con monedas del juego, nunca con moneda premium: de 3.000 a 23.000 monedas, cada una más cara que la anterior. Son para quien se queda sin espacio. |
| Crías | Un macho y una hembra adultos de la misma especie, en el mismo recinto, felices los 5 días anteriores, en su temporada de celo y con lugar libre, pueden tener crías. Cada especie tiene su ritmo, como en la naturaleza: los conejos tienen varias camadas al año y el ciervo, una cría al año (ver Ficha y reproducción de cada animal). Las crías cuentan para las metas de nivel. |
| Estaciones | 4 estaciones de unos 7 días cada una. Cambian los colores del parque, la cantidad de visitantes y los animales que aparecen para rescatar; en invierno los animales comen más. La interfaz no muestra el nombre de la estación: se reconoce por los colores del mapa y por la fecha. El juego ocurre en el hemisferio sur: si hace falta nombrar meses, la primavera va de septiembre a noviembre y el verano, de diciembre a febrero. |
| Segunda zona | La selva, con tucán, perezoso y capibara. Se abre en el nivel 4, al completar la 3.ª misión del bosque, y es necesaria para llegar a la Reserva, que pide 12 de sus animales. |

### Especies del MVP

El MVP tiene 16 especies: 8 del bosque y 8 de la selva. Cada zona tiene 1 especie rara que se desbloquea con su última misión y luego aparece en 1 de cada 10 rescates de esa zona. Las raras suman el doble de atractivo, tienen souvenirs exclusivos y un marco especial en el diario. La fauna del resto del mundo llegará con zonas nuevas.

| Especie | Zona | Se desbloquea | Recinto | Come | Juega con | Rasgo único |
| --- | --- | --- | --- | --- | --- | --- |
| Conejo | Bosque | Nivel 1 | Pequeño | Zanahorias | Túnel | Excava: necesita una zona de tierra blanda en su recinto o se aburre rápido |
| Erizo | Bosque | Nivel 1 | Pequeño | Fruta | Pelota pequeña | Nocturno: duerme de día, y hay que alimentarlo y jugar con él de noche; en invierno hiberna y casi no come |
| Ardilla | Bosque | Nivel 2 | Pequeño con árbol | Nueces | Laberinto de ramas | Esconde nueces en el parque; a veces brota un arbolito que se puede mover o quitar |
| Tortuga | Bosque | Nivel 2 | Pequeño con estanque | Lechuga | Tronco para trepar | Necesita una roca al sol; en invierno hiberna y casi no come |
| Mapache | Bosque | Nivel 3 | Pequeño | Pescado y fruta | Caja sorpresa | Lava su comida: necesita agua junto al comedero |
| Zorro rojo | Bosque | Nivel 3 | Mediano | Croquetas y bayas | Pelota | Curioso: si se aburre, cava bajo la cerca y pasea por el parque hasta que lo devuelves |
| Ciervo | Bosque | Nivel 4 | Grande | Hojas y manzanas | Poste rascador | Bota sus astas al final del invierno; se pueden vender en la tienda |
| **Panda rojo (rara)** | Bosque | 3.ª misión del bosque | Mediano con árboles | Bambú | Hamaca | Solo come bambú y necesita una plataforma alta para dormir |
| Tucán | Selva | 1.ª misión de la selva | Aviario mediano | Fruta tropical | Columpio | Solo come fruta fresca: la que no se cambia a diario se echa a perder |
| Capibara | Selva | 1.ª misión de la selva | Mediano con estanque | Pasto y sandía | Pelota flotante | Sociable: se pone triste si está sola |
| Coatí | Selva | 1.ª misión de la selva | Mediano | Fruta y huevos | Tronco hueco | Hurga en la basura: da vuelta los basureros cerca de su recinto |
| Perezoso | Selva | 2.ª misión de la selva | Mediano con árboles | Hojas | Cuerdas para colgarse | Duerme casi todo el día y se estresa si los visitantes pasan muy cerca |
| Guacamayo | Selva | 2.ª misión de la selva | Aviario mediano | Semillas | Campanas | Imita sonidos: si está feliz, conversa con los visitantes y los deja más satisfechos |
| Mono capuchino | Selva | 2.ª misión de la selva | Mediano con árboles | Fruta y nueces | Rompecabezas de comida | Travieso: si se aburre, les quita los gorros a los visitantes cercanos |
| Tapir | Selva | 3.ª misión de la selva | Grande con estanque | Hojas y fruta | Pelota grande | Necesita un charco de barro en su recinto |
| **Okapi (rara)** | Selva | 3.ª misión de la selva | Grande | Hojas | Ramas colgantes | Muy tímido: necesita vegetación densa para esconderse |

### Ficha y reproducción de cada animal

Cada animal es único: tiene nombre y una ficha que se abre al tocarlo o desde el diario.

| Dato | Qué muestra |
| --- | --- |
| Nombre | Se puede cambiar cuando quieras, gratis, con el lápiz junto al nombre en la ficha: de 1 a 12 letras, sin repetir el de otro animal del santuario, con ideas según la especie y el sexo y un botón Otra idea. Pasa por un filtro de palabras ofensivas (es un juego para toda la familia). El diario, la historia y los diálogos usan el nombre nuevo. Los animales de las misiones llegan con nombre, pero también se pueden renombrar; a cada cría se le pone nombre al nacer, con la misma ventana |
| Especie y sexo | Macho o hembra, con símbolo y palabra. Las especies raras llevan un marco especial |
| Edad | Cría o adulto; las crías muestran cuántos días les faltan para crecer |
| Peso | Dentro del rango real de su especie. Las crías nacen livianas y llegan a su peso adulto al crecer |
| Personalidad | Una de 6, con su efecto en una línea |
| Le gusta | La comida y el juguete de su especie, y una decoración favorita propia: flores, arbusto, roca, tronco caído, hongos o pajarera |
| Necesidades | Barras de comida, agua y diversión (de 0 a 100), limpieza del recinto y su estado: feliz, normal, triste o enfermo |
| Crías | Temporada de celo de su especie, y si puede tener crías ahora o por qué no: falta pareja, no es temporada, no hay lugar, no está feliz o está descansando. Si espera crías, cuántos días faltan |
| Historia | Cómo llegó (misión, rescate o nacimiento, con sus padres), el día de llegada y sus crías |

El estado sale de las barras: la felicidad es su promedio, resta 20 si el recinto está sucio y suma 10 si tiene su decoración favorita. Es feliz desde 70, normal de 40 a 69 y triste bajo 40; se enferma si la comida o el agua quedan en 0 medio día.

| Personalidad | Efecto en el cuidado |
| --- | --- |
| Glotón o glotona | Su comida baja 25 % más rápido |
| Juguetón o juguetona | Su diversión baja 25 % más rápido, pero jugar con él la llena el doble |
| Dormilón o dormilona | Sus barras bajan 15 % más lento |
| Tímido o tímida | Con visitantes pegados a la cerca, su diversión baja más rápido; un arbusto o una roca en el recinto lo calman |
| Sociable | Con otro de su especie en el recinto, su diversión baja más lento; solo, más rápido |
| Ordenado u ordenada | Ensucia la mitad |

La personalidad cambia el cuidado, nunca las monedas.

**Reproducción**

- Hace falta un macho y una hembra adultos de la misma especie, en el mismo recinto, los dos felices los 5 días anteriores, en la temporada de celo de su especie y con lugar libre. Cada día que se cumple, la hembra tiene un 30 % de probabilidad de quedar preñada.
- Cada especie tiene su ritmo, como en la naturaleza: un año de juego son 28 días (las 4 estaciones) y las gestaciones están escaladas a ese año. Los conejos tienen varias camadas al año; el ciervo, una cría al año, y el tapir, una cada dos.
- La camada se ajusta al lugar libre del recinto. El recinto de cada especie es el mínimo: en uno más grande caben más animales y más crías.
- Con la caja de transporte se puede mover un animal a otro recinto de su especie, para formar una pareja o hacer lugar.
- En la selva, gracias al valle tibio, las especies se reproducen todo el año. El erizo y la tortuga hibernan en invierno y casi no comen.
- Después de un parto, la madre descansa entre 4 días (conejo) y 44 (mono capuchino). El detalle de cada especie está en la hoja Especies del catálogo.

| Especie | Peso adulto | Celo | Gestación | Crías por parto | Adulta a los | Crías al año por pareja |
| --- | --- | --- | --- | --- | --- | --- |
| Conejo | 1,2–2,5 kg | Primavera a otoño | 3 días | 2–4 | 7 días | 7,3 |
| Erizo | 0,6–1,2 kg | Primavera y verano | 3 días | 1–3 | 21 días | 2,9 |
| Ardilla | 0,25–0,35 kg | Primavera y verano | 3 días | 1–3 | 21 días | 2,9 |
| Tortuga | 0,4–1,5 kg | Primavera | 6 días (huevos) | 1–2 | 28 días | 1,4 |
| Mapache | 4–9 kg | Invierno | 5 días | 1–3 | 21 días | 1,8 |
| Zorro rojo | 4–8 kg | Invierno | 4 días | 1–3 | 21 días | 1,8 |
| Ciervo | 60–150 kg | Otoño | 16 días | 1 | 28 días | 0,8 |
| Panda rojo | 3–6 kg | Invierno | 9 días | 1–2 | 28 días | 1,3 |
| Tucán | 0,5–0,9 kg | Todo el año | 2 días (huevos) | 1–2 | 28 días | 1,7 |
| Capibara | 35–65 kg | Todo el año | 11 días | 1–3 | 28 días | 1,6 |
| Coatí | 3–7 kg | Todo el año | 6 días | 1–3 | 28 días | 1,6 |
| Perezoso | 4–8 kg | Todo el año | 21 días | 1 | 28 días | 0,6 |
| Guacamayo | 0,9–1,5 kg | Todo el año | 2 días (huevos) | 1–2 | 28 días | 1,4 |
| Mono capuchino | 2,5–4 kg | Todo el año | 12 días | 1 | 28 días | 0,5 |
| Tapir | 150–300 kg | Todo el año | 28 días | 1 | 28 días | 0,5 |
| Okapi | 200–350 kg | Todo el año | 28 días | 1 | 28 días | 0,5 |

Las crías al año salen de la simulación: una pareja siempre feliz y con lugar, durante 10 años de juego. El ciervo calza con las estaciones: se aparea en otoño y la cría nace en primavera. Con estas reglas se volvió a probar la economía: las metas no cambian y la Reserva llega cerca del día 27.

**Animales de las misiones**

| Animal | Nombre | Sexo | Peso | Personalidad | Decoración favorita |
| --- | --- | --- | --- | --- | --- |
| Conejo | Copito | Macho | 1,8 kg | Sociable | Flores |
| Tortuga | Placa | Hembra | 1,3 kg | Dormilona | Arbusto |
| Panda rojo | Brasa | Hembra | 4,4 kg | Tímida | Hongos |
| Coatí | Tarro | Macho | 5,2 kg | Glotón | Tronco caído |
| Mono capuchino | Gorro | Macho | 3,3 kg | Juguetón | Pajarera |
| Okapi | Niebla | Hembra | 260 kg | Ordenada | Roca decorativa |

Placa es la más vieja del santuario: su placa dice que vivió en la Reserva Aurora hace más de 20 años. Los demás animales reciben sexo, peso, personalidad y decoración favorita al azar cuando llegan.

**Animales al revés**

Uno de cada 50 animales nuevos de cada especie llega con los colores invertidos, como los shiny de Pokémon. Es solo aspecto: come, juega, atrae visitantes y cuesta lo mismo que uno normal, así que la economía validada no cambia.

- **Probabilidad:** 2 % por cada animal nuevo, que se sortea al rescatarlo o al nacer. No hay garantía ni herencia: las crías de un animal al revés tienen la misma probabilidad que cualquiera.
- **Quiénes:** todas las especies, también las raras, así que un panda rojo o un okapi al revés sale en 1 de cada 500 rescates de su zona. Los 6 animales de las misiones nunca salen al revés.
- **Cómo se ve:** se invierten los colores del cuerpo, pero no el contorno ni la sombra del suelo. Si el cuerpo queda oscuro, los ojos también se invierten para que se sigan viendo.
- **En Unity:** un shader invierte los colores del sprite salvo una lista de colores protegidos por especie (contorno y sombra), y cada especie indica si sus ojos se invierten. No hace falta dibujar sprites nuevos; si alguna especie queda fea, se le pinta una paleta a mano.
- **Cómo se nota:** al aparecer suelta un destello con un sonido propio, la ficha muestra el sello «Al revés» y su historia lo menciona, y el diario cuenta cuántos hay de cada especie. Los visitantes que pasan le sacan fotos, pero es solo animación: no cambia la satisfacción.

Con el jugador típico de la simulación (300 partidas, sin contar los 6 animales de las misiones):

| Día | Animales nuevos que cuentan (mediana) | Al revés esperados | Probabilidad de ver al menos uno |
| --- | --- | --- | --- |
| 12 | 11 | 0,2 | 20 % |
| 27, la Reserva | 29 | 0,6 | 44 % |
| 45 | 54 | 1,1 | 66 % |
| 60 | 75 | 1,5 | 78 % |

Casi la mitad de los jugadores ve uno antes de la Reserva y 4 de cada 5 antes del día 60; al resto le toma más tiempo, y por eso el primero se siente especial. Las escenas y bromas de los vecinos están en el guion de la historia.

### Niveles del parque

Con el bosque se llega hasta el nivel 4, y cada nivel abre una franja nueva de terreno. La selva se abre en el nivel 4, y la Reserva cuesta el triple que el nivel anterior: pasar del 3 al 4 toma unos 5 días, y del 4 al 5, unos 15. Con días de 15 minutos, la Reserva llega tras casi 7 horas de juego. Los visitantes satisfechos se cuentan en total desde el día 1, y se sube de nivel al dormir.

| Nivel | Nombre | Para subir se necesita | Desbloquea objetos | Especies | Momento aprox. |
| --- | --- | --- | --- | --- | --- |
| 1 | Refugio | Inicio | Camino de tierra, cerca de madera, recinto pequeño, comedero, bebedero, clínica veterinaria, basurero, árbol, arbusto, flores | Conejo, erizo | Día 1 |
| 2 | Santuario | 3 animales rescatados y 40 visitantes satisfechos | Arroyo, estanque, puente, banca, baño, tienda de souvenirs | Ardilla, tortuga | Día 3 |
| 3 | Parque | 6 animales, 200 visitantes satisfechos y 3 días seguidos que terminan sin animales enfermos | Camino de piedra, farol, recinto mediano, puesto de comida, juguetes nuevos, comederos y bebederos grandes | Mapache, zorro rojo | Día 7 |
| 4 | Parque popular | 10 animales, con al menos 1 de cada una de las 6 especies del bosque, y 600 visitantes satisfechos | Recinto grande, mirador, árboles grandes, fuente | Ciervo; se abre la selva, cuyas especies llegan con sus misiones | Día 12 |
| 5 | Reserva | El triple que el nivel 4: 30 animales, al menos 12 de la selva, y 1.800 visitantes satisfechos | Empleados (cuidador, limpiador, conserje), compra de áreas extra, estatua, jardín de flores, entrada decorada, más productos en la tienda | — | Día 27 aprox. |

El catálogo completo, con costo, atractivo y tamaño de los 63 objetos, está en [Rescue Ranch — Catálogo de objetos](https://claude.ai/artifact/QK4Qdd6rGiqfT6X9NNL5Qa).

## Economía

Una sola moneda, que solo se gana jugando. Se probó con una simulación día a día: 5 tipos de jugador con 400 partidas de 60 días cada uno, más 8 casos extremos. El jugador típico llega a cada nivel el día previsto, ninguna partida queda con saldo negativo y ninguna se bloquea. Los valores, las pruebas y el día a día están en las hojas Economía, Simulación y Día a día del [catálogo](https://claude.ai/artifact/QK4Qdd6rGiqfT6X9NNL5Qa).

Los animales felices y la decoración suman atractivo, el atractivo trae visitantes y los visitantes pagan entrada, souvenirs y snacks; con eso se pagan recintos, comida y decoración, y en la Reserva, sueldos y áreas. Quitar un objeto devuelve exactamente lo que se pagó, así que decorar nunca es una pérdida.

### Ingresos

| Fuente | Cuánto | Desde |
| --- | --- | --- |
| Entradas | 8, 9, 10, 11 y 12 monedas por visitante, según el nivel | Nivel 1 |
| Souvenirs | Compra el 25 % de los visitantes más un 35 % según su satisfacción. Gasto medio: 4 + 0,5 por especie del parque + 2 por especie rara, con tope 12 (15 en la Reserva). Cada tienda atiende 120 compradores al día | Nivel 2 |
| Snacks | La mitad de los visitantes tiene hambre; cada venta deja 3 monedas y cada puesto vende hasta 60 al día | Nivel 3 |
| Premios de nivel | 500, 800, 1.500 y 3.000 al llegar a los niveles 2, 3, 4 y 5 | Una vez |
| Premios de misión | Bosque 2: 300 · Bosque 3: 800 · Selva 1: 600 · Selva 2: 900 · Selva 3: 1.500, más o menos lo que cuesta alojar a su animal | Una vez |
| Astas del ciervo | 80 por ciervo adulto al final de cada invierno | Nivel 4 |
| Inicio | 600 monedas, la clínica y el kit del tutorial (recinto pequeño, comedero y bebedero) | Día 1 |

### Gastos

| Gasto | Cuánto | Regla |
| --- | --- | --- |
| Objetos del catálogo | De 2 a 1.200 monedas | Quitar devuelve exactamente lo pagado |
| Comida de los animales | Ración diaria: recinto pequeño 3, mediano 6, grande 9, aviario 5; raras ×1,5; invierno ×1,25 (la tortuga y el erizo hibernan y comen ¼); Tito con 3 corazones, −20 % | Hasta 4 bayas o frutas recolectadas por zona reemplazan raciones cada día |
| Sueldos | Cuidador 150, limpiador 100 y conserje 100 al día | Desde la Reserva. Cuidador y limpiador atienden 6 recintos cada uno; el conserje, unos 150 visitantes |
| Áreas extra | 3.000, 4.500, 6.500, 9.000, 12.500, 17.000 y 23.000 | Desde la Reserva, de 12×12 casillas, solo con monedas del juego |
| Gratis | Agua, clínica, hierbas y comida básica | La comida básica no enferma, pero deja al animal como mucho "normal" |

### Visitantes y satisfacción

| Regla | Valor |
| --- | --- |
| Visitantes al día | 8 + 2,9 × atractivo elevado a 0,65, ±10 % al azar; verano +15 % e invierno −15 %. Cada punto de atractivo trae algo menos que el anterior, así un parque grande no se dispara |
| Aforo por nivel | 50, 100, 160, 230 y 300 visitantes al día. 300 al día son unos 50 a la vez, el límite de RNF-02; subir de nivel amplía el aforo |
| Satisfacción | 60 % + 40 % × felicidad media de los animales, −3 % por animal enfermo; cada necesidad activa que no alcanza para todos resta hasta 30 %; mirador y guacamayo feliz suman 3 % cada uno; tope 97 % |
| Servicios | Un basurero alcanza para 25 visitantes al día, un asiento para 8, un baño para 40 y un puesto para 60 ventas |

### Rescates, crías y terreno

| Regla | Valor |
| --- | --- |
| Rescates | Días 2 y 3: uno seguro cada día. Desde el día 4: uno al día y 25 % de probabilidad de un segundo |
| Qué especie aparece | Primero las desbloqueadas que el parque aún no tiene; las raras, en 1 de cada 10 rescates de su zona |
| Bosque o selva | Mientras falten animales de la selva para la Reserva, 2 de cada 3 rescates salen allá; después, mitad y mitad |
| Sin lugar | El animal espera en la caja de transporte; con la caja ocupada, el rescate del día se puede dejar pasar sin castigo |
| Misiones de historia | Bosque 2 desde el nivel 2; Bosque 3 en el nivel 4, y abre el camino a la selva; Selva 2 con 3 animales de la selva y Selva 3 con 6 |
| Crías | Macho y hembra adultos del mismo recinto, felices los 5 días anteriores, en su temporada de celo y con lugar libre: 30 % de probabilidad al día de que la hembra quede preñada. Gestación, camada y descanso dependen de la especie (ver Ficha y reproducción de cada animal) |
| Terreno | 192, 336, 504, 1.250 y 1.700 casillas por nivel, más 144 por área extra (hasta 2.708) |

### Protecciones

| Riesgo | Cómo se evita |
| --- | --- |
| Saldo negativo | Nada se cobra si no alcanzan las monedas; no existen las deudas |
| Quedarse sin monedas | Comida básica, clínica y hierbas gratis; los visitantes siguen pagando y quitar objetos devuelve lo pagado. En la prueba, tras quedar en 0 se vuelve a 1.000 monedas en 2 días |
| Sueldos impagos | Ese día los empleados no vienen, y vuelven solos cuando hay monedas |
| Sin espacio para un recinto | Quitar decoración libera espacio y devuelve el 100 %; el aviso dice cuánto espacio falta |
| Una especie que nunca aparece | Los rescates priorizan las especies que faltan: la meta del nivel 4 no depende de la suerte |
| Meta de días sin enfermos | Cuenta los días que terminan sin enfermos (curar con hierbas el mismo día vale), así un parque grande no la vuelve imposible |
| Juntar monedas repitiendo acciones | Todo ingreso depende del día (visitantes, rescates, cosechas), nunca de repetir una acción |
| Abusar de las devoluciones | Se devuelve lo pagado por ese objeto; regalos de amistad, arbolitos de la ardilla y objetos premium vuelven al inventario sin dar monedas |
| Pay-to-win | El objeto premium es solo un aspecto: se coloca pagando las mismas monedas que el normal. La moneda premium nunca se convierte en monedas ni compra áreas |

### Resultados de la simulación

Día en que se llega a cada nivel (mediana; entre paréntesis, 8 de cada 10 partidas):

| Jugador | Nivel 2 | Nivel 3 | Nivel 4 | Reserva |
| --- | --- | --- | --- | --- |
| Típico | 3 | 7 | 12 | 27 (24–30) |
| Rápido | 3 | 7 | 12 | 23 (21–26) |
| Relajado | 3 | 8 | 13 | 34 (30–40) |
| Nunca decora | 3 | 7 | 13 | 28 (26–31) |
| Gasta todo en decoración | 3 | 6 | 11 | 28 (25–31) |

Los 2.000 jugadores llegan a la Reserva antes del día 60. En los casos extremos (quedar en 0 monedas, 3 días de descuido, 5 días sin rescatar, no contratar empleados, no comprar áreas), el peor retraso para llegar a la Reserva es de 1 día.

### Ritmo del dinero del jugador típico

| Nivel | Visitantes al día | Ingreso al día | En qué se va |
| --- | --- | --- | --- |
| 1 Refugio | 18 | 140 | Recintos y basureros |
| 2 Santuario | 47 | 470 | Tienda, bancas, baños y especies nuevas: el momento más apretado |
| 3 Parque | 87 | 1.350 | Recintos medianos, comederos grandes y decoración (un tercio) |
| 4 Parque popular | 206 (aforo 230) | 3.950 | Selva y decoración (70 %) |
| 5 Reserva | 300 (aforo lleno) | 6.700 | Decoración, sueldos (unas 1.300 monedas al día) y áreas |

Un objeto de decoración se paga solo en 4 a 5 días en los niveles 1 a 3, y en unos 11 en el nivel 4. En la Reserva el parque típico ya llena el aforo: desde ahí se decora por gusto y para llenar las áreas extra, que se compran entre los días 34 y 69, unas 10 horas y media más de juego. El parque típico tiene unos 60 animales el día 45 y 80 el día 60, con unas 9 crías en 60 días: sus recintos casi siempre están llenos, y quien deja lugar tiene muchas más.

### Qué se corrigió con la simulación

- Una especie podía no aparecer en semanas y trabar el nivel 4: ahora los rescates priorizan las especies que faltan.
- La meta de 3 días sin enfermos se volvía casi imposible con muchos recintos: ahora cuenta los días que terminan sin enfermos.
- Un jugador relajado podía pasar semanas en el nivel 4 esperando animales de la selva: ahora 2 de cada 3 rescates salen allá mientras falten.
- El nivel 4 se llenaba y el dinero se acumulaba sin uso: su terreno sube a 1.250 casillas, y el aforo por nivel frena el exceso de ingresos.
- Los primeros días no alcanzaba para decorar: la entrada parte en 8 monedas y los premios de nivel suben a 500, 800, 1.500 y 3.000.
- Los materiales no tenían uso definido en el catálogo: los objetos solo cuestan monedas, y ramas y piedras sirven para los encargos de los vecinos.

### Ajustes al catálogo

| Objeto | Antes | Ahora | Por qué |
| --- | --- | --- | --- |
| Árbol | 75 monedas y 3 de atractivo | 50 y 2 | Al precio más bajo daba tanto atractivo por casilla como los objetos del nivel 4 |
| Arroyo | 8 por casilla | 15 | A 16 monedas por punto era lo más barato del juego |
| Estanque | 10 por casilla | 15 | 20 monedas por punto |
| Camino de piedra | 6 por casilla | 8 | Costaba menos por punto que el nivel 1 |
| Cerca de piedra | 12 por casilla | 9 | A 48 monedas por punto era lo más caro |

Regla del catálogo: cada nivel cuesta algo más por punto de atractivo (25 en el nivel 1, 40 en el 5), pero da más atractivo por casilla, para que los objetos nuevos valgan la pena cuando falta espacio.

## Alcance del MVP (13 semanas)

El MVP trae el juego completo hasta la Reserva: parque editable, 5 niveles, 16 especies con crías, 4 estaciones, visitantes con necesidades, empleados y 2 zonas (bosque y selva). Todo lo demás espera a que el loop sea divertido.

| Área | Entra en el MVP | Después del MVP |
| --- | --- | --- |
| Parque | Modo edición en grilla: colocar, mover y quitar caminos, arroyos, estanques, árboles, decoraciones, recintos y negocios | Terraformar, temas de bioma, fotos del parque |
| Catálogo | 63 objetos, cada uno con costo y valor de atractivo | Cientos de objetos y sets temáticos |
| Niveles | 5 niveles con metas cada vez más exigentes; la Reserva cuesta el triple que el nivel 4 y desbloquea empleados y compra de áreas | Más niveles, logros y metas por nivel |
| Animales | 16 especies (1 rara por zona) con crías; necesitan comer, beber, jugar y recintos limpios; se enferman sin comida ni agua y se curan en la clínica; se quedan para siempre | Especies raras y rasgos de personalidad |
| Visitantes | Llegan según el atractivo, recorren los caminos, pagan entrada y piden descanso, comida, baño y basureros | Tipos de visitante con gustos y reseñas |
| Negocios | Tienda de souvenirs y puesto de comida | Café, heladería y más puestos |
| Misiones | 3 vecinos con historias cortas, 3 misiones de historia por zona y rescates diarios en el bosque y la selva | Diálogos ramificados, misiones diarias, más zonas |
| Tiempo | Ciclo de días sin límite de acciones; dormir guarda y muestra el recuento del día; 4 estaciones | Clima y eventos |
| Monetización | Nada: el MVP no vende | Tienda de cosméticos con moneda premium |
| Plataformas | itch.io (PC y Web) y APK de Android para pruebas | Google Play, Steam, cloud save |
| Idioma | Español, con textos listos para traducir | Inglés y chino |

**Fuera del MVP:** combate, multijugador y cultivo.

## Stack técnico

Unity 6.3 LTS con URP 2D y C#. Es la LTS vigente, con soporte hasta diciembre de 2027 ([Unity](https://unity.com/releases/unity-6)). El plan Personal es gratis por debajo de US$200.000 de ingresos y financiamiento en 12 meses, y desde Unity 6 la pantalla "Made with Unity" es opcional ([Unity Personal](https://unity.com/products/unity-personal)).

| Capa | Herramienta | Uso |
| --- | --- | --- |
| Motor | Unity 6.3 LTS + Unity Hub | Proyecto único para Android, PC y Web |
| Render | URP con 2D Renderer + Pixel Perfect Camera | Píxeles nítidos y luces 2D para el día/noche |
| Lenguaje | C# | Toda la lógica |
| Mapas | Tilemap + 2D Tilemap Extras (Rule Tiles) | Pasto, caminos y agua que se conectan solos al pintarlos |
| Editor del parque | Grilla de colocación propia sobre Tilemaps en capas | Colocar, mover y quitar objetos; validar espacio y costo |
| Visitantes | Pathfinding A\* propio sobre la grilla de caminos | Recorren solo los caminos que el jugador construye |
| Arte | 2D Aseprite Importer | Importa archivos .aseprite con sus animaciones |
| Controles | Input System | Teclado, mando y táctil con un solo mapa de acciones |
| Cámara | Cinemachine | Seguir al jugador; zoom y paneo libre en modo edición |
| UI | uGUI + TextMeshPro con fuente pixel | HUD, inventario, catálogo, menús |
| Fuentes | Fuente pixel con licencia libre que incluya chino (por ejemplo Fusion Pixel Font) como fallback de TextMeshPro | Que el chino se vea pixel art igual que el español |
| Datos | ScriptableObjects | Especies, objetos, niveles, misiones como assets editables |
| Guardado | JSON en `Application.persistentDataPath`; en la Web, en una carpeta fija que no depende de la URL | Partida y diseño del parque en las 3 plataformas |
| Textos | Localization package | Español al lanzar; inglés y chino sin tocar código |
| Compras (post-MVP) | Unity IAP con Google Play Billing; códigos vendidos en itch.io para PC y Web | Moneda premium para cosméticos |
| Animación de UI | DOTween o PrimeTween (gratis) | Rebotes y transiciones |
| Editor de código | Visual Studio Code con extensión de Unity, o Visual Studio Community | Depuración en Unity |
| Pixel art | Aseprite (US$19,99, pago único) | Sprites, tiles y animaciones |
| Audio | jsfxr (efectos) + BeepBox (música) | Sonido chiptune sin costo |
| Versiones | Git + GitHub, `.gitignore` de Unity y Git LFS | Respaldo e historial |
| Tareas | GitHub Projects | Tablero de las 13 semanas |
| Cuentas y nube (post-MVP) | Unity Gaming Services: Authentication, Cloud Save y Cloud Code (plan gratis) | Cuentas de jugador, monedas en la nube y validación de códigos de itch.io |

## Requerimientos

### Funcionales

| ID | El jugador puede… |
| --- | --- |
| RF-01 | Moverse en 8 direcciones (animaciones en 4) |
| RF-02 | Interactuar con animales, NPC y objetos con un solo botón |
| RF-03 | Ver la ficha de cada animal: nombre, sexo, edad, peso, personalidad, gustos, historia y si puede tener crías, con sus barras de comida, agua y diversión, la limpieza de su recinto y si está enfermo |
| RF-04 | Darle comida, agua y juego a cada animal (manualmente o con comederos, bebederos y juguetes colocados) |
| RF-05 | Limpiar con una pala las heces que los animales dejan en su recinto |
| RF-06 | Llevar un animal enfermo a la clínica veterinaria y darle hierbas para acelerar su cura |
| RF-07 | Entrar al modo edición y colocar, mover y quitar en una grilla: caminos, arroyos, estanques, árboles, decoraciones, recintos y negocios; con ajuste a la grilla, vista previa verde o roja, deshacer y el tiempo en pausa |
| RF-08 | Ver el costo y el valor de atractivo de cada objeto; el atractivo total del parque decide cuántos visitantes llegan |
| RF-09 | Subir de nivel el parque cumpliendo metas (rescates, visitantes satisfechos, días sin enfermos); cada nivel desbloquea objetos y especies; desde la Reserva, contratar empleados con sueldo diario y comprar áreas extra con monedas |
| RF-10 | Alojar a un animal rescatado en un recinto compatible, donde se queda para siempre, y moverlo a otro recinto de su especie; un macho y una hembra felices del mismo recinto pueden tener crías, al ritmo de su especie |
| RF-11 | Recibir visitantes que pagan entrada, recorren los caminos, miran a los animales y compran en la tienda y el puesto de comida |
| RF-12 | Atender las necesidades de los visitantes con bancas, baños y basureros, y recoger la basura del suelo |
| RF-13 | Viajar al bosque y a la selva, hacer misiones de historia y rescates diarios, y recolectar materiales |
| RF-14 | Jugar sin límite de acciones por día; dormir guarda la partida y muestra el recuento del día (caja, visitantes con lo que más gustó y lo que faltó, animales, metas de nivel, un dato curioso y lo que viene mañana); las 4 estaciones pasan con los días |
| RF-15 | Revisar inventario, monedas, nivel y metas del siguiente nivel |
| RF-16 | Crear su personaje al inicio y usar menú principal, pausa y opciones (volumen por separado de música, efectos y ambiente; idioma; pantalla; velocidad y tamaño del texto; controles) |
| RF-17 | Consultar un diario con los animales rescatados |
| RF-18 | Comprar moneda premium y canjearla por cosméticos (después del MVP); en PC y Web, canjeando códigos comprados en itch.io |
| RF-19 | Animales al revés: el 2 % de los animales nuevos llega con los colores invertidos (shader con colores protegidos por especie), con destello al aparecer, sello en la ficha y conteo en el diario, sin cambiar la economía |

### No funcionales

| ID | Requisito | Meta |
| --- | --- | --- |
| RNF-01 | Rendimiento en PC | 60 fps estables |
| RNF-02 | Rendimiento en Android gama media | 30 fps o más con 50 visitantes en pantalla y 100 animales en el parque |
| RNF-03 | Imagen pixel perfect | Resolución lógica 320×180 escalada en enteros |
| RNF-04 | Peso del build Android | Menos de 100 MB |
| RNF-05 | Build Web | Menos de 50 MB y carga en menos de 15 s |
| RNF-06 | Guardado confiable | Autoguardado al dormir, al salir del modo edición y al cerrar la app |
| RNF-07 | Controles | Teclado y mouse, mando, y táctil (arrastrar para colocar, pellizcar para zoom) |
| RNF-08 | Accesibilidad | Texto legible en móvil; nada se comunica solo con color; en Opciones hay texto grande, reducir destellos y joystick a la izquierda o a la derecha |
| RNF-09 | Localización | Ningún texto escrito directo en el código; fuentes con caracteres chinos |
| RNF-10 | Sin pay-to-win | Un objeto pagado suma el mismo atractivo y cuesta las mismas monedas que su equivalente gratis; nunca da monedas, visitantes ni velocidad |
| RNF-11 | Código mantenible | Sistemas desacoplados por eventos; datos en ScriptableObjects |

## Plataformas y builds

Se desarrolla y prueba en PC todos los días; Web y Android se compilan al menos una vez por semana con los Build Profiles de Unity 6, para no descubrir problemas al final.

| Plataforma | Build | Controles | Dónde publicar | Ojo con |
| --- | --- | --- | --- | --- |
| Android | AAB, IL2CPP, ARM64 | Táctil (joystick virtual + botones) | Google Play (cuenta de desarrollador, pago único de US$25) | Prueba cerrada obligatoria antes de producción; nivel de API objetivo exigido por Play |
| PC | Windows x64 | Teclado y mouse, mando | itch.io primero; Steam más adelante | Resoluciones y pantalla completa |
| Web | Unity Web (WebGL) | Teclado y mouse | itch.io | Peso de descarga y audio que solo arranca tras un clic; sin botón Salir ni resolución (solo pantalla completa), y la pausa también va en P, porque en pantalla completa el navegador usa Esc para salir de ella |

**Google Play:** una cuenta personal nueva debe hacer una prueba cerrada con al menos 12 testers inscritos durante 14 días seguidos antes de pedir acceso a producción ([Google Play](https://support.google.com/googleplay/android-developer/answer/14151465)). Como la cuenta se paga después del MVP, el MVP sale primero en itch.io (PC y Web) y Android se prueba con un APK instalado a mano; la prueba cerrada empieza al pagar la cuenta y Play llega unas 3 semanas después.

## Estilo y tono

Cozy cálido en vista cenital 3/4, en la línea de Stardew Valley: colores tibios, contornos suaves y animales expresivos antes que realistas.

| Aspecto | Dirección |
| --- | --- |
| Perspectiva | Cenital 3/4: se ve el techo y la cara frontal de cada objeto. Sombra ovalada bajo personajes, animales y objetos. |
| Paleta | Verdes amarillentos, maderas, ocres y naranjos. Sombras moradas o azuladas en vez de negro; casi sin grises. |
| Luz | 4 momentos del día con luz 2D global: mañana dorada, día neutro, tarde naranja y noche azul con faroles encendidos. Cada estación cambia la paleta del pasto y los árboles: verde en primavera, amarillo en verano, naranja en otoño y nieve en invierno. |
| Animales | Formas redondeadas y ojos de 1 a 2 px, sin llegar a chibi. Cada especie exagera un rasgo (orejas del conejo, cola del zorro). Las emociones se muestran con íconos sobre la cabeza: corazón, nota musical, gota. |
| Personaje | Base neutra dibujada en capas separadas (cuerpo, pelo, ropa, sombrero), para que cada cosmético cambie solo una capa. |
| UI | Paneles de madera y papel con bordes que se estiran sin deformarse (9-slice), íconos de 16×16 y fuente pixel cálida. Botones de al menos 48 dp en móvil. |
| Respuesta al jugador | Pequeño rebote al colocar objetos; partículas de hojas, corazones y monedas; un sonido en cada acción. |
| Música | Chiptune cálido con marimba, guitarra, flauta y acordeón, y varios temas en vals: una pista por momento del día, una por zona y el tema de Aurora como hilo de la historia. La música del parque suma una capa por nivel. |
| Textos | Comedia con corazón: humor en todo el juego, pero nunca encima de un momento emotivo. Cada animal tiene nombre. Sin violencia ni muerte. |

La música y el sonido se desarrollan en [Rescue Ranch — Música y sonido](https://claude.ai/artifact/8ZJEaNUZVuUc6mjKsJA1ut), y las reglas del humor y sus textos de todos los días, en el [guion de la historia](https://claude.ai/artifact/64kt3hmV7AxwMa3pFRxxkk).

## Guía de pixel art

Todo se dibuja sobre una grilla de 16 px y se muestra a 320×180 escalado en números enteros: ×4 da 1280×720, ×6 da 1920×1080 y ×8 da 2560×1440.

| Elemento | Tamaño | Animaciones |
| --- | --- | --- |
| Tile | 16×16 px | Agua y pasto: 2–4 cuadros |
| Jugador y NPC | 16×24 px | Quieto 2–4 cuadros, caminar 4–6, en 4 direcciones |
| Animal pequeño (conejo, erizo, tortuga) | 16×16 px | Quieto, caminar, comer, feliz |
| Animal grande (ciervo, zorro) | 32×32 px | Quieto, caminar, comer, feliz |
| Íconos de UI e inventario | 16×16 px | Sin animar |

**Reglas de importación en Unity**

- Pixels Per Unit = 16, Filter Mode = Point, Compression = None.
- Pivote abajo al centro en personajes y animales.
- Orden por profundidad con Transparency Sort Axis (0, 1, 0) para que quien está más abajo se dibuje delante.
- Animaciones a 8–12 cuadros por segundo.

**Estilo**

- Una sola paleta cálida de 32 a 48 colores para todo el juego (por ejemplo, partir de una paleta de Lospec y ajustarla a tonos tibios).
- Contorno de color oscuro (no negro) en personajes y animales para separarlos del fondo.
- Una fuente pixel con licencia libre para la UI.
- Pantallas móviles alargadas (20:9): la cámara muestra más mapa a los lados en vez de deformar la imagen.

## Arquitectura y estructura del proyecto

El contenido vive en ScriptableObjects, la lógica en sistemas independientes y la pantalla solo escucha eventos; así agregar una especie o misión no requiere tocar código.

_(Diagrama «arquitectura · 3 capas»: ver la versión en línea del documento.)_

- La escena Boot carga los sistemas una sola vez (`DontDestroyOnLoad`) y abre el menú; Santuario y Bosque se cargan y descargan al viajar.
- Un animal = datos de su especie (compartidos) + su estado propio (nombre, sexo, edad, peso, personalidad, decoración favorita, padres, necesidades, recinto y preñez). Solo el estado propio se guarda.
- Los sistemas no se llaman entre sí: publican eventos de C# y la UI los escucha.
- El guardado es un solo JSON con número de versión, para cambiar el formato sin romper partidas viejas.

```text
Assets/_Proyecto/
  Arte/          sprites, tiles y archivos .aseprite
  Audio/
  Datos/         Especies, Items, Misiones, Recintos
  Prefabs/
  Escenas/       Boot, MenuPrincipal, Santuario, Bosque, Selva
  Scripts/
    Core/        GameManager, eventos, carga de escenas
    Animales/
    Santuario/   grilla y construcción
    Misiones/
    Inventario/
    Guardado/
    UI/
  Settings/      URP, Input Actions, Localization
```

## Plan de 13 semanas

El MVP se construye del 7 de diciembre al 7 de marzo, con un hito jugable al cierre de cada semana. Navidad y Año Nuevo caen en las semanas 3 y 4, así que conviene dejar 2 días de margen.

| Semana | Fechas | Qué se construye | Hito al cierre |
| --- | --- | --- | --- |
| 1 · Base | 7–13 dic | Proyecto, movimiento, cámara y necesidades; editor con grilla, vista previa y deshacer | Coloca un objeto y cuida a un animal |
| 2 · Cuidado | 14–20 dic | Limpieza de heces, enfermedad y clínica; primeras especies con sus rasgos y guardado | Animales completos que se guardan |
| 3 · Parque | 21–27 dic | Caminos, agua, árboles y catálogo; niveles, terreno por nivel y día y noche | Parque editable con niveles |
| 4 · Visitantes | 28 dic–3 ene | Entradas, atractivo y tienda de souvenirs; descanso, comida, baño y basura | Los visitantes pagan el parque |
| 5 · Bosque | 4–10 ene | Mapa del bosque, misiones y rescates diarios; vecinos con amistad y editor de personaje | Loop completo: rescatar, cuidar, cobrar |
| 6 · Fauna del bosque | 11–17 ene | Ardilla, mapache, ciervo y panda rojo; especies raras: aparición, souvenirs y diario | 8 especies del bosque con su rara |
| 7 · Crías | 18–24 ene | Reproducción y crecimiento de las crías; sprites de cría de las especies del bosque | Nace la primera cría en el parque |
| 8 · Estaciones | 25–31 ene | Paletas y tiles de las 4 estaciones; efectos en visitantes, rescates y comida | Un año completo jugable |
| 9 · Selva | 1–7 feb | Mapa de la selva y sus 3 misiones; tucán, capibara, coatí y perezoso | Rescates en dos zonas |
| 10 · Fauna de la selva | 8–14 feb | Guacamayo, mono capuchino, tapir y okapi; crías de las especies de la selva | 16 especies completas |
| 11 · Reserva | 15–21 feb | Nivel 5, empleados y sueldos; compra de áreas extra con monedas | El parque se cuida con empleados |
| 12 · Pulido | 22–28 feb | Consejos contextuales, UI, menús y audio; balance de economía y progresión | Del nivel 1 al 5 sin bloqueos |
| 13 · Lanzamiento | 1–7 mar | Builds de Android, PC y Web; pruebas con jugadores y arreglos | MVP en itch.io (PC y Web) |


El MVP sale en itch.io (PC y Web) al cerrar la semana 13. Si una semana se atrasa, se recorta catálogo (menos objetos y especies), nunca sistemas.

### Checklist antes de empezar

- [x] Instalar Unity Hub y Unity 6.3 LTS con los módulos Android, Web y Windows.
- [x] Crear el repo en GitHub con `.gitignore` de Unity y Git LFS.
- [x] Crear el proyecto con la plantilla Universal 2D y configurar Pixel Perfect Camera a 320×180.
- [ ] Comprar Aseprite (mientras tanto, Pixelorama gratis), elegir la paleta y dibujar el primer tileset 16×16 y el personaje.
- [ ] Definir las 5 especies: comida, recinto y animaciones de cada una.
- [x] Escribir las 6 misiones de historia y los encargos de los vecinos.
- [ ] Armar el tablero de tareas en GitHub Projects con los 4 hitos.
- [x] Armar el catálogo del MVP: unos 50 objetos repartidos en 5 niveles, con costo y atractivo.

## Decisiones

### Tomadas

| Tema | Decisión |
| --- | --- |
| Parque | Totalmente editable: decoraciones, caminos, arroyos, estanques, árboles y negocios; los objetos de más valor se desbloquean por nivel; con el bosque se llega al nivel 4; la Reserva exige la selva y cuesta el triple que el nivel 4; el terreno se amplía con cada nivel y, desde la Reserva, se compran áreas extra con monedas; editor con ajuste a la grilla, vista previa y deshacer |
| Animales | Necesitan comer, beber, jugar y que les limpien las heces; descuidados se ponen tristes y sin comida ni agua se enferman; se curan en la clínica (las hierbas aceleran) y nunca empeoran ni mueren; se quedan para siempre; un macho y una hembra felices del mismo recinto pueden tener crías, al ritmo real de su especie; cada animal tiene su ficha (nombre, sexo, peso y personalidad) y cada especie, un rasgo propio |
| Fauna | Mixta del mundo, por zonas; el bosque es la primera y la selva la segunda; 16 especies (8 por zona), con 1 rara por zona que se desbloquea con la última misión y aparece en 1 de cada 10 rescates |
| Economía | Una sola moneda, que solo se gana jugando. Los visitantes pagan entrada, compran en la tienda y el puesto de comida, y piden descanso, comida, baño y basureros; desde la Reserva hay empleados con sueldo diario (cuidador, limpiador y conserje) y áreas extra. Validada con una simulación de 3.600 partidas: el jugador típico llega a la Reserva el día 27, sin saldos negativos ni bloqueos |
| Ritmo | Sin límite de acciones por día; progresión lenta, con metas por nivel; 4 estaciones; días de 15 minutos y el tiempo se pausa al editar |
| Estilo | Cozy cálido |
| Perspectiva | Cenital 3/4 |
| Control | Mixto: personaje a pie en el parque y cámara alejable para gestionar y editar |
| Personaje | Se crea con un editor al inicio |
| Historia | Ligera: vecinos del pueblo con historias cortas que avanzan con los niveles y amistad con cada uno; tono emotivo con humor y un misterio común: la antigua Reserva Aurora |
| Ubicación | Aguas Tibias, un pueblo ficticio del hemisferio sur al pie de un volcán dormido, el Dormilón, con lagos, termas y bosque templado inspirados en la Araucanía; diciembre es verano, con Navidad con sol. Detalles en el guion de la historia |
| Negocio | Gratis; se venden ropa y decoraciones exclusivas (estatuas, fuentes, puentes, lagunas) que suman lo mismo que su versión gratis, con una moneda premium que se compra con Google Play en Android, con códigos vendidos en itch.io en PC y Web, y con Steam cuando el juego llegue ahí |
| Arte | Propio, hecho en Aseprite |
| Plazo | MVP de 13 semanas: 7 de diciembre al 7 de marzo, con selva, nivel 5, 16 especies, crías y estaciones |
| Google Play | La cuenta se paga después del MVP |
| Idiomas | Español al lanzar; inglés y chino después |
| Cuentas y nube | Unity Gaming Services con su plan gratis: Authentication para las cuentas, Cloud Save para monedas y compras, y Cloud Code para validar los códigos de itch.io; sin hosting propio |
| Privacidad | El juego no recoge datos personales: sin cuentas, anuncios, analítica ni chat, y la partida queda en el dispositivo. En Unity, Diagnostic Data queda en Disabled (Project Settings > Services > Diagnostics). Se deja activo el respaldo automático de Android. La política está en [Rescue Ranch — Política de privacidad](https://claude.ai/artifact/3LcwjhSoJ2rPPdBxg6W1r8), enlazada en Play Console y en Opciones; antes de publicarla faltan el nombre y el correo de contacto. |
| Público en Google Play | Grupos de 9 a 12, 13 a 15, 16 y 17, y 18 o más, porque el juego es para 10+: aplica la política Familias. Sin anuncios ni SDK de terceros; el formulario de seguridad de los datos declara que no se recogen ni comparten datos. |

### Abiertas

- [ ] Nombre (se decide más adelante): Rescue Ranch es el favorito; falta revisar que no choque con otro juego en Play Store y Steam.
- [ ] Moneda premium: nombre, precios y cuánta se regala jugando.
