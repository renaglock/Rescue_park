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

## Lo que se ve

- (20 dic) La Pixel Perfect Camera recorta `camera.pixelRect` con el tamaño anterior: para medir la pantalla, usa el `targetTexture` o `Screen`, nunca `camera.pixelWidth`, o el recorte se retroalimenta (la captura móvil salía a escala 1 con franjas).
- (20 dic) La Pixel Perfect Camera dibuja mal con una resolución de referencia impar: `PixelFit` la redondea a par (lo encontró la revisión).
- (20 dic) Sin un tema, la raíz de un `UIDocument` mide 0 de alto y no se dibuja nada; el tema del juego la estira. En las capturas, la UI se mezcla en lineal con alfa premultiplicado, y lo confirma una prueba con un panel blanco al 50 %.

## Herramientas

- (19 dic) Un script de Python con muchas ediciones que se corta en la segunda deja el código a medias y no se puede volver a correr igual. Antes de escribir, comprueba que todos los textos a reemplazar existan; o haz un script por archivo.
- (19 dic) En Git Bash los `heredoc` con caracteres como `·` pueden llegar mal a Python: usa la herramienta Edit para esas líneas.
- (19 dic) Si un script de edición y el `git commit` van en líneas separadas del mismo comando, el commit corre aunque el script falle. Encadena con `&&` o haz el commit en otra llamada.
- (19 dic) La revisión de formato marcó en `DayCycleTests` un inicializador viejo de un commit que no revisó ese archivo. Revisa todos los `.cs` del commit (`git diff --ignore-cr-at-eol --name-only`) y arregla con el mismo comando sin `--verify-no-changes`, solo en ese archivo.

## Lo que funcionó (repetirlo)

- (19 dic) Pruebas primero, código después, y un commit por tarea con todo en verde. Ninguna tarea de la primera tanda se trabó.
- (19 dic) La prueba de estrés con semilla fija encuentra errores del editor sin que nadie mire. Cada regla nueva del editor entra también en ella.
- (19 dic) Una prueba PlayMode carga una escena sin ponerla en Build Settings con `EditorSceneManager.LoadSceneAsyncInPlayMode` (dentro de `#if UNITY_EDITOR`), y así no se toca `ProjectSettings`.
- (19 dic) Si la tarea siguiente se adelanta mientras se espera otra cosa, sus archivos van fuera de `Assets` (en el scratchpad) hasta cerrar la tarea actual, para que su compilación y su commit no se mezclen.

## Tamaño de una tanda

- (19 dic) Primera tanda: 9 tareas de lógica en unos 30 minutos, con el 34 % del uso del plan.
