# Guess Who Farted VR: estado de la demo

Última actualización: 11 de diciembre de 2026 (segunda versión, tras la primera prueba de esti).

## Hecho
- Proyecto configurado para Quest 2, 3 y 3S (Android, IL2CPP, ARM64, OpenXR + Meta Quest Support, API mínima 32).
- Movimiento con las manos: código abierto de Gorilla Tag (Another-Axiom/GorillaLocomotion, MIT) en `Assets/ThirdParty/GorillaLocomotion`.
- Modelos de internet:
  - Muebles y personajes: Kenney Furniture Kit y Mini Characters (CC0).
  - Mochila: Quaternius (CC0, Poly Pizza).
  - Regla: Poly by Google (CC-BY 3.0, créditos en `Assets/ThirdParty/PolyPizza/CREDITS.txt`).
  - Carpeta: reyshapes (CC0).
  - Fuente: Lilita One (SIL OFL).
  - Los GLB se pasaron a FBX con Blender; los originales están en las carpetas `Source~`.
- Lobby: 30 s de espera y la clase empieza sola. El botón verde la empieza ya. Se ve el resultado de la última partida.
- Partida de 4 minutos. La pizarra muestra el tiempo, el % de pedos, las tareas del profe y los inocentes castigados.
- Personajes sin piernas (estilo Gorilla Tag): los alumnos llevan mochila y el profe una regla. El jugador también tiene cuerpo (torso con mochila, o de profe).
- Regla del profe:
  - Si da a quien se tiró un pedo en los últimos 15 s, ese alumno sale al pasillo 1 minuto.
  - Si castiga a 5 inocentes, despiden al profe y ganan los alumnos.
  - El profe bot sospecha por los ruidos. Si no ve quién fue, puede culpar al de al lado.
- Misión del profe: coger una carpeta física (grip), dejarla en la bandeja del ordenador y teclear las notas en el teclado (números y OK). Hay 3 carpetas más la pizarra, 6 tareas en total.
- Menú de pruebas (botón Y): los botones se pulsan con la punta del dedo derecho.
- Clase más grande (14 x 11 m, 12 pupitres, 5 alumnos bot) con las sillas bien orientadas y un pasillo detrás.
- Las escenas se generan con **Guess Who Farted > Rebuild Demo** (`Assets/GuessWhoFarted/Editor/DemoBuilder.cs`).

## Versión 4 (11-12-2026, tras probar la versión 3)
- Todo lo nuevo viene de internet con licencia libre; créditos en `Assets/ThirdParty/Sounds/CREDITS.txt`, `Assets/ThirdParty/PolyHaven/CREDITS.txt`, `Assets/ThirdParty/PolyPizza/CREDITS.txt` y las licencias de Kenney.
  - Sonidos: 14 pedos reales (Wikimedia Commons y OpenGameArt), toses, regla, spray, timbre, ventana y clics (Kenney). Están en `Resources/SoundBank.asset` (se genera con Rebuild Demo).
  - Interfaz: Kenney UI Pack (paneles y botones redondeados) y Kenney Input Prompts (teclas y botones de Quest).
  - Texturas de suelo, paredes y techo: Poly Haven (CC0).
  - Objetos: pizarra, reloj, spray, globo, libros, corcho y manzana de Poly Pizza.
- Tu personaje es un alumno con brazos que siguen tus mandos (`AvatarArms`). Tu cabeza solo se ve en el espejo del lobby (capa 11 "PlayerHead").
- Menú de pruebas, panel de la muñeca, tarjetas de ayuda y pizarra con paneles redondeados y transparentes. Los textos se dibujan encima de los paneles y usan el shader móvil de TextMesh Pro.
- Bots con IA (`BotStudent`): la presión sube despacio, se aguantan si el profe mira o está cerca, tosen para disimular y miran a los lados. Ya no se tiran pedos seguidos.
- Si te echan: ventana del pasillo a la clase y contador grande encima (`HallwayDisplay`).
- APK: `Builds/GuessWhoFarted-demo4.apk`.
- Pendiente: el fallo de los textos que dejan de verse no pasa en el editor; hay que saber cuándo pasa exactamente en las gafas.

## Versión 5 (11-12-2026)
- Tu personaje es un gorila humanizado: "Yeti" de Quaternius (CC0) recoloreado como gorila (`Assets/ThirdParty/PolyPizza/Characters/Gorilla.fbx`, se genera con `gorilla.py` de Blender). El profe es un gorila gris con pajarita.
- Brazos con Two Bone IK del paquete oficial Animation Rigging (`com.unity.animation.rigging`). Dedos: el índice sigue al gatillo y el resto al agarre (`GorillaHands`). Manos al 70 % para que no tapen.
- La cabeza solo se ve en el espejo (capa 11). El menú de pruebas va más arriba de la mano.
- Taquilla (Locker) en el menú de pruebas: 10 sombreros, 3 gafas y 4 mochilas de Poly Pizza (`PlayerCosmetics`, se guarda en PlayerPrefs). Créditos en `Assets/ThirdParty/PolyPizza/CREDITS.txt`.
- APK: `Builds/GuessWhoFarted-demo5.apk`. Instalar con el adb de Unity: `adb install -r`.

## Estado actual (versión 24, 14-12-2026)
Las versiones 6 a 24 están en el historial de git (cada commit "Demo vN" dice qué cambió). Lo principal:
- Jugador: perezoso (`Models/Sloth`), sin piernas, con movimiento GorillaLocomotion (`ThirdParty/GorillaLocomotion`, original con pocos cambios anotados en su README). Ojos a 0,5 m del suelo (v20).
- `LocomotionTester` (modo Play, sin gafas) mueve los mandos simulados: quieto, toque, andar, correr, saltar. Mide velocidad, bote y deslizamiento; con `StartAt`/`StartYaw` corre por el nivel de verdad (así se probaron los caminos del lobby).
- Lobby 36 x 34 m: zona de juegos a la izquierda, tres caminos de obstáculos con cronómetro y récord (`CourseTimer`, `CourseGate`) a la derecha. Solo se entra a clase tocando START; online, el START de uno lleva a los dos.
- Clase: alumnos y profe perezosos con IK (`SlothPuppet`), ataques de tos para disimular pedos y reacciones de los alumnos (`ClassroomReactions`, hecho en la sesión de ChatGPT), profe jugador con regla, olfatear mirando de cerca y aviso de ruidos (`NoiseIndicator`: altavoz y flecha).
- Online para 2 en la misma Wi-Fi (Netcode for GameObjects 2.11): el juego de PC (`Guess Who Farted > Build PC`) hace de anfitrión y las gafas lo buscan solas.
- Vibración de mandos en `Haptics`.
- El juego de PC se copia entero (con todas las .dll) a `E:\Descargas\GuessWhoFarted`.

## Falta
- Probar en las gafas las versiones 20 a 24 (cuerpo más corto, flecha del profe, caminos, vibración, START compartido).
- Ajustar el equilibrio de la partida tras probarla.
