# Roller Derby — Versión 30

## Correcciones

### Cámara en las escenas de inicio y menú
- Se agregó una cámara ortográfica `Main Camera` a `Boot` y `MainMenu`.
- La cámara usa fondo sólido oscuro, está etiquetada como `MainCamera` e incluye `AudioListener`.
- `RollerDerbySceneBuilder` ahora incorpora esta cámara cuando vuelve a crear esas escenas.
- El Canvas continúa usando `Screen Space - Overlay`; no se modificó el sistema de UI ni su diseño.

### Identidad de ambos equipos durante el partido
- El HUD muestra el nombre del equipo local y el nombre del rival.
- Cada nombre incluye la referencia de lado `(AZUL)` o `(ROJO)` y una muestra circular del color que identifica a sus patinadoras.
- La identidad se establece después de instanciar las alineaciones, cuando el equipo rival ya está resuelto por la configuración del partido.
- Se mantiene el tanteador existente `AZUL | ROJO` y el minimapa circular.

## Sistemas preservados
- No se modificaron `TrackWorldLoop`, `PackAIController`, `OpponentJammerAI`, la física, el reciclado de bloques ni la proyección geométrica del minimapa.
- No se alteró la selección de plantel, el JSON ni la economía.

## Validación
- Revisión estática de referencias y estructura YAML de las escenas.
- No se ejecutó Unity Editor ni Play Mode en este entorno.
