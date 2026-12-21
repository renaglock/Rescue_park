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

Una capa dice su instrumento y, si hace falta, desde qué nivel del parque suena (`nivel`), si cambia de instrumento con la estación (`estaciones`) y cuánto suena (`volumen`, de 0 a 1). La melodía de un loop se llama siempre `melodia`, sin tilde: así la encuentran los controles. Los decimales van con punto (`0.75`). Los instrumentos son `guitarra`, `onda_cuadrada`, `onda_triangular`, `marimba`, `flauta`, `acordeon`, `caja_de_musica`, `campanitas`, `colchon` y `percusion`.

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
