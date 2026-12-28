# Roller Derby 2D — Correcciones v12

## 1. Se restaura el ciclo circular del pack

- Se recupera el ciclo de reaparición de la versión 10, que había sido reemplazado en la v11.
- Cuando la jammer del jugador supera al pack, comienza el temporizador de vuelta.
- El pack sólo vuelve a colocarse delante cuando todas las bloqueadoras están completamente detrás del borde izquierdo de la cámara.
- La posición de reaparición se calcula respecto de la jammer del jugador y del ancho visible de cámara, para que el pack aparezca dentro del borde derecho.
- Salir por arriba o abajo de la pista no activa el reset de vuelta.
- El único teletransporte colectivo restante corresponde a este reset de vuelta y sucede cuando todo el pack está fuera de cámara. Una bloqueadora individual desplazada nunca se teletransporta.

## 2. Se recupera y amplía la IA táctica de las bloqueadoras

- Se recupera el comportamiento activo de formación de la v10, eliminado por la lógica de slots fijos de la v11.
- La misma lógica se aplica a ambos equipos.
- Cuando la jammer propia se acerca, la bloqueadora asignada al carril más cercano se desplaza lateralmente para abrirle paso. Mantiene su coordenada longitudinal de pack: no persigue a la jammer.
- Cuando la jammer rival amenaza el pack, otra bloqueadora se posiciona sobre su profundidad prevista para cerrar el carril. Las demás mantienen la pared escalonada.
- La prioridad de abrir el carril propio y bloquear a la rival se decide dinámicamente según la posición de ambas jammers.
- Los objetivos tácticos quedan limitados a un radio compacto de 1,58 unidades alrededor del centro del pack.

## 3. Límite de separación y regreso físico

- Se mantiene un leash de 1,80 unidades respecto del centro del pack.
- Una bloqueadora que supera el límite, se aleja demasiado de su slot o llega al borde de seguridad de la pista prioriza volver a su posición.
- El regreso utiliza movimiento de IA acelerado; no se oculta ni se teletransporta a una bloqueadora individual.
- La re-formación se suspende mientras cualquiera de las dos jammers está atravesando el pack.
- La dispersión de profundidad se mide por equipo, para que las dos defensas puedan cubrir carriles opuestos sin disparar una re-formación global accidental.

## 4. Movimiento y contactos entre compañeras

- Las bloqueadoras mantienen una velocidad de crucero de 1,45 unidades/segundo incluso al llegar a su slot; no quedan quietas dentro de la formación.
- La comprobación de re-formación ahora compara la velocidad con la deriva del pack, en lugar de exigir velocidad cero.
- Las colisiones entre bloqueadoras del mismo equipo siguen activas. Se agrega un pequeño empujón de compañera a compañera que también funciona con la defensa armada.
- Los choques entre compañeras no consumen stamina, evitando que los contactos normales agoten toda la pared.
- Se conserva la recuperación breve de stamina de la v11 para bloqueadoras de IA agotadas.

## 5. Se conserva de la v11

- La jammer rival mantiene avance hacia delante durante toda su vuelta de pista; no invierte el eje X.
- Se conserva el aro y rótulo de `RIVAL JAMMER`, el breakthrough, stamina, Gesture, Pivot, puntuación y HUD.

## Validación

Se revisaron los flujos de pack loop, objetivos de IA, colisiones y referencias entre scripts. El paquete se generó y pasó comprobaciones estructurales de código (balance de llaves/paréntesis y referencias principales). No hay Unity Editor disponible en este entorno, así que la compilación y la prueba física final siguen pendientes dentro de Unity 2022.3 LTS.
