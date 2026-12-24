# Arquitectura de Rescue Ranch

Cómo está armado el código hoy (23 de diciembre de 2026, rama `desarrollo`). Se actualiza en cada tanda que cambie la estructura. Las reglas de fondo están en `CLAUDE.md` ("Arquitectura") y en `docs/calidad.md`.

## Las tres capas

1. **Lógica en C# puro** (`Core`, `Animales`, `Santuario`, `Misiones`, `Inventario`, `Guardado`, `Vecinos`, `Historia`, `Exploracion`). No conoce escenas, `MonoBehaviour`, UI ni `UnityEditor`. Usa de Unity solo tipos de valor (`Vector2Int`, `Mathf`, `RectInt`) y los `ScriptableObject` de datos. Toda regla tiene su prueba EditMode.
2. **La partida** (`Partida`). `SanctuarySession` arma los sistemas de una partida y los conecta con eventos. En la escena vive `GameRoot`, que dura todo el juego: lleva la partida, guarda y carga, y cambia de escena. En su mismo objeto van `GameMusic` y `MusicManager`, para que la música no se corte al viajar, y el único `AudioListener`.
   Los controladores de cada escena (`SanctuaryController`, `ForestController`, `EditModeController`, `ForestGate`) también viven aquí: leen los controles y reparten el trabajo. Lo que deciden va en clases puras: `EditTool` (la mano del modo edición), `SanctuaryActions` (qué hace el botón de interactuar), `AnimalCare` (los animales de la partida), `EditFingers` (los dedos en el modo edición) y `HoldTimer`.
   En el teléfono, el joystick y los botones de la pantalla (`UI/TouchControls`) le hablan al Input System como si fueran un mando: el juego lee las mismas acciones con cualquier control.
3. **Lo que se ve y se oye** (`Vista`, `UI`, `Sonido`, `Prueba`). `MonoBehaviour` que leen la partida y escuchan sus eventos. Lo que deciden (qué texto, qué barra, qué curva) va en clases puras con pruebas: `HudModel`, `SummaryModel`, `MenuModel`, `LevelGoals`, `TextFormat`, `Feel`, `BlobTiles`, `EnclosureFence`, `PixelFit`.

## Assemblies

| Assembly | Carpeta | Puede usar |
| --- | --- | --- |
| `RescueRanch` | `Scripts/` | Unity, Input System, URP 2D, Localization |
| `RescueRanch.Editor` | `Editor/` | `RescueRanch`, Localization y Addressables del Editor, la API de sprites 2D |
| `RescueRanch.Tests.EditMode` | `Tests/EditMode/` | `RescueRanch`, `RescueRanch.Editor` |
| `RescueRanch.Tests.PlayMode` | `Tests/PlayMode/` | `RescueRanch` |

Dentro de `RescueRanch`, la lógica no depende de nada de arriba. `Partida` y lo que se ve sí se conocen entre ellos: los controladores usan las vistas y la UI, y estas leen la partida.

```mermaid
flowchart TD
    subgraph Logica["Lógica en C# puro"]
        Core["Core<br/>GameClock, Wallet"]
        Animales["Animales<br/>necesidades, limpieza, crías"]
        Santuario["Santuario<br/>ParkGrid y PlacementChecks, ParkEditor,<br/>DayCycle, VisitorCrowd, LevelProgress"]
        Misiones["Misiones<br/>MissionSystem"]
        Inventario["Inventario<br/>Backpack, ForageSystem, GiftInventory"]
        Vecinos["Vecinos<br/>NeighborSystem"]
        Historia["Historia<br/>StoryPlayer, StoryData"]
        Exploracion["Exploración<br/>ZoneMap"]
        Guardado["Guardado<br/>SaveGame, PlacementRestore, SaveData"]
    end
    Partida["Partida<br/>SanctuarySession, FieldRescues, GameRoot,<br/>GameMusic, DialogPlayer,<br/>SanctuaryController, ForestController, EditTool"]
    subgraph Escena["Lo que se ve y se oye"]
        Vista["Vista<br/>parque, personajes, sensaciones"]
        UI["UI<br/>HUD, recuento, menú, opciones"]
        Sonido["Sonido<br/>SoundPlayer, MusicManager, AudioVolumes"]
        Prueba["Prueba<br/>parque de muestra, piloto, depuración"]
    end
    Animales --> Core
    Santuario --> Core
    Santuario --> Animales
    Misiones --> Core
    Inventario --> Core
    Vecinos --> Core
    Guardado --> Santuario
    Guardado --> Animales
    Guardado --> Misiones
    Guardado --> Inventario
    Guardado --> Vecinos
    Partida --> Guardado
    Partida --> Santuario
    Partida --> Sonido
    Partida --> Historia
    Misiones --> Historia
    Vista --> Historia
    Vista --> Exploracion
    Partida --> Exploracion
    Prueba --> Partida
    Vista --> Partida
    Partida --> Vista
    Partida --> UI
    UI --> Partida
    Prueba --> Vista
    Prueba --> UI
    Prueba --> Sonido
    Vista --> Sonido
```

Ninguna flecha sube: la lógica no sabe que existe una escena. `Tests/EditMode/ArchitectureTests` lo comprueba (ver "Controles automáticos").

## Los sistemas y sus eventos

| Sistema | Publica | Lo escuchan |
| --- | --- | --- |
| `GameClock` | `Advanced(días)`, `HourChanged(hora)`, `DayChanged(día)`, `SeasonChanged` | `SanctuarySession` (avanza animales, limpieza y visitantes; aviso de la hora de dormir; cierre del día), `ParkObjectsView` (árboles de cada estación), `GameMusic` (la pista de la hora y el instrumento de la estación) |
| `Wallet` | `CoinsChanged(monedas)` | `SanctuaryController` (sonido de la moneda) |
| `ParkEditor` | `ItemPlaced`, `ItemRemoved`, `ItemMoved` | `SanctuarySession` (recalcula recintos, calma y atractivo), `ParkObjectsView`, `ParkGroundView`, `EditTool` por medio de `EditModeController` (la vista previa) |
| `CleaningSystem` | `PoopsChanged(recinto, cantidad)` | `ParkObjectsView` |
| `LitterSystem` | `Changed` | `SanctuarySession` (recalcula el atractivo), `ParkObjectsView` |
| `LevelProgress` | `LevelChanged(nivel)` | `SanctuarySession` (terreno nuevo, misiones), `ParkObjectsView`, `ParkGroundView`, `GameMusic` (el jingle, y la capa nueva a la mañana siguiente) |
| `DayCycle` | `DayClosed(resumen)` | `SanctuarySession` |
| `MissionSystem` | `MissionOpened`, `StepAdvanced`, `MissionCompleted` | `SanctuarySession` (paga el premio), `GameMusic` (el jingle) |
| `NeighborSystem` | `HeartsChanged`, `ErrandArrived`, `RewardArrived`, `GiftArrived` | `SanctuarySession` (guarda el regalo en `GiftInventory`) |
| `Backpack` | `Changed` | `FieldView` (la mochila en el bosque) |
| `GiftInventory` | `Changed` | (todavía nadie: llega con su UI) |
| `FieldRescues` | `Changed` (otro día o se abrió una misión) | `ForestController` (pone a los animales que esperan, con `RescueSites`) |
| `SanctuarySession` | `SleepTimeArrived`, `Slept`, `DayClosed(resumen)` | `GameMusic` (los jingles de dormir y de una cría). `HudView` la lee cada 0,25 s en vez de escucharla |
| `StoryPlayer` | `CueReached(imagen)`, `PanelLeft` | `PrologueController` (el sonido de cada imagen y el corte de la música). La vista y el cuadro de diálogo leen su estado en cada cuadro |
| Vistas de UI | `MenuView.NewGame/Continue/Options/Quit`, `OptionsView.VolumeChanged/Back`, `SummaryView.Closed`, `HudView.MenuRequested` | `MainMenuController`, `SanctuaryController` |

El prólogo usa `GameMusic.EnterScene` y `Silence`. `GameMusic` ya tiene listos además la vista de gestión y los remates de comedia (`MusicManager.PlayStinger`), pero todavía nadie los llama: se conectan cuando lleguen esas pantallas. Hoy se escuchan en la sala de música (F3).

La partida vive en `GameRoot` y dura más que las escenas: toda vista que se suscribe a un evento de la partida se desuscribe en su `OnDestroy`.

## Salir al bosque

`SanctuarySession.Rescues` (`FieldRescues`) sabe quién espera afuera: los rescates del día, que se sortean cada mañana con el día como semilla, y los de las misiones abiertas. No sabe de mapas. `Datos/Mapas/Bosque.txt` es el mapa, un carácter por casilla, y `ZoneMap` lo lee y dice dónde se camina. `ForestLayout` reparte los árboles, con matorrales bajos delante de lo que se usa, y `SeeThrough` vuelve transparente lo que tapa al jugador o a algo útil. El sendero y la laguna son un solo dibujo hecho desde el mapa: **si cambia el mapa, corre `herramientas/arte/dibujar/bosque.py` y Generar arte** (`ArtTests` falla si no calzan).

1. En Santuario, `ForestGate` lleva el letrero, a Rosa y la caja de transporte. Con E junto al letrero, `GameRoot.EnterForest` carga la escena Bosque; la partida es la misma.
2. `ForestController` reparte a los animales en el mapa (`RescueSiteView`) y a lo que se recolecta (`ForageLayout` decide dónde y `ForageView` lo dibuja). Cada ayuda llama a `FieldRescues.Work`; con la última, el animal pasa a la caja de transporte: un animal de la partida sin recinto.
3. Al volver, `ForestGate` llama a `FieldRescues.House`: el animal va a un recinto con lugar y ahí termina su misión. Si no hay, espera en la caja junto a la entrada, y no se puede rescatar a otro.

Los diálogos son `StoryData` sin imágenes, puestos en cada `MissionData`, y los muestra `DialogPlayer`, que apaga los controles y esconde el HUD mientras dura.

## El flujo de un día

```mermaid
sequenceDiagram
    participant J as Jugador
    participant C as SanctuaryController
    participant S as SanctuarySession
    participant R as GameClock
    participant D as DayCycle
    participant G as GameRoot
    loop cada cuadro
        C->>S: Tick(segundos)
        S->>R: avanza (pausado en el modo edición o con el recuento abierto)
        R-->>S: Advanced: animales, heces y visitantes
        R-->>S: HourChanged: atractivo; a las 20:00, SleepTimeArrived
    end
    J->>C: E junto a la cama
    C->>S: TrySleep()
    alt antes de las 20:00
        S-->>C: TooEarly (el HUD muestra una frase de la cama)
    else desde las 20:00
        S->>R: salta a las 6:00 del día siguiente
        R-->>S: DayChanged
        S->>D: CloseDay: caja, raciones, crías, nivel
        S-->>C: Slept, y el recuento queda abierto
        C->>G: Save()
        C->>J: SummaryView muestra el recuento
        J->>C: "Empezar el día"
        C->>S: CloseSummary() y el reloj sigue
    end
```

## Las escenas

| Escena | Qué tiene | Quién la arma |
| --- | --- | --- |
| `Boot` | `GameRoot` (contenido, partida, guardado, mezclador), la música y el fundido | `Rescue Ranch/Armar escenas del juego` |
| `MenuPrincipal` | Menú y Opciones (UI Toolkit) y `MainMenuController` | ídem |
| `Prologo` | «Veinte años antes»: `StoryView` (las capas), `StoryDialogView` (el cuadro de diálogo) y `PrologueController`. Se ve al elegir «Nueva partida» y sigue al Santuario | ídem; la historia es `Datos/Historia/Prologo.asset` |
| `Santuario` | El parque, el jugador, Copito, los visitantes, el HUD y el recuento | ídem, con `SanctuarySceneBuilder` |
| `Prueba` | El parque de muestra (`SampleParkData`): las 16 especies, la clínica, servicios y monedas ilimitadas, más los botones de prueba (F3 muestra los datos) | `Rescue Ranch/Armar escena de prueba` |
| `PruebaDiaUno` | Una partida nueva con los mismos botones, y «Simular», que la juega sola (`Autopilot`) | `Rescue Ranch/Armar escena de prueba` |

Abrir `Santuario` o `PruebaDiaUno` sin pasar por Boot arma una partida nueva, para probar en el Editor. `Prueba` y `Bosque` llevan un `SampleSession`, que les da el parque de muestra cuando se abren solas. Es lo único de `Prueba` que viaja en la build (en `Bosque`), y pasando por Boot no se usa.

`Scripts/Prueba/` tiene solo lo que no llega al jugador: el parque de muestra, el piloto automático, la sala de música y los botones de prueba.

## Controles automáticos

Lo que hace fallar la compilación o las pruebas sin que nadie mire (detalle en `docs/calidad.md`):

| Control | Dónde | Qué revisa |
| --- | --- | --- |
| Advertencias como errores | `Assets/csc.rsp` | Toda advertencia del compilador en nuestros 4 assemblies |
| Analizadores | `Assets/_Proyecto/Analizadores`, `Assets/Default.ruleset` | Reglas de diseño, confiabilidad, rendimiento, nombres y complejidad de .NET, y las de Unity |
| Arquitectura | `Tests/EditMode/ArchitectureTests` | La lógica sin escenas, MonoBehaviour, UI ni Editor; nada de estado estático que cambie; el juego no usa nada de `Prueba`; namespace según carpeta; clases de hasta 300 líneas y métodos de hasta 40 |
| Cobertura | `herramientas/cobertura.py` | 85 % de líneas como piso en `RescueRanch`, sin `Prueba/` ni los MonoBehaviour |
| Arte | `Tests/EditMode/ArtTests` | Colores de la paleta, tamaños de la guía, sin semitransparencias y con contorno |
| Formato | `.editorconfig` y `dotnet format` | Espacios, saltos de línea y finales de archivo |

## Contenido y herramientas

- **Datos:** especies, catálogo, misiones, vecinos, niveles y ajustes son `ScriptableObject` en `Datos/`, importados de los CSV de `docs/datos/` con los menús `Rescue Ranch/Importar…`.
- **Textos:** `Settings/Localization/textos_ui.tsv` → `Rescue Ranch/Armar Localization` → tabla `UI` en español. En el UXML, un texto que empieza con `@` es una clave.
- **Arte:** `herramientas/arte/sprites/*.txt` → `Rescue Ranch/Generar arte` → `Arte/Generado/` y `Arte/Arte.asset`. Un PNG en `Arte/Final/` gana sobre el generado.
- **Sonido:** `Rescue Ranch/Generar sonidos` → `Audio/Efectos/*.wav` y `Audio/Mezclador.mixer`.
- **Música:** `herramientas/musica/partituras/*.txt` → `Rescue Ranch/Renderizar música en LMMS` → `Audio/Musica/Final/` y `Datos/Musica.asset`. Sin LMMS, `Rescue Ranch/Generar música` la toca con el sintetizador propio (`Audio/Musica/Generado/`, fuera de git). Los pasos están en `herramientas/musica/LEEME.md`.
- **Sensaciones:** `Datos/Sensaciones.asset` (`FeelSettings`).
- **Builds:** `Rescue Ranch/Builds` → la carpeta `Builds` junto al repo.
