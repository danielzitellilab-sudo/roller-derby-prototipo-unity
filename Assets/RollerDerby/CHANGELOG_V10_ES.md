# Roller Derby 2D — Cambios v10

## Formación más compacta y estable
- Slots de las ocho blockers más cercanos, con cuatro carriles escalonados y menor dispersión horizontal/profundidad.
- Umbrales de reagrupamiento más estrictos y mayor velocidad de retorno a posiciones.
- La cohesión defensiva se calcula en una distancia más corta para evitar considerar unidas a jugadoras realmente separadas.

## Límites de pista
- Las blockers usan un margen adicional respecto de los límites de profundidad para mantener el sprite y el collider dentro de los rieles.
- Las posiciones iniciales y los destinos de IA respetan ese margen.

## Sin teletransporte en pantalla
- El reagrupamiento visible siempre ocurre mediante desplazamiento físico.
- El hard reset y la reconstrucción instantánea del pack sólo se permiten cuando todos los blockers de ambos equipos están completamente fuera del viewport.
- El ciclo circular espera a que el pack completo esté fuera de pantalla antes de reconstruirlo por delante.

## Correcciones de compilación solicitadas
- HUD utiliza `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")` directamente.
- `SkaterController` expone `public int defensiveCohesionCount;`.
- `SkaterCollisionHandler` y demás referencias usan el nombre de campo `defensiveCohesionCount`.
