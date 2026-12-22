# Música: cómo se escribe una partitura

Cada pista, jingle y motivo del juego es un archivo de texto en `partituras/`. De ahí salen los MIDI (`midi/`, menú **Rescue Ranch > Exportar partituras a MIDI**), el sonido generado y los proyectos de LMMS. La dirección musical está en `docs/musica.md`.

## Cabecera

```text
# El tempo va en negras por minuto.
titulo: Parque, tarde
tempo: 92
compas: 3/4
tono: La mayor
# "no" es un jingle o un motivo: suena una vez.
loop: sí
# Solo en las pistas del parque: el juego prende y apaga cada capa. Las demás van "juntas" (es lo normal, no hace falta decirlo).
capas: separadas
# El orden de las secciones.
forma: A A2 B A C A2
capa guitarra: guitarra volumen 0.75
capa melodia: acordeon estaciones
capa acordeon: acordeon nivel 2 volumen 0.55
```

Una capa dice su instrumento y, si hace falta, desde qué nivel del parque suena (`nivel`), si cambia de instrumento con la estación (`estaciones`; en invierno, las campanitas la tocan una octava arriba) y cuánto suena (`volumen`, de 0 a 1). La melodía de un loop se llama siempre `melodia`, sin tilde: así la encuentran los controles. Los decimales van con punto (`0.75`). Los instrumentos son `guitarra`, `onda_cuadrada`, `onda_triangular`, `marimba`, `flauta`, `acordeon`, `caja_de_musica`, `campanitas`, `colchon` y `percusion`.

## Secciones

```text
[A]
acordes: A | E/G# | F#m | D
melodia: C#5:6 D5:2 E5:4 | B4:8 G#4:4 | A4:6 B4:2 C#5:4 | D5:8 F#5:4
guitarra: @vals_tonada
acordeon: -
```

- Los compases van separados con `|`, y todas las capas tienen los mismos que `acordes`. Una línea que empieza con `|` sigue la anterior.
- **Notas:** `C#5:6` es un Do# de la octava 5 que dura 6 semicorcheas. `-:4` es un silencio. Varias notas juntas: `D4+F#4:4`.
- **Fuerza:** `D5:4'` va acentuada y `D5:4,` va más suave.
- **Fuera del tono:** se marca con `!` (`D#5!:4`, o el acorde `B7!`). Sin la marca, los controles avisan.
- **Percusión:** en vez de notas, los golpes: `madera:2 cascabel:2 bombo:4`.
- **Patrones:** `@vals_tonada` toca ese patrón de `patrones.txt` con los acordes de la sección. Un compás con dos acordes (`Em7 A7`) los reparte por mitades.
- `-` deja la capa en silencio toda la sección.

Los controles (`Editor/Musica/ScoreChecks.cs`) revisan el tono, el registro de cada instrumento, los largos, que el final lleve al comienzo y que la melodía no choque con el contracanto. Corren con las pruebas y al exportar.

## Del texto al juego

| Menú de Unity | Qué hace |
| --- | --- |
| Rescue Ranch > Generar música | Toca con el sintetizador propio las pistas que no tienen versión de LMMS (`Audio/Musica/Generado`, fuera de git) |
| Rescue Ranch > Renderizar música en LMMS | Toca en LMMS las que cambiaron y las deja en `Audio/Musica/Final`, en OGG. Todas juntas demoran unos 8 minutos |
| Rescue Ranch > Retocar en LMMS | Abre en LMMS la pista elegida en `Datos/Musica` |
| Rescue Ranch > Conectar música | Rehace `Datos/Musica.asset` con los audios que hay |

La versión de LMMS gana siempre. Cada pista se revisa al salir (volumen, pico, largo, unión del loop, notas y si la melodía queda tapada por el resto): los avisos quedan en la Console y los espectrogramas, en `Logs/musica`. Las metas están en `Editor/Musica/MetasMusica.asset`.

**La primera vez en un PC:** instala LMMS 1.2.2, pon su ruta en `herramientas/rutas.local.json` y corre `herramientas/musica/bajar_soundfont.ps1`, que baja los sonidos (GeneralUser GS, 31 MB) y comprueba que sean los de siempre.

## Retocar en LMMS

1. En Unity, elige una pista en la carpeta `Datos/Musica` (ventana Project) y abre **Rescue Ranch > Retocar en LMMS**.
2. En LMMS, cambia los sonidos, los efectos o la mezcla. Cada capa es una pista y tiene su canal en el mezclador.
3. Elige **Archivo > Guardar como…** y guárdalo en `herramientas/musica/lmms/final/`, con el nombre que te dijo Unity (por ejemplo `parque_dia.mmp`). Con Ctrl+S queda solo en el borrador.
4. Vuelve a Unity y elige **Rescue Ranch > Renderizar música en LMMS**.

Lo que hay que respetar: el tempo, el compás, el largo y los nombres de las pistas son los de la partitura. Si cambian, Unity lo dice y sigue la versión anterior. En las pistas del parque (`capas: separadas`), una pista nueva no llega al juego: súmala como capa en la partitura. En las demás, suena todo lo que agregues.

| Carpeta | Qué tiene | En git |
| --- | --- | --- |
| `lmms/generado/` | Los proyectos que escribe el código, ya mezclados. Si guardas uno aquí por error, no se pisa y Unity te avisa que va en `final/` | Sí |
| `lmms/final/` | Los tuyos: ganan siempre y nunca se pisan | Sí |
| `lmms/retoques/` | Los borradores | No |
| `lmms/plantilla.mmp` | Todas las capas del parque sin notas, para empezar de cero | Sí |
| `crudo/` | Cada capa como sale de LMMS. Se puede borrar | No |
