# Versión 24 — visibilidad de patinadoras y escala visual de la pista

## Objetivo

Corregir la desaparición visual de personajes en ciertos carriles y suavizar la presencia visual de la superficie de la pista, sin modificar la sincronización del minimapa ni el reciclado/instanciación de bloques introducidos en v23.

## Cambios

### Renderizado y visibilidad
- La superficie de la pista tenía `sortingOrder = -30`, mientras `DepthSorter` asigna órdenes dinámicos según la profundidad Y. En el carril superior, las patinadoras podían recibir un orden inferior a -30; como resultado, la superficie opaca se dibujaba por encima de sus sprites y parecía que desaparecían.
- La superficie ahora usa `sortingOrder = -5000` y los rieles/guías usan órdenes cercanos a -4900. Esto los mantiene por debajo del rango de orden dinámico de las patinadoras, sus barras de stamina y sus efectos.
- No se desactivan ni se ocultan `SpriteRenderer` de los personajes; el arreglo corrige la causa de oclusión en el orden de dibujo.

### Escala visual de la pista
- La superficie visual se retrae ligeramente respecto de los rieles (`visualShoulderWidth = 0.18` unidades), dejando un hombro visible a cada lado.
- Se reduce el contraste de la superficie mediante `surfaceOpacity = 0.62` para que la pista no parezca ocupar más espacio del que realmente delimitan los rieles.
- Estos ajustes son visuales: no cambian `laneLimit`, el ancho físico jugable, los colisionadores de los rieles ni el tamaño de los personajes.

## Sistemas preservados intencionalmente
- No se modificaron `lapLength`, `blockCount`, `BuildInitialBlocks`, `CreateBlock` en su estructura de colocación, ni el reciclado de bloques de `LateUpdate`.
- No se modificó `ProjectWorldPositionToMap` ni la lectura directa de `Transform.position` usada por el HUD.
- No se modificó el rebase del pack por una longitud exacta de vuelta ni la lógica de la jammer rival.

## Validaciones
- Diff del código confirma que los cambios en `TrackWorldLoop` se limitan a apariencia de superficie y órdenes de renderizado.
- Se comprobó el balance de llaves, paréntesis y corchetes de los 19 scripts C#.
- Se comprobó la integridad de los ZIP con `unzip -t`.
- No se ejecutó Unity Editor ni Play Mode en este entorno; la visibilidad en escena debe confirmarse en la prueba del proyecto.
