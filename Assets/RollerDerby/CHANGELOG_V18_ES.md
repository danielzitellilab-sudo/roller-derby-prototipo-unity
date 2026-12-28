# Roller Derby 2D — Cambios v18

## Sincronización del pack y la jammer rival

- Se eliminó el wrap de la jammer rival desde el borde derecho al izquierdo al terminar su vuelta.
- Al salir completamente por la derecha, la rival permanece fuera de cámara y acompaña el ritmo de la cámara hasta el siguiente ciclo del pack.
- El pack no inicia su pausa final de respawn mientras la jammer rival siga completando el tramo visible/derecho de su vuelta.
- Cuando el pack vuelve a manifestarse fuera de cámara por la derecha, la jammer rival se reposiciona junto al nuevo grupo y entra en cuadro con él. No reaparece por la izquierda al mismo tiempo que el pack vuelve por la derecha.
- Se conserva la excepción anterior: si la rival sigue atrapada en el pack cuando éste completa su vuelta, continúa vinculada al grupo.

## Velocidad de la jammer rival

- Las estadísticas base de ambas jammers siguen usando el mismo perfil (`maxForwardSpeed = 7.2`).
- La persecución normal y la búsqueda de carriles ahora limitan la velocidad horizontal de la rival a la velocidad real de la jammer activa del jugador.
- Se eliminó la ventaja artificial previa de `1.24x` en persecución y `1.30x` al buscar carril.
- La vuelta circular conserva una ventaja temporal limitada al `1.20x` (antes `1.38x`) para que la rival pueda completar el recorrido relativo a una cámara que sigue al jugador. No se aplica durante la persecución normal ni mientras espera al pack.
- `SkaterAIController` incorpora un límite opcional sólo para la velocidad horizontal, para no reducir la capacidad de cambiar de carril al acompasar el ritmo de la rival.

## Conservado

- Scrum dinámico, formación y apertura de carriles de la v16.
- Evento especial oculto de la jammer rival, con breakthrough de éxito y golpe/retroceso en caso de fallo.
- Stamina de bloqueadoras, barras overhead, colisiones y score tracker.
- Respawn del pack fuera de pantalla a la derecha, con pausa y margen de entrada de la v17.

## Validación

- Revisadas las llamadas a los nuevos métodos y el uso del límite de velocidad horizontal.
- Revisado que no queden llamadas al antiguo método `ReenterTrackFromLeft` ni referencias al estado `trackReentryCatchup`.
- Pendiente de ejecutar Unity Editor/Play Mode para validar la sincronización visual, las colisiones y el tiempo efectivo de la vuelta.
