# Reglas para cualquier tanda

Estas reglas juntan las de las dos tandas del 19 de diciembre (`docs/tandas/2026-12-19-1.md` y `docs/tandas/2026-12-19-2.md`) y lo aprendido en `docs/lecciones.md`. Para la próxima tanda basta con escribir la lista de tareas en orden y remitir a este archivo.

## Antes de empezar

- Lee `CLAUDE.md`, `docs/calidad.md` y `docs/lecciones.md`. Vuelve a leer las lecciones antes de cada tarea que toque lo mismo.
- Trabaja en la rama de trabajo, `desarrollo`, salvo que el archivo de la tanda indique otra. Junta el trabajo de varios días y se fusiona con `main` cuando el usuario lo apruebe. No toques `main`.
- Unity Hub va abierto (sin él, el modo batch falla con el código 198 por la licencia) y Unity va cerrado.
- Si existe `Rescue_park/Temp/UnityLockfile`, Unity puede estar abierto. Confírmalo con `tasklist` antes de borrarlo. Si está abierto, anótalo en el reporte y detente.

## Cada tarea, en este orden

1. Primero las pruebas, después el código.
2. Compila en modo batch. El código de salida 1 significa que hay errores. Las advertencias cuentan como errores (`Assets/csc.rsp`), también las de los analizadores (`Assets/Default.ruleset`). Un hallazgo se corrige; si la regla no tiene sentido en ese lugar, se suprime ahí con `[SuppressMessage(..., Justification = "...")]` y el motivo, nunca se apaga para todo el proyecto sin anotarlo en el reporte.
3. Corre las pruebas EditMode y, si hay escenas, también las PlayMode. Después de cada corrida, muestra en la conversación el total, las que pasaron y las que fallaron, leídos del XML (`Logs/tests.xml` y `Logs/tests-playmode.xml`). Las EditMode incluyen las de arquitectura (`ArchitectureTests`): si una falla por un método o una clase larga, divídelos en vez de subir el límite.
   - Una vez por tanda, y en toda tarea que agregue lógica, corre la cobertura (comando abajo). No puede bajar del 85 % ni de lo que anotó el último reporte.
   - Cuenta los atajos (`grep -rn "shortcut:" Rescue_park/Assets/_Proyecto`). El número va al reporte y no sube sin un motivo escrito.
   - Si la tarea toca arte, `ArtTests` revisa la paleta, los tamaños, la transparencia y el contorno.
4. Si la tarea cambia lo que se ve, toma las capturas (comando abajo), míralas con la herramienta de leer imágenes y compáralas con su maqueta de `docs/maquetas/`. Corrige lo que se vea mal antes del commit: bordes borrosos, píxeles de distinto tamaño, texto cortado o desalineado, colores fuera de la paleta, u objetos sin sombra o mal ordenados. Anota en el reporte qué corregiste gracias a las capturas, y copia las mejores a `docs/capturas/<fecha>/`.
5. Pide la revisión del diff a un subagente, según `docs/calidad.md`, y aplica lo que corresponda.
6. Haz un commit por tarea, con mensaje en español. Los `.meta` van en el mismo commit que sus archivos: después de crear archivos en `Assets`, corre el modo batch para que Unity los genere.
   - Después del commit, sube la rama a GitHub como respaldo con `GCM_INTERACTIVE=never GIT_TERMINAL_PROMPT=0 git push origin <rama>` (la primera vez, con `-u`). Nunca hagas push de `main` ni uses `--force`.
   - Si el push falla, pide credenciales o el modo auto lo bloquea, no lo reintentes: anótalo una vez en el reporte y sigue sin push.
7. Anota cuánto tardó la tarea y cuántos intentos necesitó (para el reporte).

Comandos (`<unity>` es la ruta `unity` de `herramientas/rutas.local.json` y `<repo>`, la carpeta del repo):

```bash
# Compilar
"<unity>" -batchmode -quit -projectPath "<repo>/Rescue_park" -logFile "<repo>/Rescue_park/Logs/compile.log"
# Pruebas EditMode (el comando de CLAUDE.md); para PlayMode:
#   -testPlatform PlayMode -testResults "<repo>/Rescue_park/Logs/tests-playmode.xml"
# Un script de editor (importadores, armar escenas):
#   -batchmode -quit -projectPath ... -executeMethod RescueRanch.EditorTools.<Clase>.<Metodo> -logFile ...
# Capturas (PlayMode, categoría Capturas): quedan en Rescue_park/Logs/capturas/<tarea>/<nombre>_pc.png (1280×720),
# _movil.png (844×390) y _zoom.png y _zoom_movil.png (el centro, 160×90 a ×4). Sin -nographics: hace falta la GPU.
# Para capturar una pantalla nueva: un [UnityTest] con [Category("Capturas")] que cargue la escena (CaptureTests.Load)
# y llame a Captures.Take("<tarea>", "<nombre>"). La corrida de PlayMode sin filtro también las toma.
"<unity>" -batchmode -projectPath "<repo>/Rescue_park" -runTests -testPlatform PlayMode -testCategory Capturas -testResults "<repo>/Rescue_park/Logs/tests-capturas.xml" -logFile "<repo>/Rescue_park/Logs/tests-capturas.log"
# Cobertura: las pruebas EditMode con el paquete Code Coverage, y el porcentaje como lo cuenta calidad.md
# (sin Scripts/Prueba ni los MonoBehaviour). El informe HTML queda en Logs/cobertura/Report/index.html.
"<unity>" -batchmode -projectPath "<repo>/Rescue_park" -runTests -testPlatform EditMode -testResults "<repo>/Rescue_park/Logs/tests-cov.xml" -logFile "<repo>/Rescue_park/Logs/tests-cov.log" -enableCodeCoverage -coverageResultsPath "<repo>/Rescue_park/Logs/cobertura" -coverageOptions "generateHtmlReport;assemblyFilters:+RescueRanch;pathFilters:-**/Scripts/Prueba/**"
python herramientas/cobertura.py Rescue_park/Logs/cobertura

# La build Web (unos 11 a 20 minutos, con el navegador cerrado: usa mucha memoria).
"<unity>" -batchmode -quit -buildTarget WebGL -projectPath "<repo>/Rescue_park" -executeMethod RescueRanch.EditorTools.GameBuilder.BuildWeb -logFile "<repo>/Rescue_park/Logs/exec.log"
# Unity recuerda la última plataforma: después hay que volver a Windows, y devolver con git los .meta de la música y los ajustes que cambió.
"<unity>" -batchmode -quit -buildTarget Win64 -projectPath "<repo>/Rescue_park" -logFile "<repo>/Rescue_park/Logs/exec.log"
```

## Qué se puede y qué no

- Las reglas salen de `docs/gdd.md` y los números de `docs/datos/`. No cambies los CSV. Si un número falta, propón uno, déjalo editable en un ScriptableObject y anótalo como "a balancear".
- Si el GDD o el CSV no dicen algo, no lo inventes: implementa lo que sí dicen y deja la duda como pregunta en el reporte.
- Las escenas y los prefabs se arman solo con scripts de editor corridos con `-executeMethod`. Nunca se edita su YAML a mano.
- No instales paquetes ni cambies `ProjectSettings` sin preguntar.
- No borres `Assets/Settings/InputSystem_Actions.inputactions`.
- Si una tarea sigue fallando después de 3 intentos, anótala en el reporte con el error y sigue con la siguiente.
- Si el uso se acaba, lo que esté hecho tiene que quedar en verde y con su commit.
- Si se llega al límite de turnos que fije la tanda, detente y anótalo en el reporte.

## Lecciones y calidad

- Cada vez que algo falle o cueste más de un intento, agrega una línea en `docs/lecciones.md`, en el mismo commit de la tarea, con lo que pasó y la regla para que no se repita.
- `docs/calidad.md` se cumple siempre.
- Las lecciones que más ahorran:
  - Los borradores de la tarea siguiente van fuera de `Assets`, en el scratchpad, hasta cerrar la tarea en curso. Si no, ensucian su compilación y su commit.
  - Un script con muchas ediciones comprueba todos los reemplazos antes de escribir el primero.
  - Una prueba de estrés al azar necesita sesgo y contadores para llegar a los casos raros.
  - Una `SaveData` armada a mano en una prueba lleva `day = 1` y el nivel, o `Restore` anota reparaciones que la prueba no espera.

## Al terminar

- Agrega una sección al reporte del día (`docs/reportes/AAAA-MM-DD.md`, una sección por tanda), con la misma estructura de siempre:
  - lo que quedó hecho;
  - la última corrida de pruebas, la cobertura de `RescueRanch` y cuántos atajos `shortcut:` quedan;
  - los números "a balancear";
  - las decisiones y preguntas;
  - lo que se trabó;
  - el tiempo y los intentos de cada tarea;
  - lo pendiente;
  - qué probar en el Editor.
- Actualiza "Estado del proyecto" en `CLAUDE.md` y haz el commit.

## Tamaño de una tanda

- Primera tanda: 9 tareas de lógica pura en unos 25 minutos.
- Segunda tanda: 6 tareas en unos 60 minutos y unos 130 turnos. Pesaron más las escenas, la revisión con subagente y el formato. Con revisión por tarea, calcula unos 15 a 20 turnos por tarea mediana.
- Tercera tanda del 19 (jornada larga): 11 tareas en unas 2 horas según los commits, todas con revisión. La revisión sumó un segundo intento en casi todas y ninguna llegó a 3. La tarea 12 se cerró después de una pausa y un `/clear`; para retomar sirvieron el reporte y el diff sin commit.
- Tercera tanda del 20 (lo que se ve): 10 tareas en unas 9 horas. Las visuales costaron de 3 a 5 rondas de capturas cada una, y cada ronda son unos 3 minutos de Unity en modo batch. Calcula de 1 a 1,5 horas por pantalla o sistema visual nuevo, el doble que una tarea de lógica. La build de Windows tarda unos 5 minutos. El límite de uso de 5 horas se alcanzó a mitad de la tanda: la revisión con subagente se hizo al final, junta.
