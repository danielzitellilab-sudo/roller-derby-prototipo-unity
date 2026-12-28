---
name: cerrar-version
description: Escribe el changelog de una versión nueva a partir del diff real.
argument-hint: "[número de versión]"
disable-model-invocation: true
---
# Cerrar versión $ARGUMENTS

1. Si no hay número, usá el siguiente al mayor `CHANGELOG_V*_ES.md` de `Assets/RollerDerby/`. Si ese archivo ya existe, preguntá antes de pisarlo.
2. Revisá los cambios reales desde el commit que agregó el changelog anterior: `git log`, `git diff --stat` y los diffs relevantes. Incluí lo que esté sin commitear.
3. Ejecutá la skill `verificar`.
4. Escribí `Assets/RollerDerby/CHANGELOG_VNN_ES.md` con estas secciones, y omití las que no apliquen:
   - `# Changelog vNN — Título`
   - `## Objetivo`
   - `## Instalación`, si hay pasos manuales en el Editor
   - `## Cambios`
   - `## Archivos agregados` y `## Archivos modificados`
   - `## Validación`: qué se ejecutó, con qué resultado, y qué queda sin probar
5. No crees el `.meta`: lo genera Unity.
6. Mostrá el changelog y proponé el mensaje de commit. Commit, tag y push solo si se piden.

Describí lo que muestra el diff, no lo que se planeó.
