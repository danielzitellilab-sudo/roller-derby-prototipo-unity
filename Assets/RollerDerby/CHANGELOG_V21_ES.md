# Roller Derby — versión 21

## Sincronización del minimapa con la pista jugable

- Se eliminó la integración independiente de `Rigidbody2D.velocity * Time.deltaTime` desde `LateUpdate`. Esa aproximación mezclaba pasos de física (`FixedUpdate`) con tiempos de render y se desviaba de la posición visible tras colisiones e interpolación.
- Cada patinadora expone ahora una coordenada longitudinal de pista basada en su posición visible (`transform.position.x`) más un offset explícito de vuelta.
- El pack y el HUD comparten una única longitud de vuelta (`trackMapLapLength`, por defecto 42 unidades). El HUD ya no mantiene una simulación paralela de progreso por patinadora.
- El centro lógico del pack avanza con el mismo desplazamiento que `packCenterX` en `FixedUpdate`.
- Cuando el pack se reconstruye fuera de cámara, sus bloqueadoras reciben una coordenada equivalente a una vuelta completa más su desplazamiento físico dentro de la nueva formación. El salto de reconstrucción no se interpreta como velocidad ni como una aparición aleatoria en otro punto del mapa.
- Si la jammer rival estaba físicamente dentro del pack y viaja con él, recibe la misma coordenada lógica del nuevo punto de formación.
- Las jammers que no son trasladadas por el pack se proyectan directamente desde su posición física, así que su avance y separación relativa se actualizan en tiempo real.
- Se corrigió la proyección radial: los marcadores quedan entre los dos rieles del minimapa y la profundidad (`Y`) mueve cada punto de manera consistente hacia el carril interior/exterior.

## Verificación

- Revisadas las referencias entre `SkaterController`, `PackAIController`, `OpponentJammerAI` y `RollerDerbyHUD`.
- Confirmado que el HUD ya no integra velocidad por frame ni mantiene coordenadas de avance separadas.
- Confirmado que los dos caminos de reconstrucción del pack (bloqueadoras y jammer rival trasladada) actualizan explícitamente su coordenada lógica.
- Comprobada la estructura de llaves, paréntesis y corchetes de los scripts C# y la integridad de los ZIP.
- No se ejecutó Unity Editor ni Play Mode en este entorno; la sincronización visual y el comportamiento físico deben validarse en la escena.
