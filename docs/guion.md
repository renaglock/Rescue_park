# Rescue Ranch — Guion de la historia

Dec 5, 2026 · @Renato

## Cómo leer este guion

Este guion tiene todo el texto de la historia del MVP: el prólogo, las 6 misiones, una escena de nivel, la crisis, el final, 6 escenas de amistad, las cartas, los encargos, la conversación diaria, los textos de los rescates y las notas de Aurora en el diario.

| Regla | Cómo se aplica |
| --- | --- |
| Hablantes | Cada globo empieza con el nombre de quien habla, en negrita. Las acciones van en cursiva y entre paréntesis. |
| Protagonista silencioso | El jugador no habla: los vecinos le hablan y reaccionan a lo que hace. Así no hay respuestas que elegir, porque los diálogos ramificados quedaron fuera del MVP. |
| Nombres que cambian | {jugador} es el nombre del personaje. Los animales de las misiones van entre llaves con su nombre original, como {Copito}: el juego muestra el nombre que tengan ese día, porque se pueden renombrar. |
| Nombre al rescatar | Al rescatar un animal de misión se abre la ventana de nombre con el nombre que propone un vecino. Se puede dejar o cambiar. |
| Sin género para el jugador | Ninguna línea usa palabras con género para el jugador («qué bueno que llegaste» en vez de «bienvenido»), porque el editor de personaje no pregunta el género. |
| Largo | Máximo 100 caracteres por globo, unas 3 líneas del cuadro de diálogo. Las cartas se leen en una hoja de papel de hasta 400 caracteres; la de Aurora ocupa dos hojas. |
| Variantes | Las escenas son lineales. Cuando una línea depende de algo, va marcada con «Si…», por ejemplo si ya terminaste una misión. |
| Idioma y tono | Español neutro de Latinoamérica, con tuteo. Cálido, con humor suave y sin violencia ni muerte, como pide la guía de estilo. La fuente pixel debe traer á, é, í, ó, ú, ü, ñ, ¿, ¡ y « ». |

**Lo que este guion agrega a la historia:** Rosa ofrece el terreno con un aviso en el almacén de Tito, el terreno era la entrada de la antigua Reserva Aurora y Aurora está viva, lejos del pueblo. El pueblo se llama Aguas Tibias y queda al pie de un volcán dormido, el Dormilón. También suma nombres: Bandida, la ardilla que le roba el almuerzo a Rosa; Elena, la esposa de Tito, que vendía helados en la reserva; doña Chela con su gallina, la Colorada, y El Hemisferio, el almacén de Tito.

**Para programarlo:** cada escena puede ser un archivo de diálogo en Unity, por ejemplo un ScriptableObject con su lista de globos, y los nombres entre llaves se reemplazan al mostrar cada globo.

## La historia en un vistazo

Una guardaparques pide ayuda con un aviso y el jugador termina reabriendo la reserva que cerró su madre. Cada nivel del parque trae una misión o una escena, y el misterio de por qué el bosque está lleno de animales heridos se resuelve al llegar a la Reserva, cerca del día 27.

_(Diagrama «historia por nivel del parque · 6 misiones, 1 escena de nivel, final y amistad»: ver la versión en línea del documento.)_

Las misiones 5 y 6 dependen de cuántos animales de la selva tengas, y las escenas de amistad, de los corazones: la de 5 corazones de Tito espera al nivel 3 y la de Rosa, al final.

## El pueblo y el lugar

Propuesta: el pueblo se llama Aguas Tibias y queda en el hemisferio sur, en un paisaje de lagos y volcanes inspirado en la Araucanía. Diciembre es verano: Navidad con sol, días largos y el volcán nevado al fondo.

### Por qué el sur

| Opción | Diciembre | A favor y en contra |
| --- | --- | --- |
| **Sur, inspirado en la Araucanía (recomendada)** | Verano: Navidad con sol y volcán nevado | A favor: se distingue de casi todos los juegos cozy, que son del norte; el volcán explica las termas y las termas explican la selva, y tienes el paisaje cerca para sacar fotos de referencia. En contra: quien juega en el norte espera nieve en diciembre, aunque el invierno del juego sí la tiene. |
| Norte, pueblo de montaña | Invierno: Navidad con nieve | A favor: calza con lo que espera la mayoría de los jugadores en inglés y chino. En contra: se parece a muchos juegos y pierde el sello propio. |
| Sin lugar real | Depende de la estación del juego | A favor: nadie se siente fuera. En contra: el mundo queda genérico y los diálogos pierden sabor. |

### Cómo es Aguas Tibias

- **El pueblo:** casas de madera con tejuelas, humo de estufas a leña en invierno y el almacén de Tito, El Hemisferio, con el tablero donde Rosa pegó su aviso. En el MVP no tiene mapa: aparece en diálogos, cartas y pantallas de carga.
- **El volcán:** el Dormilón, un volcán dormido con la cumbre nevada todo el año. Su calor alimenta las termas del valle tibio, donde las plantas del invernadero se volvieron selva.
- **La leyenda del nombre:** dicen que los primeros vecinos vieron vapor saliendo del bosque, pero nadie ha visto las termas en cuarenta años, porque quedaron dentro de la Reserva Aurora. La misión 4 las encuentra.
- **El bosque:** bosque templado lluvioso, con coigües, robles y araucarias en las alturas, y lluvia buena parte del año.
- **Los animales:** que haya conejos, ciervos o pandas rojos sueltos tiene explicación, porque la reserva tenía animales de todas partes. En el sur de Chile pasó algo parecido en la vida real: el conejo europeo y el ciervo rojo llegaron de otros continentes y hoy viven en libertad.
- **Sabores para los diálogos:** mermelada de murta, sopaipillas cuando llueve y pan de pascua en diciembre.

### Las estaciones y los meses

El año del juego dura 28 días y la pantalla no muestra meses. Cuando una carta o un evento necesite nombrar un mes, cada estación equivale a estos meses del sur:

| Estación del juego | Meses en el sur | Cómo se ve en Aguas Tibias |
| --- | --- | --- |
| Primavera | Septiembre a noviembre | Verde y con flores; nacen las crías de ciervo |
| Verano | Diciembre a febrero | Pasto amarillo, días largos, Navidad y Año Nuevo con sol |
| Otoño | Marzo a mayo | Bosque naranja y vuelven las lluvias |
| Invierno | Junio a agosto | Nieve en el pueblo y humo de estufas a leña |

Los eventos de fechas reales quedaron fuera del MVP. Si después se suma uno de Navidad, sería en verano: luces en las tardes largas, pan de pascua y el carrito de helados de Elena funcionando otra vez.

## Recursos dramáticos

El giro sigue siendo el mismo: Rosa es hija de Aurora y el terreno era la entrada de la reserva. Lo que cambia es cómo se prepara: cada recurso se siembra temprano y se cosecha en el final, para que la revelación se sienta inevitable y no salida de la nada.

| Recurso | Siembra | Cosecha |
| --- | --- | --- |
| Prólogo en flashback y estructura circular | Veinte años antes, una madre y su hija cierran la reja al atardecer, sin que se les vea la cara | El final abre la misma reja al amanecer, y el jugador entiende quiénes eran |
| El arma de Chéjov: la llave y el candado | Rosa lleva una llave al cuello y en el terreno hay una reja vieja, sola, cerrada con candado. Se toca la llave cada vez que algo le recuerda la reserva | En el final, a Rosa le tiemblan las manos y le pide ayuda al jugador, que gira la llave como al soltar la primera red. Después, ella se la cuelga al cuello |
| Frase eco | Aurora, en el prólogo: «Un bosque no se cuida de a uno» | Rosa la repite en el final: se demoró veinte años en entenderla |
| Ironía dramática | El jugador ve lo que los vecinos no: el prólogo, la etiqueta en el bolsillo de Rosa, la foto que se lleva y a Rosa hablándole a {Placa} de noche | Cuando Rosa confiesa, el jugador ya lo sospechaba: la revelación premia su atención |
| Pista falsa | Tito tiene el archivador de la reserva, 312 entradas y un bulto tapado en su carretilla que nunca muestra. Ana sospecha de él | El bulto es el letrero original: lo compró en el remate y lo estuvo arreglando a escondidas, por si acaso |
| Nombre que esconde una pista | Aguas Tibias se llama así por unas termas que nadie ha visto en cuarenta años | La misión 4 encuentra las termas en el valle tibio, y Tito descubre que su abuelo tenía razón |
| El momento más oscuro | Después de la misión 6, Rosa desaparece tres días con la libreta | Al amanecer, en el invernadero, confiesa su miedo y renueva su promesa |
| Anagnórisis | Las fichas, la foto de la cabaña y la libreta firmada «A.» | Tito reconoce a «Rosita», Ana reconoce la letra y Aurora pregunta por {Placa} |
| Motivo de la luz | El sol que nace en las entradas, el sello y los letreros. La reserva abría al amanecer | Aurora significa amanecer: el final ocurre al amanecer y Ana ata los cabos |
| Gag recurrente con remate | Bandida le roba el almuerzo a Rosa en el prólogo, en su escena de amistad y en el final | En el álbum aparece la bisabuela de Bandida robándole el almuerzo a Aurora |
| Documento encontrado | Desde la misión 6, cada especie del diario trae una nota a mano firmada «A.» | Después del final, las notas se firman «Aurora» |

## Chistes recurrentes

Funcionan como el de Bandida: se plantan temprano, se repiten con una vuelta nueva cada vez y rematan donde menos se espera, casi siempre en el final o en el álbum de Rosa.

| Chiste | Se repite | Remate |
| --- | --- | --- |
| Bandida le roba el almuerzo a Rosa | En la llegada, en la escena de 2 corazones (412 almuerzos anotados), en la crisis y en el final, donde ya van 420 | En el álbum aparece su bisabuela robándole el almuerzo a Aurora: «Es una tradición familiar. De las dos familias» |
| {Placa} se duerme en los momentos importantes | Se duerme en su propio rescate, bosteza cuando le ponen nombre, se queda dormida mientras Rosa le confiesa algo de noche y apenas abre un ojo cuando se abre la reja | En el álbum sale dormida en todas las fotos de hace cuarenta años |
| «El mejor del hemisferio» | Tito exagera todo: su comida, su mermelada, su polen, su heno decorativo. Hasta su almacén se llama El Hemisferio | Cuando cuelgan el letrero dice «la mejor reserva del hemisferio… del mundo, pero no quiero exagerar»: la primera vez que se queda corto |
| Ana y las gallinas | El día 2 («tienen ojos de dinosaurio»), la Colorada en su escena de 2 corazones y el encargo de sacar gallinas de la clínica | En el final, Ana dice que ya no duda de nada, la Colorada le picotea el zapato y ella corrige: «…Casi» |
| «No viste nada» | Rosa lo dice cuando Bandida la deja en ridículo el día 1 y cuando el mono le devuelve el gorro al revés | En el final se seca las lágrimas frente a todos: «Y esto no lo vieron. Ninguno» |
| El piano de Tito | Cada vez que alguien pregunta por el bulto, Tito inventa algo: un piano, una sorpresa, heno decorativo | Al destaparlo, Ana pregunta «¿Y no era un piano?» y Tito responde: «Toca el corazón. Es casi lo mismo» |
| El guacamayo toma apuntes | Desde que llega el primer guacamayo, Rosa nota que la mira raro cada vez que le grita a Bandida | En el final, cuando Rosa grita «¡BANDIDA!», el guacamayo la imita desde el aviario y ella dice: «Ahora sí tengo quien me ayude» |
| Los animales al revés | Cada vecino tiene su teoría: Rosa culpa a la luna, Ana promete investigar y Tito sueña con vender tazas al revés | Ana confiesa que la explicación científica es «no tengo idea», y la nota de Aurora en el diario repite la frase de la luna que Rosa le atribuyó a «alguien que conocí» |

## Humor y emoción

El juego es una comedia con corazón: el humor está en todas partes, pero nunca le quita peso a un momento emotivo. La meta es que el jugador sonría cada pocos minutos y se emocione en las escenas que importan.

### Cómo conviven

- **Regla del respiro:** en la línea más emotiva de una escena no hay chistes ni remates musicales. El humor llega después, para soltar la tensión: Rosa confiesa, hay silencio y recién entonces Tito se suena la nariz.
- **Se ríen con ellos, no de ellos:** los chistes salen de las manías de los personajes (Tito exagera, Ana duda, Rosa se hace la dura), nunca de su dolor. Elena, la enfermedad de Aurora y el miedo de Ana se tratan con cariño.
- **Ningún animal sufre en un chiste:** se puede reír de {Placa} durmiendo o de Bandida robando, pero no de un animal herido o enfermo.
- **Primero claro, después gracioso:** un aviso importante, como un animal sin agua, se entiende primero y hace reír después, nunca al revés.
- **Repetir con una vuelta:** un chiste recurrente cambia un poco cada vez y siempre tiene remate.
- **Cada cuánto:** fuera de las escenas, una sonrisa cada 2 o 3 minutos de juego, con un globo de visitante, una reacción de animal, una línea de vecino o el dato del recuento del día.

### Mapa de tono

| Momento | Tono | Cómo entra el humor |
| --- | --- | --- |
| Día 1 | Cómico y cálido | Bandida roba en la primera escena y Rosa dice «No viste nada» |
| Misiones 1 a 4 | Aventura liviana | Rosa comenta todo, {Placa} se duerme, el coatí come con el tarro puesto |
| Escena de las entradas | Nostálgico | Tito exagera hasta que aparecen las dos entradas sin cortar; ahí se calla |
| Misión 5 | Comedia | El mono le roba el gorro a Rosa y se lo devuelve al revés |
| Misión 6 | Emotivo | Ana tiene miedo; el humor vuelve cuando la okapi ordena las hojas |
| La crisis | El momento más triste | Un solo respiro: Bandida le roba el pan a Rosa y ella se ríe |
| El final | Emotivo, con los remates al cierre | La revelación va sin chistes; después llegan «no quiero exagerar», «…Casi» y «¡BANDIDA!» |
| Escenas de 2 corazones | Comedia | La ardilla, las gallinas y la mermelada |
| Escenas de 5 corazones | Emotivo | Un solo chiste al final de cada una, como cierre |
| Cada día | Cómico | Todo lo de la sección Humor de todos los días |

### La voz cómica de cada uno

| Personaje | Cómo hace reír | Ejemplo |
| --- | --- | --- |
| Rosa | Se hace la dura y le sale el cariño; habla con los animales como con personas | «No viste nada» |
| Ana | Dudas, datos raros y pánico a las gallinas | «La explicación científica es: no tengo idea» |
| Tito | Exagera, regatea y se corrige solo | «Del mundo. Pero no quiero exagerar» |
| Bandida | Comedia física: roba y huye | Cuatrocientos veinte almuerzos |
| {Placa} | Se duerme en cada momento importante | Dormida en todas las fotos |
| Visitantes | Preguntas obvias y niños sinceros | «¿Ese muerde?» |
| Animales | Su personalidad, en animaciones cortas | El glotón le roba la comida al vecino |

## Prólogo y misión 1: La red del sendero

El día 1 es el tutorial: una escena corta de hace veinte años abre la partida, el jugador llega por un aviso, rescata a {Copito} con Rosa y abre el parque. Dura unos 15 minutos y sigue los 7 pasos de la primera sesión del documento de diseño. La mañana del día 2 se presentan Ana y Tito.

### Veinte años antes

**Cuándo:** al empezar una partida nueva, antes del aviso. Escena corta en tonos sepia, donde no se ven las caras.

*(Atardecer. Un camión con jaulas se aleja por un camino de tierra. Junto a una reja de fierro quedan dos siluetas: una mujer mayor, apoyada en un bastón, y una más joven, con un gorro.)*

**Mujer joven:** Se llevaron a casi todos. Quedan los que no pudimos atrapar.

**Mujer mayor:** Los del invernadero y la tortuga vieja. Saben esconderse.

**Mujer joven:** Yo me quedo con ellos. Puedo sola.

*(La mujer mayor cierra la reja con una cadena y un candado.)*

**Mujer mayor:** Un bosque no se cuida de a uno.

**Mujer joven:** Puedo sola, mamá.

*(La mujer mayor le cuelga al cuello la llave del candado.)*

**Mujer mayor:** Entonces guarda esto. Y el día que no puedas, pide ayuda.

*(La joven no contesta. Detrás de ellas, el sol se esconde tras el volcán. Fundido a negro.)*

*(Texto en pantalla: «Veinte años después».)*

### El aviso

**Cuándo:** al empezar una partida nueva, antes del editor de personaje.

*(Pantalla de papel: un aviso clavado en el tablero del almacén El Hemisferio, en Aguas Tibias.)*

**Aviso:** SE PRESTA TERRENO JUNTO AL BOSQUE. A quien quiera cuidar animales. No se cobra arriendo.

**Aviso:** Preguntar por Rosa, la guardaparques.

*(Abajo, con otra letra, más chica: «Por favor».)*

### La llegada

**Cuándo:** después del editor de personaje. **Dónde:** el terreno vacío, de mañana.

*(El terreno vacío junto al bosque. A un costado del camino hay una reja de fierro oxidada, sola, sin cerca a los lados, cerrada con una cadena y un candado viejo. Al fondo, el volcán con la cumbre nevada.)*

*(Rosa está de espaldas, discutiendo con una ardilla parada en un poste.)*

**Rosa:** …y si vuelves a tocar mi sándwich, te declaro especie invasora. ¿Me oíste, Bandida?

*(La ardilla le arranca el sándwich de la mano y huye.)*

**Rosa:** ¡BANDIDA! *(Se da vuelta y te ve.)* …No viste nada.

**Rosa:** ¿Tú respondiste el aviso? Pensé que nadie iba a venir.

**Rosa:** Soy Rosa, la guardaparques. El terreno es… *(Se toca una llave que lleva colgada al cuello.)* Bueno, es largo de contar. Úsalo, que para eso está.

**Rosa:** El bosque está lleno de redes y cercas viejas. Los animales se enredan y yo no doy abasto.

**Rosa:** No te voy a preguntar por qué viniste. Aquí todos llegamos por algo.

**Rosa:** Lo que sí te pregunto: ¿me acompañas al bosque? Hay alguien que nos necesita.

*(Si el jugador revisa la reja: «Una reja vieja con candado y sin cerca a los lados. Se podría rodear, pero parece que nadie lo hace».)*

*(Consejo en pantalla: cómo moverse. Rosa camina hacia el bosque.)*

### El sendero

**Cuándo:** el jugador entra al bosque detrás de Rosa.

**Rosa:** Camina detrás de mí y pisa donde yo piso. El bosque es amable, pero distraído.

*(Un claro. Un conejo blanco patalea dentro de una red vieja.)*

**Rosa:** Ahí está. Tranquilo, pequeño, venimos a ayudar. *(A ti.)* Les hablo como a personas. Funciona.

**Rosa:** Si tiras de golpe, se asusta y se enreda más. Suelta la red despacito, sin apuro.

*(Consejo en pantalla: mantener el botón de acción 2 a 3 segundos.)*

*(La red se suelta. El conejo no huye: se acerca y te olfatea los zapatos.)*

**Rosa:** ¡Eso! Mira cómo te huele. Te está tomando la medida.

*(Rosa recoge la red. Tiene una etiqueta desteñida con una «A». La mira un segundo, se la guarda en el bolsillo y, sin darse cuenta, se toca la llave del cuello.)*

**Rosa:** Basura vieja. Vamos, que este señor necesita un techo.

**Rosa:** Le hace falta un nombre. Con ese pelo, yo diría Copito. Pero tú decides.

*(Se abre la ventana de nombre con «Copito» escrito.)*

**Rosa:** {Copito}. Le queda.

*(Consejo en pantalla: la caja de transporte. Guardas a {Copito} y vuelven al terreno.)*

### El primer recinto

**Cuándo:** de vuelta en el terreno.

**Rosa:** Te traje un recinto pequeño, un comedero y un bebedero. Regalo de bienvenida. No llores.

**Rosa:** Abre el modo edición y elige dónde va cada cosa. Si te equivocas, lo mueves. Sin drama.

*(Consejo en pantalla: el modo edición. El jugador coloca el recinto, el comedero y el bebedero.)*

**Rosa:** Perfecto. Ahora saca a {Copito} de la caja y déjalo en su recinto.

*(El conejo entra, olfatea todo y se pone a excavar una esquina.)*

**Rosa:** Bienvenido a casa, {Copito}. Ya está remodelando. Buena señal.

### Los cuidados

**Rosa:** Un animal feliz necesita cuatro cosas: comida, agua, juego y un recinto limpio.

**Rosa:** Tócalo para abrir su ficha. Las barras te dicen qué le falta.

*(El jugador lo alimenta, le da agua, juega con él y limpia el recinto. Aparecen corazones.)*

**Rosa:** ¿Viste esos corazones? Eso no se compra con nada.

### Los primeros visitantes

*(Llegan 3 visitantes a la entrada.)*

**Visitante:** ¡Mamá, mira! ¡Un conejo! ¿Podemos entrar?

**Rosa:** Cóbrales la entrada. Con eso pagas la comida, las cercas y el próximo rescate.

**Rosa:** Así funciona esto: animales felices, visitantes contentos y más animales rescatados.

### La primera noche

**Rosa:** Se hace tarde. Duerme, que mañana el bosque va a tener más trabajo para ti.

**Rosa:** Y {jugador}… gracias por venir. De verdad.

*(Rosa se va. A lo lejos, Bandida la sigue con lo que queda del sándwich.)*

*(Al dormir: recuento del día con los ingresos y la barra de nivel. Termina el tutorial.)*

**Recompensa:** recinto pequeño, comedero y bebedero.

### Los vecinos

**Cuándo:** la mañana del día 2. **Dónde:** la entrada del parque.

*(Tito llega empujando una carretilla con sacos. Ana viene detrás, abrazada a un maletín.)*

**Tito:** ¡Así que tú eres la persona del terreno! Tito, para servirte. Dueño del almacén El Hemisferio.

**Tito:** Esto es Aguas Tibias. Dicen que hubo termas, pero nadie ha visto una gota tibia en cuarenta años.

**Tito:** Vendo la mejor comida para animales del hemisferio. Bueno, del pueblo. Bueno, soy el único.

**Ana:** Hola. Soy Ana, la veterinaria. Me mudé hace poco. Si un animal se enferma, búscame.

**Ana:** Todavía no hay clínica, pero si construyes una, yo la atiendo. Traje mi maletín. Y mi lupa.

**Tito:** Ana es un genio. Lo único que le da miedo son las gallinas.

**Ana:** ¡Tito! Es un miedo razonable. Tienen ojos de dinosaurio.

**Tito:** La comida básica para tus rescatados es gratis. La buena, la vendo yo. A precio de amigo.

**Tito:** De amigo que paga, eso sí.

## Misión 2: La laguna de los plásticos

Al llegar al nivel 2, Rosa lleva al jugador a una laguna llena de basura, donde rescatan a {Placa}, una tortuga con una placa de la Reserva Aurora. Al día siguiente, Ana encuentra fichas antiguas con el mismo sello.

### La carta

**Cuándo:** la mañana después de subir al nivel 2.

**Carta de Rosa:** {jugador}: anoche oí chapoteos en la laguna del bosque y no me gustó el ruido. Te espero en el sendero cuando puedas. Trae guantes. Rosa. P.D.: Si ves una ardilla con migas, es culpable.

### La laguna

**Dónde:** la laguna del bosque.

*(Una laguna con bolsas y botellas en la orilla. Algo chapotea entre la basura.)*

**Rosa:** Antes aquí venían los patos a bañarse. Ahora vienen las bolsas.

**Rosa:** Algo se mueve en la orilla. Saca la basura para llegar hasta el agua.

*(El jugador recoge 5 basuras. Un contador muestra cuántas faltan.)*

*(Entre las bolsas aparece una tortuga enredada, con el caparazón cubierto de algas.)*

**Rosa:** ¡Una tortuga! Y mira ese caparazón: tiene sus años. Despacio, señora, que nadie la apura.

*(El jugador suelta las bolsas. La tortuga estira el cuello… y se queda dormida.)*

**Rosa:** ¿Se durmió? ¿En pleno rescate? Esta señora tiene más calma que yo.

*(Rosa limpia las algas del caparazón. Debajo hay una placa de metal con las letras «R. A.». Se queda callada.)*

**Rosa:** …Tiene una placa. Que la vea Ana, ella sabe de estas cosas.

**Rosa:** Necesita un recinto con estanque y una roca al sol. Llévala en la caja y ármale su casa.

### La placa

**Cuándo:** cuando la tortuga ya está en su recinto. **Dónde:** junto a su recinto.

*(Ana revisa a la tortuga con su lupa.)*

**Ana:** Está sana. Un poco deshidratada y muy, muy dormilona.

**Ana:** ¿Le ponemos Placa? Por la placa. Soy veterinaria, no poeta.

*(Se abre la ventana de nombre con «Placa» escrito.)*

**Ana:** Hola, {Placa}. *(La tortuga bosteza.)* Lo voy a tomar como un sí.

**Ana:** Lo raro es la placa. «R. A.»… Yo he visto esas letras en alguna parte. Déjame pensar.

### Las fichas

**Cuándo:** la mañana siguiente. **Dónde:** la entrada del parque.

*(Ana llega corriendo con una carpeta amarilla.)*

**Ana:** ¡Ya me acordé! Tito me vendió un archivador para la clínica. «Casi nuevo», me dijo.

**Ana:** Venía lleno de papeles. Mira: fichas de animales de hace más de veinte años.

*(Una ficha vieja con el dibujo de una tortuga y un sello: un sol que nace y las palabras «Reserva Aurora».)*

**Ana:** Todas tienen el mismo sello. «R. A.»: Reserva Aurora. {Placa} vivió ahí.

**Ana:** Y otra cosa: el archivador era de Tito. ¿Por qué Tito guarda cosas de una reserva cerrada?

**Ana:** ¿Tú habías oído de ese lugar? Yo tampoco. Le voy a preguntar a Rosa.

*(Al día siguiente, en la conversación diaria:)*

**Ana:** Le pregunté a Rosa por la Reserva Aurora. Cambió de tema y se puso a hablar de ardillas.

**Recompensa:** 300 monedas.

## Escena del nivel 3: las entradas de Tito

Al llegar al nivel 3, Tito muestra su colección de entradas de la Reserva Aurora y cuenta que cerró de un día para otro hace 20 años. También deja ver las dos entradas que nunca usó, que vuelven en su escena de 5 corazones.

**Cuándo:** la mañana después de subir al nivel 3. **Dónde:** la entrada del parque.

*(Tito llega con un álbum gordo bajo el brazo.)*

**Tito:** ¡Nivel 3! Esto ya no es un refugio: es un parque. Hay que celebrarlo.

**Tito:** Te traje mi tesoro. Nunca se lo muestro a nadie. Bueno, a todo el pueblo. Pero hoy, a ti.

*(Abre el álbum: filas de entradas iguales, con un sol que nace y la palabra «Aurora».)*

**Tito:** Entradas de la Reserva Aurora. Tengo 312. Fui casi todos los domingos durante seis años.

**Tito:** Había animales de todas partes, un invernadero gigante y los mejores helados del hemisferio.

**Tito:** Un día cerró. De un día para otro, hace veinte años. Sin aviso y sin despedida.

**Tito:** Dijeron que la dueña se enfermó. Las cercas se fueron cayendo y los animales se perdieron.

**Tito:** Si le preguntas a Rosa, se pone a contar ardillas. Nunca quiere hablar de eso.

*(Tito pasa a la última página. Hay dos entradas juntas, sin cortar.)*

**Tito:** Y estas dos… estas nunca las usé. Pero esa historia es para otro día.

**Tito:** ¡Hoy se celebra! Esos animales no se van a alimentar solos. Bueno, sí. Pero con mi comida.

*(Al irse, Tito sube a su carretilla un bulto grande tapado con una frazada.)*

**Tito:** ¿Eso? Nada. Mercadería delicada. No se toca. Todavía no.

### El bulto de Tito

Desde esta escena, el bulto tapado va siempre en la carretilla de Tito. Si el jugador lo revisa, Tito responde con una excusa distinta cada vez:

1. ¿Eso? Un piano. Muy chico. No preguntes.
2. Es mercadería delicada. Todavía no está a la venta. Ni a precio de amigo.
3. Es una sorpresa. No para ti. Bueno, a lo mejor para ti. ¡No preguntes!
4. Son cuarenta kilos de heno decorativo. Muy de moda en el hemisferio.

*(En la conversación diaria de Ana, después de esta escena:)*

**Ana:** ¿Viste lo que Tito lleva tapado en la carretilla? Ese hombre esconde algo.

## Misión 3: El invernadero

Al llegar al nivel 4, una tormenta abre el camino a las ruinas del gran invernadero de la reserva. Ahí rescatan a {Brasa}, una panda roja, y Tito reconoce el lugar de su última foto con Elena.

### La carta

**Cuándo:** la mañana después de subir al nivel 4. Esa noche hubo tormenta.

**Carta de Rosa:** {jugador}: la tormenta botó un árbol en el fondo del bosque, donde nunca va nadie. Detrás se oye algo chillando. Ven con ropa vieja. Rosa.

### El árbol caído

**Dónde:** el sendero del fondo del bosque.

**Rosa:** El árbol tapó el sendero. Mueve esas ramas y piedras para abrir paso. Yo te dirijo.

**Rosa:** Más a la izquierda. No, la otra izquierda. ¡Eso!

*(Al despejar el paso aparecen paredes de vidrio roto, vigas de fierro y bambú por todas partes.)*

**Rosa:** …No pensé que todavía estuviera en pie.

**Rosa:** Es un invernadero viejo. Muy viejo. Cuidado con los vidrios.

### La viga

*(Un chillido desde arriba. Una panda roja tirita, empapada, en una viga alta.)*

**Rosa:** ¡Ahí! Una panda roja. Está empapada y temblando de miedo.

**Rosa:** No va a bajar sola. Busca algo para subir y llámala con algo rico.

*(El jugador acerca una escalera vieja y arranca un brote de bambú.)*

**Rosa:** Bambú, claro. Muéstraselo despacito y no la mires fijo. Es tímida, se nota.

*(La panda baja paso a paso, toma el brote y se acurruca contra tu pierna.)*

**Rosa:** Mírala, tiritando como una brasa apagada. Le falta calor. ¿Y si le decimos Brasa?

*(Se abre la ventana de nombre con «Brasa» escrito.)*

**Rosa:** {Brasa} necesita un recinto mediano con árboles y una plataforma alta para dormir.

*(Por un hueco del fondo sube vapor tibio. Rosa lo mira, frunce el ceño y no dice nada.)*

### La foto de Tito

**Cuándo:** cuando {Brasa} ya está en su recinto. **Dónde:** junto a su recinto.

*(Tito llega con su carretilla y se queda mirando a la panda.)*

**Tito:** ¿Eso es un panda rojo? Aquí no hay pandas rojos. Solo había en…

**Tito:** …¿En el invernadero? ¿Todavía existe?

*(Tito saca de su billetera una foto gastada: él, más joven, abrazado a una mujer frente a un invernadero enorme.)*

**Tito:** Esta es Elena, mi esposa. Nuestra última foto en la reserva, frente al gran invernadero.

**Tito:** Adentro era verano todo el año. Bambú, plantas de selva, pájaros de colores…

**Tito:** Perdona. Uno se pone sentimental a cierta edad. Y a otras edades también.

*(Rosa se acerca.)*

**Rosa:** Del fondo del invernadero sale vapor tibio. Mañana vamos a ver de dónde viene.

**Recompensa:** 800 monedas y el camino a la selva.

## Misión 4: Más allá del vapor

Al terminar la misión 3, Rosa y el jugador siguen el vapor hasta un valle con termas, donde las plantas del invernadero se volvieron selva. Rescatan a {Tarro}, un coatí, encuentran un letrero de la reserva y la selva queda abierta.

### La carta

**Cuándo:** la mañana después de terminar la misión 3.

**Carta de Rosa:** {jugador}: no dormí pensando en ese vapor. Hoy bajamos por el invernadero. Yo llevo fruta y huevos, por si acaso. No preguntes por qué: es un presentimiento. Rosa.

### El valle tibio

**Dónde:** el túnel del fondo del invernadero, que baja a la selva.

*(Bajan por un túnel de raíces. Al fondo se abre un valle verde, con vapor y pozas que burbujean.)*

**Rosa:** Termas. Por eso el vapor. Y mira las plantas… parece otro país.

**Rosa:** Las semillas del invernadero llegaron hasta aquí. Con este calor, se volvieron selva.

*(Un coatí corre en círculos y choca con todo. Tiene la cabeza metida en un tarro viejo.)*

**Rosa:** ¡Pobre! Tiene el hocico metido en un tarro. Por glotón, seguro. Lo digo con cariño.

**Rosa:** Si lo persigues, corre más. Déjale fruta y huevo en el suelo. El olor lo va a calmar.

*(El coatí se detiene, olfatea y se pone a comer… con el tarro puesto.)*

**Rosa:** Ahora, mientras come. Sujeta el tarro y tira suave.

*(¡Plop! El tarro sale. El coatí sigue comiendo como si nada.)*

**Rosa:** Ni las gracias. Igualito a Tito cuando hay empanadas.

**Rosa:** Le vamos a decir Tarro. Para que no se le olvide la lección. Aunque lo dudo.

*(Se abre la ventana de nombre con «Tarro» escrito.)*

**Rosa:** {Tarro} necesita un recinto mediano. Ojo con los basureros cerca: los da vuelta.

### El letrero

*(Entre la maleza hay un letrero oxidado: «RESERVA AURORA. ZONA TROPICAL».)*

**Rosa:** *(Lo mira un rato largo.)* Así que llegaron hasta aquí.

**Rosa:** Los animales de esta selva vienen de los que escaparon del invernadero. Hijos, nietos, bisnietos…

**Rosa:** No me mires así. Lo sé porque… lo dice el letrero. Obvio.

**Rosa:** Para los pájaros de la selva vas a necesitar un aviario. Te enseño a armarlo en el parque.

**Rosa:** Desde hoy también hay rescates aquí abajo. El trabajo se nos duplicó. *(Sonríe.)* Qué bueno.

*(Se desbloquean el tucán, la capibara, el coatí y el aviario.)*

*(Al día siguiente, en la conversación diaria:)*

**Tito:** ¿Termas en el bosque? ¡Aguas Tibias! Mi abuelo tenía razón: el nombre del pueblo no era cuento.

**Recompensa:** 600 monedas; tucán, capibara y aviario.

## Misión 5: El gorro de Rosa

Con 3 animales de la selva en el parque, un mono capuchino le roba el gorro a Rosa. Lo siguen por sus huellas, lo sueltan de una cuerda vieja y encuentran en una cabaña una foto que Rosa dice no reconocer.

### La carta

**Cuándo:** la mañana después de tener 3 animales de la selva.

**Carta de Rosa:** {jugador}: hoy reviso las pozas de la selva. ¿Me acompañas? Prometo que esta vez no hay que mover árboles. Rosa.

### El robo

**Dónde:** la selva.

**Rosa:** …y por eso nunca hay que dejar comida a la vista. Los animales aprenden rápido.

*(Una mano peluda baja de una rama y le quita el gorro.)*

**Rosa:** ¡Mi gorro! ¡Ese mono me robó el gorro!

**Rosa:** ¡Sabía que la ardilla tenía cómplices! ¡Esto es una banda organizada!

**Rosa:** Sigue sus huellas. Va botando mis cosas en el camino.

*(El jugador sigue el rastro. En cada punto encuentra algo de Rosa.)*

**Rosa:** *(Un lápiz.)* Mi lápiz. Mordido. Perfecto.

**Rosa:** *(Un silbato.)* Mi silbato. Ojalá no haya aprendido a usarlo.

**Rosa:** *(Un envoltorio vacío.)* Mi galleta. Se comió mi galleta. Este mono no tiene corazón.

### La cuerda

*(El mono cuelga de una cuerda vieja del invernadero, enredado con el gorro.)*

**Rosa:** Mira dónde terminó. Enredado en una cuerda vieja. Eso le pasa por ladrón.

**Rosa:** …Bueno, sácalo. Pero con cuidado, que se asusta.

*(El jugador lo suelta. El mono mira a Rosa, mira el gorro y se lo pone en la cabeza. Al revés.)*

**Rosa:** Me lo devolvió. Mojado, mordido y al revés. Pero me lo devolvió.

*(Rosa se deja el gorro al revés, muy digna.)*

**Rosa:** No viste nada.

**Rosa:** Ya sé cómo se va a llamar: Gorro. Y que nunca se le olvide de dónde sacó el nombre.

*(Se abre la ventana de nombre con «Gorro» escrito.)*

**Rosa:** {Gorro} necesita un recinto mediano con árboles y un rompecabezas de comida.

**Rosa:** Y que no se aburra, porque si se aburre, roba gorros. Lo sé por experiencia.

### La cabaña

*(Cerca hay una cabaña de cuidadores con el techo hundido. En la pared cuelga una foto borrosa.)*

*(En la foto, una mujer de pelo corto sostiene una tortuga. A su lado, una niña con un gorro muy parecido al de Rosa.)*

**Rosa:** *(Mira la foto en silencio.)*

**Rosa:** No sé quiénes son. Gente que trabajaba aquí, supongo.

**Rosa:** Vamos, que se hace tarde. {Gorro} tiene hambre y yo tengo frío en la cabeza.

*(Rosa se queda atrás un momento y se toca la llave del cuello. Cuando sale, la foto ya no está en la pared.)*

**Recompensa:** 900 monedas; perezoso y guacamayo.

### De noche, junto a {Placa}

**Cuándo:** la primera noche después de la misión 5, si el jugador pasa cerca del recinto de {Placa}. Si no pasa, la escena no se repite.

*(Rosa está agachada junto al estanque de {Placa}, hablándole bajito. No te ve llegar.)*

**Rosa:** …tú sí te acuerdas, ¿cierto? De ella, de la reja, de todo.

**Rosa:** Yo también. Todos los días.

*({Placa} cierra los ojos y se queda dormida.)*

**Rosa:** ¿Me estás escuchando? …Igual que hace cuarenta años.

*(Rosa se da vuelta y te ve. Se levanta de golpe.)*

**Rosa:** ¡{jugador}! Vine a ver si tenía agua. Tiene. Buenas noches.

*(Se va rápido. {Placa} la mira irse.)*

## Misión 6: La niebla

Con 6 animales de la selva, una niebla trae a una okapi herida. Ana la cura en pleno campo, su primer rescate fuera de la clínica, y en la estación de la selva aparece una libreta firmada «A.» que Rosa se guarda.

### La carta

**Cuándo:** la mañana después de tener 6 animales de la selva. Ese día amanece con niebla.

**Carta de Rosa:** {jugador}: hay niebla en la selva, de esa que se come los árboles. Anoche vi huellas de pezuña que no conozco. Ven temprano y camina despacio. Rosa.

### La niebla

**Dónde:** la selva cubierta de niebla.

**Rosa:** No veo ni mi nariz. Y eso que es grande.

*(Entre los árboles pasa una silueta: patas con rayas y cuerpo oscuro. Al verlos, se esconde.)*

**Rosa:** ¿Viste eso? Patas de cebra, cuerpo de caballo… ¡Un okapi! Pensé que no quedaba ninguno.

**Rosa:** Es muy tímido. Avanza solo cuando no te mire. Si te mira, no te muevas.

*(El jugador avanza cuando el okapi mira hacia otro lado.)*

**Rosa:** Bien. Despacio. Así se acercan los amigos.

*(El okapi tiene una pata trasera enredada en alambre viejo y cojea.)*

**Rosa:** Tiene la pata enredada en alambre y se lastimó. Esto es trabajo para Ana.

*(Rosa saca su radio.)*

**Rosa:** Ana, te necesito en la selva. Trae el maletín. Sí, en el campo. Sí, ahora.

### Ana en el campo

*(Ana llega corriendo, abrazada a su maletín.)*

**Ana:** Llegué. Estoy aquí. Estoy bien. *(Respira hondo.)* Nunca he atendido a un animal fuera de la clínica.

**Ana:** No hay mesa, no hay luz, no hay… *(Mira al okapi.)* …no hay tiempo. Está bien. Puedo.

**Ana:** Es una hembra joven. {jugador}, necesito 3 hierbas para limpiarle la herida.

*(Si el jugador tiene 3 hierbas, se las pasa. Si no, Rosa las saca de su bolso.)*

**Rosa:** *(Si las pone Rosa.)* Siempre ando con hierbas. Y con migas, por culpa de Bandida.

**Ana:** Háblale bajito para que no se asuste. Rosa, el alambre. Yo, la herida.

*(Ana trabaja con cuidado. La okapi se calma.)*

**Ana:** Listo. La herida está limpia y vendada. En unos días va a estar como nueva.

**Ana:** …Lo hice. En medio de la selva, con niebla y sin mesa.

**Rosa:** Lo hiciste muy bien, doctora.

**Ana:** ¿Puedo ponerle nombre? Niebla, porque la encontramos en la niebla.

**Ana:** Y porque así me sentía yo hasta hoy.

*(Se abre la ventana de nombre con «Niebla» escrito.)*

*(La okapi junta hojas con el hocico y las deja en un montoncito ordenado.)*

**Ana:** ¿Está… ordenando las hojas? Me cae muy bien.

**Rosa:** {Niebla} te va a seguir. Necesita un recinto grande con vegetación densa, para esconderse.

### La libreta

**Dónde:** la estación de la selva, de camino al parque.

*(Sobre una mesa polvorienta hay una libreta con tapas de cuero. Adentro, un dibujo de cada especie con notas a mano.)*

**Ana:** Miren: el tucán, la capibara, el okapi… Cada especie dibujada, con notas para cuidarla.

**Ana:** «El okapi es tímido: se gana su confianza sin mirarlo a los ojos». Alguien sabía mucho.

**Ana:** Está firmada con una «A».

*(Rosa toma la libreta. Le tiemblan las manos.)*

**Rosa:** …Yo la guardo.

**Rosa:** Cuando el parque esté listo, les cuento. Se los prometo.

**Ana:** ¿Listo cómo?

**Rosa:** Cuando sea una reserva de verdad. Van a saber cuándo.

*(Antes de irse, Ana le pide la libreta a Rosa un momento.)*

**Ana:** Déjame copiar las notas al diario del santuario. Son oro para los animales.

*(Rosa duda, pero se la presta. Desde ahora, cada especie del diario trae su nota firmada «A.».)*

**Recompensa:** 1.500 monedas y el tapir.

## La crisis: Rosa se aleja

Después de la misión 6, Rosa se guarda la libreta y desaparece tres días: es el punto más bajo antes del final. Esos días no se puede conversar con ella ni recibir sus encargos, y los demás vecinos la echan de menos.

### Tres días sin Rosa

**Carta de Rosa:** {jugador}: voy a estar unos días sin pasar. No es contigo. Cuida a {Niebla} por mí. Rosa.

*(La carta llega la mañana siguiente a la misión 6. Esos días, en la conversación diaria:)*

**Ana:** ¿Has visto a Rosa? No contesta la radio. Eso no es normal en ella.

**Tito:** Rosa no pasó a comprar su pan. En veinte años nunca había faltado.

### El invernadero al amanecer

**Cuándo:** la tercera mañana después de la misión 6, o la mañana en que se llega al nivel 5 si pasa antes. Una marca en el mapa señala el invernadero.

*(Amanece. Rosa está sentada en una viga caída del invernadero, con la libreta abierta sobre las rodillas.)*

**Rosa:** Sabía que ibas a venir. Siempre vienes.

**Rosa:** Llevo tres días leyendo la misma página. La del okapi.

**Rosa:** Tengo miedo, {jugador}. Si cuento lo que sé, van a ver a la persona que dejó caer todo esto.

**Rosa:** Veinte años juntando redes, y todavía siento que no alcanza.

*(Silencio. Bandida baja de una viga, le saca el pan del bolsillo y se queda mirándola.)*

**Rosa:** *(Se ríe por primera vez en días.)* Hasta tú vienes a ver cómo estoy. Ladrona.

**Rosa:** Está bien. Voy a cumplir. Cuando el parque sea una reserva, les cuento todo.

**Rosa:** Y va a ser al amanecer. Mi mamá abría siempre al amanecer, por eso… Bueno. Ya vas a ver.

*(Rosa cierra la libreta y se toca la llave del cuello. Desde el día siguiente vuelve a pasar por el parque.)*

## Final: La Reserva Aurora

Al llegar al nivel 5, Rosa cumple su promesa al amanecer, junto a la reja vieja: la libreta es de su madre, Aurora, que fundó la reserva en este mismo terreno. Aurora le escribe al jugador, Rosa le pide ayuda para abrir la reja y el parque pasa a llamarse Reserva Aurora.

### La carta

**Cuándo:** la mañana después de subir al nivel 5.

**Carta de Rosa:** Para {jugador}, Ana y Tito: mañana al amanecer, en la reja vieja del parque. Es hora de cumplir una promesa. Rosa. P.D.: Tito, no traigas tu álbum. P.D. 2: Bueno, tráelo.

### La promesa

**Cuándo:** al amanecer del día siguiente. **Dónde:** la reja vieja, junto a la entrada del parque.

*(Todavía está oscuro y detrás del volcán empieza a clarear. Ana, Tito y Rosa esperan junto a la reja vieja. Rosa trae la libreta y un sobre. Tito, el bulto tapado de su carretilla.)*

**Tito:** ¡Ahí viene la estrella del día! Mira este lugar. Parece otro.

**Rosa:** Prometí contarles cuando el parque estuviera listo. Hoy es una reserva. Así que… aquí va.

**Rosa:** La libreta de la selva es de mi mamá. Se llama Aurora.

**Ana:** ¿Aurora? ¿Como la Reserva Aurora?

**Rosa:** Ella la fundó, hace casi cuarenta años. Y este terreno era la entrada.

*(Rosa pone la mano sobre la cadena de la reja.)*

**Rosa:** Esta era la reja de la reserva. La cerramos juntas, mi mamá y yo, la última tarde.

**Tito:** ¿Aquí estaba la boletería? *(Mira el suelo.)* ¡Aquí estaba la boletería! Con razón olía igual.

**Ana:** Aurora… amanecer. Por eso el sol que nace en todos los sellos.

**Rosa:** Hace veinte años mi mamá se enfermó y tuvo que cerrar. Yo quise seguir sola. No pude.

**Rosa:** No le pedí ayuda a nadie. Me daba vergüenza. Las cercas se cayeron y los animales se perdieron.

**Rosa:** Por eso me hice guardaparques: para recoger lo que quedó. Una red a la vez.

**Rosa:** Hace poco puse un aviso. Me demoré tres semanas en escribir «por favor».

**Rosa:** Y llegaste.

**Rosa:** Esa tarde, mi mamá me dijo que un bosque no se cuida de a uno. Me demoré veinte años en entenderlo.

*(Silencio. Tito se suena la nariz con un pañuelo enorme.)*

*(Rosa se seca los ojos con la manga.)*

**Rosa:** Y esto no lo vieron. Ninguno.

**Tito:** ¡Rosita! ¿Tú eras la niña del gorro que les daba lechuga a las tortugas?

**Rosa:** La misma. Con el mismo gorro, más o menos. Hasta que un mono opinó otra cosa.

**Ana:** Las fichas del archivador tienen la misma letra que la libreta. Eran de ella.

**Rosa:** Le conté a mi mamá de este parque. De todo lo que hiciste. Ella te escribió.

*(Rosa te entrega el sobre.)*

### La carta de Aurora

*(Pantalla de carta, en dos hojas, con letra a mano.)*

**Hoja 1:** Hola, {jugador}: Rosa me contó que alguien respondió su aviso. Que no preguntó nada y se puso a trabajar. Hace veinte años cerré la reserva y pensé que ese sueño se había terminado. Me equivoqué: los sueños se quedan esperando a que alguien los cuide.

**Hoja 2:** Gracias por cada red que soltaste y por cada animal que ahora tiene nombre. Me harías muy feliz si tu parque se llamara Reserva Aurora. Tito todavía tiene el letrero: ese hombre no bota nada. Con cariño, Aurora. P.D.: Me cuentan que {Placa} vive contigo. Fue la primera tortuga de la reserva. Salúdala de mi parte. En primavera, si mis piernas me dejan, iré a verla.

### La reja y el letrero

*(Tito lee por encima de tu hombro.)*

**Tito:** «Ese hombre no bota nada»… ¡Y tiene toda la razón! Pero eso viene después.

*(Rosa se saca la llave del cuello. Le tiemblan tanto las manos que no le atina al candado.)*

**Rosa:** Veinte años esperando esto, y ahora no puedo ni meter la llave.

**Rosa:** Mi mamá me dijo que el día que no pudiera, pidiera ayuda. *(Te mira.)* ¿Me ayudas?

**Tito:** *(A Ana, en voz baja.)* ¡Pidió ayuda! ¡Rosa pidió ayuda!

**Ana:** Shhh.

*(Rosa te pasa la llave. La giras manteniendo el botón de acción, como cuando soltaste la primera red. La cadena cae.)*

*(La reja se abre con un chirrido justo cuando el sol asoma detrás del volcán.)*

*(Lejos, en su recinto, {Placa} abre un ojo con el chirrido… y se vuelve a dormir.)*

*(Si el jugador vio la escena de 2 corazones de Rosa:)*

**Rosa:** *(A ti, bajito.)* ¿Te acuerdas de la llave? La puerta sí existía. Era esta.

*(Rosa te cuelga la llave al cuello, como hizo su mamá con ella veinte años atrás.)*

**Rosa:** Mi mamá me la dio para el día que pidiera ayuda. Ya la pedí. Ahora es tuya.

*(Tito destapa el bulto.)*

**Tito:** El letrero original de la entrada. Lo compré en el remate cuando cerró. Junto con el archivador.

**Tito:** Desde que abriste el parque lo estuve arreglando a escondidas. Por si acaso.

**Ana:** ¿El archivador «casi nuevo»?

**Tito:** Casi nuevo para su edad.

**Ana:** ¿Y no era un piano?

**Tito:** Toca el corazón. Es casi lo mismo.

*(Tito y Rosa cuelgan el letrero sobre la reja mientras Ana sujeta la escalera: «RESERVA AURORA», con el sol que nace.)*

*(El parque pasa a llamarse Reserva Aurora. La entrada decorada de este nivel lleva desde ahora el sol de la reserva.)*

**Tito:** La mejor reserva del hemisferio.

**Rosa:** ¿Del hemisferio?

**Tito:** Del mundo. Pero no quiero exagerar.

**Rosa:** Ahora sí. Veinte años después.

**Rosa:** Gracias, {jugador}. Por venir. Y por no preguntar nunca.

**Ana:** Gracias de mi parte también. Llegué a este pueblo dudando de todo. Ya no.

*(La Colorada aparece de la nada y le picotea el zapato.)*

**Ana:** …Casi.

**Tito:** Y de la mía. ¿Sí aceptan entradas viejas? ¡Es broma! Bueno, medio en broma.

*(Bandida pasa corriendo con el sándwich de Rosa.)*

**Rosa:** ¡BANDIDA! …Cuatrocientos veinte. Bueno, hoy te lo perdono.

*(Si hay un guacamayo en el parque, desde el aviario:)*

**Guacamayo:** ¡BANDIDA! ¡BANDIDA!

**Rosa:** ¿Ven? Ahora sí tengo quien me ayude.

*(Fundido a negro. Termina la historia principal y el parque sigue abierto para seguir jugando.)*

### Después del final

- La llave pasa a ser un accesorio exclusivo del personaje, que no se compra ni se vende.
- La banca que regala Rosa a los 4 corazones cambia su descripción a «Tallada por Aurora, la fundadora de la reserva».
- La ficha de {Placa} suma: «Fue la primera tortuga de la reserva».
- Las notas del diario pasan a firmarse «Aurora».
- Se abre la escena de 5 corazones de Rosa.
- La visita de Aurora en primavera queda como idea para después del MVP; en el MVP solo se menciona en su carta.

## Escenas de amistad

Cada vecino tiene dos escenas: una con humor a los 2 corazones y su historia personal a los 5. Aparecen al día siguiente de ganar el corazón; la de 5 corazones de Tito espera al nivel 3 y la de Rosa, al final.

### Rosa, 2 corazones: la guerra con la ardilla

**Dónde:** una roca junto al sendero, al mediodía.

*(Rosa almuerza sentada en una roca y te hace señas para que te acerques.)*

**Rosa:** Siéntate. Hoy vas a ver una operación de alto nivel.

**Rosa:** Llevo cinco años en guerra con esa ardilla. Bandida. Me ha robado 412 almuerzos. Los anoto.

**Rosa:** Probé de todo: lonchera con candado, sándwich falso de lechuga, almorzar arriba de un árbol.

**Rosa:** ¿El candado? Aprendió a abrirlo. Yo todavía no sé.

**Rosa:** Pero hoy traje el arma secreta: un sándwich de cebolla. Nadie se come un sándwich de cebolla.

*(Bandida baja del árbol, toma el sándwich de cebolla, lo huele… y se lo lleva igual.)*

**Rosa:** …Tiene gustos raros. Respeto eso.

*(Bandida vuelve, salta al hombro de Rosa y tira del cordón de la llave que lleva al cuello.)*

**Rosa:** ¡Eso no! *(La ardilla huye. Rosa aprieta la llave.)*

**Rosa:** …Perdón. No era contigo. Esta llave es de una puerta que ya no existe.

*(Rosa saca una bolsita de nueces del bolsillo y la deja sobre la roca.)*

**Rosa:** No me mires así. En invierno no encuentra comida, y no voy a dejar que pase hambre.

**Rosa:** Que sea una ladrona no quiere decir que no sea parte del bosque. Pero no le cuentes.

**Rosa:** Y menos a Tito. Me molestaría hasta la próxima estación.

### Ana, 2 corazones: el ataque de las gallinas

**Dónde:** la entrada del parque.

*(Ana está subida a un cajón de madera, inmóvil. Una gallina la mira desde el suelo.)*

**Ana:** {jugador}. No hagas movimientos bruscos. Nos está evaluando.

**Ana:** Es de doña Chela. Siempre se escapan. Esta es la Colorada. La jefa.

**Ana:** Ya sé lo que piensas: una veterinaria con miedo a una gallina. Tiene explicación.

**Ana:** En mi primer examen práctico de la universidad me tocó revisar una gallina.

**Ana:** Me picoteó, se me subió a la cabeza y salió volando por la ventana. Frente a todo el curso.

**Ana:** El profesor anotó: «La gallina aprobó. Ana, no tanto».

*(Te acercas a la Colorada. Se deja tomar en brazos, tranquila.)*

**Ana:** ¿Cómo hiciste eso? ¡Contigo es un peluche! Conmigo es un dinosaurio.

**Ana:** Bueno. Voy a enfrentar mi miedo, paso a paso. Primero, voy a bajarme de este cajón.

**Ana:** …Mañana. Hoy ya hice suficiente.

### Tito, 2 corazones: la historia de Elena

**Dónde:** su carretilla, en la tarde.

*(Tito te ofrece pan con mermelada desde su carretilla.)*

**Tito:** Prueba. Mermelada de murta, la mejor del hemisferio. Hecha con bayas del bosque.

**Tito:** La receta es de Elena, mi esposa. Ella sí que la hacía bien. Yo solo la exagero.

**Tito:** Elena vendía helados en la Reserva Aurora. Tenía un carrito blanco con una campanita.

**Tito:** Yo iba todos los domingos «a ver los animales». Fui seis años. No vi ni un animal.

**Tito:** Un domingo junté valor y le compré todos los helados del carrito, para invitarla a salir.

**Tito:** Me dijo que sí. Y que me iba a doler la panza. Tenía razón en las dos cosas.

**Tito:** Ya no está conmigo, pero cada vez que hago mermelada, la cocina huele a ella.

**Tito:** Uy, se me metió algo en el ojo. Polen, seguro. Del mejor polen del hemisferio.

**Tito:** ¡Bueno, basta! Llévate otro pan. Este te lo cobro. ¡Es broma! Medio en broma.

### Ana, 5 corazones: por qué dejó la ciudad

**Dónde:** la entrada del parque, de noche.

*(Ana está sentada en la entrada, con una carta en la mano.)*

**Ana:** Ah, {jugador}. ¿Tampoco tienes sueño?

**Ana:** Me llegó esta carta de la clínica donde trabajaba en la ciudad. Quieren que vuelva.

**Ana:** Nunca te conté por qué me fui, ¿cierto?

**Ana:** Era una clínica enorme, con máquinas para todo. Yo era buena. Muy buena, decían.

**Ana:** Una noche llegó un perro grave y me tocó atenderlo. Me congelé. No pude mover las manos.

**Ana:** Mi jefa me apartó y lo atendió ella. El perro se salvó, pero yo me quedé pensando.

**Ana:** «Si me congelé una vez, me puede volver a pasar». Y dejé de confiar en mí.

**Ana:** Renuncié y vine al pueblo más chico que encontré. Para empezar de nuevo, en pequeño.

*(Si ya terminaste La niebla:)*

**Ana:** Pero con {Niebla}, en la niebla, no me congelé. Bueno, un poquito. Pero no estaba sola.

*(Si todavía no:)*

**Ana:** A veces me pregunto qué haría con un animal herido en medio del bosque. Sin mesa ni luz.

*(Ana dobla la carta hasta hacer un pajarito de papel.)*

**Ana:** Les voy a decir que no. Aquí me necesitan.

**Ana:** Y aquí aprendí algo: dudar no es lo mismo que no saber.

**Ana:** Gracias por confiar en mí antes que yo. Buenas noches, {jugador}.

*(Te deja el pajarito de papel en la mano y se va.)*

### Tito, 5 corazones: la entrada que nunca usó

**Cuándo:** con 5 corazones y desde el nivel 3. **Dónde:** la entrada del parque, al cerrar.

*(Atardecer. Tito espera en la entrada con su mejor sombrero y una entrada vieja en la mano.)*

**Tito:** Buenas tardes. Quisiera entrar, por favor. Traigo mi entrada.

*(Es una entrada de la Reserva Aurora, sin cortar. La fecha: un domingo de hace veinte años.)*

**Tito:** Es del domingo después del cierre. Elena y yo íbamos a celebrar nuestro aniversario.

**Tito:** Compramos dos entradas. La reserva cerró esa semana. Nunca llegamos a usarlas.

**Tito:** Las guardé veinte años. No sabía para qué. Hoy creo que sé.

**Tito:** Tu parque es lo más parecido a la reserva que he visto desde entonces.

**Tito:** ¿Me la cortas? Como antes: un corte en la esquina, y adentro.

*(Cortas la entrada. Tito cruza la puerta despacio.)*

**Tito:** No es igual a como era. *(Respira hondo.)* Pero huele igual. A pasto y a animales contentos.

**Tito:** La otra entrada es de Elena. Esa me la quedo yo. *(La guarda en el sombrero.)*

**Tito:** Gracias, {jugador}. Hacía veinte años que no entraba a un lugar sin regatear.

**Tito:** Y no me cobres, ¿eh? Ya pagué. Hace veinte años, pero pagué.

### Rosa, 5 corazones: el álbum de su madre

**Cuándo:** con 5 corazones y después del final. **Dónde:** la entrada del parque.

*(Rosa llega con un álbum de fotos viejo.)*

**Rosa:** Me prometí no tener más secretos. Y ya sabes lo terca que soy. Mira.

*(Primera foto: una mujer joven clavando un letrero que dice «Reserva Aurora».)*

**Rosa:** Mi mamá, el día que abrió la reserva. Clavó el letrero ella misma. Y se martilló un dedo.

*(Segunda foto: una niña con gorro dándole lechuga a una tortuga pequeña.)*

**Rosa:** Esa soy yo, con {Placa}. Era la tortuga más chica de la reserva. Ahora es la más vieja.

**Rosa:** Fíjate: está dormida. En todas las fotos. Cuarenta años durmiéndose en los momentos importantes.

*(Tercera foto: un carrito de helados blanco y una mujer sonriendo.)*

**Rosa:** Elena, la de Tito. Les regalaba helado a los niños que lloraban. Yo lloraba seguido.

*(Cuarta foto: la de la cabaña, con la mujer y la niña.)*

**Rosa:** Y esta ya la conoces. Te mentí en la cabaña: sí nos reconocí. Perdón.

*(Quinta foto: una ardilla escapando con un sándwich. Detrás, una mujer joven la persigue, furiosa.)*

**Rosa:** ¿Y esta? La bisabuela de Bandida, robándole el almuerzo a mi mamá.

**Rosa:** Es una tradición familiar. De las dos familias.

**Rosa:** Lo que nunca te conté es por qué puse el aviso.

**Rosa:** Hace un año, mi mamá me escribió: «Pide ayuda, Rosa». Me demoré un año en hacerle caso.

**Rosa:** Ahora voy a pedir ayuda directo, a ver qué tal me sale.

**Rosa:** ¿Me ayudas a colgar esta foto en la entrada?

*(Cuelgan la foto de Aurora junto al letrero de la reserva.)*

**Rosa:** Listo. Pedir ayuda no era tan difícil. Bueno, sí era. Pero ya está.

## Cartas y regalos de amistad

Los corazones 1, 3 y 4 traen una carta o una visita al día siguiente; los corazones 2 y 5 son escenas. Después del quinto, cada vecino ayuda de vez en cuando y el juego lo avisa con un texto corto.

### 1 corazón: cartas de bienvenida

**Carta de Rosa:** {jugador}: no soy buena para las cartas, así que seré breve. Me alegra que estés aquí. Ya. Lo dije. Rosa. P.D.: Si una ardilla te ofrece algo, no lo aceptes.

**Carta de Ana:** Hola, {jugador}: gracias por cuidar tan bien a tus animales. Me haces la vida más fácil. Si necesitas algo, estoy en la clínica, o escondida de las gallinas. Ana.

**Carta de Tito:** ¡Hola, {jugador}! Desde hoy eres cliente oficial de la mejor tienda del hemisferio. Esta carta vale por una sonrisa. No es canjeable por dinero. Tito.

### 3 corazones: una ayuda para el parque

**Carta de Rosa:** {jugador}: desde hoy te marco en el mapa dónde hay animales en problemas. Así no caminas en círculos, como yo a tu edad. Rosa.

**Carta de Ana:** {jugador}: ordené la clínica y conseguí mejores remedios. Desde hoy las curas tardan menos. Las gallinas no ayudaron. Ana.

**Carta de Tito:** {jugador}: desde hoy, mi comida para animales te sale 20 % más barata. No se lo cuentes a nadie: tengo una fama de regatón que cuidar. Tito.

### 4 corazones: un regalo exclusivo

*(Cada vecino llega en la mañana con su regalo, que queda en el inventario.)*

**Rosa:** Te traje una banca. La talló alguien que quería mucho este bosque. Ponla donde se vea el atardecer.

**Ana:** Una fuente para aves. Las aves no me dan miedo. Las gallinas no cuentan. Bueno, sí cuentan. Pero no.

**Tito:** El carrito de helados de Elena. Lleva veinte años en mi bodega. Que vuelva a ver niños con helado.

### Después de 5 corazones

*(Avisos cortos que aparecen de vez en cuando. {nombre} es el animal que recibió la ayuda.)*

- **Rosa:** «Rosa pasó por el parque y rellenó el comedero de {nombre}.»
- **Ana:** «Ana pasó por la clínica y curó a {nombre}.»
- **Tito:** «Tito recogió la basura de un camino: “¡Gratis! Por esta vez”.»

## Encargos

Cada encargo tiene una línea al pedirlo y otra al cumplirlo. Después del sexto, los encargos se repiten con otras cantidades y las mismas líneas, cambiando el número.

### Rosa

| # | Al pedir | Al agradecer |
| --- | --- | --- |
| 1 | El letrero del sendero se cayó otra vez. ¿Me traes 5 ramas? Yo pongo los clavos y el mal genio. | Quedó derecho. Más o menos, como yo. Gracias, {jugador}. |
| 2 | Alguien tiró basura al arroyo del bosque. Saca 3 cosas, por favor. Yo voy a buscar al culpable. | El arroyo suena distinto cuando está limpio. ¿Lo oyes? Gracias. |
| 3 | Bandida escondió mi almuerzo en uno de tres escondites. Yo ya no tengo dignidad para buscar. | ¡Mi almuerzo! Mordido en una esquina, pero mío. Te debo una. O media. |
| 4 | Hoy quiero ver un animal feliz. Juega con alguno hasta que salgan corazones. Es una orden. | Eso. Esa carita. Por eso hacemos todo esto. |
| 5 | Quiero marcar un sendero nuevo para que nadie se pierda. ¿Me traes 4 piedras? | Listo. Ahora nadie se pierde. Salvo Tito, que se pierde hasta en su tienda. |
| 6 | Hoy reviso las cercas viejas del bosque. ¿Me acompañas? No me gusta ir sola a esa parte. | *(Junto a una cerca caída.)* Estas cercas las puso gente que quería mucho este bosque. Gracias por venir. |

### Ana

| # | Al pedir | Al agradecer |
| --- | --- | --- |
| 1 | Se me acabaron las hierbas del botiquín. ¿Me traes 3? Yo no salgo: hay gallinas sueltas. | ¡Perfectas! Frescas y bien elegidas. Tienes buen ojo, {jugador}. |
| 2 | Hace calor y los animales se deshidratan rápido. ¿Llenas todos los bebederos antes del mediodía? | Todos con agua antes del mediodía. Ojalá todos mis pacientes tuvieran a alguien así. |
| 3 | Un recinto limpio previene la mitad de las enfermedades. ¿Limpias 3 seguidos? Es por ciencia. | ¡Impecables! Hasta yo viviría ahí. Bueno, no. Pero casi. |
| 4 | ¡{jugador}! ¡Volvieron! Hay gallinas en la clínica. Tres. Me están mirando. Ayuda. | Te debo una. No, tres: una por gallina. |
| 5 | Te presto mi lupa. Revisa las barras de 3 animales y cuéntame cómo están. | Muy buen ojo clínico. Cuidado, que esto es contagioso. |
| 6 | Toca pesaje. ¿Me traes 3 animales pequeños a la balanza? Prometo no decirles cuánto pesan. | Todos en su peso. Bueno, uno comió de más, pero no vamos a decir quién. |

### Tito

| # | Al pedir | Al agradecer |
| --- | --- | --- |
| 1 | Necesito 4 bayas para la mejor mermelada del hemisferio. De este lado del cerro, por lo menos. | ¡Maravilla! Con esto sale un frasco. O medio, depende de cuánto pruebe mientras cocino. |
| 2 | Mi mostrador cojea. Necesito 4 piedras lisas, de las buenas. Las del arroyo son de primera. | ¡Firme como una roca! Literalmente. Gracias, {jugador}. |
| 3 | Quiero comprobar algo: dale su comida favorita a 3 animales distintos. Es estudio de mercado. | ¡Lo sabía! Comida buena, animales felices. Lo voy a poner en un letrero. |
| 4 | Tengo un pedido de heno para Ana. ¿Se lo llevas? A mí me da charlas de nutrición. | ¿Te dio las gracias? ¿Dijo algo de mí? ¿Algo bueno? Bueno, no importa. Gracias. |
| 5 | A Elena, mi esposa, le encantaban las flores en las entradas. ¿Plantas 3 en la tuya? | Ahora sí da gusto llegar. A ella le habría encantado. |
| 6 | Este sombrero vale una fortuna. A ti te lo dejo en… ¡No! Regatea, que si no, no tiene gracia. | ¡Ja! Me ganaste. El sombrero no se vende, pero el regateo estuvo de primera. |

**El regateo del encargo 6:** son tres conversaciones seguidas el mismo día.

1. ¡Diez mil monedas! ¿Mucho? Bueno… ocho mil, y porque me caes bien.
2. ¿Todavía mucho? ¡Cinco mil! Me estás dejando en la ruina.
3. ¡Tres mil y un apretón de manos! …¿Cómo que no lo quieres comprar? ¡Entonces ganaste!

## Conversación diaria

Conversar con un vecino una vez al día suma 1 punto de amistad. El juego elige la frase en este orden: primero una de contexto si corresponde (animal enfermo, cría nueva, nivel nuevo o primer día de una estación) y, si no, una general según los corazones, sin repetir las últimas 3.

### Rosa

| Cuándo | Frase |
| --- | --- |
| 0 a 2 corazones | El bosque amaneció tranquilo. Eso me pone nerviosa. |
| 0 a 2 corazones | Si encuentras una red vieja, avísame. Las cuento todas. Llevo 218. |
| 0 a 2 corazones | Les hablo a los animales como a personas, y a las personas como a animales. Funciona igual. |
| 0 a 2 corazones | ¿Has visto a Bandida? Si la ves, no le digas dónde almuerzo. |
| 0 a 2 corazones | Un recinto limpio es un animal feliz, y un animal feliz trae visitantes. Así de simple. |
| 0 a 2 corazones | No camines por el bosque de noche. No porque sea peligroso: porque no se ve nada. |
| 3 a 5 corazones | Ayer me quedé mirando a tus visitantes. Se ríen. Hacía años que no oía eso aquí. |
| 3 a 5 corazones | Me cuesta pedir ayuda. Contigo me sale más fácil. No te acostumbres. |
| 3 a 5 corazones | Hoy le hablé a un ciervo diez minutos. Creo que me dio la razón. |
| 3 a 5 corazones | ¿Sabes qué es lo mejor de este trabajo? Que los animales no preguntan. Solo confían. |
| 3 a 5 corazones | Bandida me robó el almuerzo otra vez. A estas alturas ya somos casi familia. |
| 3 a 5 corazones | Gracias por quedarte, {jugador}. Lo digo poco, así que aprovecha. |
| Primavera | Primavera. Todo nace, todo crece y todo se come mis plantas. |
| Verano | Hace calor. Revisa que no falte agua en ningún bebedero. |
| Otoño | Otoño. Los ciervos andan enamorados y Bandida guarda nueces robadas. |
| Invierno | Invierno. Los erizos y las tortugas duermen. Yo también lo haría, si me dejaran. |
| Animal enfermo | Tienes un animal enfermo. Llama a Ana, y no lo dejes para mañana. |
| Cría nueva | ¡Una cría! Mira esas patitas. Para esto existe un santuario. |
| Nivel nuevo | El parque subió de nivel. Alguien muy sabio decía que un lugar crece cuando crecen sus animales. |
| Después del final | Mi mamá pregunta por {Placa} cada semana. Le mando reportes. Muy detallados. |
| Después de tener un guacamayo | Ese guacamayo me mira raro cuando le grito a Bandida. Como si estuviera tomando apuntes. |

### Ana

| Cuándo | Frase |
| --- | --- |
| 0 a 2 corazones | Si un animal deja de comer, es una señal. Los animales no se quejan: avisan. |
| 0 a 2 corazones | Hoy me levanté temprano para evitar a las gallinas. No funcionó. Se levantan antes. |
| 0 a 2 corazones | ¿Sabías que los conejos pueden mover cada oreja por separado? Yo no puedo ni silbar. |
| 0 a 2 corazones | Ordené mi clínica por colores. Después, por tamaño. Mañana la vuelvo a ordenar. |
| 0 a 2 corazones | Un recinto sucio le quita mucha felicidad a un animal. Más de la que crees. |
| 0 a 2 corazones | Me gusta este pueblo. Es tranquilo. Demasiado tranquilo. Sospechosamente tranquilo. |
| 3 a 5 corazones | Ayer atendí a un erizo y no me temblaron las manos. Pequeños pasos. |
| 3 a 5 corazones | En la ciudad nadie sabía mi nombre. Aquí hasta las gallinas lo saben. Para mal, pero lo saben. |
| 3 a 5 corazones | Tus animales están cada día mejor. Eso habla bien de ti. Y de mí, un poquito. |
| 3 a 5 corazones | Leí que los okapis se comunican con sonidos que no podemos oír. Me encanta este trabajo. |
| 3 a 5 corazones | A veces pienso en la ciudad. Después veo tu parque y se me pasa. |
| 3 a 5 corazones | Gracias por confiar en mí con tus animales, {jugador}. No es poca cosa. |
| Primavera | Primavera: temporada de crías. Deja espacio libre en los recintos, por si acaso. |
| Verano | Con este calor, el agua es lo más importante. Revisa los bebederos dos veces. |
| Otoño | Otoño. Buen momento para revisar el peso de todos antes del invierno. |
| Invierno | En invierno comen más. No te asustes si los comederos se vacían rápido. |
| Animal enfermo | Tienes un paciente. Tráemelo a la clínica y lo dejo como nuevo. |
| Cría nueva | ¡Una cría! Tráela a la clínica cuando puedas. Solo para conocerla. |
| Nivel nuevo | ¡Felicitaciones! Más animales, más trabajo… y más pacientes felices. |
| Después del final | Puse una foto de {Niebla} en la clínica. Para acordarme de que sí puedo. |
| Después de la escena del nivel 3 | ¿Viste lo que Tito lleva tapado en la carretilla? Ese hombre esconde algo. |
| Después de la misión 6 | Copié todas las notas de la libreta. Quien las escribió quería mucho a estos animales. |
| Mientras Rosa no está | ¿Has visto a Rosa? No contesta la radio. Eso no es normal en ella. |

### Tito

| Cuándo | Frase |
| --- | --- |
| 0 a 2 corazones | ¡Buenos días! ¿Sabías que mi heno es el mejor del hemisferio? Ya lo sabías. Te lo recuerdo igual. |
| 0 a 2 corazones | Hoy no regateo. Bueno, un poquito. Es por deporte. |
| 0 a 2 corazones | En mis tiempos los animales comían lo que había. Hoy comen gourmet. ¡Mejor para mi negocio! |
| 0 a 2 corazones | Le llevé zanahorias a Ana y me dio una charla de nutrición de media hora. |
| 0 a 2 corazones | Un cliente feliz vuelve. Un animal feliz, también. ¡Aquí todos vuelven! |
| 0 a 2 corazones | Si tus animales comen bien, tus visitantes sonríen. Y si sonríen, yo vendo. ¡Ciclo perfecto! |
| 3 a 5 corazones | Anoche soñé con la reserva. Tu parque estaba en su lugar. Qué sueño más raro, ¿no? |
| 3 a 5 corazones | Desde que llegaste, vengo al parque todos los días. Antes no salía mucho, ¿sabes? |
| 3 a 5 corazones | Elena te habría adorado. Y te habría ganado en cualquier regateo. |
| 3 a 5 corazones | Te guardé el mejor saco de la bodega. No te lo regalo, pero te lo guardé. Eso es cariño. |
| 3 a 5 corazones | En el pueblo preguntan por tu parque. Les digo que es lo mejor del hemisferio. ¡Y es verdad! |
| 3 a 5 corazones | Gracias por aguantar a este viejo charlatán, {jugador}. Lo digo en serio. Por esta vez. |
| Primavera | ¡Primavera! Llegó la zanahoria nueva, recién salida de la tierra. La mejor del hemisferio. |
| Verano | Con este calor, todos quieren fruta fresca. ¡Y yo tengo la mejor! |
| Otoño | Otoño: temporada de nueces y manzanas. Las ardillas me miran raro. |
| Invierno | Invierno. Los animales comen más y yo vendo más. No es que me alegre. Bueno, un poco. |
| Animal enfermo | Si un animal está enfermo, primero Ana y después mi comida. En ese orden. |
| Cría nueva | ¡Una cría! Hay que celebrarla. Yo pongo la mermelada. |
| Nivel nuevo | ¡El parque subió de nivel! Esto merece un descuento. No, mentira: merece un aplauso. |
| Después del final | Pasé por donde estaba la boletería. Todavía huele igual. |
| Después de la misión 4 | ¿Termas en el bosque? ¡Aguas Tibias! Mi abuelo tenía razón: el nombre del pueblo no era cuento. |
| Después de la misión 6 | ¿Una libreta firmada con «A»? ¡A de Ana! ¡Confiesa, Ana! …Es broma. Llegó hace nada. |
| Mientras Rosa no está | Rosa no pasó a comprar su pan. En veinte años nunca había faltado. |

## Rescates diarios

Cada rescate diario usa uno de los 5 tipos que estrenan las misiones. Al encontrar y al soltar al animal aparece un texto sin hablante, y su ficha guarda una línea de historia. Al terminar se abre la ventana de nombre con una idea al azar de su especie y sexo, que se acepta con un toque.

**Variables:** {un animal} y {el animal} son la especie con su artículo, como «un erizo» o «la ardilla». Por eso los textos de rescate no llevan adjetivos que cambien con la especie. En la ficha, {o/a} cambia según el sexo del animal, y {día}, {zona}, {madre} y {padre} salen de la partida.

### Textos al rescatar

| Tipo | Al encontrarlo | Al soltarlo |
| --- | --- | --- |
| Red o cerca (A) | Hay {un animal} con una pata enredada en una red vieja. | ¡Libre! {El animal} te mira un momento… y se queda a tu lado. |
| Red o cerca (B) | Una cerca caída le cerró el paso a {un animal}. | Sin la cerca encima, {el animal} se sacude y se acerca a olerte. |
| Basura (A) | Hay {un animal} entre bolsas y botellas. Recoge la basura para llegar a su lado. | Sin basura alrededor, {el animal} por fin puede respirar. |
| Basura (B) | Algo se mueve dentro de una bolsa. Es {un animal}. Saca la basura de alrededor. | Ya está. {El animal} sale de la bolsa y te mira con cara de «gracias». |
| Tormenta | La tormenta botó ramas y piedras. Del otro lado se oye a {un animal}. | El paso está libre. {El animal} cruza despacio hacia ti. |
| Huellas | Hay huellas frescas en el barro. Alguien se perdió. Síguelas. | Al final del rastro estaba {el animal}, lejos de su hogar. Ya no tiene que esperar más. |
| Animal tímido | Algo se mueve entre los arbustos. {El animal} no se deja ver: acércate cuando no mire. | {El animal} por fin se deja tocar. La confianza también se rescata. |

### Historia en la ficha

Al final de cada línea, el juego suma la pareja y las crías, como en la ficha del mockup («Pareja: Copito. Crías: ninguna todavía»).

| Cómo llegó | Línea en la ficha |
| --- | --- |
| Red | Rescatad{o/a} el día {día} en {zona}, enredad{o/a} en una red vieja. |
| Cerca | Rescatad{o/a} el día {día} en {zona}, enredad{o/a} en una cerca vieja. |
| Basura | Rescatad{o/a} el día {día} en {zona}, entre bolsas y botellas. |
| Tormenta | Rescatad{o/a} el día {día} en {zona}, aislad{o/a} por una tormenta. |
| Huellas | Rescatad{o/a} el día {día} en {zona}. L{o/a} encontraste siguiendo sus huellas. |
| Animal tímido | Rescatad{o/a} el día {día} en {zona}. Tardó en confiar, pero se quedó. |
| Nacimiento | Nació el día {día} en el santuario. Hij{o/a} de {madre} y {padre}. |

### Historia de los animales de las misiones

| Animal | Línea en la ficha |
| --- | --- |
| {Copito} | Rescatado el día 1 en la misión La red del sendero: fue el primer animal del santuario. |
| {Placa} | Rescatada el día {día} en la misión La laguna de los plásticos. Su placa dice que vivió en la Reserva Aurora hace más de 20 años. Después del final suma: «Fue la primera tortuga de la reserva». |
| {Brasa} | Rescatada el día {día} en la misión El invernadero, después de una tormenta. Bajó de una viga por un brote de bambú. |
| {Tarro} | Rescatado el día {día} en la misión Más allá del vapor, con el hocico metido en un tarro. Fue el primero de la selva. |
| {Gorro} | Rescatado el día {día} en la misión El gorro de Rosa, después de robárselo. Lo devolvió, más o menos. |
| {Niebla} | Rescatada el día {día} en la misión La niebla, con una pata enredada en alambre. Ana la curó en el campo. |

## Animales al revés

Uno de cada 50 animales nuevos llega con los colores invertidos; las reglas están en el documento de diseño. La primera vez que aparece uno, los tres vecinos vienen a verlo y cada uno tiene su teoría. Después, cada nuevo animal al revés trae una línea corta. {nombre} es el nombre del animal.

### El primero

**Cuándo:** la mañana siguiente a la llegada del primer animal al revés. **Dónde:** junto a su recinto.

*(Rosa, Ana y Tito miran el recinto en silencio. {nombre} los mira de vuelta, con los colores al revés.)*

**Tito:** ¿Al revés? Si está bien parado.

**Ana:** Los colores, Tito. Tiene los colores al revés.

**Rosa:** En cuarenta años de bosque vi uno solo. Era de noche y no había almorzado, así que no cuenta.

**Rosa:** Yo digo que es la luna. Alguien que conocí decía que la luna, a veces, pinta al revés.

**Ana:** Científicamente es una… una cosa rarísima. Voy a revisar todos mis libros.

**Tito:** ¡Tazas al revés! ¡Peluches al revés! ¡Camisetas al revés!

**Tito:** …No, esas ya existen. Se llaman camisetas mal puestas.

*(Al día siguiente, en la conversación diaria:)*

**Ana:** Revisé todos mis libros. La explicación científica es: no tengo idea.

### Cuando aparece otro

Cada vecino dice su línea la primera vez que conversas con él después de que llega el animal. Las líneas de una especie tienen prioridad sobre las generales.

| Caso | Quién | Línea |
| --- | --- | --- |
| Cualquier especie | Rosa | Otro más. Esta luna anda distraída. |
| Cualquier especie | Ana | Lo anoté. Ya tengo una página entera que dice «no tengo idea». |
| Cualquier especie | Tito | ¡Otro! Voy a abrir una sección en el almacén: «Cosas que salieron al revés». |
| Cría al revés | Ana | Nació al revés y sus papás ni se inmutaron. Los animales hacen menos escándalo que nosotros. |
| Ardilla | Rosa | Una ardilla al revés. Si es pariente de Bandida, me cambio de bosque. |
| Conejo | Tito | ¡Un conejo de gala! Solo le falta la corbata. |
| Panda rojo | Ana | Un panda rojo al revés… ¿es un panda azul? Lo voy a anotar como «panda rojo, pero no». |
| Okapi | Rosa y Ana | Rosa: «¿Una cebra?». Ana: «Es un okapi al revés». Rosa: «Bueno. Igual parece cebra». |
| Guacamayo | Tito | ¿Y ahora repite todo al revés? Dile «hola», a ver si dice «aloh». |

### Los visitantes

Los visitantes que pasan junto a un animal al revés se detienen, le sacan una foto y a veces dicen algo:

- ¡Mamá, mira! ¡Ese está al revés!
- Le saqué una foto y salió normal. ¿Será la cámara?
- —¿Está enfermo? —No, está de moda.

### En la ficha y en el diario

La historia del animal suma una frase al final: «Llegó con los colores al revés» si lo rescataron, o «Nació con los colores al revés» si nació en el santuario. Desde la misión 6, la página del primer animal al revés muestra una nota de Aurora (está en la tabla de la sección siguiente): repite la frase de la luna que Rosa le atribuyó a «alguien que conocí».

## Notas de Aurora en el diario

Desde la misión 6, el detalle de cada especie en la pestaña Especies del diario muestra una nota a mano de la libreta, firmada «A.». Las especies que se descubren después traen su nota al aparecer, y después del final la firma cambia a «Aurora». Cada nota repite en su voz el rasgo de la especie, así que también sirve de consejo.

| Especie | Nota |
| --- | --- |
| Conejo | Cavar es su forma de estar en casa. Un rincón de tierra blanda vale más que diez zanahorias. |
| Erizo | Duerme de día; no lo despiertes. Visítalo de noche, con fruta y paciencia. |
| Ardilla | Esconde nueces y olvida la mitad. Así, sin querer, planta el bosque. |
| Tortuga | Pide poco: sol en una roca, agua tranquila y que la dejen dormir el invierno. |
| Mapache | Lava todo antes de comer. Ponle agua junto al comedero o lavará tu sombrero. |
| Zorro rojo | Si se aburre, cava; si cava, se va de paseo. Un zorro entretenido se queda. |
| Ciervo | Bota las astas al final del invierno. No es tristeza: es la primavera que se anuncia. |
| Panda rojo | Solo bambú y una rama alta para dormir. Es tímido: deja que la confianza la ponga él. |
| Tucán | Fruta fresca, todos los días. La de ayer no la quiere ni regalada. |
| Capibara | Nunca la dejes sola: una capibara sin compañía se apaga. |
| Coatí | Da vuelta los basureros. No es maldad: es curiosidad con hambre. |
| Perezoso | Duerme casi todo el día. Que los visitantes pasen lejos: su calma se rompe fácil. |
| Guacamayo | Imita lo que oye. Si está feliz, conversa con la gente. Cuidado con lo que dices cerca. |
| Mono capuchino | Si se aburre, roba gorros. Lo sé por experiencia: a mí me robó tres. |
| Tapir | Necesita barro. Un tapir limpio es un tapir preocupado. |
| Okapi | El okapi es tímido: se gana su confianza sin mirarlo a los ojos. |
| Animal al revés | La luna, a veces, pinta al revés. Si ves uno, no se lo cuentes a nadie: nadie te va a creer. |

## Humor de todos los días

Estos textos mantienen la comedia entre escena y escena, en las partes que el jugador ve todos los días. {nombre} es el nombre de un animal y {o/a} cambia según su sexo.

### El dato del recuento del día

Al dormir, después de los ingresos y la barra de nivel, el recuento del día muestra un dato curioso distinto cada noche.

| Dato | De dónde sale |
| --- | --- |
| Almuerzos de Rosa robados por Bandida: {n} | Empieza en 410 y suma 1 cada 3 días, así que da 412 cuando Rosa lo cuenta en su escena y cerca de 420 en el final |
| Siestas de {Placa} hoy: {n} | Un número al azar entre 5 y 9, porque es dormilona |
| Visitantes que preguntaron si {nombre} muerde: {n} | Al azar, hasta el 10 % de los visitantes del día |
| Excusas de Tito sobre el bulto: {n} | Cuántas veces el jugador revisó el bulto, desde el nivel 3 |
| Gallinas de doña Chela en el parque: {n} | De 0 a 2 al azar. Con 0, agrega: «Ana durmió tranquila» |
| Basura recogida hoy: {n}. Rosa está orgullosa | El conteo real del día |
| Corazones repartidos hoy: {n} | El conteo real de animales que se pusieron felices |
| Animales al revés: {n}. Nadie te va a creer | Solo si hay al menos uno |

### Pantallas de carga

1. Consejo de Rosa: un recinto limpio vale más que diez decoraciones. Bueno, que nueve.
2. Consejo de Ana: si un animal no come, búscame. Si es una gallina, no me busques.
3. Consejo de Tito: la buena comida hace animales felices. La mía es la mejor del hemisferio.
4. Los erizos duermen de día. No es flojera: es horario nocturno.
5. Las ardillas olvidan dónde escondieron la mitad de sus nueces. Así nacen los árboles.
6. Un zorro aburrido cava bajo la cerca. Un zorro entretenido, no. Haz la matemática.
7. El ciervo bota sus astas al final del invierno. No las botes tú: se venden en la tienda.
8. Los visitantes necesitan bancas, baños y basureros. Igual que tú, pero ellos pagan entrada.
9. Uno de cada 50 animales llega al revés. Si ves uno, no se lo cuentes a nadie.
10. Bandida no tiene recinto. Bandida no necesita recinto. Bandida está en todas partes.
11. {Placa} lleva cuarenta años en este bosque. La mitad, durmiendo.
12. En modo edición el tiempo se detiene. Los animales no se dan cuenta. Bandida sí.
13. Dormir guarda la partida. También es bueno para la salud: Ana lo aprueba.

### Globos de los visitantes

Cada globo responde a algo real del parque, así que además de hacer reír, avisa.

| Situación | Globo |
| --- | --- |
| Un animal feliz cerca | ¡Mamá, me saludó! / Ese conejo está mejor peinado que yo. |
| Un recinto sucio | Aquí huele a… vida salvaje. / Alguien debería pasar la pala. |
| Un animal durmiendo | ¿Está dormido o está meditando? |
| Faltan bancas | Me duelen los pies. ¿Nadie pensó en una banca? |
| Falta baño | ¿Dónde está el baño? Es urgente. Muy urgente. |
| Basura en el suelo | ¿Esto es arte moderno o basura? |
| La tienda | Me llevo el peluche. Y otro, por si el primero se siente solo. |
| El puesto de comida | Las sopaipillas de este lugar deberían ser patrimonio. |
| Bandida pasa corriendo | ¡Una ardilla me robó el sándwich! |
| Un okapi | ¿Una cebra con vergüenza? |
| Tito en el parque | Ese señor dice que su heno es el mejor del hemisferio. Le creo. |

### Los animales también hacen reír

Cada personalidad tiene una animación corta que aparece de vez en cuando. Es solo animación: no cambia las barras.

| Personalidad | Animación |
| --- | --- |
| Glotón | Mira fijo el plato del vecino y, si comparten recinto, le roba un bocado |
| Juguetón | Persigue su cola o empuja su juguete hacia los visitantes |
| Dormilón | Se duerme a mitad de camino y da un par de pasos dormido |
| Tímido | Se esconde detrás de su decoración favorita y se asoma cuando nadie mira |
| Sociable | Saluda a los visitantes y al recinto de al lado |
| Ordenado | Junta ramitas en un montoncito y lo arregla si alguien se lo desordena |

### Avisos de la interfaz

Primero se entiende qué pasa; el chiste va al final.

| Situación | Aviso |
| --- | --- |
| Sin monedas | No te alcanza. Tito acepta muchas cosas, pero no promesas. |
| Recinto lleno | Ya no cabe nadie más. Ni con el mejor regateo de Tito. |
| Lugar no válido | Aquí no cabe. Prueba en otro lugar. |
| Animal enfermo | {nombre} se enfermó. Lléval{o/a} a la clínica: Ana sabe qué hacer. |
| Bebedero vacío | ¡El bebedero de {nombre} está vacío! Te está mirando fijo. |
| Recinto sucio | El recinto de {nombre} necesita la pala. Por el bien de todas las narices. |
| Caja de transporte ocupada | La caja ya tiene un pasajero. Primero hazle un hogar. |
| Nada que deshacer | No hay nada que deshacer. Por ahora todo va bien. |
| Partida guardada | Partida guardada. Bandida no puede robársela. |
| Sin terreno | No queda terreno. Sube de nivel para abrir más, o reacomoda. |

### Descripciones del catálogo

Cada objeto del catálogo lleva una línea que dice para qué sirve, con un toque de humor. Las 63 están en la columna «Descripción en el juego» de [Rescue Ranch — Catálogo de objetos](https://claude.ai/artifact/QK4Qdd6rGiqfT6X9NNL5Qa), al lado de su regla, para que no se separen al cambiar un objeto.
