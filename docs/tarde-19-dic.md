# Jornada larga del 19 de diciembre (15:30 a 2:00)

Valen todas las reglas de `docs/noche-reglas.md`, con estos cambios:

- **Rama:** sigue en `noche-19-dic`. Todavía no está fusionada con `main`, así que no crees otra rama desde `main`.
- **Preguntas abiertas del reporte de la noche:** mientras nadie las responda, mantén lo que elegiste y avisa en el reporte qué tareas dependen de ellas.
- **Escena de prueba:** cada 3 tareas, muestra lo nuevo en `Escenas/Prueba.unity` (a través de su armador y del HUD de depuración) y amplía su prueba PlayMode, para que se pueda ver el avance al volver.
- **Reporte:** va en un archivo nuevo, `docs/reporte-tarde-19-dic.md`, con la estructura de siempre. Actualízalo cada 3 tareas, no solo al final.
- **Respaldo (agregado a las 19:40):** después de cada commit, sube la rama con `GCM_INTERACTIVE=never GIT_TERMINAL_PROMPT=0 git push origin noche-19-dic` (la primera vez, con `-u`). Nunca hagas push de `main` ni uses `--force`. Si el push falla, pide credenciales o el modo auto lo bloquea, no lo reintentes: anótalo una vez en el reporte y sigue sin push.
- Esta jornada no tiene tope de tareas: sigue hasta que se acabe el uso. **Cuando termines esta lista y su cierre, sigue sin esperar con `docs/noche-20-dic.md`, desde su tarea 1** (antes lee `docs/decisiones.md`).

## Tareas, en orden

1. **Atractivo y visitantes** (la tarea 8 de anoche). Conecta también `TraitRules` con `AnimalSimulation` y prueba un invierno completo.
2. **El día completo** (la tarea 9). Al cerrar cada día, conecta las crías: `EndDayMood`, `TryConceive`, `AdvanceDay` y `Grow`, con `EnclosureRules.FreeSpaces` para el lugar libre.
3. **Simulación de la economía** (la tarea 10).
4. **Rescates diarios** (la tarea 11).
5. **Caminos de los visitantes.** Búsqueda de rutas sobre los caminos y la regla "nunca se bloquea el parque" dentro de la validación única: tiene que haber camino desde la entrada hasta la tienda, los negocios y la puerta de cada recinto. Súmala a la prueba de estrés y agrega una prueba de rendimiento con 50 visitantes.
6. **Visitantes en la escena de prueba.** Entran, recorren los caminos, miran los recintos, usan los servicios y pagan. El HUD muestra cuántos hay y su satisfacción.
7. **Día y noche, y el recuento del día.** En la escena de prueba: la luz cambia con la hora, el jugador duerme y aparece un panel de depuración con los datos del recuento (RF-14).
8. **Inventario y recolección.** La mochila; lo que se recolecta afuera (bayas, hierbas, ramas y piedras, y frutas en la selva) y lo que se repone cada mañana, según el GDD; las bayas como comida gratis y las hierbas para curar. Todo entra en el guardado.
9. **Misiones como datos.** ScriptableObjects en `Datos/Misiones` con los pasos de las 6 misiones del GDD y el guion (objetivos, condición para abrirse y premios), y el sistema que avanza los pasos con eventos. Los mapas del bosque y la selva quedan para cuando haya arte.
10. **Vecinos y amistad.** Rosa, Ana y Tito con sus corazones, un encargo a la vez (el siguiente llega a la mañana siguiente) y los beneficios por corazones de la tabla del GDD. Todo entra en el guardado.
11. **Estaciones completas.** Todos sus efectos en visitantes, raciones, hibernación y celo, y las astas del ciervo que se venden al final del invierno.
12. **Empleados y áreas extra** (nivel 5). Cuidador, limpiador y conserje con su zona y su sueldo, que no vienen si no hay monedas para pagarles; áreas extra de 12×12 que se compran con monedas.

## Al terminar o al quedarte sin uso

- Termina el reporte (`docs/reporte-tarde-19-dic.md`), con los pasos para ver lo nuevo en la escena de prueba.
- Actualiza "Estado del proyecto" en `CLAUDE.md`, las lecciones y "Tamaño de una noche" en `docs/noche-reglas.md`, y haz el commit.
- Después del cierre, sigue sin esperar con `docs/noche-20-dic.md`, desde su tarea 1.
