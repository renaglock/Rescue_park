# Plan de trabajo remoto (semana 1)

Se trabaja desde el móvil: Claude Desktop controla este PC y RustDesk muestra la pantalla. Escribir y probar en el móvil cuesta, así que el trabajo remoto se centra en lo que Claude hace solo: lógica en C# puro y sus pruebas. Lo visual (escenas, prefabs, Play) se deja para cuando estés frente al PC.

## Esta noche, frente al PC

1. Windows > Configuración > Sistema > Energía: suspensión en **Nunca** con el equipo enchufado. La pantalla sí puede apagarse.
2. Windows Update: **Pausar actualizaciones** por 1 semana, para que el PC no se reinicie solo.
3. RustDesk: instálalo como servicio para que arranque con Windows. En Ajustes > Seguridad pon una **contraseña permanente** y anota el ID.
4. Desde el móvil, con datos móviles y no con el Wi-Fi de la casa, prueba:
   - que RustDesk se conecta y ves el escritorio;
   - que Claude Desktop abre la sesión de Code en `E:\Rena\Rescue_park` y responde.
5. Deja **Unity cerrado**. Si está abierto, Claude no puede correr las pruebas.

Ya está comprobado (7 dic): las pruebas corren en modo batch y la licencia de Unity responde sin abrir el Editor.

## Cómo se trabaja mañana

- Unity se queda cerrado. Claude corre las pruebas con el comando de `CLAUDE.md` y lee el resultado en `Rescue_park/Logs/tests.xml`.
- Cada tarea se hace en este orden: primero las pruebas, después el código, luego todo en verde y un commit. Sin push hasta que lo pidas.
- RustDesk se usa solo si hay que mirar algo en el Editor. Al terminar, cierra Unity de nuevo.
- Si algo necesita muchos clics en Unity, no se hace a distancia: queda anotado para cuando estés en el PC.

## Tareas de mañana

Están en orden. Cada una termina con sus pruebas en verde y un commit.

1. **Estructura.** Carpetas de `Assets/_Proyecto/` según `CLAUDE.md`, los 3 assemblies (`RescueRanch`, `RescueRanch.Editor`, `RescueRanch.Tests.EditMode`) y borrar `Prueba.cs`. Listo cuando el modo batch compila sin errores.
2. **Grilla y validación única.** Cada celda sabe qué tiene encima. Una sola función decide si un objeto cabe y, si no, da el motivo: fuera de la grilla, ocupado, no alcanzan las monedas. Leer antes "Editor sin fallos" en `docs/gdd.md` y los tamaños en `docs/datos/catalogo.csv`.
3. **Colocar, quitar y deshacer.** Las monedas se descuentan solo al colocar. Quitar devuelve el 100 %. Deshacer deja el parque y las monedas exactamente como estaban. Una prueba por regla.
4. **Necesidades de un animal.** Lógica pura de las necesidades que define el GDD, con el tiempo del juego: un día son 15 minutos y el tiempo se pausa en el modo edición.

Si sobra tiempo, se adelanta la lógica del día y el calendario (28 días por año).

## Para cuando estés frente al PC

- Escena de prueba con la grilla visible y la vista previa en verde o rojo. Claude prepara un menú `Rescue Ranch/...` que la arma; tú solo lo ejecutas y pruebas con Play.
- Movimiento del personaje con el Input System y la cámara siguiéndolo.
- Primer tileset 16×16 y el personaje (Aseprite o Pixelorama). Mientras tanto se usan cuadrados de colores.

Con eso se cierra el hito de la semana: colocar un objeto y cuidar a un animal.
