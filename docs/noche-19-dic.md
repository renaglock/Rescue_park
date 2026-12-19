# Trabajo de la noche (19 de diciembre)

Claude Code trabaja solo, sin nadie mirando. Unity está cerrado y todo se verifica en modo batch.

## Reglas

- Trabaja en la rama `noche-19-dic`, creada desde `main` con `git switch -c noche-19-dic`. No toques `main` y no hagas push.
- Antes de empezar, revisa que no exista `Rescue_park/Temp/UnityLockfile`. Si existe, Unity está abierto: anótalo en el reporte y detente.
- Cada tarea va en este orden: primero las pruebas, después el código. Luego compila en modo batch y corre las pruebas EditMode. Con todo en verde, haz un commit con mensaje en español.
- Después de crear archivos dentro de `Assets`, corre el modo batch para que Unity genere los `.meta`, y súbelos en el mismo commit.
- Esta noche solo va lógica en C# puro con sus pruebas, más los assets que creen scripts de editor en modo batch. Nada de escenas, prefabs, paquetes nuevos ni cambios en `ProjectSettings`.
- Las reglas salen de `docs/gdd.md` y los números de `docs/datos/`. Si falta un número, propón uno, déjalo editable en un ScriptableObject y anótalo como "a balancear" en el reporte.
- Si una tarea sigue fallando después de 3 intentos, anótala en el reporte con el error y sigue con la siguiente.
- Después de cada corrida de pruebas, muestra en la conversación el total, las que pasaron y las que fallaron, leídos de `Rescue_park/Logs/tests.xml`.

Compilación en modo batch (código de salida 1 = hay errores; el detalle queda en el log):

```bash
"E:/Unity/Editores/6000.3.30f1/Editor/Unity.exe" -batchmode -quit -projectPath "E:/Rena/Rescue_park/Rescue_park" -logFile "E:/Rena/Rescue_park/Rescue_park/Logs/compile.log"
```

Las pruebas se corren con el comando que está en `CLAUDE.md`.

## Tareas, en orden

1. **Estructura.** Carpetas de `Assets/_Proyecto/` según `CLAUDE.md` y los 3 assemblies: `RescueRanch` (Scripts), `RescueRanch.Editor` (Editor, solo para el Editor, con referencia a `RescueRanch`) y `RescueRanch.Tests.EditMode` (Tests/EditMode, solo para el Editor, con las referencias del Test Framework). Borra `Prueba.cs` con su `.meta`. Queda lista cuando compila y pasa una prueba mínima.
2. **Reloj del juego.** Un día dura 15 minutos reales y el tiempo se puede pausar (para el modo edición). Hora del día, número de día y estación: un año son 28 días, 4 estaciones de 7 días. Eventos al cambiar la hora, el día y la estación.
3. **Grilla y validación única.** Lee antes "Editor sin fallos" en el GDD. Cada celda sabe qué tiene encima: suelo, agua, camino u objeto. Los objetos tienen el tamaño de `docs/datos/catalogo.csv`. Una sola función decide si un objeto cabe y, si no, da el motivo: fuera de la grilla, ocupado, hay agua o no alcanzan las monedas.
4. **Colocar, quitar y deshacer.** Las monedas nunca quedan negativas y se descuentan solo al colocar. Quitar devuelve el 100 %. Deshacer deja la grilla y las monedas exactamente como estaban. Agrega una prueba de estrés: miles de acciones al azar con semilla fija, revisando después de cada una que no haya objetos superpuestos ni fuera de la grilla y que las monedas cuadren.
5. **Especies desde el CSV.** Un ScriptableObject de especie con las columnas de `docs/datos/especies.csv` más el ritmo de cada barra. Un importador de editor, con menú `Rescue Ranch/Importar especies` y que también corra con `-executeMethod`, crea o actualiza los 16 assets en `Datos/Especies` leyendo `../docs/datos/especies.csv`. Prueba el lector de CSV, corre el importador en modo batch y sube los assets.
6. **Necesidades.** Comida, agua y diversión de 0 a 100, que bajan con el reloj al ritmo de la especie, con las 6 personalidades del GDD. La felicidad es el promedio, menos 20 si el recinto está sucio y más 10 si tiene su decoración favorita. Feliz desde 70, normal de 40 a 69 y triste bajo 40.
7. **Limpieza.** Los animales dejan heces en su recinto cada cierto tiempo (el Ordenado ensucia la mitad) y la pala las recoge. Un recinto sucio resta felicidad.
8. **Enfermedad y clínica.** El animal se enferma si la comida o el agua quedan en 0 durante medio día. En la clínica se cura en 1 día, y con hierbas en medio día. Nunca empeora ni muere. Mientras está enfermo está triste y no suma atractivo.
9. **Guardado.** Un solo JSON con número de versión en `Application.persistentDataPath`, con las monedas, el reloj, la grilla y el estado propio de cada animal (no los datos de su especie). Prueba de ida y vuelta: guardar, cargar y comparar. Al cargar, la grilla se valida con la misma función de la tarea 3.

## Al terminar

- Escribe `docs/reporte-noche-19-dic.md` con lo que quedó hecho, el resumen de la última corrida de pruebas, los números "a balancear", lo que quedó trabado y lo que hay que probar en el Editor.
- Actualiza "Estado del proyecto" en `CLAUDE.md`.
- Haz el último commit en la rama, sin push.
