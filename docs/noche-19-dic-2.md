# Trabajo de la noche, segunda tanda (19 de diciembre)

Sigue en la rama `noche-19-dic`, sin tocar `main` ni hacer push. Valen todas las reglas de `docs/noche-19-dic.md`, con estos cambios:

- Unity Hub queda abierto (sin él falla la licencia en modo batch) y Unity cerrado.
- Ahora sí se pueden crear escenas y prefabs, pero solo con scripts de editor que corran con `-executeMethod`, nunca editando el YAML a mano.
- Se puede agregar el assembly `RescueRanch.Tests.PlayMode` en `Tests/PlayMode`. Las pruebas PlayMode se corren con el comando de `CLAUDE.md`, cambiando a `-testPlatform PlayMode` y a `-testResults ".../Logs/tests-playmode.xml"`.
- No borres `Assets/Settings/InputSystem_Actions.inputactions`: está asignado como acciones del proyecto.
- No instales paquetes. La cámara sigue al personaje con un script propio, sin Cinemachine.
- No cambies los CSV de `docs/datos/`.

## Tareas, en orden

Si se acaba el uso a mitad de camino, lo que quede hecho debe estar en verde y con su commit.

1. **Revisión de la primera tanda.** Pide a un subagente que no haya visto el código que revise la rama contra `docs/gdd.md` (necesidades, felicidad, enfermedad, limpieza, grilla, deshacer y guardado) y contra las decisiones del reporte. Corrige lo que sea un error real, cada corrección con su prueba. Lo que decidas no cambiar, anótalo en el reporte con el motivo.
2. **Escena de prueba jugable.** Un menú `Rescue Ranch/Armar escena de prueba` (que también corra con `-executeMethod`) crea `Escenas/Prueba.unity`. La escena tiene:
   - una grilla de unas 20×12 casillas, dibujada con cuadrados de colores de 16×16 generados por código;
   - un personaje que camina en 8 direcciones con un `Controles.inputactions` propio en `Settings/`, con los mapas Jugador, Gestión y Edición del GDD, para teclado y mando;
   - la cámara siguiéndolo sin romper la Pixel Perfect Camera;
   - un recinto pequeño con un conejo: E o A le da comida, agua o juego, y la pala limpia;
   - el modo edición con B o Y, que pausa el reloj: colocar con clic y vista previa verde o roja, quitar con clic derecho y deshacer con Ctrl+Z;
   - un texto de depuración con las monedas, la hora y las barras y el ánimo del conejo.

   Prueba PlayMode de humo: carga la escena, avanza unos cuadros, coloca y quita un objeto por código y falla si aparece cualquier error en la Console.
3. **Completar el editor.** Mover objetos como un solo paso de deshacer (un recinto se mueve con todo lo de adentro). Un recinto con animales no se puede quitar. El puente se pone sobre agua y cuenta como camino, y el arco de flores también cuenta como camino. La prueba de estrés suma mover, y cada cierto número de pasos guarda, carga y compara.
4. **Catálogo como ScriptableObject.** Igual que las especies: un asset por objeto de `catalogo.csv` en `Datos/Items`, con su importador `Rescue Ranch/Importar catálogo`. La grilla pasa a usar esos assets.
5. **Niveles y terreno.** Las metas de cada nivel y los premios al subir (`economia.csv`), lo que se desbloquea en cada nivel y el terreno por nivel (192, 336, 504, 1.250 y 1.700 casillas). Nada se coloca fuera del terreno abierto, con su propio motivo.
6. **Recintos y especies.** Qué recinto acepta a cada especie (recinto mínimo, aviario), cuántos animales caben, los objetos que exige cada una (tierra blanda, roca para asolearse, plataforma alta, charco de barro, vegetación densa), alojar a un animal y moverlo a otro recinto de su especie (RF-10). Agrega los rasgos de `especies.csv` que no dependen de los visitantes, como la hibernación y la capibara triste si está sola.
7. **Crías.** Las condiciones de la hoja de economía (macho y hembra adultos del mismo recinto, felices los 5 días anteriores, en su celo y con lugar libre), un 30 % de probabilidad al día con semilla fija en las pruebas, y la gestación, la camada, el descanso de la madre y el crecimiento de la cría según su especie.
8. **Atractivo y visitantes.** El atractivo total del parque, como dice el GDD, y los visitantes del día con la fórmula de `economia.csv`: azar de ±10 % con semilla, efecto de las estaciones, aforo por nivel y 3 visitantes el día 1. Ingresos por entradas según el nivel.
9. **El día completo.** Satisfacción y servicios (capacidades y el nivel en que se activa cada necesidad), tienda y snacks, raciones y gastos del día, y las protecciones del saldo. Con eso, los datos del recuento del día que pide RF-14 (sin pantalla todavía).
10. **Simulación de la economía.** Una prueba que simule a un jugador típico durante varias semanas de juego y compare el dinero y los días en que sube de nivel con "Resultados de la simulación" y "Ritmo del dinero del jugador típico" del GDD, con una tolerancia razonable. Si no calza, anota la diferencia en el reporte en vez de cambiar los números.
11. **Rescates diarios.** Cuántos rescates hay cada día, qué especie aparece (primero las desbloqueadas que faltan, las raras 1 de cada 10, bosque o selva) y la caja de transporte cuando no hay lugar.

## Al terminar o al quedarte sin uso

- Agrega una sección "Segunda tanda" a `docs/reporte-noche-19-dic.md` con lo mismo que la primera: lo hecho, el resumen de las pruebas, los números "a balancear", las decisiones, lo trabado y qué probar en el Editor. Para la escena de prueba, explica paso a paso cómo abrirla y qué tocar.
- Actualiza "Estado del proyecto" en `CLAUDE.md` y haz el commit.

## Lecciones (agregado durante la noche)

- Lee `docs/lecciones.md` ahora, y otra vez antes de cada tarea que toque lo mismo.
- Cada vez que algo falle o cueste más de un intento, agrega o corrige una línea en `docs/lecciones.md`, en el mismo commit de la tarea: qué pasó y la regla para que no se repita.
- En el reporte, anota cuánto tardó cada tarea y cuántos intentos necesitó, para calcular cuántas tareas caben en una noche.
- Al terminar:
  - agrega `docs/lecciones.md` a la tabla de documentos de `CLAUDE.md`, con la regla "léelo antes de empezar";
  - junta en `docs/noche-reglas.md` las reglas que sirven para cualquier noche (las de las dos tandas y las lecciones), para que la próxima noche solo haya que escribir la lista de tareas.

## Calidad (agregado durante la noche)

- Desde ahora, cada tarea cumple `docs/calidad.md`, incluida la revisión de un subagente antes de cada commit.
- Al cerrar la tarea en curso, haz esta tarea de calidad antes de seguir:
  - crea un `.editorconfig` en la raíz con el estilo que ya usa el código;
  - aplica el formato al código existente en un commit aparte, que solo cambie formato;
  - haz que las advertencias de nuestros assemblies cuenten como errores, y compruébalo con una advertencia de prueba que haga fallar el modo batch (después la quitas).
  - Si algo de esto no queda estable en 2 intentos, anótalo en `docs/lecciones.md` y sigue con las tareas.
- Al terminar, agrega a `CLAUDE.md` una sección corta "Calidad" que remita a `docs/calidad.md` y diga que se cumple siempre.
