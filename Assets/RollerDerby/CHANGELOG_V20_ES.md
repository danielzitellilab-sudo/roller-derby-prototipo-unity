# Roller Derby — versión 20

## Correcciones del minimapa circular y la vuelta rival

- El minimapa dejó de usar a la jammer activa como origen angular. Cada patinadora mantiene un progreso circular propio, integrado desde su velocidad horizontal real.
- Los marcadores siguen avanzando mientras las jugadoras están fuera de cámara. Los saltos de coordenadas usados para reconstruir el pack ya no generan saltos en el mapa.
- La jammer rival ya no termina su vuelta esperando inmóvil fuera del borde derecho ni vuelve a teletransportarse al pack cuando este reaparece.
- Después de superar el pack, la rival continúa patinando hacia delante a la velocidad de referencia de la jammer del jugador. Cuando el pack vuelve a quedar delante de ella, retoma la IA normal de persecución y bloqueo.
- El ciclo del pack ya no espera a que la jammer rival complete un estado de vuelta artificial. Solo espera a que el pack salga de cámara y a que la rival no siga atrapada en el scrum.
- Se mantienen las colisiones normales durante el recorrido; el modo de vuelta no equivale a un breakthrough ni vuelve intangible a la rival.

## Verificación

- Revisadas las referencias entre `RollerDerbyHUD`, `OpponentJammerAI` y `PackAIController`.
- Revisados los símbolos antiguos de espera/teletransporte de la rival: ya no quedan referencias activas.
- Comprobada la estructura de los scripts C# y la integridad de los ZIP.
- No se ejecutó Unity Editor ni Play Mode en este entorno; la sensación de velocidad y la sincronización visual deben probarse en la escena.
