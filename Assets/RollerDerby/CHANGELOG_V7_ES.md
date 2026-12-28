# Roller Derby 2D — Prototype v7

## Correcciones principales

### Defensa rival
- Las hitboxes de las blockers ahora coinciden mucho mejor con el tamaño visual de los tokens: radio 0.40 (antes 0.32).
- La pista útil se estrechó: `laneLimit` pasa de 1.70 a 1.35; la profundidad jugable es 0.97 por lado.
- La línea defensiva ocupa casi toda la profundidad disponible, con centros de carril cercanos y cobertura solapada.
- Las blockers se desplazan a una línea común delante de la jammer, en lugar de formar una diagonal con huecos.
- Cuando tres o más blockers de un equipo están conectadas por proximidad, entran en postura defensiva: aumentan mucho su masa efectiva y su resistencia al knockback, pero siguen siendo dinámicas y pueden ceder ante un impacto realmente fuerte.
- Las blockers aisladas continúan siendo dinámicas y desplazables.
- Una blocker agotada deja de aportar cohesión defensiva y puede ser desplazada por contacto físico; así los choques prolongados pueden abrir una oportunidad.
- Si la jammer rival queda detenida contra la pared compacta, su IA puede activar un breakthrough automático tras 0,9 s de bloqueo para que también pueda completar pases.
- Al chocar con una blocker braced, la jammer recibe un fuerte retroceso y pérdida normal de stamina. Un breakthrough exitoso sigue ignorando temporalmente las colisiones rivales.

### Jammer contraria visible
- La rival comienza más adelante que la jammer del jugador y en otra línea de profundidad.
- Su IA utiliza una velocidad de persecución mayor para no quedarse detrás de la cámara.
- El objetivo de avance se calcula respecto de las blockers del equipo del jugador.
- El reingreso ocurre inmediatamente detrás de la línea defensiva y dentro del encuadre cuando es posible; durante el breve reset queda translúcida en vez de desaparecer por completo.
- Si queda rezagada fuera del borde izquierdo, vuelve a colocarse detrás del pack visible.
- Se agregó un aro amarillo y el rótulo `RIVAL JAMMER` para distinguirla visualmente.
- Se ignoran las colisiones entre la jammer rival y las blockers de su propio equipo, pero se conservan las colisiones con las blockers del jugador.

### Cámara y pack circular
- El pack reaparece algo más hacia el interior de la pantalla para dejar espacio visible a la jammer rival para aproximarse, cruzar la línea y completar su pase.
- Se conserva el avance continuo de la jammer del jugador y el desplazamiento conjunto del pack.

## Archivos principales modificados
- `Scripts/AI/PackAIController.cs`
- `Scripts/AI/OpponentJammerAI.cs`
- `Scripts/Skaters/SkaterController.cs`
- `Scripts/Skaters/SkaterCollisionHandler.cs`
- `Scripts/Core/TeamManager.cs`
- `Scripts/World/RollerDerbyBootstrap.cs`

### Corrección de compilación (v7.1)
- Se expone `SkaterController.IsDefensiveBraced` como propiedad pública de solo lectura, conectada al estado interno `defensiveBrace`.
- Esto resuelve la referencia utilizada por `SkaterCollisionHandler` al calcular la respuesta de una blocker que está formando una defensa compacta.
- No cambia las reglas de colisión ni los valores de balance de la v7.
