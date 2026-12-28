# Hotfix v28 — OpponentJammerAI

## Corrección

- Eliminada la referencia residual a `spriteRenderer.flipX` en `BeginTrackTurn()`.
- El marcador circular de la jammer rival se había retirado en v27, pero quedaba una instrucción que intentaba acceder a un campo ya eliminado. Esto provocaba `CS0103` e impedía compilar `OpponentJammerAI.cs`.
- No se modifica el comportamiento de movimiento, los perfiles/stats, el efecto visual (que sigue eliminado), la pista modular, el reciclado de bloques ni la sincronización del HUD.

## Alcance

Únicamente se modifica `Assets/RollerDerby/Scripts/AI/OpponentJammerAI.cs` respecto de v27.
