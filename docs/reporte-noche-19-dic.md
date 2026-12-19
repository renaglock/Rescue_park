# Reporte de la noche (19 de diciembre)

Las 9 tareas de `docs/noche-19-dic.md` quedaron hechas, cada una en su commit en la rama `noche-19-dic`. No toqué `main` ni hice push. Ninguna tarea se trabó: solo la 9 necesitó un segundo intento (detalle abajo).

## Lo que quedó hecho

| # | Tarea | Commit | Qué hay |
| --- | --- | --- | --- |
| 1 | Estructura | `ab653028` | Carpetas de `Assets/_Proyecto/` según `CLAUDE.md` (las vacías llevan un `.gitkeep` para que Git las guarde), los 3 assemblies y una prueba mínima. `Prueba.cs` borrado con su `.meta` |
| 2 | Reloj del juego | `66107fca` | `Core/GameClock`: un día son 15 min reales (37,5 s por hora), años de 28 días y 4 estaciones de 7, pausa, y eventos `Advanced`, `HourChanged`, `DayChanged` y `SeasonChanged`. Un `Tick` grande dispara todas las horas que pasaron |
| 3 | Grilla y validación única | `53f2b39a` | `Santuario/ParkGrid.Validate` es la única regla: fuera de la grilla, ocupado, hay agua, cruza la cerca o no alcanzan las monedas. Los tamaños se leen de `catalogo.csv` (`CatalogCsv`) con un lector de CSV propio (`Core/CsvParser`) |
| 4 | Colocar, quitar y deshacer | `d9ba4a79` | `Santuario/ParkEditor` y `Core/Wallet`. Incluye la prueba de estrés: 5.000 acciones al azar con semilla fija, revisando en cada paso que no haya superposiciones ni nada fuera de la grilla, que las monedas cuadren y que deshacer vuelva exactamente a la foto anterior |
| 5 | Especies desde el CSV | `b480bc42` | `Animales/SpeciesData` (ScriptableObject) y el importador `Rescue Ranch/Importar especies`, que también corre con `-executeMethod`. Lo corrí en modo batch y los 16 assets están en `Datos/Especies`. Una segunda corrida actualiza sin duplicar y no toca el ritmo de las barras editado a mano |
| 6 | Necesidades | `6aa9f10b` | `Animales/NeedsRules`: barras, las 6 personalidades, felicidad (promedio, −20 sucio, +10 decoración favorita) y estados de ánimo. Los números van en `Datos/AjustesAnimales.asset` (menú `Rescue Ranch/Crear ajustes de animales`) |
| 7 | Limpieza | `5a0d2e04` | `Animales/CleaningSystem`: heces por recinto, el Ordenado ensucia la mitad, la pala recoge de a una y desde cierta cantidad el recinto cuenta como sucio |
| 8 | Enfermedad y clínica | `5da73816` | `Animales/HealthRules` y `AnimalSimulation.Advance`, que es el paso de tiempo de cada animal: clínica, después enfermedad y después barras. Se enferma tras medio día con comida o agua en 0, la clínica cura en 1 día y con hierbas en medio. Nunca empeora ni muere. Enfermo muestra el ícono de enfermo y no suma atractivo |
| 9 | Guardado | `27d2a5b8` | `Guardado/SaveGame`: un JSON con `version` en `Application.persistentDataPath/partida.json`, con monedas, reloj, grilla, heces y el estado propio de cada animal. Al cargar, la grilla pasa por `ParkGrid.Validate` y se repara |

## Última corrida de pruebas

Leído de `Rescue_park/Logs/tests.xml` al terminar la tarea 9:

| Total | Pasaron | Fallaron | Omitidas | Duración |
| --- | --- | --- | --- | --- |
| 107 | 107 | 0 | 0 | 23 s |

Casi todo el tiempo se lo lleva la prueba de estrés (unos 23 s).

## Números "a balancear"

Faltaban en `docs/` y los propuse. Todos se editan en el Inspector:

| Número | Valor propuesto | Dónde se edita |
| --- | --- | --- |
| Ritmo de la comida | 50 puntos por día de juego (se vacía en 2 días) | Cada asset de `Datos/Especies` |
| Ritmo del agua | 60 por día | Cada asset de `Datos/Especies` |
| Ritmo de la diversión | 40 por día | Cada asset de `Datos/Especies` |
| Tímido con visitantes en la cerca | diversión ×1,5 | `Datos/AjustesAnimales.asset` |
| Sociable con otro de su especie | diversión ×0,75 | `AjustesAnimales` |
| Sociable solo | diversión ×1,25 | `AjustesAnimales` |
| Cada cuánto deja heces | cada 0,25 días (4 al día; el Ordenado, 2) | `AjustesAnimales` |
| Recinto sucio desde | 3 heces | `AjustesAnimales` |
| Tope de heces por recinto | 20 | `AjustesAnimales` |
| Comida y agua al salir de la clínica | 100 | `AjustesAnimales` |
| Atractivo de un animal "normal" | 50 % del atractivo de feliz | `AjustesAnimales` |

Por ahora las 16 especies tienen el mismo ritmo. Conviene diferenciarlas al balancear, por ejemplo con el erizo y la tortuga en invierno.

## Decisiones que tomé (revísalas)

El GDD no las resolvía y elegí la opción más simple que no cierra puertas:

- **Recintos como capa.** Un recinto no tapa el suelo: marca sus casillas como interior, y adentro se colocan comederos, juguetes y estanques. Un objeto queda todo adentro o todo afuera, y por eso agregué el motivo "cruza la cerca" (`EditError.CrossesFence`). Un recinto no pisa otro.
- **Un recinto con cosas adentro no se puede quitar** (`EnclosureNotEmpty`). Primero se quita lo de adentro.
- **Orden de los motivos** cuando hay varios: ocupado, después agua, después cerca y al final monedas.
- **Caminos y agua** se pintan casilla por casilla y cada casilla es un paso de deshacer. Solo se pintan sobre suelo.
- **El tipo de objeto sale de su nombre** (`Camino…` es camino, `Arroyo` y `Estanque` son agua, `Recinto…` y `Aviario…` son recintos), porque el CSV no tiene esa columna. Está marcado con `shortcut:` en `CatalogCsv.cs`.
- **Ids en ASCII sin espacios** para assets, guardado y futuras claves de Localization: "Zorro rojo" queda `ZorroRojo` y "Tucán" queda `Tucan`.
- **Namespace del editor**: es `RescueRanch.EditorTools` y no `RescueRanch.Editor`, porque `RescueRanch.Editor` tapa a la clase `UnityEditor.Editor` dentro del proyecto. El assembly sí se llama `RescueRanch.Editor`.
- **La pala recoge una hez por uso.**
- **Las hierbas se dan una vez** y dejan la cura total en medio día aunque se den tarde. Si ya pasó medio día en la clínica, cura en el siguiente paso.
- **En la clínica las barras no bajan** y el animal no ensucia.
- **Al cargar, lo que no cabe se quita y se devuelve lo que se pagó.** Un animal cuyo recinto ya no existe vuelve a la caja de transporte. Las reparaciones quedan en `LoadedGame.Repairs` como texto de depuración.
- **El guardado escribe primero `partida.json.tmp`** y después lo cambia por el archivo, para no perder la partida si algo falla a medias. Rechaza partidas sin versión o de una versión más nueva.

## Lo que se trabó o falló

- **Licencia de Unity.** La primera compilación en modo batch salió con el código 198 ("No valid Unity Editor license found"; el token de Unity Hub no estaba disponible) porque el Hub estaba cerrado. Abrí Unity Hub y desde ahí todo corrió bien. Esa corrida fallida dejó un `Temp/UnityLockfile` sin ningún Unity abierto, y lo borré. **Para próximas noches: deja Unity Hub abierto (con tu sesión iniciada) y Unity cerrado.**
- **Tarea 9, primer intento.** Falló 1 de 107 pruebas: una partida `{}` sin versión se aceptaba, porque `JsonUtility` usa el valor inicial del campo. Ahora `version` parte en 0 y `Capture` pone la versión actual. Pasó en el segundo intento.
- Ninguna tarea llegó a 3 intentos fallidos.

## Fuera del alcance de esta noche (pendiente)

- **Mover objetos** (el GDD lo pide en el editor y en la prueba de estrés). Hoy se puede quitar y volver a colocar.
- **"Bloquea el camino"**: falta revisar que los visitantes sigan llegando a todo. Va con los visitantes, en la semana 4.
- **Puente sobre agua**: hoy se valida como un objeto común, así que no se puede poner sobre agua.
- **Un recinto con animales no se quita**: hoy solo se revisan los objetos de adentro. Falta conectar el conteo de animales.
- **Terreno por nivel** (franjas de 192, 336… casillas) y rotación de objetos.
- La prueba de estrés todavía no incluye mover ni guardar y cargar, como pide el GDD.
- **Rasgos de especie** (erizo nocturno, capibara triste sola, hibernación, etc.) y la reproducción.
- El catálogo como ScriptableObject con su importador, igual que las especies.
- Los textos de los motivos (`EditError`) en Localization.
- Ningún MonoBehaviour conecta todavía estas clases con una escena: eso es lo próximo.
- Probar `File.Replace` en Android y en Web: en Web además hace falta sincronizar el sistema de archivos del navegador.

## Qué probar en el Editor

1. Abre Unity Hub y después el proyecto. Espera a que termine de importar.
2. Abre Window > General > Console y revisa que no haya errores rojos.
3. Abre Window > General > Test Runner, elige la pestaña EditMode y haz clic en Run All. Deben pasar las 107 pruebas.
4. En la ventana Project, abre `Assets/_Proyecto/Datos/Especies` y haz clic en `Conejo`. En el Inspector revisa los datos del CSV y, abajo, el ritmo de las barras.
5. Haz clic en `Assets/_Proyecto/Datos/AjustesAnimales` y revisa los números de la tabla "a balancear".
6. En el menú de arriba abre Rescue Ranch > Importar especies. En la Console debe salir "0 especies creadas y 16 actualizadas", y Git no debe mostrar cambios en los assets.
7. Cuando termines, revisa los commits de la rama `noche-19-dic` y, si te parecen bien, fusiónala con `main`.

---

# Segunda tanda (19 de diciembre, madrugada)

Tareas de `docs/noche-19-dic-2.md`, en la rama `noche-19-dic`, sin push. Llegué hasta la tarea 7 y me detuve al llegar al límite de 150 turnos, como pide la meta. Las tareas 8 a 11 quedan pendientes (ver más abajo).

## Lo que quedó hecho

| # | Tarea | Commit | Qué hay |
| --- | --- | --- | --- |
| 1 | Revisión | `e689d183` | Correcciones de la revisión de la primera tanda, cada una con su prueba: bucle infinito con un intervalo de heces en 0 (`AnimalSettings.Sanitize`), cargar con grilla inválida o monedas enormes, reparar animales al cargar, ids repetidos y heces de recintos que ya no existen |
| 2 | Escena de prueba | `a45b146a` | `Escenas/Prueba.unity`, armada por `Rescue Ranch/Armar escena de prueba`. Lleva jugador, cámara que sigue (script propio, sin Cinemachine), Copito el conejo, modo edición con vista previa, colocar, quitar y deshacer, y un HUD de depuración. `Settings/Controles.inputactions` tiene los mapas Jugador, Gestión y Edición, con teclado y mando. Prueba PlayMode `RescueRanch.Tests.PlayMode` |
| 3 | Completar el editor | `9edb620b` | Mover objetos (un recinto se mueve con todo lo de adentro), recintos con animales que no se pueden quitar, puente sobre el agua y arco de flores que cuenta como camino. Todo con deshacer y dentro de la prueba de estrés |
| — | Calidad | `41d52db6`, `7a2d25f5` | `.editorconfig`, `Assets/csc.rsp` (advertencias = errores; se comprobó con una advertencia de prueba) y un commit que solo cambia formato |
| 4 | Catálogo como ScriptableObject | `6efb3562` | `Rescue Ranch/Importar catálogo` crea un `ItemData` por fila en `Datos/Items` y los junta en `Datos/Catalogo.asset`. Antes de escribir valida todo y avisa de los assets huérfanos. Regla nueva: "una por parque" |
| 5 | Niveles y terreno | `0e427263` | `Datos/Niveles.asset` (`Rescue Ranch/Crear niveles`) con metas, premios, terreno, aforo y entrada. `LevelProgress` sube un nivel al dormir y paga el premio. Nada se coloca fuera del terreno (motivo propio `OutsideTerrain`). El guardado pasa a la versión 2 y migra la 1 |
| 7 | Crías | `689aa694` | El guardado pasa a la versión 3 con los días felices, el descanso y el padre. `BreedingRules` revisa las condiciones y devuelve el motivo para la ficha (`BreedingBlock`): hembra adulta, preñada, descansando, fuera de celo, no feliz 5 días, sin pareja feliz o sin lugar. Sorteo del 30 % con `System.Random`, gestación con el padre anotado, camada ajustada al lugar libre, descanso de la madre y crecimiento con el peso subiendo hasta el adulto medio |
| 6 | Recintos y especies | `a278e445` | `EnclosureRules` revisa tamaño mínimo, aviario solo para aves, una especie por recinto y capacidad, y lista los objetos que exige cada especie (si faltan, el animal se aloja igual pero se aburre). Sirve para alojar y para mover (RF-10). `TraitRules` cubre la hibernación (come ¼ en invierno), los nocturnos (se cuidan de noche), la capibara triste si está sola y el aburrimiento cuando falta el objeto exigido |

## Última corrida de pruebas

- EditMode: total 208, pasaron 208 y fallaron 0 (`Rescue_park/Logs/tests.xml`).
- PlayMode: total 1, pasaron 1 y fallaron 0 (`Rescue_park/Logs/tests-playmode.xml`).

## Números "a balancear"

En `Datos/AjustesAnimales.asset`, sección "Rasgos de especie":

| Campo | Valor | De dónde sale |
| --- | --- | --- |
| `hibernationFoodMultiplier` | 0,25 | GDD ("come 1/4") |
| `missingRequirementFunMultiplier` | 2 | A balancear: cuánto más rápido baja la diversión sin el objeto que exige (el GDD dice "se aburre") |
| `sadAloneMargin` | 1 | A balancear: la capibara sola queda justo bajo "normal", o sea triste |
| `nightStartHour` / `nightEndHour` | 20 / 6 | A balancear: horario en que se cuida a los nocturnos |
| `conceiveChancePerDay` | 0,3 | GDD |
| `happyDaysToBreed` | 5 | GDD |
| `newbornWeightFactor` | 0,1 | A balancear: peso al nacer como parte del peso adulto medio |

Los niveles (`Datos/Niveles.asset`) copian `economia.csv`, y una prueba compara la tabla por defecto con el CSV. Las especies que se desbloquean en cada nivel salen de la tabla del GDD, porque no están en el CSV.

## Decisiones que tomé (revísalas)

- **Editor:**
  - Un puente necesita al menos una casilla de agua; puede apoyarse en la orilla.
  - Mover no cuesta nada y conserva el id.
  - Mover al mismo lugar no deja paso para deshacer.
  - El puente vive en su propia capa y el agua sigue debajo. El agua con un puente encima no se quita ni se mueve.
- **Recintos con animales:** se pueden mover, pero no quitar.
- **Una por parque:** la clínica y la entrada decorada. Mover una sí se puede.
- **Terreno:**
  - Es un rectángulo que crece desde la esquina: 16×12, 24×14, 24×21, 50×25 y 50×34 (192, 336, 504, 1.250 y 1.700 casillas). La grilla mide 50×34.
  - Las áreas extra de 12×12 quedan para la semana 11.
  - Al cargar, el terreno sale del nivel, y lo que quede afuera se quita y se devuelve.
- **Niveles:**
  - Se sube un nivel por noche, aunque se cumplan las metas de dos.
  - Las crías cuentan como animales.
  - Los objetos bloqueados por nivel no van en la validación de la grilla: el catálogo no los ofrece (`LevelProgress.IsItemUnlocked`).
- **Recintos y especies:**
  - El tamaño mínimo cuenta "hacia arriba": un conejo cabe en un recinto grande.
  - El aviario es solo para aves, y las aves solo van en aviario.
  - La capacidad sale del texto "Hasta N" del catálogo.
  - Los objetos que exige cada especie salen del texto del rasgo: tierra blanda, roca al sol, plataforma alta, charco de barro y vegetación densa. El agua solo la exige la tortuga ("Estanque y roca al sol"), y tiene que ser un estanque: un arroyo no sirve.
  - Si falta un objeto exigido, el animal igual se puede alojar, pero su diversión baja más rápido. Así lo dice el GDD ("o se aburre rápido") y así no se traba el tutorial de Copito, que llega sin tierra blanda.

**Preguntas para ti:**

1. ¿La clínica se debe poder quitar? Hoy se puede (el CSV solo dice que se puede mover).
2. El GDD y el CSV no calzan en los requisitos del recinto. La tabla de especies del GDD pide "con estanque" para la capibara y el tapir, y árboles para la ardilla, el panda rojo, el perezoso y el mono. `recinto_minimo` en el CSV solo trae el tamaño. No exigí lo que falta en el CSV. ¿Agregamos esos requisitos al CSV (por ejemplo, al texto del rasgo)? El importador ya entiende "estanque".
3. El mapache "lava su comida: agua junto al comedero". ¿Es una regla de colocación (agua al lado del comedero) o solo una animación?
4. ¿Dentro de un recinto se puede poner cualquier objeto (bancas, basureros), o solo los de "Recintos y cuidado"?
5. Crías sin lugar: cada hembra preñada reserva un lugar del recinto y, si al parir no queda ninguno (porque se movió otro animal adentro), el parto espera un día. ¿Te parece, o prefieres otra regla?
6. Las crías de especies que ponen huevos siguen la misma regla (la "gestación" es la incubación). ¿Debería verse distinto?

## Lo que se trabó o falló

Ninguna tarea llegó a 3 intentos. Las fallas quedaron como lecciones en `docs/lecciones.md`:

- Pruebas que heredaban pasos de la preparación en el historial de deshacer.
- Una prueba de estrés que no llegaba a los casos raros (le agregué sesgo y contadores).
- Partidas de prueba sin día o sin nivel.
- Un script de edición que se cortó a medias.

## Tiempo e intentos por tarea

Los tiempos salen de los commits.

| # | Tarea | Tiempo | Intentos | Notas |
| --- | --- | --- | --- | --- |
| 1 | Revisión | ~18 min (03:08–03:26) | 1 | Incluye leer los documentos y esperar al subagente |
| 2 | Escena de prueba | ~10 min | 1 | Escrita en paralelo mientras esperaba la revisión de la tarea 1 |
| 3 | Completar el editor | ~17 min (03:29–03:46) | 2 | 3 pruebas fallaron al primer intento, y 4 corridas para que la prueba de estrés cubriera todo |
| — | Calidad | ~1 min de commits | 1 | |
| 4 | Catálogo | ~9 min (03:47–03:56) | 2 | Una prueba sin día |
| 5 | Niveles y terreno | ~8 min (03:56–04:04) | 3 | La revisión cambió el diseño del terreno al cargar |
| 6 | Recintos y especies | ~15 min | 1 | Verde al primer intento; la revisión cambió que los objetos exigidos no bloqueen el alojamiento |
| 7 | Crías | ~15 min | 1 | Verde al primer intento; la revisión agregó el lugar reservado, la personalidad al azar, validaciones y 7 pruebas |

En promedio, una tarea con revisión del subagente tomó unos 12 minutos y entre 15 y 20 turnos. El límite fueron los turnos, no el tiempo. El cálculo para planificar va en `docs/noche-reglas.md`.

## Pendiente (no alcanzó)

Estas tareas de `docs/noche-19-dic-2.md` no se empezaron:

- 8, atractivo y visitantes;
- 9, día completo;
- 10, simulación de la economía;
- 11, rescates diarios.

Siguen en ese orden. Las crías (`BreedingRules`) tampoco están conectadas a la simulación del día: eso entra con la tarea 9 (día completo), que debe llamar a `EndDayMood`, `TryConceive`, `AdvanceDay` y `Grow` al cerrar cada día, y usar `EnclosureRules.FreeSpaces` para el lugar libre.

`TraitRules` todavía no está conectado a `AnimalSimulation`: hoy las barras usan `SpeciesData.Rates`. Conectarlo es una línea, y conviene hacerlo junto con las estaciones (tarea 8) para probar el invierno completo.

## Qué probar en el Editor

Cómo abrir y usar la escena de prueba:

1. Abre Unity Hub y el proyecto `Rescue_park`. Espera a que termine de compilar y revisa que la Console no tenga errores rojos.
2. En el menú de arriba, elige **Rescue Ranch > Importar catálogo**. Ya está hecho en el repo; repítelo solo si cambias `docs/datos/catalogo.csv`.
3. Elige **Rescue Ranch > Armar escena de prueba**. Esto vuelve a crear `Assets/_Proyecto/Escenas/Prueba.unity`.
4. En la ventana Project, abre `Assets/_Proyecto/Escenas/` y haz doble clic en **Prueba**.
5. Presiona **Play** (el triángulo de arriba al centro). Haz clic en la vista Game para que reciba el teclado.
6. Muévete con **WASD** (o el stick izquierdo del mando). La cámara te sigue.
7. Acércate a Copito y presiona **E** para darle lo que más le falta: comida, agua o juego. Si hay heces cerca, **E** usa la pala. El HUD de arriba a la izquierda muestra las barras, las monedas y la hora.
8. Presiona **B** para entrar al modo edición. El tiempo se pausa.
   - **Q** y **E** cambian el objeto elegido.
   - Mueve el mouse para ver la vista previa: verde si cabe, roja si no.
   - **Clic izquierdo** coloca y descuenta las monedas.
   - **Clic derecho** quita y devuelve el 100 %.
   - **M** toma un objeto y **M** otra vez lo suelta en otro lugar.
   - **Ctrl+Z** deshace.
   - **Esc** o **B** sale del modo edición.
9. Para probar las reglas, intenta:
   - quitar el recinto de Copito (no te deja porque tiene un animal);
   - poner un puente fuera del agua;
   - poner una segunda clínica.
10. Detén Play. Si en la Console aparece algo rojo, cópialo y pégamelo.

Para correr las pruebas en el Editor: **Window > General > Test Runner**, pestaña **EditMode**, botón **Run All**. Después, la pestaña **PlayMode**, **Run All**.
