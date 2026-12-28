---
paths:
  - "Assets/RollerDerby/Scripts/Meta/**"
  - "Assets/RollerDerby/Scripts/League/LeagueService.cs"
---
# Perfil, economía e IAP

- El perfil está en `Application.persistentDataPath/roller_derby_profile.json`. Los perfiles existentes deben seguir cargando: a cada campo nuevo dale un valor por defecto y reparalo en `NormalizeSave`. No renombres ni quites campos sin migrar.
- No borres ni edites el perfil real para probar. Es el progreso de quien juega.
- Las ruedas se modifican solo en `RollerDerbyGameRuntime`. Patrón: validar, modificar, `SaveGame()`, `DataChanged`.
- Resultado de liga, recompensa y premio van en un mismo guardado, para que un cierre no deje datos a medias.
- `ResolveInterruptedMatch` corre antes del primer guardado de `LoadSave`. No cambies ese orden.
- Las compras pasan por `GrantPurchasedWheels(amount, transactionId)`, que evita otorgar dos veces la misma transacción.
- Los IDs `rollerderby_wheels_*` deben coincidir con Google Play Console. No los cambies.
- Las compras no tienen verificación en servidor. Es un límite conocido y hay que resolverlo antes de publicar.
