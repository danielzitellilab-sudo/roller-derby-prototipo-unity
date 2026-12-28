# Roller Derby 2D — Assets v27

Prototipo de roller derby 2D para Unity 2022.3 LTS.

## Instalación

Copiar la carpeta `RollerDerby` dentro de `Assets/` del proyecto Unity. Para reconstruir la escena de prueba, usar `Tools > Roller Derby > Create Demo Scene`.

## Sistemas principales

- **Pista por bloques repetibles:** un bloque físico recto representa exactamente una vuelta completa. Contiene superficie, rieles visuales, guías y colisionadores laterales; se recicla por delante de la cámara cuando queda completamente atrás.
- **Coordenada longitudinal continua:** cada `SkaterController` usa su `Transform.position.x` real como distancia sobre la pista desplegada. El HUD proyecta esa coordenada módulo la longitud del bloque. No integra velocidades ni mantiene una posición paralela.
- **Equivalencia geométrica:** si `L` es la longitud del bloque, el ángulo del mapa es `2π * (x mod L) / L`. La posición radial se convierte con la misma escala de mundo a pantalla, por lo que el ancho de pista del minimapa corresponde al ancho real de carriles.
- **Una vuelta del pack sin reconstruir formación:** cuando todo el scrum está fuera de cámara y cumple la espera configurada, cada bloqueadora se desplaza exactamente `+L`. Se conservan su velocidad, stamina, estado de colisión y separación respecto de las compañeras. La jammer rival se traslada con el pack sólo si sigue formando parte de él; si circula separada, su rebase se procesa individualmente y sólo fuera de cámara.
- Bloqueadoras con comportamiento táctico simétrico, cohesión elástica, empujones y desgaste de stamina reducido.
- Jammer rival con contacto físico, evento especial oculto, breakthrough y recorrido continuo.
- Transferencia única de jammer a Pivot, controles móviles, HUD de puntuación y stamina.

La longitud de una vuelta se configura en `RollerDerbyBootstrap.trackLapLength`. Ese mismo valor gobierna la geometría repetida, el rebase de una vuelta y la proyección del HUD.

La v24 también corrige el orden de renderizado de la superficie para evitar que oculte las patinadoras y suaviza su presencia visual sin alterar el ancho jugable. Consultar `CHANGELOG_V24_ES.md` para el detalle de cambios y validaciones.


## Perfiles de jugadoras (v27)

Las bloqueadoras y Pivot se crean con perfiles individuales (Ancla, Velocista, Técnica, Resistente y Potente). Fuerza, masa, equilibrio y resistencia al retroceso afectan los contactos; velocidad, aceleración, profundidad y aceleración de dirección afectan el movimiento; stamina y recuperación afectan la duración del esfuerzo. Las dos jammers también tienen perfiles diferentes y la IA rival obtiene su velocidad de sus propios atributos.

Se retiraron el aro y la etiqueta flotante sobre la jammer rival. Para detalles, consultar `CHANGELOG_V27_ES.md`.
