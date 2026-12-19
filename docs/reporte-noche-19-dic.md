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
