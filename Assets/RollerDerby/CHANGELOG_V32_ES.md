# Changelog v32 - Interfaz realmente serializada

## Corrección principal

La v31 incluía un script de Editor como único mecanismo para generar la interfaz, pero el ZIP no contenía los prefabs ni la jerarquía UI en `MainMenu.unity`. Por eso la escena seguía vacía al abrir el proyecto.

En v32 se elimina ese paso y se guardan directamente los objetos de interfaz:

- `MainMenu.unity` contiene Canvas, CanvasScaler, GraphicRaycaster, EventSystem, HomePage, OverlayLayer, los siete paneles y sus botones, textos, imágenes y contenedores.
- `MainMenuView` y `MainMenuController` están agregados al Canvas y sus referencias ya están asignadas en el YAML de la escena.
- `Boot.unity` contiene Canvas, cámara, barra de progreso y las referencias reales de `BootSceneView`.
- Se crean seis prefabs bajo `Assets/RollerDerby/Prefabs/UI/`: cuatro variantes de PlayerCard, MenuButton y MenuToggle.
- Las listas usan `HorizontalLayoutGroup`; la reserva usa `ScrollRect` y `RectMask2D`.
- Se elimina `EditableMenuSceneBuilder.cs`; ya no hay que ejecutar un menú para crear la UI.

## Código

`MainMenuController` permanece como controlador de flujo y datos. Solo se cambió el mensaje de validación para que indique revisar referencias en el Inspector. No se agregaron llamadas de creación de UI a runtime.

## Preservación

`RollerDerbyDemo.unity`, los scripts de carrera, el JSON de equipos/jugadoras, IAP y economía no se modificaron.
