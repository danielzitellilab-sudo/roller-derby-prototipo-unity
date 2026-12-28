# Versión 23 — pista modular y equivalencia geométrica

## Objetivo

Eliminar las simulaciones paralelas del HUD y dejar de reconstruir el pack en una formación nueva cuando completa una vuelta. La pista jugable y el minimapa ahora comparten una única longitud de vuelta.

## Cambios

### Pista física por bloques
- Se agregó `TrackWorldLoop`, que crea bloques consecutivos de pista de longitud `trackLapLength`.
- Cada bloque contiene una superficie, dos rieles visuales, guías de carril, marcas de tramo, línea de salida/meta y colisionadores laterales.
- El reciclador mueve únicamente bloques de geometría que quedaron completamente detrás de la cámara y los agrega al final de la secuencia. No modifica los `Transform` de las patinadoras.
- Se eliminó la creación anterior de rieles de longitud fija de 20.000 unidades.

### Coordenadas reales y mapa circular
- `TrackWorldLoop.LapLength` es la única longitud usada por el bloque físico, el rebase del pack y el HUD.
- El HUD toma directamente `SkaterController.transform.position`. La coordenada X se interpreta como distancia de arco sobre la pista desplegada: `ángulo = 2π * (x mod L) / L`.
- La coordenada Y se convierte a radio usando la misma escala de mundo a pantalla derivada de la circunferencia. El ancho radial del minimapa corresponde ahora al ancho real de la pista.
- No se integran velocidades, no se promedian posiciones y no se mantienen offsets individuales.

### Vueltas sin reconstruir el scrum
- Al completar el ciclo fuera de cámara, cada bloqueadora conserva su posición relativa y se traslada exactamente `+L`.
- El desplazamiento preserva velocidad del Rigidbody2D, stamina, estado de colisión, rol y offsets entre compañeras.
- La jammer rival se traslada con el grupo únicamente si seguía dentro del scrum y también había salido de cámara. Si circula separada, su rebase individual se hace sólo cuando está completamente fuera de cámara y por un múltiplo entero de `L`.
- Los rebases por vueltas no usan velocidad estimada ni distancias de seguridad inventadas. El punto de pista permanece idéntico porque sumar/restar `L` no cambia la coordenada módulo `L`.

## Validaciones realizadas
- 19 scripts C# en el proyecto; balance de llaves, paréntesis y corchetes comprobado.
- Referencias entre Bootstrap, TrackWorldLoop, PackAIController, SkaterController, OpponentJammerAI y HUD verificadas.
- Confirmado que el pack ya no usa `TeleportAllBlockersToFormation` para completar una vuelta.
- Ambos ZIP se verifican con `unzip -t`.

## Limitación

No se ejecutó Unity Editor ni Play Mode en este entorno. La implementación se verificó estructuralmente, pero el comportamiento de colisiones de los rieles, el reciclado visual de bloques y los rebases fuera de cámara requiere prueba en la escena real. La geometría jugable es un tramo recto desplegado y repetido; la equivalencia con el óvalo es por longitud de arco, no una curva física dentro del plano lateral.
