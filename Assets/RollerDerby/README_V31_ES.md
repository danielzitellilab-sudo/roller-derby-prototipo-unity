# Guía de edición de la interfaz — v31

## Primera apertura del proyecto

1. Abrí el proyecto con Unity 6.2.
2. Esperá a que termine la compilación de scripts.
3. En el menú superior elegí **Tools → Roller Derby → Build Editable Menu UI**.
4. Confirmá la regeneración. El proceso guarda cambios pendientes antes de reemplazar `Boot.unity` y `MainMenu.unity`.
5. Unity crea los prefabs de interfaz y abre `MainMenu.unity`.

La herramienta corre en modo Editor. No construye los paneles ni los controles durante Play Mode. La generación se hace una vez sobre los archivos persistentes del proyecto.

## Dónde editar

`Assets/RollerDerby/Prefabs/UI/`

- `MainMenuUIRoot.prefab`: Canvas, página principal y paneles anidados.
- `OptionsPanel.prefab`: panel y controles de sonido y música.
- `PreMatchPanel.prefab`: comparación de equipos y contenedores de tarjetas.
- `TeamManagementPanel.prefab`: titulares, reserva y Scroll View.
- `PlayerDetailPanel.prefab`: retrato, datos, mejoras e incorporación al equipo.
- `StorePanel.prefab`: productos de ruedas y compra de sobres.
- `WheelPackResultPanel.prefab`: resultado de sobre con recursos.
- `PlayerPackResultPanel.prefab`: resultado de sobre con una jugadora.
- `MenuButton.prefab` y `MenuToggle.prefab`: controles base reutilizables.
- `PlayerCardMatch.prefab`: tarjeta compacta para la pantalla previa al partido.
- `PlayerCardStarter.prefab`: tarjeta de titulares en gestión de equipo.
- `PlayerCardReserve.prefab`: tarjeta compacta para la reserva.
- `PlayerCardReward.prefab`: tarjeta grande para mostrar una jugadora obtenida.

Las tarjetas comparten el componente `PlayerCardView`, pero cada variante tiene sus propios `RectTransform` y tamaños guardados en el prefab. Para cambiar el aspecto o tamaño de una presentación, editá su prefab en Prefab Mode; el controlador no vuelve a calcular ni sobrescribe esas dimensiones.

Los paneles están anidados como instancias de prefab dentro de `MainMenuUIRoot`. Podés abrir cada uno con Prefab Mode y ajustar composición, anchors, posiciones, colores, tipografías, imágenes y componentes. Los botones y toggles también usan prefabs base.

La escena `Boot.unity` contiene un Canvas y los objetos de carga como objetos reales de la escena: fondo, títulos, barra y etiqueta de estado. Sus referencias se muestran en `BootSceneView`.

## Qué queda en código

- `MainMenuController`: conecta eventos, navega entre pantallas, solicita mejoras/compras y actualiza datos.
- `MainMenuView`: referencias serializadas hacia los objetos de la escena y los prefabs.
- `PlayerCardView`: recibe los datos de cada jugadora y actualiza los campos existentes de la tarjeta. No modifica geometría.
- `BootSceneController`: actualiza el progreso de la carga.
- `BootSceneView`: referencias a la barra y al texto de carga.

El único objeto visual que se instancia repetidamente en Play Mode es una de las variantes de `PlayerCard` ya definida como prefab. Es necesario porque la cantidad de tarjetas depende de la reserva disponible y del equipo rival seleccionado. No se crean `GameObject`, `Text`, `Image`, `Button`, `Toggle`, Canvas ni paneles desde los controladores de runtime.

## Importante

**No vuelvas a ejecutar `Build Editable Menu UI` después de personalizar el diseño**, porque el comando reconstruye los prefabs y las escenas de menú con sus valores iniciales. Usalo solo para la conversión inicial o para restaurar deliberadamente el layout base.

`RollerDerbyDemo.unity` y los sistemas de carrera no se modifican con esta herramienta.
