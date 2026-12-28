# Roller Derby 2D — Cambios de la versión 5

## 1. Pista más compacta

- Se redujo `RollerDerbyBootstrap.laneLimit` de `2.35` a `1.70` unidades.
- El límite de movimiento de las jugadoras queda en `1.32` unidades desde el centro, dejando un área útil total de `2.64` unidades en profundidad (antes era `3.94`).
- Las cuatro posiciones iniciales de blockers ahora se distribuyen de forma compacta, con una separación aproximada al diámetro de sus colliders.
- La jammer rival empieza dentro de los nuevos límites de pista.

## 2. Pared defensiva más consistente

- La IA rival mantiene cuatro carriles distribuidos a lo ancho de la pista reducida, en lugar de desplazar a toda la formación hacia la posición de la jammer y dejar libre el lado opuesto.
- El carril más cercano a la trayectoria prevista de la jammer recibe una mayor prioridad de avance.
- Se redujo la separación longitudinal de la formación y se aumentó la velocidad de reposicionamiento de las blockers rivales.
- Las blockers aliadas mantienen su prioridad de abrir el carril para la jammer y siguen asignando dos jugadoras a interceptar a la jammer rival.

## 3. Transferencia a la Pivot: una sola vez por carrera

- `TeamManager` registra si ya se utilizó la transferencia durante el partido.
- La transferencia sigue disponible únicamente para la jugadora con rol `Pivot` y dentro del radio configurado.
- Una vez completada, no puede repetirse aunque la jammer anterior pase a ocupar el rol de Pivot.
- Los intentos posteriores muestran un mensaje indicando que el cambio ya fue utilizado.
- El estado se reinicia automáticamente al iniciar un partido nuevo, porque se crea un `TeamManager` nuevo.

## 4. Reinicio de stamina en el cambio

- Al completar la transferencia, tanto la jammer entrante como la saliente recuperan su stamina al máximo.
- También se limpian el estado de agotamiento, los temporizadores de aturdimiento y las velocidades/impulsos residuales.
- La nueva jammer comienza el control con la barra llena; la anterior vuelve al pack como Pivot con stamina restaurada.

## Parámetros para balance

- `RollerDerbyBootstrap.laneLimit`: ancho de profundidad de la pista.
- `PackAIController.blockerSpacingX`: separación longitudinal de la formación.
- `PackAIController.defenseRange`: distancia a la que la IA rival empieza a organizar la pared.
- `TeamManager.jammerTransferRange`: distancia máxima para realizar la única transferencia.
