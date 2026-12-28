# Versión 27 — perfiles de jugadoras y eliminación del aro de la jammer rival

## Objetivo

Dar identidad jugable a cada patinadora mediante atributos propios y retirar el efecto circular/etiqueta flotante que rodeaba a la jammer rival. Se conserva la arquitectura de pista y de mapa establecida en v23.

## Perfiles de bloqueadoras

Cada bloqueadora recibe un perfil individual. Los dos equipos tienen la misma composición, pero en distinto orden:

- **Ancla:** mucha fuerza, masa y equilibrio; cuesta desplazarla, pero acelera y cambia de carril más lentamente.
- **Velocista:** alta velocidad, aceleración y capacidad lateral; es ágil, pero liviana y más fácil de empujar.
- **Técnica:** equilibrio entre movilidad y defensa, con mejor habilidad de gesto.
- **Resistente:** mayor reserva y recuperación de stamina para sostener el esfuerzo.
- **Potente:** fuerza y masa elevadas, con movilidad lateral intermedia.

Los perfiles se aplican también a la Pivot. Al transferirle el rol de jammer, conserva sus atributos propios.

## Atributos conectados con el juego

- `maxForwardSpeed` y `cruiseForwardSpeed` determinan la velocidad punta y de crucero.
- `acceleration` y `braking` controlan cómo sube y baja la velocidad longitudinal.
- `depthSpeed` y `steeringAcceleration` determinan la rapidez con que una jugadora alcanza otro carril. Ahora el control lateral por aceleración también se aplica a la IA.
- `strength`, `balance`, `mass` y `knockbackResistance` afectan tanto el resultado del contacto como cuánto cede una jugadora ante un empujón. La fuerza añade una bonificación moderada a la resistencia al desplazamiento.
- `maxStamina`, `staminaRecoveryPerSecond`, `movingRecoveryBonus` y los costes de choque cambian cuánto tiempo puede sostener la actividad.
- `gestureSkill` influye en las posibilidades del evento especial.

La IA de bloqueadoras también utiliza el `cruiseForwardSpeed` propio cuando llega a su objetivo, en lugar de una velocidad global fija.

## Perfiles de jammers

- **Jammer del jugador — Explosiva:** más aceleración, velocidad punta y agilidad lateral; menos masa y capacidad de resistir choques que una jammer más pesada.
- **Jammer rival — Táctica:** más equilibrio, masa y stamina. Su velocidad de persecución se calcula a partir de su propio `cruiseForwardSpeed`, `maxForwardSpeed` y `aiPursuitSpeedRatio`; la vuelta fuera del pack utiliza su crucero propio. Nunca lee la velocidad ni las entradas de la jammer del jugador.

## Presentación de la jammer rival

Se eliminó el aro amarillo y el texto flotante `RIVAL JAMMER`. La rival mantiene su sprite y color de equipo normales; no cambia su colisión, IA, posición ni representación real en el minimapa.

## Sistemas preservados

No se modificaron `TrackWorldLoop`, `PackAIController` ni `RollerDerbyHUD`: se conservan la pista modular, el reciclado de bloques, el desplazamiento del pack por una vuelta exacta y la correspondencia geométrica directa entre posiciones del mundo y mapa circular.

## Archivos C# modificados

- `Core/RollerDerbyTypes.cs`
- `World/RollerDerbyBootstrap.cs`
- `Skaters/SkaterController.cs`
- `AI/SkaterAIController.cs`
- `AI/OpponentJammerAI.cs`

## Validaciones

- Se verificó que solo esos cinco scripts cambian respecto de v26.
- Se comprobó que el sistema de pista, el reciclado de bloques y el HUD quedan byte a byte iguales a v26.
- Se comprobó que no queden referencias al aro ni a la etiqueta flotante de la jammer rival.
- Se comprobó la estructura de los 19 scripts C# y la integridad de los ZIP.
- No se ejecutó Unity Editor ni Play Mode en este entorno.
