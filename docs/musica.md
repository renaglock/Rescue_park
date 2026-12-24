# Rescue Ranch — Música y sonido

Dec 6, 2026 · @Renato

## Dirección

La música es chiptune cálido con instrumentos acústicos y un acento del sur de Chile: suena a juego de 16 bits, pero con marimba, guitarra, flauta y acordeón, y varios temas van en ritmo de vals. Acompaña sin cansar, porque se escucha horas seguidas, y guarda sus momentos grandes para la historia.

- **Cálida, no épica:** melodías que se pueden tararear, tempos tranquilos (80 a 110 pulsos por minuto) y nada de tambores de batalla. Hasta la música de rescate tiene una tensión suave, porque los rescates no se pueden fallar.
- **Con sello del sur:** rasgueos de vals y tonada en 3/4 y 6/8, acordeón como en la música chilota, lluvia de fondo en invierno y el viento del volcán.
- **Un tema que lo une todo:** el tema de Aurora aparece escondido en el menú, en el prólogo y en el invernadero, y suena completo recién en el final.
- **La comedia también suena:** cada personaje tiene un motivo corto que funciona como remate. El de Bandida suena cada vez que roba.
- **Crece con el parque:** cada nivel suma un instrumento a la música del parque, así que el jugador escucha su progreso.
- **Silencio cuando importa:** en los momentos más emotivos la música baja o se detiene.

| Instrumento | Papel | Dónde se usa |
| --- | --- | --- |
| Onda cuadrada suave | Melodía principal, como una flauta de 16 bits | Parque y menú |
| Onda triangular | Bajo redondo | Todas las pistas |
| Marimba | Acordes y arpegios | Parque de día y selva |
| Guitarra acústica | Rasgueo de vals | Parque y escenas con Rosa |
| Flauta | Melodías abiertas | Mañana y bosque |
| Acordeón | Color del sur, a veces cómico | Tito, el pueblo y el final |
| Caja de música | El pasado | Prólogo, álbum y cartas de Aurora |
| Percusión suave | Pulso sin golpes fuertes (cascabel, bombo blando) | Tarde y selva |

**Cuidado cultural:** los instrumentos mapuche, como el kultrún, tienen un sentido ceremonial, así que no se usan como decorado sonoro. Si más adelante se quiere sumar música de la zona más allá del folclor criollo, lo correcto es hacerlo junto a músicos de esas comunidades.

## El tema de Aurora y los motivos

El tema de Aurora es el corazón musical del juego: un vals en Re mayor que empieza con tres notas que suben, como un sol que nace. Se escucha a pedazos durante toda la historia y suena completo recién en el final.

### El tema de Aurora

Vals en 3/4, Re mayor, 92 pulsos por minuto y 16 compases. Las tres notas del comienzo (Fa#, Sol, La) son el mismo dibujo del sol que nace en el sello de la reserva.

| Compases | Melodía | Acordes |
| --- | --- | --- |
| 1 a 4 | Fa# Sol La · Si (larga) La · Fa# Mi Re · Mi (larga) | Re · Sol · Re · La |
| 5 a 8 | Fa# Sol La · Re agudo (largo) Si · La Sol Fa# · Mi (larga) | Re · Sol · Re · La |
| 9 a 12 | Fa# Mi Re (agudos) · Do# (larga) Si · Si Do# Re · Mi agudo (larga) | Re · La · Sol · La |
| 13 a 16 | Fa# Sol La · Si (larga) La · Sol Mi Do# · Re (larga) | Re · Sol · La7 · Re |

**El truco narrativo:** el prólogo toca solo la primera mitad, en caja de música, y se corta en Mi, sin resolver: la historia queda abierta igual que la reja. El final toca el tema completo y por fin cierra en Re.

### Motivos de los personajes

Cada personaje tiene un motivo corto. Los de la comedia duran 1 a 3 segundos y suenan encima de la música, como el remate de un chiste.

| Motivo | Cómo suena | Cuándo suena |
| --- | --- | --- |
| Tema de Aurora | El vals completo | A pedazos en el menú, el prólogo, el invernadero y la crisis; completo en el final |
| Tema de Rosa | El comienzo del tema de su mamá al revés: La, Sol, Fa# bajando, en guitarra | Misiones con Rosa. En su escena de 5 corazones suena junto al de Aurora |
| Bandida | Cuatro pasitos de puntillas y un «¡zas!» de marimba hacia arriba | Cada vez que roba un almuerzo |
| Tito | Acordeón saltarín, como una polca exagerada | Cuando llega con su carretilla y cuando regatea |
| Ana | Toc-toc nervioso de bloque de madera y una flauta que duda | Cuando aparece una gallina. Al curar a {Niebla}, la misma flauta suena segura |
| {Placa} | Una nota grave de onda triangular que baja despacio, como un bostezo | Cada vez que se queda dormida |
| Destello al revés | Campanitas que suben y después las mismas al revés | Cuando aparece un animal al revés |

### Bocetos para escuchar

Son síntesis simples hechas con código para escuchar las ideas. La música del juego está en `Audio/Musica/Final`, tocada por LMMS (ver "Producción"), y para opinar sobre ella está `docs/musica-escucha.md`.

- **tema\_aurora\_final.mp3:** el vals completo con melodía, bajo, guitarra, marimba y cascabel (36 segundos).
- **tema\_aurora\_prologo.mp3:** la primera mitad en caja de música, cortada sin resolver (20 segundos).
- **motivo\_bandida.mp3** y **destello\_al\_reves.mp3:** los dos remates sonoros (2 segundos cada uno).
- **tema\_aurora.mid:** melodía, guitarra y bajo en tres pistas, para abrirlos en un editor de música.

## Lista de pistas del MVP

El MVP necesita 11 pistas y 6 jingles, unos 15 minutos de música en total. Las tonalidades son vecinas de Re mayor, así que cualquier pista puede pasar a otra sin chocar.

| Pista | Cuándo suena | Tempo, compás y tono | Instrumentos | Loop |
| --- | --- | --- | --- | --- |
| Aguas Tibias (menú) | Pantalla de inicio. En Web arranca después del primer clic, porque el navegador no deja sonar audio antes | 88, 3/4, Re mayor | Guitarra, flauta y las tres notas del sol que nace escondidas en la marimba | 1:00 |
| Parque, mañana | La mañana dorada, el primer cuarto del día | 96, 6/8, Sol mayor | Flauta, guitarra y pájaros | 1:30 |
| Parque, día | El día, con luz neutra | 104, 4/4, Re mayor | Onda cuadrada, marimba y bajo | 2:00 |
| Parque, tarde | La tarde naranja | 92, 3/4, La mayor | Acordeón y guitarra en vals | 1:30 |
| Parque, noche | La noche azul, hasta dormir | 72, 3/4, Si menor | Caja de música, colchón suave y grillos | 1:30 |
| Bosque | Al explorar el bosque | 96, 4/4, Mi menor | Flauta, guitarra pulsada y cascabel | 1:30 |
| Selva | Al explorar la selva | 100, 4/4, Re mayor | Marimba, percusión de madera y flauta | 1:30 |
| Rescate | Desde que aparece un animal en problemas hasta soltarlo | 108, 4/4, La menor | Guitarra pulsada y un motivo que sube; tensión suave | 0:45 |
| Tema de Rosa | Misiones y escenas con Rosa | 84, 3/4, Re mayor | Guitarra sola | 1:00 |
| Tito | Escenas cómicas de Tito: el bulto, el regateo | 120, 2/4, Sol mayor | Acordeón y bajo saltarín | 0:30 |
| Reserva Aurora (final) | Final y créditos | 92, 3/4, Re mayor | Todos los instrumentos | 2:00 |

**Jingles** (de 2 a 6 segundos, sin loop): subir de nivel, misión cumplida, nace una cría, rescate logrado, dormir (una canción de cuna corta antes del resumen del día) y el destello al revés.

## Música que reacciona al juego

La música del parque se arma en capas que suenan juntas y al mismo tiempo, y el juego sube o baja cada capa según el nivel, la hora, la estación y lo que esté haciendo el jugador. Así el parque se escucha cada vez más lleno a medida que crece.

### Capas por nivel del parque

| Capa | 1 Refugio | 2 Santuario | 3 Parque | 4 Parque popular | 5 Reserva |
| --- | --- | --- | --- | --- | --- |
| Guitarra | ✓ | ✓ | ✓ | ✓ | ✓ |
| Melodía | ✓ | ✓ | ✓ | ✓ | ✓ |
| Bajo |  | ✓ | ✓ | ✓ | ✓ |
| Marimba |  |  | ✓ | ✓ | ✓ |
| Percusión suave |  |  |  | ✓ | ✓ |
| Contracanto de flauta o acordeón |  |  |  |  | ✓ |

La capa nueva entra la mañana después de subir de nivel, con un fundido de 8 segundos, justo después del jingle de nivel. La marimba, la percusión y el contracanto solo están en la pista del día: esa primera vez entran con el mismo fundido cuando empieza esa pista.

### Otros cambios

- **Hora del día:** cada momento tiene su pista. El cambio espera el final del compás y cruza las dos pistas en 4 segundos.
- **Estación:** cambia el instrumento de la melodía: flauta en primavera, onda cuadrada brillante en verano, acordeón en otoño y campanitas en invierno, con un viento suave de fondo.
- **Modo edición:** se apagan la melodía y la percusión y queda un colchón tranquilo para pensar. Al salir, vuelven en 2 segundos.
- **Vista de gestión:** la música baja un poco, como si el parque se escuchara desde lejos.
- **Rescate:** la pista de rescate entra al ver al animal. Al soltarlo, cierra con el jingle de rescate logrado y vuelve la pista de la zona.
- **Escenas:** cada escena trae su tema y devuelve la música del lugar al terminar.
- **Remates de comedia:** los motivos cortos suenan encima y bajan la música a la mitad durante 2 segundos, para que se escuche el chiste.

### Cómo se programa en Unity

- Un **MusicManager** escucha los eventos del juego (nivel, hora, estación, modo y escena), igual que el resto de los sistemas, y cada pista vive en un ScriptableObject con su tempo, su compás y sus capas.
- Cada capa es un AudioSource con un clip del mismo largo. Todas parten con **PlayScheduled** en el mismo instante, así que nunca se desfasan, y los cambios de pista se programan para el comienzo del compás siguiente.
- Todas las capas van al grupo Música del **AudioMixer**, que es el que mueve el volumen de Opciones. El volumen de cada capa se cambia en su AudioSource.
- **En la versión Web** el mezclador solo permite cambiar el volumen de los grupos, por eso el diseño no depende de filtros ni efectos: todo se logra subiendo y bajando capas. Además, en Web un loop puede sonar con un salto en el punto de unión, así que hay que probar cada loop en esa versión ([Unity: audio en Web](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/develop/audio)).
- **Lo que se midió en la Web** (22 de diciembre, en Edge): el salto era silencio de relleno, de hasta 23 milésimas de segundo por vuelta, porque la Web comprime en bloques de 1.024 muestras. Por eso cada loop mide un número entero de bloques, lo que mueve su final a lo más 12 milésimas. Medido de nuevo el 23 de diciembre: el largo ya calza justo, pero la Web silencia los primeros 10 ms de cada clip y corta el ataque de la primera nota en cada vuelta. Para quitarlo (semana 12), cada vuelta tendría que partir con otra fuente de audio y un trozo previo de la pista.

## Momentos musicales de la historia

La música sigue el misterio con una pista sonora: cada vez que aparece una pista de la Reserva Aurora, una caja de música toca las tres notas del sol que nace. El jugador aprende a reconocerlas sin que nadie se lo explique, y en el final entiende de dónde venían.

**Regla del respiro:** en la línea más emotiva de cada escena no suena ningún remate de comedia y la música baja o calla. El chiste llega después, para soltar la emoción, nunca encima de ella.

| Escena | Qué suena | Detalle |
| --- | --- | --- |
| Veinte años antes | Primera mitad del tema de Aurora, en caja de música | Se corta sin resolver justo cuando se cierra el candado. Dos segundos de silencio antes del aviso |
| La llegada | Viento, y el motivo de Bandida cuando roba el sándwich | La pista de la mañana entra cuando Rosa invita al bosque |
| Misión 1 | Bosque, rescate y jingle de rescate logrado | Al volver, el parque suena solo con guitarra y melodía: es el nivel 1 |
| Pistas del misterio | Las tres notas del sol que nace en caja de música | La etiqueta «A», la placa «R. A.», las fichas, las dos entradas sin cortar, la foto de la cabaña y la libreta |
| Misión 3, el invernadero | El tema de Aurora lejano, con eco, como si viniera del pasado | Se apaga cuando Rosa ve el vapor |
| Misión 4, el valle tibio | La pista de la selva nace desde el silencio y el vapor | Primera vez que suena la selva |
| Misión 6, la niebla | Solo viento y un colchón suave | La flauta de Ana duda al llegar y suena segura cuando termina de curar |
| La crisis | El parque pierde su capa de melodía los tres días que Rosa no está | En el invernadero suena el tema de Aurora en guitarra sola y lenta; el motivo de Bandida rompe la tensión cuando le roba el pan |
| El final | Al amanecer, solo pájaros mientras Rosa cuenta la verdad | La carta de Aurora repite la caja de música del prólogo y se corta en el mismo lugar. Cuando giras la llave entra el tema completo, y cuando se abre la reja resuelve en Re por primera vez |
| Después del final | Remates de Tito, Ana, Bandida y el guacamayo | Llegan cuando el tema ya terminó, nunca encima |
| Escenas de 2 corazones | El motivo del personaje y una pista liviana | Comedia: los remates suenan con todo |
| Escenas de 5 corazones | Un solo instrumento y silencio en la frase clave | Tito con acordeón suave, Ana con flauta y Rosa con el tema de su mamá y el suyo juntos |
| Primer animal al revés | Destello al revés y la pista de Tito | Toda la escena es comedia |

## Efectos de sonido

Cada acción tiene un sonido corto y suave, como pide la guía de estilo. Los efectos chiptune se hacen con código (`Rescue Ranch > Generar sonidos`), y los ambientes se pueden grabar con el teléfono en el sur (lluvia, río, pájaros) y bajarles la calidad para que calcen con el resto.

| Sistema | Sonidos |
| --- | --- |
| Personaje | Pasos en pasto, tierra, piedra, madera y agua baja; recoger algo; abrir la mochila |
| Animales | Un sonido por especie y uno por estado: corazón al estar feliz, suspiro triste, estornudo de enfermo, ñam al comer y ronquido al dormir. El tapir silba de verdad, y el okapi no se oye: se comunica con sonidos demasiado graves, así que solo aparece un globito con «…» |
| Cuidado | Llenar comedero y bebedero, la pala (con un «plop» cómico), curar y jugar |
| Modo edición | Tomar un objeto (pop), colocarlo (rebote suave), rotar (clic), quitar (puf), pintar camino y agua, «no se puede» (un golpecito sordo) y deshacer, que suena como una cinta rebobinando |
| Visitantes | Murmullo que crece con la cantidad de gente, caja registradora al pagar la entrada, compras, risas y el clic de la cámara frente a un animal al revés |
| Mundo | Viento, pájaros distintos por momento del día, grillos de noche, el arroyo y el vapor de las termas |
| Interfaz | Paneles de papel, páginas del diario, llegada de una carta, teclitas al escribir un nombre, monedas que suman y restan |
| Voces | No hay actores de voz: al hablar, cada vecino suena con pitidos de su propio tono. Rosa en tono medio y firme, Ana alto y suave, y Tito rápido, porque habla mucho |
| Remates de comedia | Motivo de Bandida, bostezo de {Placa}, cacareo de la Colorada con el toc-toc de Ana, acordeón de Tito, el guacamayo gritando «¡BANDIDA!» y el destello al revés |

**Accesibilidad:** los sonidos que cuentan algo (un animal enfermo, una carta, un remate) tienen también un ícono o un globito, para jugar sin audio.

## Producción

La música se escribe como partituras en texto y la toca LMMS, gratis y de código abierto, con el SoundFont GeneralUser GS para los instrumentos acústicos (decisión 21). Reemplaza a BeepBox y jsfxr. Los efectos se generan con código. Cómo escribir una partitura, tocarla y retocarla en LMMS está en `herramientas/musica/LEEME.md`.

1. **Partitura:** `herramientas/musica/partituras/`, con el tempo, los acordes y las notas de cada capa. Los controles revisan el tono, el registro y los choques.
2. **LMMS:** un menú de Unity escribe el proyecto, lo toca y lo mezcla. Lo que se guarda a mano en `lmms/final/` gana siempre.
3. **Oídos:** cada pista se mide sola (volumen, pico, largo, unión, notas y melodía tapada) y deja su espectrograma en `Logs/musica/`.
4. **Escucha:** las notas van en `docs/musica-escucha.md`. Se rehace lo que tenga menos de 9, con la rúbrica de `docs/calidad.md`.

**Estado al 23 de diciembre:** las 26 partituras están tocadas en LMMS y pasan los controles. `Sonido/MusicManager` ya las usa en el parque. Hoy solo se oyen en la sala de música las pistas del bosque, la selva y el rescate, los motivos de los personajes, la vista de gestión y las pistas de Rosa y de Tito: se conectan cuando exista cada pantalla.

### Formato y peso

- **Exportar:** cada capa sale de LMMS, se corta al largo exacto y queda en OGG en `Audio/Musica/Final`. Unity la comprime en Vorbis para Android y PC, y en AAC para la Web ([Unity: audio en Web](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/develop/audio)).
- **Peso:** la meta es unos 25 MB de audio en total. Para no pasarse, las capas de bajo y percusión van en mono, los loops duran de 1 a 2 minutos y solo la pista de día del parque usa las 6 capas completas; las otras horas usan 3.
- **Volúmenes:** las opciones tienen controles separados para música, efectos y ambiente. Por defecto, la música queda más baja que los efectos, porque se escucha horas seguidas.

### Calendario dentro del plan de 13 semanas

| Semana | Audio |
| --- | --- |
| 3 · 21 a 27 dic | MusicManager con capas y cambio por hora del día, usando los bocetos |
| 5 · 4 a 10 ene | Pistas del bosque y de rescate, y jingle de rescate logrado |
| 6 y 7 · 11 a 24 ene | Motivos de los personajes y sonidos de los animales del bosque |
| 8 · 25 a 31 ene | Cambios de instrumento por estación |
| 9 y 10 · 1 a 14 feb | Pista de la selva y sonidos de sus animales |
| 11 · 15 a 21 feb | Tema de Aurora completo para el final y los créditos |
| 12 · 22 a 28 feb | Mezcla, loops, volúmenes y pruebas en la versión Web (el plan ya reserva esta semana para el audio) |
