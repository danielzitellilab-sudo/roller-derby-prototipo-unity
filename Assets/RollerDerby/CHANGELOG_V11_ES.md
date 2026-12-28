# Roller Derby 2D — Cambios v11

## Jammer rival: avance continuo
- Durante la vuelta de pista, la velocidad sobre el eje X se mantiene siempre positiva; la jammer rival no recibe objetivos detrás de su posición ni invierte el sentido de marcha.
- La profundidad describe una vuelta completa y suave, mientras el avance longitudinal sigue el ritmo de la jammer del jugador y nunca cae por debajo del avance del pack.
- Al terminar la vuelta, una corrección corta la devuelve al carril de entrada antes de iniciar la siguiente pasada.

## Blockers ligadas al pack
- Cada blocker conserva un slot estable respecto del centro del pack.
- Se eliminó la persecución de ambas jammers y los desplazamientos individuales para interceptarlas. La defensa se mantiene compacta; ninguna blocker abandona el pack para perseguir a una rival.
- El radio de separación del pack queda limitado a 1.8 unidades. Al superar ese margen o alejarse demasiado del slot, la IA aumenta la velocidad de retorno.

## Recuperación activa
- Una blocker de IA agotada sólo queda aturdida brevemente (máximo 0.35 s); después vuelve a patinar y recupera stamina durante el movimiento.
- Si una blocker sale de la zona de pista o queda fuera de cámara, recibe un objetivo de retorno a su slot y vuelve mediante movimiento físico.
- Se eliminó la recolocación instantánea de blockers del ciclo de vuelta y del reagrupamiento visible.
- El centro del pack puede adelantarse al completar una vuelta, pero el sistema espera a que todas las blockers hayan regresado físicamente a sus slots antes de iniciar el siguiente ciclo. Esto evita adelantos repetidos mientras la formación todavía está llegando.

## Validación
- Revisión estructural de los scripts y balance de llaves/paréntesis.
- La compilación y la validación de colisiones/movimiento deben comprobarse en Unity 2022.3 LTS; no se ejecutó Unity Editor en este entorno.
