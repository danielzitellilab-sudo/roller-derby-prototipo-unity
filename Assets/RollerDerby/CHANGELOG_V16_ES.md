# Roller Derby 2D — Cambios v16

## Pack más abierto y dinámico

- Se amplió la profundidad de la pista (`laneLimit` 1.35 → 2.05 unidades).
- Las cuatro filas de bloqueadoras se distribuyen en un rango mayor, con offsets de profundidad opuestos entre equipos para evitar una pared perfectamente alineada.
- Se redujo levemente el radio de colisión de las bloqueadoras (0.40 → 0.37) sin cambiar el tamaño visual de los personajes.
- La formación base de PackAI usa una profundidad mayor (1.36), mayor alcance de disputa local y una correa elástica ligeramente más amplia.
- Se ajustó el radio de cohesión para evitar que todas las bloqueadoras se consideren permanentemente apoyadas cuando sólo deberían disputar espacio.
- Se conserva el movimiento, los choques, la apertura de carril para la jammer propia y la intercepción de la jammer rival.

## Jammer rival: evento especial oculto

- La IA rival puede activar el evento especial al entrar en contacto físico con una bloqueadora del equipo del jugador.
- La probabilidad de activar el evento es 28%, con cooldown de 1.65 s; la resolución tiene una probabilidad base de éxito de 55%, ajustada ligeramente por gestureSkill.
- Éxito: activa el breakthrough existente, deshabilita temporalmente las colisiones contra las bloqueadoras defensoras y muestra el glow de la skater. El objetivo queda más allá del frente del pack para que JammerPassTracker registre el punto.
- Fallo: la bloqueadora más cercana golpea a la jammer rival; recibe impulso hacia atrás y pierde stamina.
- No se muestra el patrón de gesture, panel, texto ni prompt en pantalla. El jugador sólo ve el resultado físico.
- Se mantiene la búsqueda de carriles y la vuelta ovalada; el especial sólo se activa tras un contacto real.

## Conservado

- Ciclo de vuelta de la jammer rival y reentrada desde la izquierda.
- Excepción de jammer rival que continúa atrapada dentro del pack al rearmarse.
- Stamina diferenciada y barras de equipo sobre las bloqueadoras.
- Controles móviles, transferencia a Pivot, reloj y puntuación.

## Validación

- Se verificó la estructura, llaves y referencias de los scripts modificados y la integridad de los ZIP.
- No se ejecutó Unity Editor/Play Mode en este entorno; la física y el balance deben comprobarse en Unity 2022.3 LTS.
