# Noche del 20 de diciembre

Valen todas las reglas de `docs/noche-reglas.md`, con estos cambios:

- **Rama:** sigue en `noche-19-dic`. Todavía no está fusionada con `main`, así que no crees otra rama desde `main`.
- **Respaldo:** después de cada commit, sube la rama con `GCM_INTERACTIVE=never GIT_TERMINAL_PROMPT=0 git push origin noche-19-dic` (la primera vez, con `-u`). Nunca hagas push de `main` ni uses `--force`. Si el push falla, pide credenciales o el modo auto lo bloquea, no lo reintentes: anótalo una vez en el reporte y sigue sin push.
- **Decisiones:** las preguntas de los reportes hasta el 19 de diciembre ya están respondidas en `docs/decisiones.md`, que manda sobre el GDD y los CSV cuando no calzan. Las preguntas nuevas van al reporte, y mientras nadie las responda mantén lo que elegiste.
- **Paquete permitido:** `com.unity.localization`, que ya está previsto en `CLAUDE.md`, con los cambios de configuración que necesite. No instales ningún otro.
- **Build Settings:** puedes poner ahí las escenas Boot, MenuPrincipal, Santuario, Bosque y Selva.
- **Escenas:** cada 3 tareas, muestra lo nuevo en las escenas (siempre armadas por script) y amplía las pruebas PlayMode, para que se pueda ver el avance.
- **Reporte:** va en `docs/reporte-noche-20-dic.md`, con la estructura de siempre. Actualízalo cada 3 tareas, no solo al final.
- **Sin tope de tareas:** sigue con la lista hasta que se acabe el uso. Si la terminas, propón en el reporte las siguientes tareas del plan de 13 semanas y empieza por la primera que no dependa de arte ni de una pregunta abierta.

## Tareas, en orden

0. **Lo pendiente de la tarde.** Si falta la tarea 12 de `docs/tarde-19-dic.md` (empleados y áreas extra) o su cierre (reporte, "Estado del proyecto", lecciones y "Tamaño de una noche"), termínalos primero.
1. **Aplicar las decisiones del 19 de diciembre.** Las 14 de `docs/decisiones.md`, cada una con su prueba. Las reglas nuevas del editor van dentro de la validación única y de la prueba de estrés. Agrega `docs/decisiones.md` a la tabla de documentos de `CLAUDE.md`, con la nota de que manda sobre el GDD y los CSV.
2. **Economía con caminos y sueldos.** Repite la simulación del jugador típico cobrando también los caminos y los sueldos, como pide el reporte de la tarde, y con las decisiones ya aplicadas. Anota la nueva comparación con el GDD sin cambiar los números.
3. **La partida completa.**
   - La escena Boot carga los sistemas una sola vez (`DontDestroyOnLoad`) y abre un menú principal provisional con "Nueva partida" y "Continuar".
   - La escena Santuario se arma por script a partir de la escena de prueba.
   - Dormir guarda la partida y "Continuar" la carga.
   - Prueba PlayMode: partida nueva, jugar un día, dormir, volver a cargar y comparar.
4. **Localization.** Instala el paquete y arma tablas en español para el HUD, el recuento del día, los motivos del editor (`EditError`) y las claves de las misiones, con los textos del guion. Desde aquí, todo texto que ve el jugador sale de las tablas.
5. **El bosque jugable, con arte provisional.**
   - La escena del bosque se arma por script.
   - Se sale del santuario y se vuelve.
   - Se recolecta en el mapa.
   - Los rescates de las misiones del bosque (encontrar, liberar y traer) funcionan con `MissionSystem`, y el animal rescatado llega al santuario.
   - Prueba PlayMode del ciclo rescatar, cuidar y cobrar, que es el hito de la semana 5.
6. **La selva jugable.** Igual que el bosque, y se abre como dice el GDD.
7. **Lista de arte.**
   - `docs/arte-pendiente.md` con cada sprite y animación que el juego necesita según el GDD: el personaje, las 16 especies con sus crías, los tiles de cada estación, los objetos del catálogo y la UI. Incluye el nido con huevos y el mapache lavando su comida (decisiones 3 y 6). Cada uno con su tamaño en píxeles, sus cuadros de animación y la semana en que hace falta.
   - Un `AssetPostprocessor` que deje todo lo que entre a `Arte/` en 16 PPU, Point y sin compresión.
8. **Música.**
   - `MusicManager` con capas sincronizadas según `docs/musica.md`: reacciona al nivel, la hora, la estación, el modo edición y las escenas.
   - Usa grupos del AudioMixer y clips de prueba generados por código.
   - La regla de qué capas suenan va en C# puro, con pruebas.
9. **Rendimiento.**
   - Una prueba PlayMode con 100 animales y 50 visitantes que mida el tiempo por cuadro y la memoria nueva de cada cuadro (RNF-01 y RNF-02).
   - Arregla lo que aparezca, por ejemplo los arreglos de las rutas marcados como `shortcut:`.
10. **Builds de prueba.**
   - Scripts de editor que armen las versiones de Windows y Web en modo batch, guardadas fuera del repo, en `E:/Rena/Builds/`.
   - Anota en el reporte el tamaño, el tiempo y los problemas, como `File.Replace` en la versión Web.

## Al terminar o al quedarte sin uso

- Termina `docs/reporte-noche-20-dic.md` con los pasos para ver lo nuevo en las escenas.
- Actualiza "Estado del proyecto" en `CLAUDE.md`, las lecciones y "Tamaño de una noche" en `docs/noche-reglas.md`, y haz el commit.
