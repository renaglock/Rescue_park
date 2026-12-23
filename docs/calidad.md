# Calidad del código

Estas reglas se cumplen siempre, también en una tanda sin nadie mirando. Si una tarea no se puede terminar sin romperlas, se anota en el reporte. No se entrega código a medias.

## Antes de cada commit

1. Compila en modo batch sin errores y sin advertencias nuevas en nuestro código, contando las de los analizadores de Unity y .NET (`Assets/Default.ruleset`).
2. Todas las pruebas pasan: EditMode, y PlayMode si las hay. Entre las EditMode están las de arquitectura (`ArchitectureTests`) y las del arte (`ArtTests`).
3. Un subagente que no escribió el código revisa el diff contra esta lista y contra `docs/gdd.md`. Lo que encuentre se corrige antes del commit. Lo que se decida no corregir va al reporte, con el motivo.
4. El diff trae solo lo de la tarea: nada de código comentado, archivos sueltos ni cambios de formato en archivos que la tarea no tocó.

## Diseño

- Una responsabilidad por clase. Si una clase pasa de unas 300 líneas o un método de unas 40, se divide.
- Las reglas del juego van en clases de C# puro. Los MonoBehaviour solo conectan esas clases con la escena.
- Cada regla y cada número viven en un solo lugar: un ScriptableObject o una constante con nombre. Nada de números mágicos.
- La lógica no conoce la UI ni las escenas: se comunican por eventos.
- Nada de estado estático que cambie, ni singletons nuevos sin anotarlos como decisión en el reporte.
- Si un bloque de código se repite, se extrae a un método o clase.

## Código

- Nombres claros y completos, en inglés. Los comentarios van en español y explican el porqué, no el qué.
- Cada clase y método público lleva un comentario `///` de una línea.
- `[SerializeField] private` en vez de campos públicos, y `readonly` o `sealed` cuando corresponda.
- Los métodos públicos validan lo que reciben y fallan con un mensaje claro. Ninguna excepción se atrapa para ignorarla.
- Los eventos se suscriben en `OnEnable` y se desuscriben en `OnDisable`.
- En `Update` no se usa LINQ ni `GetComponent`, ni se crean objetos en cada cuadro: las referencias se guardan.
- Nada de `TODO` sueltos: lo pendiente va al reporte.
- Un atajo a sabiendas se marca `// shortcut: <el límite>, <cuándo se mejora>`. Cada reporte anota cuántos hay, y el número no sube sin un motivo escrito.
- Los límites de 300 líneas por clase y 40 por método valen para `Scripts` y `Editor`, y los revisa `ArchitectureTests`. Las pruebas quedan fuera: una prueba de estrés es una sola idea aunque sea larga.

## Pruebas

- La cobertura de líneas del assembly `RescueRanch`, sin `Scripts/Prueba/` ni los MonoBehaviour que solo conectan la escena, no baja del 85 %, y ninguna tarea la baja. Se mide con `herramientas/cobertura.py` (comando en `docs/tandas/reglas.md`) y cada reporte anota el porcentaje.

- Cada regla del GDD tiene su prueba, y cada error corregido deja una prueba que lo habría detectado.
- El nombre dice el comportamiento: `Metodo_Situacion_Resultado`.
- Cada prueba prepara, actúa y comprueba una sola idea.
- Las pruebas son deterministas: semilla fija y reloj simulado, nunca la hora real.

## Lo que se ve

- La lógica se prueba con pruebas; lo que se ve, con capturas. Toda tarea que cambie lo que se ve toma sus capturas en PC (1280×720) y en móvil (844×390) con `Tests/PlayMode/Captures` (el comando está en `docs/tandas/reglas.md`), las mira y las compara con su maqueta antes del commit.
- Se corrige antes del commit: bordes borrosos, píxeles de distinto tamaño, texto cortado o desalineado, colores fuera de la paleta, objetos sin sombra o mal ordenados, y franjas negras (la cámara muestra más parque, `Core/PixelFit`).

## Arte y música

Cada sprite y cada pista pasan sus controles automáticos y después una revisión con la rúbrica. Entran con 9 de 10 o más. Si en 3 vueltas no llegan, queda en el reporte lo que falta.

**Controles del arte** (`Editor/ArtChecks`, los corre `ArtTests`): todo pasa paleta, tamaño y píxeles sueltos; los personajes y animales, además, contorno cerrado, pies en la última fila, temblor en sus animaciones y espejo en sus cuadros de lado. `ItemSpritesTests` exige dibujo e ícono para cada objeto del catálogo.

**Controles de la música** (`Editor/Musica/ScoreChecks` y `AudioChecks`): tono, registro, choques, largo exacto, unión del loop, volumen y pico, saturación, notas que de verdad suenan y melodía tapada.

**Rúbrica del arte**, 2 puntos por criterio (en un dibujo quieto, Limpieza vale doble en lugar de Animación):

- **Estilo:** calza con las maquetas y con la semilla de sprites.
- **Lectura:** la silueta y la especie se reconocen a tamaño real.
- **Limpieza:** líneas sin dientes ni píxeles sueltos.
- **Luz y volumen:** luz desde arriba a la izquierda, rampas de la paleta, sin sombreado de almohada.
- **Animación:** tiempos, peso, movimiento secundario y nada de temblor entre cuadros.

**Rúbrica de la música**, 2 puntos por criterio:

- **Melodía:** se puede tararear, con frases claras.
- **Armonía y forma:** cadencias, secciones que cambian, y un loop que vuelve al inicio con naturalidad.
- **Carácter:** el tempo, el compás, el tono y los instrumentos de `docs/musica.md`, con su sello del sur.
- **Mezcla:** cada capa suena bien sola y con las demás, sin choques, dentro de la meta de volumen.
- **Técnica:** loop sin salto, largos exactos y sin saturar.

La revisión la hace un subagente que no vio el trabajo mientras se hacía. Recibe las láminas, los espectrogramas, los números de los controles y la rúbrica, y devuelve un puntaje por criterio y arreglos concretos.

## Formato

- El código sigue el `.editorconfig` de la raíz del repo.
- Las advertencias de nuestros assemblies cuentan como errores.
