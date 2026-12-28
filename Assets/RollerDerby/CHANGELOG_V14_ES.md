# Roller Derby 2D — Cambios v14

## Jammer rival: vuelta completa y reingreso por la izquierda

- Se corrige el ciclo que terminaba la curva y dejaba a la jammer rival avanzando indefinidamente fuera de cámara.
- Tras superar el frente del pack, la rival completa una vuelta visible de profundidad mientras mantiene avance positivo en X.
- Al terminar la curva, continúa por la recta de retorno hasta que todo su sprite y su identificador hayan salido por la derecha de la cámara.
- El cierre del circuito se realiza fuera de cámara: vuelve a posicionarse justo más allá del borde izquierdo y entra patinando hacia el pack. No reaparece en mitad de la pantalla.
- La velocidad de la vuelta puede acompañar un breakthrough de la jammer del jugador, evitando que la rival quede perdida detrás de cámara por una diferencia transitoria de velocidad.
- Las colisiones contra bloqueadoras rivales se ignoran durante el tramo de giro/retorno y se restauran antes de que la jammer vuelva a entrar por la izquierda.
- La profundidad de entrada conserva la profundidad del inicio de la vuelta; la nueva aproximación vuelve a elegir un carril menos defendido.
- Después de entrar por la izquierda, recibe una ventaja de velocidad temporal hasta alcanzar el pack, incluso si la jammer propia acaba de usar breakthrough.

## Excepción: jammer rival atrapada en el pack

- Si la jammer rival sigue dentro del scrum cuando el pack completa el reset de vuelta, se desplaza junto con el pack mientras ambos están fuera de cámara.
- No se la envía al recorrido de retorno ni se la fuerza a reaparecer por la izquierda: permanece en el pack para que la jammer del jugador pueda volver a encontrarla al completar su propia vuelta.
- Esta excepción no se aplica si la rival ya está en su recorrido circular.

## Conservado

- Se mantienen la IA de scrum, las funciones ofensiva/defensiva de las bloqueadoras, la stamina diferenciada y sus barras de equipo.
- No se modifican los valores de desgaste, resistencia o recuperación incorporados en v13.

## Validación

- Revisados los bloques de estado, los métodos llamados y los pares de llaves/paréntesis de los scripts modificados.
- Los ZIP se generan desde el mismo árbol de proyecto para mantener idéntica la carpeta `Assets/RollerDerby`.
- Pendiente de ejecutar en Unity Editor/Play Mode para validar la trayectoria visual y las colisiones físicas en tiempo real.
