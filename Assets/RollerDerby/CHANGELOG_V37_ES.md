# Changelog v37 — Fuente LegacyRuntime

## Objetivo
Unificar todas las fuentes de los textos uGUI del proyecto en `LegacyRuntime.ttf`, que es la fuente built-in que Unity recomienda usar en las versiones actuales cuando `Arial.ttf` ya no está disponible.

## Cambios
- Se agregó `Editor/LegacyRuntimeFontMigration.cs`.
- La migración se ejecuta automáticamente al abrir/cargar el proyecto en Unity Editor; no requiere usar un comando del menú Tools.
- Recorre todas las escenas (`*.unity`) y todos los prefabs (`*.prefab`) dentro de `Assets`.
- Para cada componente `UnityEngine.UI.Text`, asigna `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")`.
- Guarda únicamente escenas y prefabs en los que haya cambiado al menos una fuente.
- El HUD de carrera ya carga `LegacyRuntime.ttf`; se mantiene sin cambios.

## Alcance
No se modificaron las escenas, sus jerarquías, el diseño de los paneles, la base de datos, la economía, la física, la pista modular, el reciclado de bloques ni el minimapa. El único archivo nuevo de código es la migración de Editor y su `.meta`.

## Validación estática
- No quedan llamadas a `GetBuiltinResource<Font>("Arial.ttf")` ni otras solicitudes explícitas de Arial en scripts del proyecto.
- Se identificaron 79 referencias serializadas a fuentes uGUI en los archivos existentes: 57 en escenas y 22 en prefabs.
- El script de migración cubre todas las escenas y prefabs bajo `Assets`, incluidos los que se agreguen más adelante.
- No se ejecutó Unity Editor en este entorno; la reasignación y el guardado efectivos se ejecutan automáticamente al abrir el proyecto en Unity.
