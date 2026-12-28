# Roller Derby 2D — Cambios v17

## Ciclo de reaparición del pack

- La espera de reaparición ahora empieza cuando todas las bloqueadoras terminaron de salir por el borde izquierdo de la cámara; ya no se consume mientras el pack todavía está visible.
- Se amplió la pausa posterior a la desaparición a 3.4 segundos.
- El nuevo pack se coloca usando el borde derecho real de la cámara y queda completamente fuera de pantalla.
- La posición de aparición suma un margen equivalente a unos 2 segundos de movimiento relativo normal antes de que el grupo empiece a entrar en cuadro.
- Si la jammer rival sigue atrapada dentro del pack, el ciclo espera a que también salga de cámara por la izquierda. Así puede acompañar el reset sin un teletransporte visible.
- Si la rival está fuera del pack o recorriendo la vuelta oval, el sistema comprueba que el nuevo punto de aparición no quede demasiado cerca de ella; si hace falta, desplaza el pack más adelante en vez de mover a la rival.

## Conservado

- Formación, apertura de carriles, disputa física y stamina de la v16.
- Evento especial oculto de la jammer rival y su resolución de éxito/fallo.
- Vuelta oval de la rival, colisiones normales y reentrada desde la izquierda.

## Validación

- Se revisaron los cambios de flujo, las referencias de los métodos y el balance de llaves/paréntesis/corchetes de los scripts C#.
- Se comprobó la integridad de los ZIP generados.
- No se ejecutó Unity Editor ni Play Mode en este entorno; el comportamiento temporal, la cámara y las colisiones deben probarse en Unity 2022.3 LTS.
