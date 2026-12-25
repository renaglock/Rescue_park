# Lecciones aprendidas

Son reglas que salieron de errores o de tiempo perdido. Léelas antes de empezar a trabajar.

Cada vez que algo falle o cueste más de un intento, agrega o corrige una línea aquí, en el mismo commit de la tarea: qué pasó y la regla para que no se repita. Si una lección deja de servir, bórrala. Que cada lección quepa en una o dos líneas.

## Unity en modo batch

- (19 dic) Sin Unity Hub abierto, el modo batch termina con el código 198 ("No valid Unity Editor license found"). Antes de la primera compilación, revisa que Unity Hub esté corriendo. Si no lo está, ábrelo y espera a que cargue la sesión.
- (19 dic) Una corrida fallida puede dejar `Temp/UnityLockfile` aunque no haya ningún Unity abierto. Antes de borrarlo, confirma con `tasklist` que no hay un proceso `Unity.exe`.
- (19 dic) Los `.meta` los crea Unity al importar. Después de crear archivos dentro de `Assets`, corre el modo batch antes del commit.

## C# en Unity

- (19 dic) `Assets/csc.rsp` con `-warnaserror+` hace que las advertencias de nuestros assemblies sean errores (no toca los paquetes). Probado: una variable sin usar hace fallar el modo batch con código 1.
- (19 dic) El formato se aplica con `dotnet format whitespace Rescue_park/Assets/_Proyecto --folder`, sin abrir Unity ni usar los `.csproj`. Revisa con `git diff -w` que solo cambie formato.

- (19 dic, tanda 3) `dotnet format whitespace` reescribe los finales de línea de todos los `.cs`, y `git status` los marca como cambiados aunque `git diff` no muestre nada. Agrega al commit solo los archivos de la tarea, nunca `git add -A`.
- (19 dic) Si un campo falta en el JSON, `JsonUtility` le deja su valor inicial. Un campo de versión tiene que partir en 0 para poder detectar partidas sin versión.
- (19 dic) El namespace `RescueRanch.Editor` tapa a la clase `UnityEditor.Editor`. El código de editor usa `RescueRanch.EditorTools`.
- (19 dic) Git no guarda carpetas vacías: llevan un `.gitkeep`.
- (19 dic, tanda 3) Quien trabaja hoy sale de lo que se pagó en la mañana, no de los contratados: si no, quien se contrata después del pago trabaja gratis ese día (lo encontró la revisión).
- (19 dic, tanda 3) Un método público que recibe una casilla revisa primero que esté dentro de la grilla: `ParkGrid.IsOpen(-1, -1)` daba true porque solo comparaba con el ancho y el alto.
- (19 dic, tanda 3) Una zona de "6 recintos" se arma con los que necesitan algo (con animales o con heces), no con todos los ids: un recinto vacío ocupaba cupo.
- (20 dic) Una regla nueva de `Validate` cambia también lo que se quita al cargar una partida vieja. Si algo no se puede quitar (la clínica), la carga lo cambia de lugar en vez de borrarlo (lo encontró la revisión).
- (20 dic) Si una acción del editor hace varios cambios en la grilla (la entrada decorada quita caminos y se coloca), los eventos se publican al final, con la grilla ya completa: si no, quien escucha ve un parque que nunca existió, por ejemplo sin entrada (lo encontró la revisión).

## Pruebas

- (19 dic) Una prueba de estrés al azar casi nunca llega a los casos raros (mover un recinto con cosas adentro, puentes sobre agua): costó 4 intentos notarlo. Dirige parte de las acciones a esos casos y exige con un contador que hayan ocurrido.
- (19 dic) Si una acción puede no hacer nada (mover al mismo lugar), la prueba de estrés guarda la foto para deshacer solo cuando de verdad cambió algo.
- (19 dic) Una `SaveData` armada a mano en una prueba necesita `day = 1`: si no, `Restore` anota también la reparación del reloj y la cuenta de `Repairs` falla.

- (19 dic, tanda 3) NUnit usa la misma instancia de la clase para todas sus pruebas. Un campo que se llena a pedido (`_x ??= ...`) tiene que volver a `null` en el `TearDown`, o la prueba siguiente recibe ScriptableObjects ya destruidos.

- (19 dic) Cambiar el sorteo de una prueba de estrés con semilla fija cambia toda su secuencia, y lo que antes ejercitaba (mover recintos con cosas) puede dejar de pasar. Una regla nueva entra en la prueba de siempre solo como revisión; si necesita su propio sorteo, va en una prueba de estrés aparte.

- (19 dic) `Light2D` está en el assembly `Unity.RenderPipelines.Universal.2D.Runtime`, no en `Unity.RenderPipelines.Universal.Runtime`. Antes de sumar una referencia al asmdef, mira cuál usa el de `Editor`.

- (19 dic) Dentro de una clase con una propiedad llamada igual que un enum (`Forage`), el nombre apunta a la propiedad: usa el nombre completo del enum.

- (19 dic) Los creadores de assets no sobrescriben los que existen: si agregas un campo a `CreateDefaults`, borra y vuelve a crear esos assets, o el campo queda en su valor por defecto.

- (20 dic) Al agregar un parámetro obligatorio, busca las llamadas por el nombre del método, no por el argumento que suelen repetir: una llamada a `SaveGame.Capture` pasaba sus propios empleados y no compiló.
- (20 dic) Antes de exigir un contador en la prueba de estrés de siempre, mira si el caso de verdad ocurre: con la grilla llena, nada prohibido cayó en una casilla libre dentro de un recinto en 5.000 pasos. La regla fue a su propia prueba de estrés, con recintos que no se pueden quitar para que siempre haya dónde probar. Con los regalos pasó igual: uno colocado casi nunca vuelve al inventario quitando casillas al azar, así que la mitad de los "quitar" van a un regalo colocado.

- (19 dic) Si una prueba reusa un animal de prueba con otra especie, cambia también su `speciesId`: las reglas de crías revisan que la especie sea la del animal y fallan con "La especie no es la del animal".
- (21 dic) Una prueba PlayMode que espera algo al azar (Copito que pasea) fija `Random.InitState` y también `Time.captureFramerate`: la semilla sola no basta si el azar depende de cuánto dura cada cuadro. Con 12 s y sin fijar nada, fallaba 1 vez en unas 6 corridas.
- (21 dic) Una prueba de "no cambia al cargar" tiene que comprobar que sin el arreglo sí cambiaría: el día 1 trae siempre los mismos visitantes y la primera versión pasaba sin probar nada.
- (21 dic) La simulación del jugador típico copia lo que regala la partida nueva (`NewGameData`) y no pasa del aforo al anticipar visitantes: si no, cobró el camino inicial y contrató un conserje de más. Una prueba de "se paga" comprueba el resultado completo (el borde pavimentado), no solo que el total sea mayor que 0.
- (21 dic) Una imagen de prueba sin píxeles transparentes se importa sin canal alfa (RGB24), aunque no esté comprimida. Para probar "sin compresión", la imagen lleva transparencia, como un sprite real.

## Lo que se ve

- (20 dic) La Pixel Perfect Camera recorta `camera.pixelRect` con el tamaño anterior: para medir la pantalla, usa el `targetTexture` o `Screen`, nunca `camera.pixelWidth`, o el recorte se retroalimenta (la captura móvil salía a escala 1 con franjas).
- (20 dic) La Pixel Perfect Camera dibuja mal con una resolución de referencia impar: `PixelFit` la redondea a par (lo encontró la revisión).
- (20 dic) Sin un tema, la raíz de un `UIDocument` mide 0 de alto y no se dibuja nada; el tema del juego la estira. En las capturas, la UI se mezcla en lineal con alfa premultiplicado, y lo confirma una prueba con un panel blanco al 50 %.
- (20 dic) El tema por defecto de UI Toolkit no corta las líneas: sin `.unity-text-element { white-space: normal; }` los textos largos se salen de las tarjetas. Solo se notó en las capturas.
- (20 dic) `rootVisualElement` de un `UIDocument` es null hasta su `OnEnable`. Un controlador con `DefaultExecutionOrder` negativo que conecta la UI en `Awake` falla: la UI se conecta en `Start`.
- (20 dic) Abrir una escena nueva desde un script de editor descarga los assets que nada usa, y una referencia cargada antes queda vacía sin error (el menú quedó sin su `PanelSettings`). Carga los assets después de `NewScene`.
- (20 dic) En modo batch cada cuadro de una captura dura unos 0,3 s: lo que dura menos que eso (el polvo) nace y se apaga en el mismo cuadro y no sale en la foto. Para capturar algo animado, fija `Time.captureFramerate = 60` mientras se toma.
- (20 dic) Una prueba que espera "N cuadros" no sirve en modo batch, donde los cuadros pasan sin esperar a la pantalla: espera por tiempo real (`Time.realtimeSinceStartup`).
- (20 dic) Leer una tecla directo (`Keyboard.current.escapeKey`) se salta los mapas de Input Actions: Escape salía del modo edición y además mandaba al menú. Las teclas del juego van siempre por una acción de su mapa.
- (20 dic) Una prueba de tiempo con un solo intento falla de vez en cuando con la máquina ocupada (44 ms donde lo normal es 3). Se toma la mejor de 3 corridas.
- (20 dic) La build final compila sin `DEVELOPMENT_BUILD`: un campo serializado que solo se lee dentro del `#if` da la advertencia CS0414, que aquí es error. Las builds de prueba también se corren, no basta con el Editor.

## Herramientas

- (19 dic) Un script de Python con muchas ediciones que se corta en la segunda deja el código a medias y no se puede volver a correr igual. Antes de escribir, comprueba que todos los textos a reemplazar existan; o haz un script por archivo.
- (19 dic) En Git Bash los `heredoc` con caracteres como `·` pueden llegar mal a Python: usa la herramienta Edit para esas líneas.
- (19 dic) Si un script de edición y el `git commit` van en líneas separadas del mismo comando, el commit corre aunque el script falle. Encadena con `&&` o haz el commit en otra llamada.
- (20 dic) Un reemplazo de texto en un `.uss` cambió también `.movil .aviso` porque contenía `.aviso {`, y partió la regla del móvil en dos: el aviso quedó en la posición del móvil también en PC. Antes de reemplazar, comprueba que el texto aparezca una sola vez (`count == 1`), no solo que exista.
- (20 dic) Python en Windows escribe `\r\n` si abres el archivo sin `newline=''`: `dotnet format` lo marca como error de fin de línea.
- (20 dic) Unity no tiene una API pública para crear un `AudioMixer`: se arma por reflexión con `AudioMixerController` (ver `SoundGenerator`). `AddGroupToCurrentView` falla en un mezclador recién creado; no hace falta.
- (20 dic) Construir la build reescribe `ProjectSettings.asset` y la configuración de URP con valores por defecto. No se suben: se descartan con `git checkout` después de cada build.
- (19 dic) La revisión de formato marcó en `DayCycleTests` un inicializador viejo de un commit que no revisó ese archivo. Revisa todos los `.cs` del commit (`git diff --ignore-cr-at-eol --name-only`) y arregla con el mismo comando sin `--verify-no-changes`, solo en ese archivo.
- (21 dic) Un borde de 1 px hecho estirando un cuadrado queda corrido un píxel y se come las esquinas. Las líneas del modo edición son tiles con su línea dibujada (`borde_1` a `borde_15`) en un Tilemap: siempre calzan con la grilla.
- (21 dic) Dibujar en un script que solo acepta caracteres de la paleta evita los colores de afuera, pero no los defectos de lectura: 29 de 44 sprites que se veían "bien" en la lámina no llegaban a 9. Lo que más falla a 16×16: marcos gruesos, tramas en superficies chicas y contornos más claros que el relleno. La lámina se mira a tamaño real y sobre pasto antes de pedir la revisión.
- (21 dic) Lo más delicado del catálogo (el puente, el camino de piedra y la entrada) no salía en ninguna captura, y ahí estaba el error más visible. La lista de capturas se arma mirando qué es nuevo, no qué es fácil de colocar.
- (21 dic) Una vista que redibuja un objeto con `Hide` y `Show` pierde lo que otro evento le agregó (las heces del recinto). Redibujar tiene que reponer todo.
- (21 dic) Exportar directo sobre el archivo bueno y revisarlo después es tarde: si sale mal, ya se perdió. Se exporta a una carpeta temporal, se revisa y recién ahí se copia.
- (21 dic) Un programa externo que se corre desde las pruebas usa la configuración del usuario (recientes, carpeta por defecto). Se le da una carpeta de datos propia, con la variable `APPDATA` del proceso.
- (21 dic) Godot corta los decimales al pasar un color a 8 bits: en la paleta para Pixelorama cada valor va un cuarto de paso más arriba, o 47 se pinta como 46.
- (21 dic) Un archivo que se escribe a mano (partituras, patrones) necesita un lector que rechace todo lo que no entiende: un nombre de capa mal escrito o una coma decimal pasaban callados y la música salía incompleta.
- (21 dic) Los controles de una partitura no oyen que una melodía ya existe. Una revisión con oído de músico, aparte de las pruebas, encontró dos temas que sonaban a canciones conocidas.
- (21 dic) Un control que no pudo medir tiene que decir «sin medir», nunca «100 %». El de las notas daba perfecto en 22 pistas que no miraba, y nadie lo habría notado: se descubrió callando capas a propósito. Cada control nuevo se prueba con el defecto puesto.
- (21 dic) Un umbral comparado con toda la pista esconde lo local: un corte en la unión del loop era más chico que un ataque de guitarra. Se compara con los 50 ms de alrededor, que es lo que el oído compara.
- (21 dic) Varios archivos que valen juntos (las capas de una pista) se escriben en una carpeta temporal y se copian al final. Y se usan solo si están todos.
- (22 dic) Un clip hecho con `AudioClip.Create` no revive después de `UnloadAudioData`: dice que está cargado y no suena. Las pruebas que sueltan y vuelven a pedir una pista usan los clips del proyecto.
- (22 dic) `Object.Destroy` en un `TearDown` espera al final del cuadro: la prueba siguiente encontró un `AudioListener` que estaba por irse, no creó el suyo y midió silencio. En las pruebas, `DestroyImmediate`.
- (22 dic) Una prueba que falla «a veces» se repite sola varias veces antes de culpar al azar. Las del MusicManager fallaban siempre al correrlas sin las demás.
- (22 dic) Buscar archivos con `*.mmp*` también trae las copias `.bak`, y una sola que no se puede leer detenía todo el render. Se filtra por la extensión exacta, y un archivo dañado se nombra y se salta.

- (23 dic) Unity Hub puede ser el de la Microsoft Store: no tiene `.exe` a la vista. Se abre con `Start-Process "shell:AppsFolder\UnityTechnologies.UnityHub_2vrhnee42bhxm!UnityHub"`.
- (23 dic) En modo batch la Game view no tiene foco y el teclado simulado no llega al juego: las pruebas de controles usan un `Gamepad` simulado y revisan aparte que las teclas estén en su acción.
- (23 dic) Un botón de UI Toolkit que se puede enfocar también responde al mando: el botón que avanza el diálogo podía pulsar «Saltar». Donde el mando tiene su propia acción, el botón va con `focusable="false"`.
- (23 dic) Un fondo se prueba con `PixelFit.For` sobre una lista de pantallas (16:9, 16:10, 21:9 y 4:3), no con un tamaño escrito a mano: en 16:10 se veía bajo el suelo y la prueba pasaba.
- (23 dic) Un dibujo de 32 px achicado a 16 pierde el contorno y los letreros. Los objetos simples salen bien achicados por código; los árboles y los edificios se dibujan de nuevo al tamaño del ícono.
- (23 dic) Las plantas se miran sobre el suelo de su mapa, no sobre un fondo cualquiera: el helecho tenía hojas del mismo verde que el pasto del bosque y solo se notó en la lámina del mapa armado.
- (23 dic) Que una build termine sin errores no dice que funcione: la Web salió «bien» y sin ningún texto. Addressables arma los textos para la plataforma activa del editor, así que en modo batch va `-buildTarget WebGL`. Toda build se abre y se mira antes de darla por buena.
- (23 dic) Una build Web cambia sola los `.meta` de la música (pasa a AAC), los ajustes de URP y `ProjectSettings`. Además Unity se queda en esa plataforma: después se abre una vez con `-buildTarget Win64` y lo demás se devuelve con git antes del commit.
- (23 dic) Este PC tiene 16 GB: una build Web junto con el navegador y el juego abierto en una pestaña lo deja sin memoria, y se corta. Se arma sola, con lo demás cerrado.

- (23 dic) Cuando la partida empieza a vivir en más de una escena, todo lo que detiene el reloj tiene que soltarlo al salir: el modo edición abierto en pleno fundido lo dejaba parado en el bosque.
- (23 dic) Al agregar un `ArtLibrary.Get` de una hoja nueva, primero `Generar arte` y después armar las escenas: al revés, el armador falla porque la hoja no existe.

## Lo que funcionó (repetirlo)

- (19 dic) Pruebas primero, código después, y un commit por tarea con todo en verde. Ninguna tarea de la primera tanda se trabó.
- (19 dic) La prueba de estrés con semilla fija encuentra errores del editor sin que nadie mire. Cada regla nueva del editor entra también en ella.
- (19 dic) Una prueba PlayMode carga una escena sin ponerla en Build Settings con `EditorSceneManager.LoadSceneAsyncInPlayMode` (dentro de `#if UNITY_EDITOR`), y así no se toca `ProjectSettings`.
- (19 dic) Si la tarea siguiente se adelanta mientras se espera otra cosa, sus archivos van fuera de `Assets` (en el scratchpad) hasta cerrar la tarea actual, para que su compilación y su commit no se mezclen.

## Tamaño de una tanda

- (19 dic) Primera tanda: 9 tareas de lógica en unos 30 minutos, con el 34 % del uso del plan.
- **Una prueba de pantalla tiene que exigir que la pantalla se vea** (24 dic): la de lectura pasaba con el documento escondido y con un solo animal. Pide un texto que tiene que aparecer y usa los datos más largos de verdad.
- **Una fuente se prueba dibujada, no por su lista de letras** (24 dic): Departure Mono (`.otf`) importa sin errores y sale en blanco en UI Toolkit. Las `.ttf` funcionan.
- **El mouse y los toques simulados tampoco llegan en modo batch** (24 dic), igual que el teclado. `Tests/PlayMode/InputWithoutFocus` los deja pasar mientras dura la prueba.
- **Una ventana que usa `Focus()` deja que el mando llegue a los botones de atrás** (24 dic): los botones del HUD van con `focusable="false"`, y la ventana que se esconde suelta el foco.
- **Una regla que evita algo malo necesita una prueba de que lo bueno sigue pasando** (24 dic): los animales no se amontonaban porque casi no se movían.
- **Un arreglo de un píxel en un dibujo se prueba en todos sus cuadros** (24 dic): borrar un píxel en uno solo hace temblar la animación. Se corrige en el script que dibuja, no en la hoja.
- **Lo que se deduce al cargar se prueba guardando a la mitad** (24 dic): la guía del primer día repetía diálogos al continuar, y la prueba no lo veía porque guardaba antes de que pasara nada.
- **Quien abre un diálogo solo mira todo lo que puede estar abierto** (24 dic): Rosa hablaba encima de la ficha de un animal y dejaba los controles trabados. Una ventana nueva se agrega a esa lista.
- **Si algo que pasaba siempre ahora puede pasar tarde, se revisa el reparto del día** (24 dic): al abrir el parque a media tarde, los visitantes «ya habían venido».
- **Al cambiar qué significa un color de la paleta, se buscan sus usos también en los scripts que dibujan** (24 dic): las hojas estaban corregidas, pero al volver a generar la tortuga regresaba el color viejo.
- **Las pruebas con animales que pasean apartan a los demás** (24 dic): elegir «el más cercano» dependía del azar y la prueba fallaba de vez en cuando.
- **Si una prueba depende del sorteo del día, se prueban todos los lugares posibles** (24 dic): un matorral tapaba la basura de un rescate y la prueba solo lo veía si ese día tocaba ahí.
- **Un límite que falla no se sube: se busca qué lo pasa** (24 dic): lo que tapaba al jugador eran los matorrales, que no se transparentaban.
- **Una mancha grande se dibuja entera desde el mapa, no con piezas de 16 px** (24 dic): así la laguna y el sendero tienen orillas curvas (`dibujar/bosque.py`).
- **Todo lo que el modo edición tapa o quita se guarda aparte, no se borra** (24 dic): la basura debajo de un objeto no volvía al deshacer. Cada cosa nueva que viva en la grilla lleva su prueba de deshacer.
- **Una prueba no busca nada en la pantalla justo después de una captura** (24 dic): la captura del teléfono cambia el tamaño y los controles, y tardan unos cuadros en volver. `Captures.Take` ahora espera a que vuelvan.
- **`Armar escenas del juego` no arma las de prueba** (24 dic): si cambia un armador compartido, corre también `Armar escena de prueba`, o las pruebas usan una escena vieja.
- **Una regla de paso se prueba con el jugador caminando contra ella** (24 dic): los recintos tenían cerca dibujada, reglas y pruebas, pero ninguna prueba caminaba hacia ella, y se atravesaban desde el primer día.
- **Un sonido nuevo se revisa junto con los que ya suenan en ese momento** (24 dic): quitar un objeto pagado hacía sonar el «puf» y la moneda a la vez, porque la devolución también avisa. Cada acción suena desde un solo lugar.
- **Las builds Web y Android van de a una, en primer plano y sin nada pesado abierto** (24 y 25 dic): lo que pide memoria es el enlace final. Con 7 GB libres y otras cosas corriendo se cortó dos veces; con 7,5 GB y nada más, terminó (en el peor momento quedaban 1,3 GB).
- **Una build Web se prueba guardando y recargando la página, no solo abriéndola** (25 dic): cargaba bien, pero la partida nunca llegaba al navegador. Además, la carpeta de guardado de Unity en la Web cambia con la URL.
- **`rescate.py` y `visitantes.py` con un argumento solo muestran la vista previa** (25 dic): para escribir las hojas se corren sin argumentos, y después `Generar arte`.
- **Nada queda sin commit solo en una carpeta temporal** (25 dic): las tareas 4 y 5 estuvieron una hora fuera del repo mientras se hacía otra, y el usuario creyó que se habían perdido. Cada tarea se cierra con su commit antes de seguir. Si hay que apartar algo, se avisa la ruta y se copia a una carpeta durable.
- **Los datos que salen de una tabla los pone al día el armador que la lee** (25 dic): las caras de los diálogos solo se escribían en 3 de los 15 assets. Ahora `Armar Localization` las actualiza todas.
- **Una piel oscura se dibuja con su propia luz** (25 dic): recolorear una cara clara deja mal los brillos, las mejillas y los labios. Cada tono lleva los suyos.
- **Al hablar, lo que baja es la mandíbula** (25 dic): si se mueve el labio de arriba, la boca parece saltar.
- **Cada parte de un retrato nace de un lugar creíble y no pesa más que la cara** (25 dic): la trenza de Rosa salía de la mejilla y era tan ancha como el cuello. El director de arte la había aprobado: ahora también se le pregunta de dónde sale cada parte.
