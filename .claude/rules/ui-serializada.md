---
paths:
  - "Assets/RollerDerby/Scripts/Menu/**"
  - "Assets/RollerDerby/Scripts/League/UI/**"
  - "Assets/RollerDerby/Editor/**"
  - "Assets/RollerDerby/Prefabs/**"
  - "Assets/RollerDerby/Scenes/**"
---
# UI de menú y liga

- La UI vive en escenas y prefabs para poder editarla en el Inspector. Los controladores enlazan eventos y rellenan datos; no crean UI ni fijan tamaños en runtime.
- Las clases `*View` solo guardan referencias y muestran datos. La lógica va en `*Controller`.
- Las listas instancian prefabs de fila o tarjeta dentro de contenedores que ya existen.
- `MenuUIFactory` la usa solo `LeagueUIBuilder`, desde el Editor. No la llames en runtime.
- Una referencia nueva en una View queda en null hasta asignarla en el Inspector. Agregala a la validación del controlador y avisá que falta asignarla.
- Toda suscripción a un evento de `RollerDerbyGameRuntime` se quita en `OnDestroy`: el runtime sobrevive al cambio de escena.
- Las herramientas de Editor no regeneran prefabs sin confirmación.
