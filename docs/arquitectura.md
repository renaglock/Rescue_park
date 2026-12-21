# Arquitectura de Rescue Ranch

Cómo está armado el código hoy (20 de diciembre de 2026, rama `desarrollo`). Se actualiza en cada tanda que cambie la estructura. Las reglas de fondo están en `CLAUDE.md` ("Arquitectura") y en `docs/calidad.md`.

## Las tres capas

1. **Lógica en C# puro** (`Core`, `Animales`, `Santuario`, `Misiones`, `Inventario`, `Guardado`, `Vecinos`). No conoce escenas, `MonoBehaviour`, UI ni `UnityEditor`. Usa de Unity solo tipos de valor (`Vector2Int`, `Mathf`, `RectInt`) y los `ScriptableObject` de datos. Toda regla tiene su prueba EditMode.
2. **La partida** (`Partida`). `SanctuarySession` arma los sistemas de una partida y los conecta con eventos. `GameRoot` es el único `MonoBehaviour` que vive entre escenas: lleva la partida, guarda y carga, y cambia de escena.
3. **Lo que se ve y se oye** (`Vista`, `UI`, `Sonido`, `Prueba`). `MonoBehaviour` que leen la partida y escuchan sus eventos. Lo que deciden (qué texto, qué barra, qué curva) va en clases puras con pruebas: `HudModel`, `SummaryModel`, `MenuModel`, `LevelGoals`, `TextFormat`, `Feel`, `BlobTiles`, `EnclosureFence`, `PixelFit`.

## Assemblies

| Assembly | Carpeta | Puede usar |
| --- | --- | --- |
| `RescueRanch` | `Scripts/` | Unity, Input System, URP 2D, Localization |
| `RescueRanch.Editor` | `Editor/` | `RescueRanch`, Localization y Addressables del Editor, la API de sprites 2D |
| `RescueRanch.Tests.EditMode` | `Tests/EditMode/` | `RescueRanch`, `RescueRanch.Editor` |
| `RescueRanch.Tests.PlayMode` | `Tests/PlayMode/` | `RescueRanch` |

Dentro de `RescueRanch`, las dependencias van en un solo sentido:

```mermaid
flowchart TD
    subgraph Logica["Lógica en C# puro"]
        Core["Core<br/>GameClock, Wallet"]
        Animales["Animales<br/>necesidades, limpieza, crías"]
        Santuario["Santuario<br/>ParkGrid y PlacementChecks, ParkEditor,<br/>DayCycle, VisitorCrowd, LevelProgress"]
        Misiones["Misiones<br/>MissionSystem"]
        Inventario["Inventario<br/>Backpack, ForageSystem, GiftInventory"]
        Vecinos["Vecinos<br/>NeighborSystem"]
        Guardado["Guardado<br/>SaveGame, PlacementRestore, SaveData"]
    end
    Partida["Partida<br/>SanctuarySession, GameRoot"]
    subgraph Escena["Lo que se ve y se oye"]
        Vista["Vista<br/>parque, personajes, sensaciones"]
        UI["UI<br/>HUD, recuento, menú, opciones"]
        Sonido["Sonido<br/>SoundPlayer, AudioVolumes"]
        Prueba["Prueba<br/>controlador de escena, depuración"]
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
    Vista --> Partida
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
| `GameClock` | `Advanced(días)`, `HourChanged(hora)`, `DayChanged(día)`, `SeasonChanged` | `SanctuarySession` (avanza animales, limpieza y visitantes; aviso de la hora de dormir; cierre del día), `ParkObjectsView` (árboles de cada estación) |
| `Wallet` | `CoinsChanged(monedas)` | `TestSceneController` (sonido de la moneda) |
| `ParkEditor` | `ItemPlaced`, `ItemRemoved`, `ItemMoved` | `SanctuarySession` (recalcula recintos, calma y atractivo), `ParkObjectsView`, `ParkGroundView`, `TestSceneController` (mueve a Copito con su recinto) |
| `CleaningSystem` | `PoopsChanged(recinto, cantidad)` | `ParkObjectsView` |
| `LevelProgress` | `LevelChanged(nivel)` | `SanctuarySession` (terreno nuevo, misiones), `ParkObjectsView`, `ParkGroundView` |
| `DayCycle` | `DayClosed(resumen)` | `SanctuarySession` |
| `MissionSystem` | `MissionOpened`, `StepAdvanced`, `MissionCompleted` | `SanctuarySession` (paga el premio) |
| `NeighborSystem` | `HeartsChanged`, `ErrandArrived`, `RewardArrived`, `GiftArrived` | `SanctuarySession` (guarda el regalo en `GiftInventory`) |
| `Backpack`, `GiftInventory` | `Changed` | (todavía nadie: llegan con su UI) |
| `SanctuarySession` | `SleepTimeArrived`, `Slept`, `DayClosed(resumen)` | `HudView` lo lee cada 0,25 s en vez de escucharlo |
| Vistas de UI | `MenuView.NewGame/Continue/Options/Quit`, `OptionsView.VolumeChanged/Back`, `SummaryView.Closed`, `HudView.MenuRequested` | `MainMenuController`, `TestSceneController` |

La partida vive en `GameRoot` y dura más que las escenas: toda vista que se suscribe a un evento de la partida se desuscribe en su `OnDestroy`.

## El flujo de un día

```mermaid
sequenceDiagram
    participant J as Jugador
    participant C as TestSceneController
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
| `Boot` | `GameRoot` (contenido, partida, guardado, mezclador) y el fundido | `Rescue Ranch/Armar escenas del juego` |
| `MenuPrincipal` | Menú y Opciones (UI Toolkit) y `MainMenuController` | ídem |
| `Santuario` | El parque, el jugador, Copito, los visitantes, el HUD y el recuento | ídem, con `TestSceneBuilder.BuildScene` |
| `Prueba` | Lo mismo que Santuario más el panel de depuración (F3), con su propia partida | `Rescue Ranch/Armar escena de prueba` |

Abrir `Santuario` o `Prueba` sin pasar por Boot arma una partida nueva, para probar en el Editor.

## Controles automáticos

Lo que hace fallar la compilación o las pruebas sin que nadie mire (detalle en `docs/calidad.md`):

| Control | Dónde | Qué revisa |
| --- | --- | --- |
| Advertencias como errores | `Assets/csc.rsp` | Toda advertencia del compilador en nuestros 4 assemblies |
| Analizadores | `Assets/_Proyecto/Analizadores`, `Assets/Default.ruleset` | Reglas de diseño, confiabilidad, rendimiento, nombres y complejidad de .NET, y las de Unity |
| Arquitectura | `Tests/EditMode/ArchitectureTests` | La lógica sin escenas, MonoBehaviour, UI ni Editor; nada de estado estático que cambie; namespace según carpeta; clases de hasta 300 líneas y métodos de hasta 40 |
| Cobertura | `herramientas/cobertura.py` | 85 % de líneas como piso en `RescueRanch`, sin `Prueba/` ni los MonoBehaviour |
| Arte | `Tests/EditMode/ArtTests` | Colores de la paleta, tamaños de la guía, sin semitransparencias y con contorno |
| Formato | `.editorconfig` y `dotnet format` | Espacios, saltos de línea y finales de archivo |

## Contenido y herramientas

- **Datos:** especies, catálogo, misiones, vecinos, niveles y ajustes son `ScriptableObject` en `Datos/`, importados de los CSV de `docs/datos/` con los menús `Rescue Ranch/Importar…`.
- **Textos:** `Settings/Localization/textos_ui.tsv` → `Rescue Ranch/Armar Localization` → tabla `UI` en español. En el UXML, un texto que empieza con `@` es una clave.
- **Arte:** `herramientas/arte/sprites/*.txt` → `Rescue Ranch/Generar arte` → `Arte/Generado/` y `Arte/Arte.asset`. Un PNG en `Arte/Final/` gana sobre el generado.
- **Sonido:** `Rescue Ranch/Generar sonidos` → `Audio/Efectos/*.wav` y `Audio/Mezclador.mixer`.
- **Sensaciones:** `Datos/Sensaciones.asset` (`FeelSettings`).
- **Builds:** `Rescue Ranch/Builds` → la carpeta `Builds` junto al repo.
