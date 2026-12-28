# Roller Derby 2D — Cambios v9

## Reagrupamiento y reconstrucción del pack

- El centro del pack ahora es un ancla de mundo estable. Ya no se recalcula a partir del promedio de blockers dispersas, evitando que la formación persiga su propia dispersión.
- Se incorporó un estado explícito de reagrupamiento. Cuando el pack supera límites configurables de extensión horizontal/profundidad o varias blockers quedan demasiado lejos de sus posiciones asignadas, la IA pausa las tácticas individuales y vuelve a formar el pack.
- Durante el reagrupamiento, cada blocker recibe un slot fijo y acelera hacia él. Si la física impide completar la formación dentro del tiempo configurado, se ejecuta un reset físico determinista de las blockers a sus slots.
- Si el grupo de blockers sale de la cámara mientras la jammer ya avanzó más allá del pack, se inicia el ciclo de pista y, al finalizar la demora, el pack vuelve a aparecer por delante completamente rearmado; no se conserva una disposición rota.
- Al completar cada vuelta, se reconstruye la formación estándar de las ocho blockers en lugar de desplazar la forma anterior.
- Se conserva la IA normal de apertura para compañeras y la pared defensiva para contrarias una vez finalizado el reagrupamiento.

## Parámetros configurables en PackAIController

- `maxFormationHorizontalSpan`: extensión horizontal máxima antes de rearmar.
- `maxFormationDepthSpan`: extensión en profundidad máxima antes de rearmar.
- `displacedBlockerDistance`: distancia desde el slot asignado que cuenta como dispersión.
- `displacedBlockersToTriggerReform`: cantidad de blockers desviadas necesaria para activar el reagrupamiento.
- `reformSpeedScale`: rapidez de retorno a la formación.
- `reformArrivalRadius`: tolerancia para considerar que una blocker llegó a su slot.
- `reformHardResetAfter`: tiempo máximo antes de teletransportar a los slots a las blockers que quedaron atascadas.
- `offscreenResetMargin`: margen de cámara para detectar que el pack quedó fuera de pantalla.

## Nota de validación

Se revisó la estructura del código y las referencias a los componentes del prototipo. La compilación y la prueba física deben confirmarse dentro de Unity Editor 2022.3 LTS.
