# Versión 26 — independencia de velocidad de la jammer rival

## Problema corregido

Al frenar la jammer del jugador, la jammer rival también reducía su velocidad. La causa estaba en `OpponentJammerAI`: la IA leía `teams.ActivePlayerJammer.Body.velocity.x` y usaba esa velocidad como límite de avance en sus órdenes de movimiento. Por lo tanto, el freno del usuario se convertía indirectamente en una orden de freno para la rival.

## Corrección

- `OpponentJammerAI` ya no consulta la velocidad del Rigidbody de la jammer del jugador.
- La velocidad de persecución, búsqueda de carril y reenganche se limita usando el atributo propio `cruiseForwardSpeed` de la jammer rival.
- Durante la vuelta circular, la velocidad directa también usa el crucero propio de la rival.
- Frenar o acelerar a la jammer controlada no cambia la velocidad objetivo de la rival. Ambas conservan sus controles y decisiones independientes.
- Se conserva el coste de stamina, las colisiones, el evento de gesto invisible, el avance circular, y el comportamiento de reenganche del pack.

## Sistemas preservados

Esta versión parte de v25. No modifica `SkaterController`, `PlayerInputRouter`, `TrackWorldLoop`, `PackAIController`, el sistema modular de bloques, el reciclado de pista ni la proyección del minimapa.

## Validaciones

- Solo se modificó `Assets/RollerDerby/Scripts/AI/OpponentJammerAI.cs` respecto de v25.
- Se confirmó que `OpponentJammerAI` ya no lee `ActivePlayerJammer.Body.velocity` ni contiene `GetPlayerReferenceSpeed`.
- Se comprobó el balance de delimitadores del script modificado, y la integridad de ambos ZIP.
- No se ejecutó Unity Editor ni Play Mode en este entorno; la prueba de movimiento debe realizarse en la escena.
