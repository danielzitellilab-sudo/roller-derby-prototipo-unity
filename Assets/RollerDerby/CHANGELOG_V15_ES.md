# Roller Derby 2D — Cambios v15

## Jammer rival: colisiones reales durante la vuelta y la pasada

- Se eliminó el breakthrough automático de la IA rival cuando queda trabada contra la defensa. Ese comportamiento desactivaba las colisiones y le permitía atravesar a las bloqueadoras del jugador.
- La vuelta ovalada ya no desactiva colisiones. La jammer rival mantiene colisiones físicas contra las bloqueadoras contrarias durante la curva, la recta de retorno y la reentrada.
- Al comenzar el tramo de pista y antes de reingresar por la izquierda se fuerza la restauración de las colisiones contra las bloqueadoras del jugador, como protección frente a cualquier estado residual de breakthrough.
- Si la defensa le cierra el carril, la rival analiza cinco carriles y cambia su objetivo hacia una ruta menos congestionada. Mantiene el contacto físico: busca una abertura, no atraviesa la pared.

## Continuidad de la vuelta

- Se aumentó moderadamente la ventaja de velocidad exclusiva del tramo de vuelta/retorno (1.38) para que la rival no parezca estacionada a la derecha mientras la jammer propia está frenada o trabada.
- La velocidad sigue limitada por el máximo configurado de la skater.
- La rival continúa avanzando en X; sólo se reposiciona cuando su sprite y marcador ya quedaron fuera de cámara por la derecha. Reingresa por la izquierda y vuelve a la pasada con colisiones activas.
- Se conserva la excepción de la v14: si la rival continúa atrapada dentro del pack cuando éste completa su reset, acompaña al pack en vez de iniciar una vuelta artificial.

## Se conserva

- IA táctica y scrum de las bloqueadoras, cohesión elástica y empujes entre compañeras.
- Stamina diferenciada y barras de stamina por equipo.
- Ciclo circular y reaparición del pack de la v14.

## Validación

Se revisaron los estados de la IA rival, las llamadas a `SetBreakthroughCollisionIgnore`, el balance de llaves y las referencias a los componentes usados. La prueba de colisiones físicas y del ritmo de la vuelta sigue requiriendo Unity Editor en Play Mode.
