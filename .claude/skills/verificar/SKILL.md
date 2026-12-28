---
name: verificar
description: Compila el proyecto Unity, revisa la consola del Editor y corre los tests EditMode. Usar después de cambiar C#, asmdef, prefabs o escenas, antes de dar una tarea por terminada, o cuando se pida compilar, testear o ver errores de Unity.
---
# Verificar

Elegí el camino según lo que esté disponible.

## A. Editor abierto y MCP `unityMCP` conectado

1. `refresh_unity` y esperá a que termine de compilar.
2. `read_console`, solo errores. Si hay errores de compilación, frená acá.
3. `manage_tools(action="activate", group="testing")`. Hace falta una vez por sesión.
4. `run_tests` en EditMode y consultá `get_test_job` hasta que termine.
5. `read_console` otra vez, por errores que aparezcan durante los tests.

## B. Editor abierto, sin MCP

```
dotnet build RollerDerbyUnityPrototype29.sln -m -nologo -v q
```

No incluye los `.cs` creados desde el último refresco del Editor: comprobá que el archivo figure en el `.csproj`. Los tests no se pueden correr por este camino. Pedí que se corran en `Window > General > Test Runner`.

## C. Editor cerrado

Solo si ningún proceso `Unity.exe` tiene abierto este proyecto. `Temp/UnityLockfile` puede quedar de un cierre forzado, así que mirá los procesos. No cierres el Editor por tu cuenta.

```powershell
$out = Join-Path $env:TEMP 'rollerderby-tests'
New-Item -ItemType Directory -Force $out | Out-Null
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.0.66f2\Editor\Unity.exe'
$p = Start-Process $unity -Wait -PassThru -ArgumentList "-batchmode -projectPath `"$PWD`" -runTests -testPlatform EditMode -testResults `"$out\results.xml`" -logFile `"$out\unity.log`""
$p.ExitCode
```

No agregues `-quit`: corta los tests. Corré esto en segundo plano y desde la raíz del proyecto. Si no se crea `results.xml`, buscá `error CS` en el log.

## Informe

- Compilación: correcta o errores con `archivo:línea`.
- Tests: pasados y fallidos, con el mensaje de cada fallo.
- Qué no se verificó: Play Mode, Android, compras o aspecto visual.

Solo la liga tiene tests. Si el cambio fue en otra parte, decí que los tests no lo cubren.
