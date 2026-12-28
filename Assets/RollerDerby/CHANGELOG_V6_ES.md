# Roller Derby 2D — Cambios v6

## 1. Pack más compacto y con resistencia compartida
- Las blockers de ambos equipos apuntan a una formación más compacta, con carriles de profundidad reducidos y posiciones X alternadas para no superponer sus colliders.
- Se calcula la cantidad de blockers aliadas cercanas a cada blocker.
- La masa física efectiva aumenta según la cohesión del grupo.
- La resistencia al desplazamiento escala de forma no lineal con el apoyo: dos o más blockers cercanas forman una pared mucho más difícil de empujar.
- Una blocker aislada todavía puede ceder ante un impacto suficientemente fuerte; acelerar contra un grupo compacto ya no debería desplazarlo en cadena.

## 2. Pack circular
- Al superar el borde delantero de todo el pack, la jammer continúa avanzando sin teletransportarse.
- La cámara sigue a la jammer activa.
- Tras una demora configurable, todas las blockers se desplazan juntas a una posición por delante de la jammer, conservando la forma del pack.
- El pack reaparece desde la derecha y vuelve a quedar delante de la jammer, simulando una pista circular. La distancia se adapta al ancho visible de la cámara para mantener ese punto de entrada en pantallas apaisadas y verticales.
- Las guías de pista tienen una longitud extensa para que el desplazamiento de cámara no deje atrás las líneas.

## 3. Puntuación
- Se eliminó el teletransporte de la jammer del jugador detrás del pack después de sumar un pase.
- La puntuación sigue registrándose al superar las blockers contrarias.
- La reaparición del pack por delante rearma naturalmente la próxima pasada cuando la jammer queda detrás de la nueva formación.

## Parámetros configurables
En `PackAIController`:
- `compactFormationDepthSpan`: profundidad de la formación compacta.
- `cohesionRadius`: radio para contar blockers que colaboran en la defensa.
- `packLoopDelay`: demora antes de que el pack reaparezca.
- `packReappearAheadDistance`: distancia a la que reaparece por delante de la jammer.
- `packExitClearance`: cuánto debe superar la jammer el borde delantero para iniciar el ciclo.

## Prueba
Abrir el proyecto con Unity 2022.3 LTS, ejecutar `Tools > Roller Derby > Create Demo Scene` y presionar Play.
