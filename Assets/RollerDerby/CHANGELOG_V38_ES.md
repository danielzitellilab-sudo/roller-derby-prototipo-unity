# Changelog v38 — Liga

## Objetivo
Agregar un torneo en formato liga que reutiliza la escena de partido, el catálogo, el panel prepartido y el perfil guardado.

## Instalación (una sola vez)
1. Abrir el proyecto y esperar la compilación y la instalación de `com.unity.test-framework`.
2. Ejecutar `Tools > Roller Derby > Install League UI`.
3. Revisar `MainMenu.unity` y guardar la escena.

No hay escenas nuevas ni cambios en Build Profiles.

## Reglas
- 8 equipos (el propio y 7 al azar), 7 fechas, solo ida. Victoria 3, empate 1, derrota 0.
- Desempate: diferencia, pases a favor, enfrentamiento directo y sorteo fijo por temporada.
- Los demás partidos se simulan según las stats de cada equipo, más azar, al terminar el partido propio.
- Cerrar el juego durante un partido de liga es derrota 0-3. Se registra al volver a abrirlo. Si el sistema operativo cierra la app en segundo plano, también cuenta.
- Premios: 150 ruedas por victoria, como en los amistosos, y 600 / 300 / 150 para los tres primeros.
- Abandonar la liga no da premio ni queda en el historial.

Los valores se ajustan en `Scripts/League/Core/LeagueRules.cs`. `SimulatedBasePasses` (3 pases por equipo) es una estimación: conviene acercarla a los marcadores reales.

## Archivos agregados
- `Scripts/League/Core/`: reglas, fixture, tabla, simulación y temporada (`RollerDerby.League.asmdef`, sin dependencias de Unity).
- `Scripts/League/LeagueService.cs`: conexión con el catálogo y el perfil.
- `Scripts/League/UI/`: vista, controlador y filas.
- `Editor/LeagueUIBuilder.cs`: genera `Prefabs/UI/League/` y los conecta al menú.
- `Tests/EditMode/`: 17 pruebas, en `Window > General > Test Runner`.

## Archivos modificados
- `RollerDerbyDataModels.cs`: campo `league` en el perfil. Los perfiles anteriores siguen siendo válidos.
- `RollerDerbyGameRuntime.cs`: inicio de partido de liga, registro del resultado y derrota por cierre.
- `MainMenuView.cs` y `MainMenuController.cs`: acceso a la liga y prepartido compartido.
- `Packages/manifest.json`: `com.unity.test-framework` 1.6.0.

## Preservación
Sin cambios en la escena de partido, `RollerDerbyBootstrap`, `JammerPassTracker`, HUD, IA, física ni base de datos.
