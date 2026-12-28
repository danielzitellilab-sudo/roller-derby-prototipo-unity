# Roller Derby — Versión 31

## Objetivo

Separar la interfaz de menú de la lógica de los controladores para que la composición visual, las dimensiones y los controles se puedan editar directamente en escenas y prefabs.

## Cambios

- `MainMenuController` ahora solo enlaza eventos, navega entre pantallas, actualiza datos y rellena contenedores existentes.
- `BootSceneController` actualiza referencias a una barra y un texto existentes en la escena.
- Se incorporan `MainMenuView`, `BootSceneView` y `PlayerCardView` como componentes de enlace de interfaz.
- Se elimina `MenuUIFactory`, que creaba Canvas, imágenes, textos, botones, toggles y overlays durante Play Mode.
- Se añade `EditableMenuSceneBuilder`, herramienta de Editor que crea los prefabs y las escenas persistentes fuera de Play Mode.
- Los paneles estáticos se separan en prefabs: opciones, prepartido, gestión de equipo, detalle de jugadora, tienda y resultados de sobres.
- Los botones y toggles usan `MenuButton.prefab` y `MenuToggle.prefab`.
- Las tarjetas repetibles se dividen en cuatro prefabs de presentación: `PlayerCardMatch`, `PlayerCardStarter`, `PlayerCardReserve` y `PlayerCardReward`.
- Cada variante de tarjeta guarda sus dimensiones y la geometría de sus elementos en el prefab. `PlayerCardView` ya no calcula ni modifica tamaños durante Play Mode.
- `MainMenuUIRoot.prefab` contiene el Canvas, la página inicial y las instancias de los paneles modulares, con sus referencias enlazadas en `MainMenuView`.
- `Boot.unity` contiene el Canvas y los elementos de carga como objetos reales de escena.
- Se conserva el flujo Boot → MainMenu → RollerDerbyDemo.

## Cómo generar la jerarquía editable

Al abrir el proyecto en Unity 6.2:

1. Esperá a que termine la compilación de scripts.
2. Ejecutá **Tools → Roller Derby → Build Editable Menu UI**.
3. Confirmá el proceso. Se generan los prefabs, se reconstruyen `Boot.unity` y `MainMenu.unity`, y se actualizan Build Settings.
4. Abrí `MainMenu.unity`, expandí `MainMenuUIRoot` y editá los paneles desde la jerarquía o Prefab Mode.
5. Para cambiar las tarjetas, editá el prefab correspondiente al contexto. Las dimensiones están guardadas ahí; no hace falta modificar el controlador.

El comando es una migración de edición y reconstruye el layout inicial. **No lo vuelvas a ejecutar después de personalizar prefabs y escenas**, salvo que intencionalmente quieras regenerarlos.

## Sistemas preservados

No se modificaron `RollerDerbyDemo.unity`, la pista modular, `TrackWorldLoop`, `PackAIController`, `OpponentJammerAI`, `SkaterController`, la física, el reciclado de bloques ni la sincronización geométrica del minimapa. Tampoco se modificaron la economía, la base JSON ni IAP.

## Verificación y limitaciones

Se revisaron las referencias del `MainMenuView`, la presencia de los cuatro prefabs de tarjeta en el builder, la ausencia de creación de UI en los controladores runtime, los GUID y que la escena de carrera y los sistemas principales permanezcan idénticos a v30.

El entorno no tiene Unity Editor ni compilador C# instalado. Por ello no fue posible ejecutar el comando de migración, compilar dentro de Unity o probar Play Mode. Los prefabs y la jerarquía final de `Boot.unity` y `MainMenu.unity` se generan al ejecutar el comando indicado dentro del Editor.
