# Versión 25 — continuidad de movimiento de la jammer

## Problema identificado

La jammer podía perder casi toda su velocidad en contactos ordinarios contra varias bloqueadoras. La causa era acumulativa: tenía una masa muy baja (`0.95`), poca resistencia al empuje (`0.32`), recibía el 100% del coste de stamina de cada contacto repetido y el cálculo de colisión podía aplicarle un retroceso fuerte frente a bloqueadoras apoyadas por el scrum. Al llegar a cero de stamina, `SkaterController` detiene deliberadamente el Rigidbody durante el tiempo de agotamiento.

## Cambios

### Movimiento y momentum
- La masa de las jammers pasa de `0.95` a `1.25`; siguen siendo más ágiles y livianas que las bloqueadoras, pero ya no son desplazadas tan fácilmente por contactos normales.
- La resistencia al knockback pasa de `0.32` a `0.48`, con un mínimo adicional para el rol jammer de `0.52` aplicado al resolver impulsos.
- La jammer controlada conserva un avance mínimo de `1.35` unidades/s durante contactos ordinarios cuando no se está frenando. El freno explícito, el agotamiento y la pausa del gesto siguen teniendo prioridad.

### Colisiones
- Se reduce al 35% el desgaste de stamina por contactos ordinarios para jammers. Los golpes duros de un gesto fallido siguen aplicando el coste completo configurado.
- Se modera el retroceso al perder un choque contra una bloqueadora (`45%` del retroceso anterior).
- Se reduce la contribución de apoyo de la formación defensiva y se da un pequeño plus de potencia al empuje de una jammer contra una bloqueadora. La defensa todavía puede resistir, pero no debería detenerla con tanta facilidad.

## Sistemas preservados
- No se modificaron `TrackWorldLoop`, `PackAIController`, `RollerDerbyHUD`, `TrackWorldLoop.LapLength`, el reciclado/instanciación de bloques, ni el mapeo directo de posiciones reales al minimapa.
- No se modificaron controles táctiles, aceleración/frenado configurados, lógica de transferencia a Pivot ni la resolución de gestos.
- El coste de stamina de golpes duros y la pausa por agotamiento permanecen como penalizaciones intencionales.

## Validaciones
- Solo se modificaron `SkaterController.cs`, `SkaterCollisionHandler.cs` y `RollerDerbyBootstrap.cs` respecto de v24.
- Se verificó balance de llaves, paréntesis y corchetes en los 20 scripts C#.
- Se verificó la integridad de ambos ZIP.
- No se ejecutó Unity Editor ni Play Mode en este entorno; la respuesta física final requiere prueba en la escena.
