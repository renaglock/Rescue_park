# Rescue Ranch — guía para Claude Code

Juego de pixel art en Unity: un santuario de animales rescatados en Aguas Tibias, un pueblo inspirado en la Araucanía. El jugador cuida a los animales, arma el parque en una grilla, recibe visitantes y sale a rescatar al bosque y a la selva. "Rescue Ranch" es el nombre provisional; el repo y el proyecto se llaman Rescue_park.

El MVP se construye en 13 semanas (7 de diciembre de 2026 a 7 de marzo de 2027) para Android, Windows y Web (itch.io).

Quien te escribe está aprendiendo Unity. Responde en español. Cuando algo se haga en el Editor de Unity, da pasos numerados y no te saltes ninguno.

## Documentos

Léelos antes de diseñar un sistema. Si algo no está en ellos o se contradicen, pregunta antes de inventar.

| Archivo | Qué tiene |
| --- | --- |
| `docs/decisiones.md` | Las respuestas del usuario a las preguntas de los reportes. Manda sobre el GDD y los CSV: si se contradicen, vale la decisión |
| `docs/gdd.md` | Documento de diseño. Manda sobre todo lo demás, menos las decisiones: sistemas, reglas, requerimientos (RF y RNF), arquitectura y plan semanal |
| `docs/datos/especies.csv` | Las 16 especies: zona, recinto, ración, celo, gestación, crías y rasgo |
| `docs/datos/catalogo.csv` | Los 63 objetos del modo edición: categoría, nivel, costo, atractivo, tamaño, regla y texto |
| `docs/datos/economia.csv` | Números de la economía: visitantes, ingresos, gastos, metas por nivel y protecciones |
| `docs/arte.md` | Biblia del arte: paleta por materiales, luz, contornos, escala, animación y especies. Léelo antes de dibujar |
| `docs/arte-pendiente.md` | Cada sprite que falta, con su tamaño, sus cuadros y su semana |
| `docs/guion.md` | Historia, misiones, diálogos y chistes. Los textos del juego salen de aquí |
| `docs/musica.md` | Dirección musical, pistas, capas y cómo funciona el MusicManager |
| `docs/privacidad.md` | Política de privacidad: el juego no recoge datos, y nada que agregues puede recogerlos |
| `docs/plan-remoto.md` | Cómo se trabaja desde el móvil y las tareas pendientes de la semana 1 |
| `docs/lecciones.md` | Lo que falló antes y cómo evitarlo. Léelo antes de empezar |
| `docs/calidad.md` | Reglas de calidad del código y del proceso (ver "Calidad") |
| `docs/tandas/reglas.md` | Reglas para trabajar sin supervisión; cada tanda (`docs/tandas/AAAA-MM-DD.md`) solo agrega su lista de tareas, y su reporte va en `docs/reportes/AAAA-MM-DD.md` |

Tono de los textos: cálido y con humor, pero sin chistes en los momentos emotivos (ver "Humor y emoción" en el guion).

## Estructura del repo

```text
Rescue_park\                      raíz del repo; abre Claude Code aquí
  CLAUDE.md  README.md  .gitattributes
  .vscode\                        configuración de VS Code para la raíz
  docs\                           documentos de diseño y datos en CSV
  Rescue_park\                    proyecto de Unity
    .gitignore                    el .gitignore de Unity vive aquí, no en la raíz
    Rescue_park.code-workspace    hace que Unity abra VS Code en la raíz
    Assets\  Packages\  ProjectSettings\
```

## Motor y paquetes

- Unity 6000.3.30f1 (6.3 LTS). Las rutas de los programas en cada PC (Unity, Pixelorama, LMMS y ffmpeg) van en `herramientas/rutas.local.json`, fuera de git: se crea copiando `herramientas/rutas.ejemplo.json` con las rutas propias. El código las lee con `Editor/ToolPaths`.
- URP con 2D Renderer (`Assets/Settings/UniversalRP.asset` y `Renderer2D.asset`).
- Pixel Perfect Camera en la Main Camera: 16 PPU, referencia de 320×180, Crop Frame en Letterbox y Grid Snapping en Upscale Render Texture. No cambies estos valores. La referencia es el mínimo: en el juego, `View/PixelPerfectFit` la agranda según la pantalla (`Core/PixelFit`, escala entera y resolución par), para mostrar más parque en vez de franjas negras, como pide el GDD.
- Input System 1.20, con el Input Manager antiguo desactivado.
- Ya instalados: 2D Aseprite Importer, Tilemap y Tilemap Extras, 2D Animation, uGUI 2.0 (trae TextMeshPro) y Test Framework 1.6.
- Se agregan cuando toque: Cinemachine 3 (cámara), Localization (con el primer texto en pantalla) y PrimeTween o DOTween (animación de la UI). Pregunta antes de instalar cualquier otro paquete.

## Arquitectura

Resumen de "Arquitectura y estructura del proyecto" en el GDD:

- El contenido vive en ScriptableObjects, la lógica en sistemas independientes y la UI solo escucha eventos. Agregar una especie, un objeto o una misión no debe requerir tocar código.
- Los sistemas no se llaman entre sí: publican eventos de C# y los demás se suscriben.
- La escena Boot carga los sistemas una vez (`DontDestroyOnLoad`) y abre el menú. Santuario, Bosque y Selva se cargan y descargan al viajar.
- Un animal = los datos de su especie (un ScriptableObject compartido) + su estado propio: nombre, sexo, edad, peso, personalidad, decoración favorita, padres, necesidades, recinto y preñez. Solo el estado propio se guarda.
- El guardado es un solo JSON con número de versión en `Application.persistentDataPath`; en la Web, en una carpeta fija (`SaveGame.FolderOn`), porque la de Unity cambia con la URL.
- Las reglas van en clases de C# puras, sin MonoBehaviour, para poder probarlas. Los MonoBehaviour solo conectan esa lógica con la escena.
- Ningún texto que vea el jugador va escrito en el código (RNF-09): va en tablas de Localization. Los textos de depuración sí pueden ir en el código.

```text
Assets/_Proyecto/
  Arte/       sprites, tiles y archivos .aseprite
  Audio/
  Datos/      Especies, Items, Misiones, Recintos (ScriptableObjects), Mapas (texto)
  Prefabs/
  Escenas/    Boot, MenuPrincipal, Santuario, Bosque, Selva
  Scripts/    Core, Animales, Santuario, Misiones, Inventario, Exploracion, Guardado, Partida, Vista, UI
  Editor/     scripts de editor
  Settings/   Input Actions y Localization
  Tests/EditMode/
```

Assemblies: `RescueRanch` (Scripts), `RescueRanch.Editor` (Editor) y `RescueRanch.Tests.EditMode` (Tests/EditMode).

## Reglas que no se negocian

- Pixel perfect: todo sobre una grilla de 16 px. Los sprites usan 16 PPU, Filter Mode en Point y sin compresión.
- El modo edición no puede fallar (ver "Editor sin fallos" en el GDD). Una sola función de validación sirve a la vista previa, a la colocación y a la carga. Deshacer devuelve el parque y las monedas exactamente como estaban. Las monedas se descuentan solo al colocar, y quitar devuelve el 100 %. Cada regla tiene su prueba.
- Un día dura 15 minutos reales y el tiempo se pausa en el modo edición. Un año son 28 días.
- Sin pay-to-win, anuncios, analítica ni datos personales.
- Rendimiento: 60 fps en PC y 30 fps en un Android de gama media con 50 visitantes y 100 animales.

## Convenciones de código

- Clases, métodos y variables en inglés; comentarios en español.
- Namespaces `RescueRanch.Core`, `RescueRanch.Animals`, `RescueRanch.Sanctuary` y así por sistema.
- Un tipo por archivo, con el mismo nombre. Campos privados en `_camelCase`, con `[SerializeField]` si se editan en el Inspector.
- Eventos con `event Action<...>`, o canales ScriptableObject cuando cruzan escenas.
- Nada de `GameObject.Find` ni `FindObjectOfType` durante el juego.

## Trabajar con Unity

- Unity suele estar abierto mientras trabajas: recompila al volver a su ventana y los errores salen en su Console. Pide que te los peguen.
- No edites a mano `.unity`, `.prefab` ni `.asset`, salvo cambios mínimos. Si una escena o un prefab necesita muchos pasos, crea un menú de editor (`Rescue Ranch/...`) que lo arme, o da pasos numerados y cortos.
- Nunca edites `.csproj` ni `.slnx`: Unity los regenera.
- Todo archivo y carpeta dentro de `Assets` tiene su `.meta`. Muévelos y súbelos juntos, y nunca borres un `.meta` solo.
- Pruebas con Unity Test Framework en modo Edit. Con Unity cerrado puedes correrlas así (`<unity>` es la ruta `unity` de `herramientas/rutas.local.json` y `<repo>`, la carpeta del repo):

```bash
"<unity>" -batchmode -projectPath "<repo>/Rescue_park" -runTests -testPlatform EditMode -testResults "<repo>/Rescue_park/Logs/tests.xml" -logFile -
```

  Con Unity abierto ese comando falla porque el proyecto está tomado: pide que las corran en Window > General > Test Runner.

## Calidad

`docs/calidad.md` se cumple siempre, en cada tarea: compila sin errores ni advertencias nuevas (`Assets/csc.rsp` las vuelve errores), todas las pruebas en verde, revisión del diff antes del commit y formato según `.editorconfig`.

## Git

- Rama `main` y remoto `origin` en GitHub (privado). Git LFS guarda imágenes, audio, fuentes y archivos de Aseprite (ver `.gitattributes`).
- Un commit por tarea terminada, con mensaje en español.
- Después de cada commit, sube la rama de trabajo a GitHub como respaldo, con `GCM_INTERACTIVE=never GIT_TERMINAL_PROMPT=0 git push origin <rama>`. Nunca hagas push de `main` ni uses `--force`.
- Antes del commit, recuerda guardar la escena en Unity (Ctrl+S).

## Plan de 13 semanas

| Semana | Fechas | Qué se construye | Hito al cierre |
| --- | --- | --- | --- |
| 1 · Base | 7–13 dic | Proyecto, movimiento, cámara y necesidades; editor con grilla, vista previa y deshacer | Coloca un objeto y cuida a un animal |
| 2 · Cuidado | 14–20 dic | Limpieza de heces, enfermedad y clínica; primeras especies con sus rasgos y guardado | Animales completos que se guardan |
| 3 · Parque | 21–27 dic | Caminos, agua, árboles y catálogo; niveles, terreno por nivel y día y noche | Parque editable con niveles |
| 4 · Visitantes | 28 dic–3 ene | Entradas, atractivo y tienda; descanso, comida, baño y basura | Los visitantes pagan el parque |
| 5 · Bosque | 4–10 ene | Mapa del bosque, misiones y rescates diarios; vecinos y editor de personaje | Loop completo: rescatar, cuidar, cobrar |
| 6 · Fauna del bosque | 11–17 ene | Ardilla, mapache, ciervo y panda rojo; especies raras | 8 especies del bosque |
| 7 · Crías | 18–24 ene | Reproducción y crecimiento de las crías | Nace la primera cría |
| 8 · Estaciones | 25–31 ene | Paletas y tiles de las 4 estaciones y sus efectos | Un año completo jugable |
| 9 · Selva | 1–7 feb | Mapa de la selva, 3 misiones; tucán, capibara, coatí y perezoso | Rescates en dos zonas |
| 10 · Fauna de la selva | 8–14 feb | Guacamayo, mono capuchino, tapir y okapi, con crías | 16 especies completas |
| 11 · Reserva | 15–21 feb | Nivel 5, empleados y sueldos; áreas extra | El parque se cuida con empleados |
| 12 · Pulido | 22–28 feb | Consejos, UI, menús y audio; balance | Del nivel 1 al 5 sin bloqueos |
| 13 · Lanzamiento | 1–7 mar | Builds de Android, PC y Web; pruebas con jugadores | MVP en itch.io |

Si una semana se atrasa, se recorta catálogo (menos objetos y especies), nunca sistemas.

## Estado del proyecto

Actualiza esta lista al cerrar cada tarea grande.

- 7 dic: proyecto creado con la plantilla Universal 2D; Pixel Perfect Camera configurada en `Assets/Scenes/SampleScene.unity`. Todavía no hay gameplay.
- 19 dic (rama de trabajo, hoy `desarrollo`, sin fusionar): estructura de `Assets/_Proyecto` y los 3 assemblies; lógica en C# puro con 107 pruebas EditMode para el reloj (`Core/GameClock`), la grilla con validación única (`Santuario/ParkGrid.Validate`), colocar, quitar y deshacer (`ParkEditor`, `Core/Wallet`), las especies como ScriptableObject con su importador (`Rescue Ranch/Importar especies`, 16 assets en `Datos/Especies`), necesidades, limpieza, enfermedad y clínica (`Animales/`, números en `Datos/AjustesAnimales.asset`) y el guardado (`Guardado/SaveGame`). El namespace del editor es `RescueRanch.EditorTools`. Todavía ningún MonoBehaviour conecta esto con una escena. Detalle, decisiones y números "a balancear" en `docs/reportes/2026-12-19.md`, tanda 1. Para el modo batch, Unity Hub tiene que estar abierto (si no, falla la licencia).
- 19 dic, segunda tanda (misma rama): escena de prueba jugable (`Escenas/Prueba.unity`, armada con `Rescue Ranch/Armar escena de prueba`) con Input Actions propias (`Settings/Controles.inputactions`), cámara que sigue y modo edición; el editor completo (mover, puentes, recintos con animales); el catálogo como ScriptableObject (`Datos/Items`, `Datos/Catalogo.asset`); niveles, metas, premios y terreno (`Datos/Niveles.asset`, guardado versión 2), recintos con especies y rasgos (`Animales/EnclosureRules`, `TraitRules`) y crías (`Animales/BreedingRules`). 208 pruebas EditMode y 1 PlayMode. Quedan pendientes las tareas 8 a 11 de `docs/tandas/2026-12-19-2.md` (visitantes, día completo, simulación de la economía y rescates). Detalle en la tanda 2 de `docs/reportes/2026-12-19.md`. Calidad: `.editorconfig` y advertencias como errores.
- 19 dic, tercera tanda (misma rama, respaldada en GitHub desde la tarea 12): las 12 tareas de `docs/tandas/2026-12-19-3.md`.
  - Atractivo y visitantes, y el día completo con caja, raciones y crías (`Santuario/DayCycle`). La simulación del jugador típico llega a la Reserva el día 23; el GDD dice el 27.
  - Rescates diarios, caminos con la regla "nunca se bloquea el parque" y visitantes que caminan en la escena de prueba.
  - Día y noche con dormir y recuento, inventario y recolección (`Inventario/`), misiones como datos (`Misiones/`, `Datos/Misiones`), vecinos (`Vecinos/`) y estaciones con astas.
  - La Reserva: empleados con sueldo y zona (`Santuario/EmployeeSystem`) y 7 áreas extra (`ExtraAreaRules`), que necesitan una grilla de 62×46.
  - Guardado versión 7. 394 pruebas EditMode y 1 PlayMode. Los vecinos y la Reserva todavía no se ven en una escena.
  - Detalle en la tanda 3 de `docs/reportes/2026-12-19.md`. Las respuestas a sus preguntas están en `docs/decisiones.md`, que aplica la tanda del 20 (`docs/tandas/2026-12-20.md`).
- 20 dic, tercera tanda (`docs/tandas/2026-12-20-3.md`, rama `desarrollo`): el juego se ve y se juega de punta a punta.
  - Escenas `Boot`, `MenuPrincipal` y `Santuario` en Build Settings, armadas con `Rescue Ranch/Armar escenas del juego`. `Partida/GameRoot` vive en Boot, lleva la partida entre escenas con fundidos, guarda al dormir y carga con "Continuar". `Prueba.unity` queda para depurar (F3).
  - Arte en texto (`herramientas/arte/sprites/`) que `Rescue Ranch/Generar arte` pasa a PNG y a `Arte/Arte.asset`; el parque, el jugador, Copito y los visitantes ya son pixel art.
  - UI Toolkit (`UI/*.uxml`, `UI/Tema.uss`, versión de PC y de móvil) con HUD, recuento del día, menú y opciones. Los textos salen de Localization: se escriben en `Settings/Localization/textos_ui.tsv` y `Rescue Ranch/Armar Localization` arma la tabla UI. Localization trajo Addressables (`Assets/AddressableAssetsData`).
  - Sensaciones en `Datos/Sensaciones.asset`; sonidos generados (`Rescue Ranch/Generar sonidos`) y mezclador `Audio/Mezclador.mixer` con Música, Efectos y Ambiente.
  - Capturas para revisar lo que se ve (`-testCategory Capturas`, en `Logs/capturas/`) y builds en la carpeta `Builds` junto al repo con `Rescue Ranch/Builds`. 547 pruebas EditMode y 8 PlayMode. Detalle en la tanda 3 de `docs/reportes/2026-12-20.md`.
- 21 dic (rama `desarrollo`): calidad (analizadores, cobertura, pruebas de arquitectura), visitantes del día en el guardado (versión 10), simulación con caminos y sueldos (sueldos en la Reserva: 1.200 al día; el juego todavía no los cobra), el personaje sin parpadeo en diagonal y la prueba de rendimiento (`Tests/PlayMode/PerformanceTests`, 100 animales y 56 visitantes a 0,68 ms por cuadro, sin VSync). Después, la tanda del 21 (`docs/tandas/2026-12-21.md`, arte y música, que reemplaza las tareas 7 y 8 del 20): reglas de importación del arte (`Editor/ArtImportRules`), `docs/arte-pendiente.md` y las rutas de cada PC en `herramientas/rutas.local.json` (`Editor/ToolPaths`). 578 pruebas EditMode y 9 PlayMode. De `docs/tandas/2026-12-20.md` faltan la 5 (bosque) y la 6 (selva). Detalle en `docs/reportes/2026-12-20.md` y `2026-12-21.md`.
- 22 dic (rama `desarrollo`): tareas 1 a 11 de la tanda del 21. Los 63 objetos del catálogo dibujados, retoque en Pixelorama, y la música completa: 26 partituras en texto que toca LMMS (`Rescue Ranch/Renderizar música en LMMS`) o el sintetizador propio, `Sonido/MusicManager` y `Partida/GameMusic` (viven en Boot), y la sala de música en el panel F3. Quedan la 12 (prólogo), la 13 (arte en lote) y la 14 (cierre), y volver a probar los loops en la Web.
- 23 dic (rama `desarrollo`): tareas 12 y 13 de la tanda del 21. El prólogo (`Escenas/Prologo.unity`, `Historia/`, `Partida/PrologueController`); los vecinos, las 15 especies y las 16 crías; el agua congelada; los íconos del catálogo y del inventario; y los árboles, plantas y suelos del bosque y la selva, todo dibujado por `herramientas/arte/dibujar/`. Los animales, los vecinos y las plantas nuevas todavía no aparecen en el juego: se conectan con el bosque jugable (tarea 5 de `docs/tandas/2026-12-20.md`). Decisión 24: en el teléfono, solo en horizontal. 807 pruebas EditMode y 43 PlayMode. La 14 (cierre) también: la build Web en modo batch va con `-buildTarget WebGL`, y ahí cada loop pierde sus primeros 10 ms (pendiente para la semana 12). Sigue el bosque jugable.
- 23 dic, después (rama `desarrollo`): para probar antes del bosque, `Prueba.unity` es un parque de muestra con las 16 especies y monedas ilimitadas, y `PruebaDiaUno.unity`, una partida nueva que se puede jugar sola (`Prueba/Autopilot`). También en el juego: todos los animales se ven (`Vista/AnimalsView`), la clínica viene colocada y cura, y el modo edición tiene su panel con el catálogo (`UI/Edicion.uxml`). Detalle en `docs/reportes/2026-12-23.md`.
- 23 dic, el bosque (rama `desarrollo`): tarea 5 de `docs/tandas/2026-12-20.md`. La partida nueva empieza sin Copito: se rescata en `Escenas/Bosque.unity` (`Prueba/ForestController`), que sale del mapa en texto `Datos/Mapas/Bosque.txt` (`Exploracion/ZoneMap`). Rescates del día y misiones 1 a 3 en `Partida/FieldRescues`, caja de transporte, recolección y diálogos (`Partida/DialogPlayer`, `Datos/Historia/Mision*`). Guardado versión 11. `Bosque.unity` se puede abrir sola en el Editor. 832 pruebas EditMode y 54 PlayMode. Sigue la selva (tarea 6).
- 24 dic (rama `desarrollo`): tareas 0 a 5 de la tanda de pulido (`docs/tandas/2026-12-24.md`); **faltan la 6 a la 11 antes de la selva**. Los controladores viven en `Partida/` (`ForestController` ya no está en `Prueba/`). Letra Jersey 10 y `ReadabilityTests`; burbujas, ficha y nombre de los animales; `Vista/RestingSpots`; pasto en una sola textura (`Vista/GrassCarpet`) y nieve automática (`nieve=N` en `sprites/estaciones.txt`); un patio bajo la grilla donde se camina y no se construye (`ParkGrid.YardDepth`, `Vista/YardView`); y Rosa guía el primer día (`Partida/FirstDay` y `RosaGuide`). El parque abre cuando llega el primer animal. 931 pruebas EditMode y 64 PlayMode. Detalle en `docs/reportes/2026-12-24.md`.
- 24 dic, después (rama `desarrollo`): tareas 6 a 10 de la tanda de pulido. Lo construido no se atraviesa (`Santuario/ParkWalk`) y a los recintos se entra por su puerta (`Vista/GateDoor`); el parque del nivel 1 mide 28×18 (decisiones 25 y 26); ambiente (`Sonido/Ambience`) y una voz por especie (`Audio/Voces`); y `Tests/PlayMode/ThreeDaysTests` juega los 3 primeros días. 992 pruebas EditMode y 73 PlayMode. El APK de prueba ya se genera (`Builds/Android`), sin probar en un teléfono. **De la tarea 11 falta la build Web** (se cortó por falta de memoria) y que el usuario juegue 3 días; después sigue la selva.
- 25 dic (rama `desarrollo`): cerrada la primera parte (tareas 1 a 5) de `docs/tandas/2026-12-25.md` y la tarea 1 de `docs/tandas/2026-12-25-carino.md`, que va antes que las tareas 6 a 15 (decisión 33). La build Web guarda la partida (`Assets/WebGLTemplates/RescueRanch`); el factor de visitantes es 2,6; los 63 objetos chocan o se pisan, y Rosa los rodea (`Tests/PlayMode/SolidParkTests`); Rosa, Ana y Tito conversan con retrato y expresiones; y Rosa reacciona si Copito se queda sin recinto (`FirstDayStep.NeedsPen`). El panel F3 provoca situaciones con `Prueba/DebugTriggers`. 1011 pruebas EditMode y 80 PlayMode. Detalle en `docs/reportes/2026-12-25.md`. **Lo próximo es la tarea 3 de `docs/tandas/2026-12-25-carino.md` (gestos de cuidado)**; la 2 (nombre y aspecto) sigue pendiente.
