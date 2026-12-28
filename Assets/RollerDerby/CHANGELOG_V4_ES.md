# CHANGELOG V4 — Defensa, stamina y Pivot

## Defensa del pack rival

- Las blockers contrarias predicen la profundidad de la jammer activa y se desplazan para construir una pared de cuatro carriles.
- Aumentó su velocidad de respuesta y capacidad de retroceso para volver a cerrar huecos.
- La resolución de contactos ahora da una ventaja posicional a la blocker que cuenta con apoyo cercano. Una jammer rápida todavía puede superar a una blocker aislada, pero ya no debería atravesar sin resistencia una formación compacta.
- Las blockers propias continúan abriendo el carril de la jammer y asignan parte de la formación a interceptar a la jammer contraria.

## Puntuación por blockers contrarias

- Cada jammer se arma al quedar detrás de la línea de blockers del equipo contrario.
- El pase se acredita únicamente al superar el frente de esas blockers, en lugar de usar los extremos combinados del pack.
- Se mantiene la partida por tiempo y el conteo para ambos equipos.

## Stamina

- Se agregó stamina a las estadísticas de cada skater.
- Los choques comunes consumen stamina moderadamente; el golpe de una blocker al fallar el gesture consume mucho más.
- La recuperación es lenta en reposo y aumenta al desplazarse sin nuevos contactos.
- Al llegar a cero, la jugadora queda inmóvil durante un aturdimiento y permanece quieta mientras recupera el umbral mínimo para volver a moverse.
- El HUD muestra una barra de stamina con estados normal, bajo y agotado.

## Gesture

- Completar correctamente el patrón aleatorio activa el glow y el breakthrough automático, como en la versión anterior.
- Dibujar un patrón incorrecto o dejar vencer el tiempo se considera fallo.
- En caso de fallo, la blocker rival más cercana ejecuta un golpe que aplica knockback y una pérdida alta de stamina.

## Rol Pivot

- Cada equipo comienza con tres blockers y una Pivot.
- La Pivot se comporta y se ve como una blocker normal.
- El cambio de jammer solo puede transferir el rol a la Pivot dentro del radio establecido.
- La antigua jammer pasa a ser la nueva Pivot, manteniendo siempre una única Pivot de equipo.
- Botón táctil y tecla `Tab` muestran que la transferencia requiere estar cerca de la Pivot.

## Archivos principales modificados

- `Core/RollerDerbyTypes.cs`
- `Core/TeamManager.cs`
- `Core/JammerPassTracker.cs`
- `Skaters/SkaterController.cs`
- `Skaters/SkaterCollisionHandler.cs`
- `AI/PackAIController.cs`
- `AI/SkaterAIController.cs`
- `Input/PlayerInputRouter.cs`
- `UI/RollerDerbyHUD.cs`
- `World/RollerDerbyBootstrap.cs`

## Nota de validación

Se revisó la estructura de scripts y las referencias entre los componentes. Esta versión todavía requiere abrirse y probarse dentro de Unity Editor para confirmar compilación y balance de juego.
