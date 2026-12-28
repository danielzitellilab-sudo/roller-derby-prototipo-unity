# Versión 19 — Mapa circular sincronizado en el HUD

## Nuevo HUD de pista
- Se incorpora un minimapa circular en la esquina superior derecha.
- Muestra las posiciones reales de todas las jugadoras registradas: jammers y bloqueadoras.
- Azul identifica al equipo del jugador; rojo, al rival; amarillo distingue a la jammer rival y blanco marca a la jammer controlada.
- El desplazamiento longitudinal del mundo (eje X) se convierte en posición angular alrededor del óvalo; la profundidad (eje Y) desplaza cada marcador entre carriles interiores y exteriores.
- La jammer activa del jugador sirve como referencia angular, por lo que el mapa sigue los cambios de cámara y las transferencias de rol sin depender de coordenadas de pantalla.

## Integración
- `RollerDerbyBootstrap` entrega `TeamManager` y `PackAIController` al HUD.
- El HUD lee cada frame las posiciones de los mismos `SkaterController` que participan en la simulación. No usa posiciones estimadas ni una animación independiente.

## Verificación
- Revisión estática de referencias y sintaxis básica.
- No se ejecutó Unity Editor ni Play Mode en este entorno; la escala angular del minimapa y la percepción del recorrido deben validarse en ejecución.
