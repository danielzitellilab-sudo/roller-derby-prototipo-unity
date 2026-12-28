# Roller Derby 2D — Proyecto Unity v29

Proyecto de roller derby 2D para Unity 6.0.66f2. Esta versión agrega el flujo de inicio, menú principal, gestión de plantel, tienda, economía y una base de datos editable, manteniendo la escena de carrera existente como escena del partido.

## Abrir y ejecutar

1. Abrí la carpeta `RollerDerbyUnityPrototype` desde Unity Hub con **Unity 6000.0.66f2**.
2. Esperá a que Unity Package Manager resuelva las dependencias, incluida `com.unity.purchasing` 5.4.4.
3. En `File > Build Profiles` / `Build Settings`, confirmá que las escenas estén en este orden: `Boot`, `MainMenu`, `RollerDerbyDemo`. El proyecto ya las registra así.
4. Ejecutá desde `Boot`. La pantalla muestra el progreso de carga y pasa al menú.

Las escenas `Boot` y `MainMenu` tienen sus controladores serializados; el Canvas, los paneles, las tarjetas y los botones se construyen al iniciar mediante `MenuUIFactory`. Los paneles de opciones, prepartido, equipo y tienda son overlays de `MainMenu`, no escenas separadas. `RollerDerbyDemo` es la escena de carrera original.

También se conserva el menú del editor `Tools > Roller Derby > Create Startup and Menu Scenes` para regenerar las escenas de inicio y actualizar Build Settings. `Tools > Roller Derby > Create Demo Scene` sigue disponible para recrear la escena de prueba original.

## Flujo de escenas

- **Boot:** inicializa el perfil persistente, carga la base de datos JSON y muestra una barra de progreso real de `LoadSceneAsync`.
- **MainMenu:** opciones de sonido/música, panel previo al partido, ver equipo y store.
- **Prepartido:** muestra los dos equipos separados, sus cinco tarjetas, nombres, roles, stats individuales y promedio del equipo. Permite volver o cargar la carrera.
- **Ver equipo:** presenta las cinco titulares y la reserva; se puede elegir el puesto a reemplazar, incorporar una reservista y mejorar fuerza, velocidad, agilidad o stamina con ruedas.
- **Store:** permite abrir sobres con ruedas del juego y ofrece paquetes de ruedas de Google Play.
- **RollerDerbyDemo:** carrera existente con el plantel elegido. Al terminar aparece el panel de resultado; al volver al menú se restaura `Time.timeScale`.

## Base de datos editable

Archivo: `Assets/RollerDerby/Resources/RollerDerbyDatabase.json`.

La estructura es plana e independiente:

- `teams[]`: entidades `DerbyTeamData` con `id`, `name`, `city`, `logoText`, `primaryColor`, `secondaryColor` y `description`.
- `players[]`: entidades `DerbyPlayerData` con `id`, `displayName`, `teamId`, `preferredRole`, `archetype`, `jerseyNumber`, `rosterOrder`, `portraitSeed`, `cardArtKey` y `stats` (`SkaterStats`).

Contenido inicial:

- **50 equipos rivales**, con **5 jugadoras cada uno**: 250 jugadoras rivales.
- **1 equipo propio** (`HOME_CLUB`) con **15 jugadoras propias**.
- **265 jugadoras en total** y 51 definiciones de equipo contando el equipo propio.
- `OWN001` a `OWN005` forman la alineación inicial. `OWN006` a `OWN015` son las diez jugadoras propias que pueden salir en sobres.
- En cada equipo rival, `rosterOrder` 0 es jammer, 1–3 son bloqueadoras y 4 es pivot.

El `teamId` de cada jugadora referencia un `teams[].id`. Para transferir una jugadora a otro club, cambiá su `teamId` y ajustá su `rosterOrder` si corresponde. No es necesario mover la entrada de la jugadora dentro de otro objeto de equipo: la lista `players[]` siempre permanece separada.

**Importante al editar:** mantené únicos los `id` de equipos y jugadoras, y asegurate de que cada `teamId` exista. No renombres IDs que ya estén guardados en el perfil salvo que migres también el guardado.

El perfil del jugador se guarda aparte en `Application.persistentDataPath/roller_derby_profile.json`. Ahí quedan ruedas, propiedad de jugadoras, titulares, reserva, mejoras, preferencias de audio y transacciones IAP procesadas. Por eso, cambiar el JSON de catálogo no reinicia automáticamente el progreso existente.

## Tarjetas, stats y mejoras

Las tarjetas generan retratos estilizados en runtime a partir de `portraitSeed` y el color del equipo. Los logos de equipo se representan inicialmente como una insignia con `logoText` y los colores del equipo; todavía no son 265 ilustraciones PNG ni escudos dibujados a mano. `cardArtKey` queda disponible como identificador de arte para una futura sustitución por sprites finales.

Los valores de `stats` no son solamente decorativos: `RollerDerbyBootstrap` toma los cinco perfiles del plantel seleccionado y entrega sus `SkaterStats` reales a los skaters que participan de la carrera. Velocidad máxima/crucero, aceleración, frenado, dirección, profundidad, fuerza, balance, masa, resistencia al retroceso, stamina, recuperación y habilidad de gesto afectan los sistemas de movimiento y contacto existentes.

Los promedios de equipo se calculan con las cinco titulares y sus mejoras activas. Mejoras disponibles:

- **Fuerza:** incrementa fuerza y balance.
- **Velocidad:** incrementa velocidad máxima y crucero.
- **Agilidad:** incrementa velocidad de profundidad y aceleración de dirección.
- **Stamina:** incrementa stamina máxima.

El costo comienza en 75 ruedas y aumenta 40 por nivel; el límite es nivel 10 por atributo y jugadora.

## Economía inicial

- El perfil nuevo empieza con **500 ruedas**.
- Ganar un partido otorga **150 ruedas**. Empate o derrota no otorgan recompensa.
- Un sobre cuesta **120 ruedas**.
- Mientras queden jugadoras propias sin desbloquear, un sobre tiene 42% de probabilidad de entregar una jugadora y 58% de entregar entre 35 y 110 ruedas. Las jugadoras obtenidas van directamente a la reserva. Cuando se consiguen las diez, los sobres entregan recursos.

Los precios, recompensas y probabilidades están centralizados en `RollerDerbyGameRuntime` para poder balancearlos después.

## Opciones de sonido y música

Las preferencias se guardan y se aplican a dos canales separados (`RollerDerbyAudioManager`). El proyecto que recibí no contenía clips de música ni efectos de audio, así que los toggles y el mute están preparados, pero no habrá sonido audible hasta agregar clips y conectarlos con `PlayMusic` / `PlaySfx`.

## Google Play Billing / Unity IAP

Se agregó `com.unity.purchasing` 5.4.4 y un servicio nativo para Android. Los IDs definidos en `GooglePlayIapService` son consumibles:

- `rollerderby_wheels_500` → 500 ruedas.
- `rollerderby_wheels_1500` → 1500 ruedas.
- `rollerderby_wheels_4000` → 4000 ruedas.

Para habilitarlos:

1. Creá esos tres productos con los mismos IDs en Google Play Console y configurálos como consumibles, con sus precios reales.
2. En Unity, activá In-App Purchasing y configurá el proyecto/clave de licencia de Google Play donde corresponda.
3. Subí una build a una pista de prueba interna y probá desde una instalación descargada de Google Play. El Editor muestra un mensaje indicando que las compras reales sólo funcionan en Android.

Los botones muestran la cantidad de ruedas; Google Play presenta el precio localizado en su hoja de compra. Los IDs deben coincidir exactamente con Google Play Console.

**Límite de producción:** esta implementación de prototipo persiste las ruedas y los IDs de transacción en el almacenamiento local. Antes de publicar para usuarios reales, hay que añadir verificación remota de recibos y persistencia de compras consumibles en un backend/cuenta en la nube. El guardado local por sí solo no permite recuperar con seguridad las ruedas compradas tras reinstalar o cambiar de dispositivo.

## Qué se preservó de la carrera

No se modificaron los controladores de pista modular, reciclado de bloques, IA del pack, IA de jammer rival, física de skaters ni sincronización/proyección del minimapa. Los cambios sobre los scripts existentes se limitan a:

- `RollerDerbyBootstrap`: inyecta nombre y `SkaterStats` de las cinco jugadoras del JSON.
- `JammerPassTracker`: registra el resultado y la recompensa al terminar.
- `RollerDerbyHUD`: añade el panel final y el botón para volver al menú; el código existente de minimapa se conserva.
- `RollerDerbySceneBuilder`: agrega el comando para crear/regenerar Boot y MainMenu, conservando la creación de Demo.

## Controles de carrera

Se conservan los controles existentes del prototipo: `W/S` o flechas arriba/abajo para profundidad, `Space` o flecha derecha para acelerar, `Left Shift` o flecha izquierda para frenar, `G` para gesto y `Tab` para transferir la jammer. En móvil se mantienen joystick y botones táctiles.

## Validación de esta entrega

Se verificaron estáticamente el JSON (51 equipos, 265 jugadoras, IDs únicos y referencias `teamId` válidas), los GUIDs y referencias de escenas, los 29 archivos C# por balance léxico de llaves/paréntesis/corchetes y la integridad estructural de los ZIP. No se ejecutó Unity Editor, compilación ni Play Mode en este entorno; por eso la resolución final de paquetes y la prueba visual/funcional deben hacerse al abrir el proyecto en Unity.
