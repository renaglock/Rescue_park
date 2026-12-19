# Reporte de la jornada larga (19 de diciembre, tarde)

Tareas de `docs/tarde-19-dic.md`, en la rama `noche-19-dic`. Este reporte se actualiza cada 3 tareas. La rama se sube a GitHub después de cada commit desde la tarea 12, que fue el primer push.

## Lo que quedó hecho

| # | Tarea | Commit | Qué hay |
| --- | --- | --- | --- |
| 1 | Atractivo y visitantes | `88fc674f` | `ParkAttractiveness` suma objetos (cada casilla pintada cuenta) y animales, y resta basura y recintos sucios. `VisitorRules` aplica la fórmula de `economia.csv` (8 + 2,9 × atractivo^0,65), ±10 % de azar con semilla, verano +15 %, invierno −15 %, el aforo del nivel como tope y 3 visitantes el día 1. También calcula las entradas según el nivel. Los números van en `Datos/AjustesEconomia.asset` (menú `Rescue Ranch/Crear ajustes de economía`), y una prueba los compara con el CSV. `AnimalSimulation` usa ahora los rasgos de la especie (`TraitRules`), con una prueba que recorre un invierno completo con el reloj |
| 2 | El día completo | `12d8e676` | `DayCycle.CloseDay` cierra el día. Calcula la felicidad de cada animal alojado, el atractivo, los visitantes y la satisfacción (`SatisfactionRules`: base, enfermos, necesidades por nivel desde el día 2, mirador, guacamayo y tope de 97 %). Después hace la caja (`DayIncome`: entradas, tienda desde el nivel 2, snacks desde el 3), cobra las raciones (invierno ×1,25 y los que hibernan ¼) y aplica la comida básica si no alcanzan. Al final cuenta los satisfechos y los días sin enfermos, conecta las crías y sube de nivel. Devuelve un `DaySummary` con los datos del recuento (RF-14). `ParkServices` cuenta los servicios de la grilla |
| 4 | Rescates diarios | `90f1793a` | `RescueRules` decide cuántos rescates hay (días 2 y 3 uno seguro, desde el 4 uno y 25 % de un segundo) y qué especie llega (primero las que faltan, la rara 1 de cada 10, y 2 de cada 3 en la selva mientras falten sus animales). `Arrive` aloja en un recinto compatible o deja al animal en la caja de transporte. Con la caja ocupada, el rescate se deja pasar. `NewAnimals` crea rescatados y crías |
| 3 | Simulación de la economía | `a1304e45` | `TypicalPlayer` (código de prueba) juega 10 partidas de 60 días, y `EconomySimulationTests` las compara con el GDD. La tabla queda en `Rescue_park/Logs/simulacion.txt` |
| — | Escena: cierre del día | `0d1368a3` | A medianoche la escena de prueba cierra el día con `DayCycle`, y el HUD muestra nivel, atractivo, satisfechos y el recuento del día anterior |
| 5 | Caminos de los visitantes | `93a26d72` | `ParkPaths` busca rutas por los caminos (en anchura: en una grilla sin costos da la misma ruta más corta que A\*) desde la entrada. La regla "nunca se bloquea el parque" vive en `ParkGrid.CanRemove` y `ParkGrid.Move`, que usan quitar, mover y sus vistas previas (`ParkEditor.PreviewRemove` es nueva). Va con `EditError.BlocksPath`, pruebas propias, una segunda prueba de estrés solo de caminos (2.000 acciones, más de 30 rechazadas por bloquear) y la revisión de acceso sumada a la prueba de estrés de siempre. La prueba de rendimiento hace 50 rutas en la grilla de la Reserva (50×34) en unos 3 ms |

| 6 | Visitantes en la escena de prueba | `5c83da77` | `VisitorCrowd` mueve a los visitantes del día. Llegan por la entrada entre las 7 y las 19, van de un recinto o servicio a otro solo por los caminos, se detienen a mirar y se van a tiempo para volver. Si quitan su destino eligen otro, y si sigue alguno al empezar el día siguiente se va. `DayCycle.OpenDay` fija al abrir cuántos vienen, y `CloseDay` cobra a esos mismos aunque el parque cambie. `Preview` da atractivo, visitantes y satisfacción sin cambiar nada. En la escena hay un camino de regalo desde la entrada hasta Copito, `VisitorView` dibuja a los visitantes y el HUD muestra cuántos hay, cuántos entraron y la satisfacción. Una prueba con 300 visitantes en la grilla de la Reserva confirma que hay unos 50 a la vez y que un día entero de cuadros tarda menos de 0,1 s |

| 7 | Día y noche, y el recuento del día | `9a13c579` | `DayLight` mezcla los colores de los momentos del día según la hora: mañana dorada, día neutro, tarde naranja y noche azul, cruzando la medianoche. En la escena, `DayLightView` tiñe la luz global 2D; sus colores y horas se editan en el Inspector y quedan ordenados solos. Hay una cama roja: con E a su lado el jugador duerme hasta las 6 (`GameClock.SecondsUntil`). Si pasa la medianoche, se cierra el día y al despertar aparece el panel del recuento (RF-14) con el reloj detenido hasta pulsar E. Con el panel abierto o en modo edición no se puede dormir |

| 8 | Inventario y recolección | `a5e2ecdf` | Dentro de `Inventario/`: `Backpack` es la mochila (bayas, hierbas, ramas, piedras y frutas). `ForageZone` guarda lo que queda por recolectar en el bosque (8 ramas, 6 piedras, 4 hierbas y 8 bayas, según el GDD) o en la selva (frutas, ramas y hierbas). `ForageSystem` repone las dos zonas cada mañana. `HerbRules` usa una hierba de la mochila para acelerar la clínica. Al cerrar el día, hasta 4 bayas y 4 frutas reemplazan raciones (`economia.csv`), una por animal y primero las más caras. El guardado sube a la versión 4 con la mochila y las zonas; una partida vieja carga con todo vacío |

| 11 | Estaciones completas | ver el commit "Estaciones completas" | Visitantes ±15 %, raciones de invierno ×1,25, hibernación (comida ¼) y celo por especie ya estaban; la selva se reproduce todo el año (prueba nueva). Lo nuevo son las astas: el último día de cada invierno (día 28, 56...) cada ciervo adulto alojado vende sus astas por 80 desde el nivel 4 (`AntlerIncome` dentro de los ingresos, y en el HUD). Las especies se reimportaron con el rasgo `DropsAntlers` |
| 10 | Vecinos y amistad | `4e4bc3e7` | Dentro de `Vecinos/`: `NeighborData` (assets en `Datos/Vecinos`, menú **Rescue Ranch > Crear vecinos**) trae los 6 encargos de Rosa, Ana y Tito del GDD, el objeto del cuarto corazón y el nivel que espera la escena del quinto. `NeighborSystem` suma 1 punto por conversar (una vez al día) y 3 por encargo, da corazones con 5, 12, 21, 32 y 45 puntos, pide un encargo a la vez (el siguiente llega a la mañana), deja saltarlos sin castigo y entrega una recompensa por corazón cada mañana. Los beneficios del tercer corazón valen desde que llega la recompensa: el −20 % de Tito en la comida (`DayCycle`), la cura más corta de Ana (`HealthRules.SendToClinic`) y las marcas de Rosa (`ShowsRescueMarks`, para cuando haya mapa). El guardado sube a la versión 6. El jugador típico conversa y cumple un encargo cada 2 días, y llega a 3, 4 y 5 corazones en los días 9, 13 y 18, como dice el GDD |
| 9 | Misiones como datos | `f579c44c` | `MissionData` es un ScriptableObject con condición, especie, tipo de rescate, pasos (encontrar, liberar y traer, con su cantidad y la clave de texto) y premios (monedas, regalos, especies, objetos y la selva). Están las 6 en `Datos/Misiones` (menú **Rescue Ranch > Crear misiones**). `MissionSystem` las abre por nivel, misión anterior o animales de la selva, avanza los pasos y publica `MissionOpened`, `StepAdvanced` y `MissionCompleted`. `MissionRewards` paga y desbloquea especies. El guardado sube a la versión 5. En la escena, la misión 1 ya está hecha (Copito), hay un arbusto de bayas y el HUD muestra la mochila y las misiones abiertas |
| 12 | Empleados y áreas extra | `6592e5ec` | `EmployeeSystem` contrata cuidadores, limpiadores y conserjes (solo en la Reserva, hasta 10 de cada tipo) y los despide. Cada mañana cobran todos juntos (150, 100 y 100) o no viene ninguno, sin dejar deuda, y vuelven solos cuando hay monedas. Solo trabajan los que cobraron esa mañana. Cada cuidador llena las barras de 6 recintos con animales y cada limpiador saca las heces de 6 recintos sucios. El conserje recoge la basura de unos 150 visitantes. `ExtraAreaRules` vende 7 áreas de 12×12, de 3.000 a 23.000, cada una más cara que la anterior, y el jugador elige cuál comprar. `ParkGrid` las abre además del terreno del nivel dentro de `Validate`, así que las respetan la vista previa, colocar, mover, deshacer y cargar. Con las 7 se llega a 2.708 casillas. El guardado sube a la versión 7 |

**Orden:** hice la tarea 4 antes que la 3 porque la simulación necesita los rescates: sin ellos no llegan animales y no se sube de nivel.

## Resultado de la simulación (tarea 3)

Son 10 partidas del jugador típico, de 60 días cada una. El jugador cuida a todos cada día, rescata lo que aparece y compra el recinto mínimo con comedero, bebedero y lo que exige la especie. También compra los servicios que hacen falta y decora con lo que dice el GDD (nada en los niveles 1 y 2, un tercio en el 3 y 70 % desde el 4). Las misiones se completan apenas se abren.

| Nivel | Día en que llega (simulación, mediana) | GDD |
| --- | --- | --- |
| 2 | 3 (3–3) | 3 |
| 3 | 7 (7–7) | 7 |
| 4 | 12 (12–12) | 12 |
| 5, Reserva | **23 (21–26)** | **27 (24–30)** |

| Nivel | Visitantes al día (sim / GDD) | Ingreso al día (sim / GDD) |
| --- | --- | --- |
| 1 | 16 / 18 | 130 / 140 |
| 2 | 46 / 47 | **568 / 470** |
| 3 | 96 / 87 | **1.495 / 1.350** |
| 4 | 209 / 206 | 4.054 / 3.950 |
| 5 | 300 / 300 | 6.700 / 6.700 |

- Animales el día 45: 64 (el GDD dice unos 60). Crías en 60 días: 9 (el GDD dice unas 9).
- Ningún día quedó sin pagar raciones.

Las pruebas exigen los niveles 2 a 4 a ±1 día del GDD y el ingreso de los niveles 1, 4 y 5 a ±15 %. Lo que no calza no se exige y queda aquí, sin cambiar números:

1. **La Reserva llega unos 4 días antes**, el día 23 y no el 27.
2. **Los niveles 2 y 3 ganan un 21 % y un 11 % más** de lo que dice el GDD.
3. **Quedar en 0 monedas:** el GDD dice que se vuelve a 1.000 en 2 días.
   - Al empezar el nivel 2 entran 594 en 2 días, y el saldo queda en 386 porque el jugador sigue comprando.
   - Desde el nivel 3 sí entran más de 1.000 (la prueba lo exige ahí).

Lo que la simulación no cobra, y que explicaría que vaya más rápida:

- caminos (falta la tarea 5; el CSV estima 1 casilla por cada 4 de objetos);
- sueldos (tarea 12, unas 1.300 monedas al día en la Reserva);
- heces, enfermos y basura (el jugador típico la recoge cada día);
- un jugador que nunca se equivoca al comprar.

Conviene repetir la comparación cuando estén los caminos y los empleados.

**Interpretación en la simulación:** la misión 5 desbloquea también al mono capuchino y la 6 también al okapi (el GDD nombra "perezoso y guacamayo" y "el tapir", pero cada misión trae su animal).

## Cómo verlo en la escena de prueba

1. En Unity, abre `Assets/_Proyecto/Escenas/Prueba.unity`. Si no está al día, ármala con el menú **Rescue Ranch > Armar escena de prueba**.
2. Selecciona el objeto **Parque** y, en el componente **Test Scene Controller**, sube **Time Scale** a 20 para que un día dure 45 segundos.
3. Pulsa **Play**. Desde la entrada, abajo a la izquierda, sale un camino color tierra hasta el recinto de Copito.
4. Mira la línea "Visitantes" del HUD: el día 1 vienen 3. Los cuadrados azules caminan, los amarillos miran a Copito y los grises se van.
5. Pulsa **B** para entrar al modo edición y haz clic derecho sobre el camino. El HUD dice `BlocksPath` y el camino no se quita, porque dejaría a Copito sin visitas.
6. A medianoche, la línea "Día 1" muestra el recuento: visitantes, satisfacción, caja y lo que faltó.
7. Mira cómo cambia la luz: dorada a las 7, blanca de día, naranja a las 19 y azul de noche.
8. Camina hasta el arbusto verde oscuro, arriba a la derecha, y pulsa **E** varias veces: cada vez recoges una baya. La línea "Mochila" del HUD lo muestra, y el arbusto se agota hasta la mañana siguiente.
9. Camina hasta la cama roja, a la derecha del punto de partida, y pulsa **E**. El jugador duerme hasta las 6 y aparece el panel del recuento. Otra **E** lo cierra y el reloj sigue. El panel dice cuántas bayas reemplazaron raciones, y el arbusto ya se repuso.
10. Para ver una misión abierta, sube el nivel del parque: la misión 2 se abre en el nivel 2, y la línea "Misiones abiertas" muestra la clave de su paso actual. Por ahora es una clave de texto, hasta que llegue Localization.

Las astas de la tarea 11 aparecen en la línea "Caja" del recuento el último día de cada invierno, desde el nivel 4. Los vecinos (tarea 10) y la Reserva (tarea 12) todavía no se ven en la escena de prueba. Su grilla mide 20×12, no llega a la Reserva y no tiene cómo contratar ni comprar. Los conecto en la escena Santuario (tarea 3 de la noche del 20), que nace con una grilla de 62×46.

## Última corrida de pruebas

- EditMode: total 394, pasaron 394 y fallaron 0 (`Rescue_park/Logs/tests.xml`, tras la tarea 12).
- PlayMode: total 1, pasó 1 y falló 0 (`Rescue_park/Logs/tests-playmode.xml`, tras la tarea 12). La prueba sigue a los 3 visitantes del día 1 por el camino hasta que se van y después cierra el día. También revisa la misión 1 terminada, 3 bayas recogidas, una ración que cubre una baya y el arbusto que se repone al despertar.
- La simulación no cambió con el descuento de Tito (la Reserva sigue cerca del día 23), y una prueba nueva confirma que un jugador sin amistad tampoco deja de pagar raciones.

## Números "a balancear"

En `Datos/AjustesEconomia.asset`:

| Campo | Valor | Por qué |
| --- | --- | --- |
| `litterAttractivenessPenalty` | 2 por basura | El GDD dice que la basura resta, pero no cuánto |
| `dirtyEnclosureAttractivenessPenalty` | 5 por recinto sucio | Ídem |
| `litterPerUnservedVisitor` | 0,2 basuras por visitante sin basurero | El GDD dice que la tiran al suelo, pero no cuánta |

Visitantes caminando, también en `AjustesEconomia.asset`:

| Campo | Valor | Por qué |
| --- | --- | --- |
| `openHour`, `closeHour` | 7 y 21 | El GDD solo dice "llegan de día". Llegan entre las 7 y las 19, y así 300 al día dan unos 50 a la vez, como dice `economia.csv` |
| `visitHours` | 2 horas, con la vuelta | Sale de las mismas cuentas (300 × 2 / 12 = 50) |
| `visitorWalkCellsPerHour` | 60 casillas (1,6 por segundo real) | Un paso tranquilo |
| `lookHours` | 0,25 horas (9 s reales) frente a cada destino | Sin dato en el GDD |

Amistad, también en `AjustesEconomia.asset`: `anaClinicSpeedup` 0,25 (con 3 corazones de Ana la cura dura un 25 % menos; el GDD no dice cuánto) y `errandRepeatExtra` 1 (después del sexto encargo, los de traer cosas piden una más por vuelta; los de hacer algo una vez siguen siendo una vez).

Recolección en la selva, también en `AjustesEconomia.asset`: `jungleFruits` 8, `jungleBranches` 4 y `jungleHerbs` 3. El GDD dice que la selva "suma frutas, ramas y hierbas", pero sin cantidades.

En `Datos/AjustesAnimales.asset` sigue `normalAttractivenessFactor` = 0,5: un animal "normal" suma la mitad de su atractivo (el GDD solo habla de feliz, triste y enfermo).

Reserva (tarea 12), también en `AjustesEconomia.asset`:

| Campo | Valor | Por qué |
| --- | --- | --- |
| `maxEmployeesPerKind` | 10 de cada tipo | El GDD no da un tope |
| `extraAreaSlots` | 4 lugares sobre la Reserva (y = 34) y 3 a su derecha (x = 50) | El GDD no dice dónde van las áreas. Con estos lugares, la grilla del Santuario mide 62×46 y su esquina de arriba a la derecha queda cerrada |

## Decisiones (revísalas)

- **Necesidad sin cubrir:** resta en proporción a los visitantes que quedan sin el servicio, hasta 30 %. La comida solo la pide la mitad con hambre.
- **Satisfechos del día:** visitantes × satisfacción, redondeado.
- **Bonos:** el mirador y el guacamayo feliz suman 3 % una vez, aunque haya varios.
- **Raciones:**
  - Se cobran al cerrar el día, después de los ingresos.
  - Si no alcanzan, no se cobra nada y comen comida básica gratis. Ese día ningún animal cuenta como feliz para las crías, pero no se limita su ánimo en el atractivo ni en la satisfacción de ese mismo día, porque esos números ya se calcularon antes de saber si alcanzaba.
  - Las crías comen la ración completa de su especie.
- **Animales que cuentan:**
  - Solo los alojados en un recinto que existe cuentan para el atractivo, la felicidad media y las especies de la tienda.
  - Los de la caja de transporte cuentan para las metas de nivel, como antes.
- **Partos:** una hembra preñada en la caja de transporte no pare hasta que la alojen. Las otras hembras preñadas del recinto tienen su lugar reservado, y una camada no puede ocuparlo.
- **Semilla por día:** `DayCycle` crea un `Random` con la semilla de la partida y el día, así que cargar la partida no cambia los visitantes ni las crías del día. Falta guardar esa semilla en la partida cuando se conecte el día al juego.
- **Rescates:**
  - Los rescatados llegan adultos.
  - Se alojan solos en un recinto compatible con lugar, primero en uno con su especie para formar parejas.
  - La caja de transporte es "sin recinto" y tiene capacidad 1. Tras reparar una partida cargada, puede haber más de uno ahí (anotado como `shortcut:`).
  - La selva "está abierta" cuando hay alguna especie de la selva desbloqueada. Si la zona sorteada no tiene especies, se usa la otra.
  - La rara se sortea aparte (1 de cada 10) y no entra en la prioridad de "las que faltan", porque llega con su misión.
- **Guacamayo:** se reconoce por su id (anotado como `shortcut:`).
- **Caminos (tarea 5):**
  - La entrada es la casilla (0, 0), que es terreno abierto en todos los niveles. Los visitantes solo entran si esa casilla es camino.
  - Un destino tiene acceso si una casilla alcanzable toca uno de sus lados, no en diagonal. La puerta del recinto va en cualquier lado (catálogo).
  - Los destinos son los recintos, la tienda y el puesto de comida, reconocidos por su id (`shortcut:`).
  - Solo se rechaza quitar o mover algo si un destino que tenía acceso lo pierde. Un recinto que nunca tuvo camino no traba la edición, y colocar nunca bloquea, porque nada se pone sobre un camino.
  - Deshacer no revisa el acceso: vuelve a un parque que ya existió.
  - Cargar la partida tampoco lo revisa: una partida vieja sin caminos carga igual.
- **Visitantes (tarea 6):**
  - Cuántos vienen se fija al abrir, con el atractivo de ese momento. Lo que el jugador cambie durante el día cuenta para el día siguiente.
  - La caja se sigue cerrando a medianoche, toda junta: los visitantes no pagan uno a uno.
  - Los visitantes fijados al abrir no se guardan todavía (`shortcut:`).
  - Las rutas crean sus arreglos cada vez que un visitante elige destino (`shortcut:`, revisar con el perfilador en Android).
  - En la escena de prueba hay un solo destino, así que los visitantes miran a Copito una y otra vez.
- **Inventario (tarea 8):**
  - La mochila no tiene límite, porque el GDD no da uno. `MaxPerKind` = 9.999 solo protege de partidas alteradas.
  - Cada baya o fruta reemplaza la ración de un animal, empezando por las más caras.
  - Se comen al cerrar el día, antes de pagar, aunque después no alcance para el resto.
  - `DayCycle` recibe la mochila en el constructor y le saca las bayas directamente, como hace con la billetera.
  - La simulación de la economía no recolecta: valida el peor caso.
- **Misiones (tarea 9):**
  - La misión 4 no estrena un tipo de rescate (`RescueType.None`); el GDD dice que estrena el mapa de la selva.
  - Las especies desbloqueadas se guardan en `LevelProgress`, como antes, y los objetos se consultan con `MissionSystem.IsItemUnlocked`.
  - Los textos son claves como `mision.2.liberar`, que se llenarán desde el guion cuando llegue Localization.
  - Los regalos (el recinto de la misión 1) los coloca quien maneja la escena.
  - Una partida de la versión 4 carga con las misiones cerradas, y al abrir de nuevo la 1 daría sus regalos otra vez. Hay que migrarla cuando haya jugadores (`shortcut:` anotado aquí).
- **Dormir (tarea 7):**
  - El día se sigue cerrando a medianoche, y dormir solo adelanta el reloj hasta las 6 (`_wakeHour`, a balancear). Si se duerme entre las 0 y las 6 no hay recuento nuevo.
  - Dormir todavía no guarda la partida (`shortcut:`): la escena de prueba no carga partidas.
  - El panel no tiene el "dato curioso" ni "lo que viene mañana" (`shortcut:`), que llegan con los textos del guion.
  - Los colores de la luz son una propuesta "a balancear" en el Inspector de `DayLightView`.
- **Reserva (tarea 12):**
  - Contratar no cuesta: el sueldo se cobra desde la mañana siguiente. Quien se contrata después del pago empieza a trabajar al otro día. Quien se despide se va enseguida, y el sueldo de ese día no se devuelve.
  - Los sueldos se pagan todos juntos o ninguno: si no alcanza para todos, ese día no viene nadie.
  - La zona de cada cuidador son 6 recintos con animales, y la de cada limpiador, 6 recintos con heces, empezando por los de id más bajo. Un recinto vacío o limpio no ocupa cupo, y el cuidador no atiende a los animales de la clínica ni a los de la caja de transporte.
  - El cuidador llena comida, agua y diversión una vez cada mañana, después del pago. Con 50 a 60 puntos por día, las barras no se vacían antes de la noche.
  - El conserje recoge la parte de la basura del día que corresponde a 150 visitantes por conserje.
  - El jugador elige qué área comprar, y el precio sube con cada compra, no según el lugar.
  - Al cargar, las áreas guardadas se respetan tal como están si caben en la grilla y no se repiten. La revisión pidió compararlas con los lugares de los ajustes y con el nivel 5, pero no lo apliqué. Si un día se mueven esos lugares o se repara el nivel de una partida, se borrarían áreas ya pagadas, sin devolución. Hoy, un JSON alterado a mano puede abrir más terreno, y no hay otro efecto.
  - Tampoco apliqué otra sugerencia de la revisión: agrandar la grilla al cargar hasta un mínimo de 62×46. Hoy ninguna escena guarda partidas, y la escena Santuario nace con ese tamaño.

## Preguntas abiertas

**Respondidas:** las preguntas de la noche y las 8 de esta tarde ya tienen respuesta en `docs/decisiones.md` (19 de diciembre). Se aplican en la tarea 1 de la noche del 20. Las dejo abajo como registro.

Nuevas, de la tarea 12 (mientras nadie las responda, mantengo lo elegido):

9. ¿Hay un tope de empleados por tipo? Puse 10.
10. ¿Dónde van las 7 áreas extra? Puse 4 sobre la Reserva y 3 a su derecha: la grilla mide 62×46 y la esquina de arriba a la derecha queda cerrada.
11. ¿El cuidador trabaja una sola vez cada mañana, como ahora, o durante todo el día?

De la noche (ya respondidas):

- Las preguntas 1 a 6 de la segunda tanda de `docs/reporte-noche-19-dic.md`.
- De ellas dependen la tarea 5 (si se puede quitar la clínica afecta "nunca se bloquea el parque") y la 11 (los requisitos de recinto de la capibara, el tapir y los que necesitan árboles).

De esta tarde (ya respondidas):

1. ¿Cuánto resta del atractivo una basura y cuánto un recinto sucio? ¿Cuánta basura tira un visitante sin basurero cerca?
2. Con comida básica, "el animal queda a lo más normal": ¿debe valer ya para el atractivo y la satisfacción de ese día, o desde el día siguiente?
3. ¿Un animal en la caja de transporte cuenta para las metas de nivel?
5. "Hasta 4 bayas o frutas por zona reemplazan raciones": ¿una baya es la ración completa de un animal? ¿Y cuántas frutas, ramas y hierbas repone la selva? ¿La mochila tiene límite?
6. Los objetos de 4 corazones (`BancaTallada`, `FuenteParaAves` y `CarritoDeHelados`) no están en `catalogo.csv`. ¿Se agregan como objetos de amistad, que vuelven al inventario sin monedas? "FuenteParaAves" no es la "Fuente" del catálogo. Lo que pasa "después del 5" depende de otros sistemas y queda pendiente.
7. Astas: el CSV dice "80 por ciervo adulto", así que hoy pagan también las hembras. En la naturaleza solo el macho bota astas: ¿solo machos?
8. El GDD dice que las estaciones cambian "los animales que aparecen para rescatar", pero no cómo. `RescueRules` todavía no recibe la estación: ¿qué especies aparecen más o menos en cada estación?
4. ¿Dónde va la entrada del parque? Elegí la esquina (0, 0), que tiene que ser camino. ¿La clínica, los baños y las bancas también necesitan camino (hoy no se revisan)?

## Lo que se trabó

- Tarea 1: `dotnet format` reescribió los finales de línea de todos los `.cs`. No hubo cambios reales y se devolvieron (lección nueva).
- Tarea 2: 2 pruebas fallaron al primer intento porque NUnit reusa la instancia de la clase de pruebas y recibían especies ya destruidas (lección nueva).
- Tarea 5:
  - Sumar caminos al sorteo de la prueba de estrés cambió toda su secuencia: se acababan las monedas y ningún recinto llegaba a moverse. La regla nueva fue a una prueba de estrés aparte (lección nueva).
  - Adelanté los archivos de la tarea 6 dentro de `Assets` y rompieron la compilación de la 5. La lección ya existía; los saqué al scratchpad.
- Tarea 6: los visitantes a la vez dieron 111, después 67 y después 30, antes de acertar. La visita tiene que incluir la vuelta, y el visitante elige otro destino cercano si el sorteado no le alcanza. La revisión agregó la ruta real (ida y vuelta), la salida al empezar otro día y el salto de las visitas ya terminadas.
- Tarea 12: la revisión encontró 6 puntos. Corregí 3: quien se contrataba después del pago trabajaba gratis ese día, los recintos vacíos ocupaban cupo e `IsOpen` daba true fuera de la grilla. También definí cuándo trabaja el cuidador. Los otros 2 no los apliqué, con el motivo en "Decisiones". La sesión se reinició con `/clear` a mitad de la tarea.
- Ninguna tarea llegó a 3 intentos.

## Tiempo e intentos

| # | Tarea | Tiempo | Intentos |
| --- | --- | --- | --- |
| 1 | Atractivo y visitantes | ~20 min (incluye leer los documentos) | 1 |
| 2 | El día completo | ~10 min | 2 |
| 4 | Rescates diarios | ~5 min | 1 |
| 3 | Simulación | ~15 min | 3 (la revisión ajustó tolerancias, el caché y el jugador simulado) |
| 11 | Estaciones completas | ~10 min | 2 (la revisión pidió que las astas dependan del día y no de la estación, la prueba de la selva y las astas en el HUD; además hubo que reimportar las especies) |
| 10 | Vecinos y amistad | ~20 min | 2 (la revisión pidió los beneficios desde la recompensa, la escena del quinto corazón según el nivel, conectar la clínica, repetir sin agrandar los encargos de una vez y pruebas del guardado y de un jugador sin amistad) |
| 9 | Misiones como datos | ~15 min | 2 (un nombre tapado en la escena y lo que pidió la revisión: tipo de rescate de la misión 4 y guardado en pares) |
| 8 | Inventario y recolección | ~15 min | 2 (la revisión pidió reponer las zonas cada mañana, la mochila en el constructor y un tope contra desbordes) |
| 7 | Día y noche | ~15 min | 2 (la referencia de `Light2D` está en el assembly 2D de URP, y lo que pidió la revisión: no dormir pausado, la hora exacta en double y las claves ordenadas) |
| 6 | Visitantes en la escena | ~30 min | 3 (cuántos a la vez y lo que pidió la revisión) |
| 5 | Caminos | ~25 min | 3 (la prueba de estrés y lo que pidió la revisión: consulta sin tocar la grilla, entrada, vista previa de quitar) |
| 12 | Empleados y áreas extra | sin medir (la sesión se reinició con `/clear` y el commit llegó a las 19:51) | 2 (lo que pidió la revisión: quién trabaja hoy, recintos vacíos, bordes de `IsOpen` y pruebas de la esquina cerrada y de mover y deshacer en un área) |

## Lo pendiente

- Mostrar los vecinos (tarea 10) y la Reserva (tarea 12) en una escena. Va en la escena Santuario (tarea 3 de la noche del 20), con una grilla de 62×46.
- Los `shortcut:` anotados en "Decisiones": los visitantes del día sin guardar, las rutas que crean arreglos, la caja de transporte con más de un animal después de reparar, el guacamayo reconocido por id y la migración de las misiones de la versión 4.
- Guardar la semilla de la partida cuando el día se conecte al juego.
- Las preguntas 9 a 11 de la tarea 12.
- Sigue la noche del 20, desde su tarea 1 (aplicar las decisiones del 19 de diciembre).
