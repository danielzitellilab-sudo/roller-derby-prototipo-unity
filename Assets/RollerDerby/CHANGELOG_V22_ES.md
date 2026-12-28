# Roller Derby — versión 22

## HUD: posiciones enlazadas directamente con los objetos de juego

### Corrección principal

Se eliminó el sistema de coordenadas sintéticas que existía entre el juego y el minimapa:

- `SkaterController.TrackMapWorldX` y su offset por jugadora fueron eliminados.
- Se eliminó `packTrackMapCenterX` y la acumulación independiente de distancia del pack.
- Se quitaron las llamadas que reasignaban coordenadas de HUD al teletransportar bloqueadoras o a la jammer rival.
- El HUD obtiene la posición de cada punto exclusivamente desde `skater.transform.position` en `LateUpdate`, es decir, desde el mismo Transform que representa a la jugadora en la escena.
- No se usan velocidades, interpolaciones de velocidad, diferencias con la jammer del jugador ni progreso acumulado por personaje para ubicar marcadores.

### Proyección explícita a la pista circular

La única conversión visual es una función determinista de la posición real:

- `world X` se proyecta al ángulo usando `trackMapWorldOriginX` y `trackMapWorldLength`.
- `world Y` se proyecta al radio usando el semiancho físico de la pista, recibido desde `RollerDerbyBootstrap`.
- La profundidad ya no se recorta artificialmente: si una jugadora sale de los límites laterales, el marcador también queda fuera del anillo.

`trackMapWorldLength` es la escala de proyección configurada en el Inspector (42 unidades de mundo por vuelta por defecto); no se deduce de velocidades. El prototipo jugable sigue siendo una pista lateral abierta con un ciclo de pack fuera de cámara, no una geometría oval física. Por eso el círculo del HUD es una proyección de las coordenadas de mundo, y un teletransporte real del pack aparecerá inmediatamente como un cambio real de posición en el mapa. No se falsea continuidad visual con offsets.

### Respawn del pack

Se eliminó la predicción de distancia de aparición basada en `Rigidbody2D.velocity * tiempo`. El pack se posiciona a una distancia espacial fija y configurable detrás del borde derecho de cámara, conservando la protección de separación con la jammer rival.

### Archivos revisados

- `RollerDerbyHUD.cs`
- `PackAIController.cs`
- `SkaterController.cs`
- `OpponentJammerAI.cs`
- `RollerDerbyBootstrap.cs`

### Verificación

- Eliminadas todas las referencias a `TrackMapWorldX`, `SetTrackMapWorldX` y `packTrackMapCenterX`.
- Confirmado que el HUD usa exclusivamente la posición de `Transform` para ubicar a todas las jugadoras.
- Confirmado que la longitud de vuelta y el semiancho de pista se leen de una única configuración del pack.
- Revisados los delimitadores de todos los scripts C# y las referencias a métodos modificados.
- No se ejecutó Unity Editor ni Play Mode en este entorno; no se afirma validación visual en tiempo real.
