# Interfaz editable v32

La UI ya está serializada en escenas y prefabs. No hace falta ejecutar ninguna herramienta ni menú de Editor para crearla.

## Escenas

- `Assets/RollerDerby/Scenes/Boot.unity`: cámara, Canvas de carga, barra de progreso y `BootSceneView` con referencias serializadas.
- `Assets/RollerDerby/Scenes/MainMenu.unity`: cámara, EventSystem, Canvas y toda la jerarquía de menú.
- `Assets/RollerDerby/Scenes/RollerDerbyDemo.unity`: escena de carrera sin cambios.

## Jerarquía de MainMenu

`MainMenuUIRoot` contiene `MainMenuView` y `MainMenuController`. Debajo del Canvas están `HomePage` y `OverlayLayer`. Este último contiene los paneles `OptionsPanel`, `PreMatchPanel`, `TeamManagementPanel`, `PlayerDetailPanel`, `StorePanel`, `WheelPackResultPanel` y `PlayerPackResultPanel`.

Cada botón, texto, imagen, panel y contenedor es un GameObject de escena con `RectTransform` editable. Los campos de `MainMenuView` ya están asignados en el Inspector.

## Prefabs reutilizables

En `Assets/RollerDerby/Prefabs/UI/`:

- `PlayerCardMatch.prefab`
- `PlayerCardStarter.prefab`
- `PlayerCardReserve.prefab`
- `PlayerCardReward.prefab`
- `MenuButton.prefab`
- `MenuToggle.prefab`

Cada tarjeta tiene su propio tamaño y distribución en Prefab Mode. Todas implementan `PlayerCardView`; el controlador instancia estos prefabs para las listas que dependen de los datos. `MenuButton` y `MenuToggle` quedan como plantillas reutilizables para agregar controles nuevos. Los botones y toggles que ya aparecen en MainMenu son GameObjects de escena independientes para que puedas ajustar cada tamaño, posición y etiqueta directamente. No se crean componentes visuales por código durante Play Mode.

## Ajustes habituales

- Posición/tamaño de botón: seleccionar el GameObject `...Button` y editar su `RectTransform`.
- Tipografía: seleccionar el hijo `..._Label` o cualquier objeto `Text`.
- Color de panel: seleccionar el objeto `...Panel` y editar el componente `Image`.
- Distribución de tarjetas: editar el `HorizontalLayoutGroup` del contenedor.
- Diseño de una tarjeta: abrir el prefab correspondiente en Prefab Mode.

No hay que ejecutar `Tools > Roller Derby > Build Editable Menu UI`; ese generador fue retirado. Los objetos ya vienen guardados en el ZIP.
