---
name: catalogo
description: Consulta, edita y valida equipos y jugadoras de RollerDerbyDatabase.json sin leer el archivo entero. Usar para balancear stats, transferir jugadoras, agregar equipos o revisar el catálogo.
---
# Catálogo de equipos y jugadoras

Archivo: `Assets/RollerDerby/Resources/RollerDerbyDatabase.json`, con 51 equipos y 265 jugadoras. No lo leas entero.

## Consultar y validar

```
powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/catalogo/scripts/validar-catalogo.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/catalogo/scripts/validar-catalogo.ps1 -Id TEAM_002
```

Con `-Id` muestra un equipo con su plantel, o una jugadora con sus stats. Sin `-Id` valida todo y termina con código 1 si hay errores.

## Editar

- Para pocos registros, ubicá el `id` con Grep, leé ese tramo y usá Edit.
- Para cambios masivos, usá un script de Node que conserve sangría de 2 espacios y UTF-8 sin BOM. No uses `ConvertTo-Json` de PowerShell: cambia el formato de todo el archivo.
- Validá siempre después, y revisá que `git diff --stat` muestre solo lo esperado.

## Reglas

- IDs: `HOME_CLUB` y `TEAM_NNN` para equipos; `OWNNNN` para jugadoras propias y `RIVNNN_NN` para rivales.
- No renombres IDs: están guardados en los perfiles.
- `rosterOrder`: 0 jammer, 1 a 3 blockers, 4 pivot. Los rivales tienen exactamente cinco.
- `OWN001` a `OWN005` son la alineación inicial. Las demás `OWN` salen en sobres.
- Los campos de `stats` deben existir en `SkaterStats` (`Scripts/Core/RollerDerbyTypes.cs`). `JsonUtility` ignora en silencio los nombres mal escritos.
- El catálogo no modifica el progreso ya guardado.
