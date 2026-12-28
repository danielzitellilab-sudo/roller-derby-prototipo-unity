# Roller Derby 2D — Cambios v13

## Stamina de bloqueadoras

- Las bloqueadoras y Pivot conservan su propia stamina, como las jammers.
- El desgaste por daño de stamina se multiplica por 0,40 para cualquier skater en rol Blocker/Pivot. La stamina de las jammers no cambia.
- Las bloqueadoras pasan a 120 de stamina máxima, recuperación base de 3,6 por segundo y bonus de recuperación en movimiento de 2,5.
- El coste de un golpe fuerte también usa el multiplicador reducido de bloqueadora.
- El agotamiento de una bloqueadora de IA deja de detenerla: conserva el objetivo táctico, patina al 78% de su movimiento habitual, recupera una reserva mínima mientras se desplaza y sigue siendo susceptible a empujones.
- La fatiga reduce temporalmente su fuerza y su capacidad de desplazamiento. No la convierte en un obstáculo inmóvil.
- La jammer mantiene su regla anterior de agotamiento y recuperación.

## Indicadores visuales de stamina

- Nuevo componente `SkaterStaminaBar.cs` con barras de mundo sobre las jugadoras.
- Barras azules para el equipo azul y rojas para el equipo rojo, independientemente de cuál sea el equipo del jugador.
- El ancho del relleno representa la stamina restante; el fondo oscuro permite leer el valor aun con fondos claros.
- Se muestran sobre Blockers y Pivot. Se ocultan automáticamente sobre cualquier skater que tenga el rol de Jammer.
- Las barras siguen la profundidad y el orden de dibujo de cada personaje.
- La barra del HUD continúa mostrando la stamina de la jammer controlada.

## Pack dinámico y enfrentamientos

- Las bloqueadoras ahora buscan disputar el espacio contra la bloqueadora rival más cercana, en vez de limitarse a permanecer sobre una coordenada fija.
- La disputa se combina con la apertura lateral del carril de la jammer propia y la intercepción de la jammer contraria.
- Los objetivos de enfrentamiento se limitan al área inmediata del pack.
- La cohesión funciona como un límite elástico: dentro del pack se permiten maniobras y contactos; al acercarse al borde, la IA aumenta progresivamente la prioridad de volver a su posición; al superar el límite, deja de perseguir y regresa.
- Se reduce la masa adicional que aporta la cohesión defensiva. Las bloqueadoras siguen resistiendo mejor cuando tienen apoyo, pero pueden ser desplazadas.
- Los choques rivales siempre producen una consecuencia posicional: si una bloqueadora gana, desplaza a la rival; si pierde, también cede algo de terreno.
- Los empujones entre compañeras se mantienen, son más suaves que los impactos rivales y no consumen stamina.
- La re-formación grupal queda reservada para dispersiones mayores para no interrumpir la dinámica normal del scrum.

## Archivos principales

- `Scripts/Skaters/SkaterController.cs`
- `Scripts/Skaters/SkaterCollisionHandler.cs`
- `Scripts/Skaters/SkaterStaminaBar.cs` (nuevo)
- `Scripts/AI/PackAIController.cs`
- `Scripts/World/RollerDerbyBootstrap.cs`
- `Scripts/World/DepthSorter.cs`

## Validación

- Se verificó la integridad de los archivos fuente y la estructura de los dos ZIP.
- Se revisaron las referencias entre el bootstrap, el componente de stamina y el orden de dibujo.
- No se pudo ejecutar Unity Editor ni validar las colisiones 2D dentro de Play Mode en este entorno. El comportamiento físico y el balance final requieren prueba en Unity 2022.3 LTS.
