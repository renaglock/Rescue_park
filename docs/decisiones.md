# Decisiones de diseño

Son las respuestas a las preguntas que dejaron los reportes. Cuando no calzan con el GDD o con los CSV, mandan estas. Cada una se aplica con su prueba.

## 19 de diciembre

### Recintos y animales

1. **La clínica no se quita, solo se mueve.** Si se intenta quitar, el editor lo rechaza con un motivo propio.
2. **Requisitos que faltaban.** La capibara y el tapir piden un estanque dentro del recinto. La ardilla, el panda rojo, el perezoso y el mono capuchino piden un árbol o un árbol grande. Funcionan como los otros requisitos: si falta, el animal se aloja igual, pero su diversión baja más rápido. El tapir sigue pidiendo además su charco de barro.
3. **El mapache lava su comida solo como animación,** junto a su bebedero. No hay regla de colocación.
4. **Dentro de un recinto** solo van los objetos de "Recintos y cuidado", "Juguetes", "Naturaleza" y "Decoración", más el agua (arroyo y estanque). Los caminos, el puente, el arco de flores, los servicios y los negocios van solo afuera. El editor rechaza lo demás con un motivo propio.
5. **Crías sin lugar:** queda como está. La hembra preñada reserva un lugar y, si al parir no queda ninguno, el parto espera un día.
6. **Especies que ponen huevos:** siguen la misma regla, y la incubación cuenta como gestación. Mientras dura, se ve un nido con huevos.

### Economía y visitantes

7. **Basura y recintos sucios:** se quedan los números actuales, a balancear jugando. Son −2 de atractivo por basura, −5 por recinto sucio y 0,2 basuras por visitante sin basurero.
8. **Comida básica:** el día después de una noche sin raciones pagadas, esos animales quedan a lo más en "normal" para todo: atractivo, satisfacción y crías.
9. **Metas de nivel:** solo cuentan los animales alojados en un recinto. Los de la caja de transporte no.
10. **Entrada y servicios.**
    - La entrada se queda en la esquina de abajo a la izquierda, la casilla (0, 0).
    - Los servicios (baño, banca, mesa de pícnic, glorieta y mirador) y los negocios necesitan un camino que llegue a uno de sus lados. Sin camino no atienden a nadie, y la vista previa del editor lo avisa.
    - Una vez conectados, entran en la regla "nunca se bloquea el parque".
    - El basurero funciona por distancia (4 casillas) y la clínica no necesita camino.
11. **Recolección.** Una baya o una fruta vale la ración de un animal. La selva repone cada mañana 8 frutas, 8 ramas y 4 hierbas. La mochila no tiene límite en el MVP.

### Vecinos y estaciones

12. **Regalos de 4 corazones.** La banca tallada, la fuente para aves y el carrito de helados son objetos de amistad: no se venden en el catálogo, se colocan sin pagar y, al quitarlos, vuelven al inventario sin dar monedas. Sus números van "a balancear".
13. **Astas:** solo las bota el ciervo macho adulto.
14. **Rescates en invierno:** no aparecen el erizo ni la tortuga, porque están hibernando. Las demás especies siguen igual en todas las estaciones.

## 20 de diciembre

15. **Basurero lejos de los caminos.** La vista previa avisa si no hay ninguna casilla de camino a 4 casillas o menos, porque ahí nadie lo usaría. Igual se puede colocar.
16. **Entrada decorada.** Solo va donde está la entrada del parque, en la esquina (0, 0), y reemplaza a la entrada simple. Cuenta como camino, para que los visitantes entren por ella. Nunca va dentro de un recinto ni en otro lugar.
17. **Dormir desde las 20:00.** Solo se puede dormir desde las 20:00; antes, la cama responde con una frase y el día no pasa. Esto reemplaza el "se puede dormir cuando se quiera" del GDD, porque el día se podía saltar apenas empezaba. A medianoche el día se sigue cerrando solo, sin castigo. El acelerador del tiempo existe solo en el editor y en las builds de desarrollo, dentro del panel de depuración. La hora queda en un ajuste, por si hay que moverla.

## 21 de diciembre

18. **Herramientas de arte y música.** El arte se retoca en Pixelorama y la música se produce en FL Studio, los dos instalados en el PC del proyecto. Esto reemplaza a BeepBox y jsfxr en `docs/musica.md`; la dirección musical no cambia. Lo que se genera por código sigue funcionando sin ellos, y lo hecho en ellos gana siempre.
19. **Tamaño de las especies.** Las de recinto pequeño y las aves van en 16×16, y las de recinto mediano o grande, en 32×32, como propuso el reporte del 21: el coatí y el mono capuchino quedan en 32×32, y el mapache, la ardilla y las aves, en 16×16. El conejo, el erizo y la tortuga siguen en 16×16, y el ciervo y el zorro en 32×32, como dice el GDD.
20. **El agua se congela en invierno.** Lo que eso cambie en el juego, si el GDD no lo dice, va como pregunta al reporte.
21. **Música en LMMS.** La versión final de la música se hace en LMMS, gratis y de código abierto, con el SoundFont GeneralUser GS para los instrumentos acústicos. Reemplaza a FL Studio en la decisión 18; el arte sigue en Pixelorama. FL Studio no se usa para el juego.
22. **El prólogo como cuento.** La escena en sepia de hace 20 años se cuenta con varias imágenes fijas, una tras otra, con los diálogos del guion. Es más trabajo que una sola imagen, pero se siente más cuidado.
23. **Qué cambia con el agua congelada** (sigue a la 20). Los bebederos no se congelan, para no sumar una tarea cada mañana. Los estanques congelados siguen sirviendo a la tortuga, el capibara y el tapir: el invierno no castiga. El jugador puede caminar sobre el hielo como atajo de invierno; los visitantes siguen usando los caminos.

## 23 de diciembre

24. **Solo en horizontal.** En el teléfono el juego no gira a vertical: se puede dar vuelta hacia los dos lados, siempre acostado. Aprobado el cambio en `ProjectSettings`.

## 24 de diciembre

25. **Más terreno desde el principio.** El parque del nivel 1 cabía en una pantalla y se sentía chico. El terreno por nivel pasa de 192, 336, 504, 1.250 y 1.700 casillas a 504 (28×18), 720 (36×20), 1.040 (40×26), 1.500 (50×30) y 1.700 (50×34). La Reserva y las áreas extra no cambian. El usuario pidió un mapa más grande; los tamaños son una propuesta a balancear.
26. **Lo construido no se atraviesa.** El jugador choca con las cercas, los edificios, los árboles, los muebles, el agua y las cosas del patio. A un recinto se entra por su puerta, que se abre al acercarse. Se pisan los caminos, los puentes, el arco y la entrada, y lo que está a ras de suelo: flores, hongos, tierra blanda y charco de barro.

## 25 de diciembre

27. **La selva espera.** No se empieza hasta que el usuario juegue 3 días seguidos y dé el visto bueno. Es la condición de la lista «Para abrir la selva» de la tanda del 24.
28. **Menos visitantes.** El factor de la fórmula de visitantes baja de 2,9 a 2,6 (8 + 2,6 × atractivo^0,65), porque desde el nivel 4 sobraban monedas. Manda sobre el GDD y `economia.csv`.
29. **El tapir es café.** Queda el dibujo nuevo: patas cortas, cuerpo redondo y trompa corta.
30. **Las ideas nuevas las elige el usuario.** Claude Code no construye ideas propias: las anota en el reporte para conversarlas.
31. **Lo que se suma antes de la selva.** El usuario eligió: Bandida en acción, Tito y Ana en el parque, visitantes con voz, las mañas de los animales, los animales al revés, los mejores amigos, el cielo de los rescatados, la postal del día y la niña que vuelve, que se llama Emilia. El detalle está en `docs/tandas/2026-12-25.md`. La lluvia quedó fuera por ahora.
32. **La clínica se juega por dentro.** Se entra por la puerta y adentro están Ana y los animales enfermos. Es un interior, como excepción: los demás edificios siguen sin interior.
33. **El cariño va antes que lo nuevo.** El usuario prefiere un juego bien hecho, divertido y con cariño antes que sacar builds rápido. La tanda `2026-12-25-carino.md` va antes que las tareas 6 a 15 de `2026-12-25.md`. La regla: si un texto cuenta algo, eso se ve en pantalla.
34. **Retratos que conversan.** Los vecinos y el jugador aparecen en busto junto a sus diálogos, con expresiones. En el prólogo no, porque las siluetas esconden quiénes son.
35. **El editor de personaje se adelanta.** Nombre, piel, pelo y ropa se eligen después del prólogo, desde ya. El protagonista sigue sin hablar.
36. **El primer recinto lo coloca el jugador,** como dice el guion. No viene puesto de antes.
37. **Descansar no es dormir.** Sentarse junto a un animal o en una banca hace correr el tiempo más rápido, como máximo hasta las 20:00. La decisión 17 no cambia. El día 1 suma un segundo rescate corto por la tarde, si la simulación lo permite.
38. **El recuento parte con un momento del día** y deja los números para después. Esc abre una pausa.
