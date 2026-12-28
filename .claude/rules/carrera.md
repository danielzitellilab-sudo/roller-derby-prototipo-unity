---
paths:
  - "Assets/RollerDerby/Scripts/{AI,Skaters,World,Core,Input,UI}/**"
---
# Partido

- `RollerDerbyBootstrap.BuildPrototype` crea y conecta todo por código. El orden de los `Configure` importa: el HUD recibe la identidad de los equipos después de crear a las patinadoras.
- Pista modular, reciclado de bloques, física, IA y minimapa están muy ajustados entre sí. No los cambies si el pedido no lo requiere, y avisá si hace falta tocarlos.
- Las stats salen del catálogo mediante `GetMatchPlayer` y `GetEffectiveStats`. Los valores fijos de `Create*Stats` son solo el respaldo.
- El movimiento se aplica en `FixedUpdate` sobre `Rigidbody2D`, no sobre `transform`.
- Evitá asignar memoria por frame (LINQ, strings, `new List`) en `Update` y `FixedUpdate`: el objetivo es Android a 60 fps.
- El resultado se registra una sola vez por partido, desde `JammerPassTracker`. Al volver al menú, `Time.timeScale` debe quedar en 1.
- Estos cambios no tienen tests. Decí qué hay que probar en Play Mode.
