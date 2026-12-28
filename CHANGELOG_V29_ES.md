# Changelog — Roller Derby Unity Prototype v29

## Escenas y navegación

- Se agregó `Boot.unity` con inicialización del perfil y carga asíncrona de `MainMenu` con barra de progreso.
- Se agregó `MainMenu.unity` con interfaz generada por código y botones Jugar, Ver equipo, Store y Opciones.
- `EditorBuildSettings.asset` registra Boot, MainMenu y RollerDerbyDemo, en ese orden.
- El panel previo al partido compara los dos equipos, sus cinco tarjetas, stats y promedios; permite volver o iniciar la escena de carrera existente.
- El panel final del partido informa victoria/empate/derrota, recompensa y botón para volver al menú.

## Plantel y datos

- Se agregó `RollerDerbyDatabase.json` con 51 equipos (50 rivales + equipo propio) y 265 jugadoras (250 rivales + 15 propias).
- La estructura es independiente: `teams[]` y `players[]`; cada jugadora referencia equipo mediante `teamId`.
- Cinco propias componen el plantel inicial; diez son candidatas de sobres.
- Se añadieron tarjetas con retrato estilizado generado en runtime, rol, dorsal y estadísticas.
- Se añadieron titulares, reserva, intercambio de puesto y mejoras por ruedas.
- Los stats seleccionados se inyectan en los `SkaterStats` reales de los skaters de carrera.

## Economía y persistencia

- Se agregó perfil local persistente para ruedas, alineación, reserva, propiedad, mejoras, opciones y transacciones IAP procesadas.
- Las victorias otorgan 150 ruedas; empate/derrota no otorgan recompensa.
- Los sobres cuestan 120 ruedas y pueden entregar jugadora o recursos.
- Se añadió Unity IAP 5.4.4 y el flujo Android/Google Play con IDs de productos configurables.

## Archivos principales agregados

- `Scripts/Meta/RollerDerbyDataModels.cs`
- `Scripts/Meta/RollerDerbyGameRuntime.cs`
- `Scripts/Meta/GooglePlayIapService.cs`
- `Scripts/Meta/RollerDerbyAudioManager.cs`
- `Scripts/Menu/BootSceneController.cs`
- `Scripts/Menu/MainMenuController.cs`
- `Scripts/Menu/MenuUIFactory.cs`
- `Scripts/Menu/PlayerCardArtFactory.cs`
- `Resources/RollerDerbyDatabase.json`
- `Scenes/Boot.unity`
- `Scenes/MainMenu.unity`

## Scripts existentes modificados

- `World/RollerDerbyBootstrap.cs`: alimenta el partido con las cinco jugadoras seleccionadas y sus stats reales.
- `Core/JammerPassTracker.cs`: registra el final del partido y la recompensa.
- `UI/RollerDerbyHUD.cs`: agrega el panel final con retorno al menú.
- `Editor/RollerDerbySceneBuilder.cs`: agrega creación de escenas de inicio/menú sin eliminar la creación de la escena Demo.

## Preservación

Sin cambios en `TrackWorldLoop`, `PackAIController`, `OpponentJammerAI`, `SkaterController`, `SkaterCollisionHandler`, `DepthSorter`, cámara, instanciación/reciclado de bloques ni lógica del minimapa.

## Validación y límites conocidos

- JSON validado: 51 equipos, 265 jugadoras, IDs únicos, 50 rosters rivales de cinco integrantes y referencias `teamId` válidas.
- 29 archivos C# revisados con análisis léxico y de delimitadores; referencias de escenas/GUIDs verificadas.
- ZIPs verificados después de generarlos.
- No se pudo ejecutar Unity Editor, compilar ni hacer Play Mode en este entorno.
- Los clips de audio no estaban incluidos en el proyecto original; se deben agregar para que los toggles tengan audio que silenciar.
- Los retratos son estilizados/procedurales, no ilustraciones finales individuales.
- Las compras consumibles usan persistencia local de prototipo. Antes de publicar hace falta verificación y persistencia remotas para proteger compras tras reinstalación/cambio de dispositivo.
