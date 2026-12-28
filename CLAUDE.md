# Roller Derby 2D

Juego 2D de roller derby para Android. Unity **6000.0.66f2**, C# 9, uGUI, Physics2D, Input Manager clásico, Unity IAP 5.4.4.

## Mapa

Todo el código propio está en `Assets/RollerDerby/`:

| Carpeta | Contenido |
|---|---|
| `Scripts/Meta` | Perfil guardado, economía, catálogo, IAP y audio. `RollerDerbyGameRuntime` es el servicio persistente |
| `Scripts/Menu` | Controladores y vistas de `Boot` y `MainMenu` |
| `Scripts/League/Core` | Reglas de la liga en C# puro (assembly `RollerDerby.League`) |
| `Scripts/League` | `LeagueService` (conecta reglas y perfil) y `UI/` |
| `Scripts/{World,Skaters,AI,Core,Input,UI}` | Partido: pista, física, IA, controles y HUD |
| `Editor` | Herramientas del menú `Tools > Roller Derby` |
| `Tests/EditMode` | Tests NUnit de la liga, los únicos que hay |
| `Resources/RollerDerbyDatabase.json` | Catálogo de equipos y jugadoras |

Flujo de escenas: `Boot` → `MainMenu` → `RollerDerbyDemo` (el partido) → `MainMenu`.

## Fuentes de verdad

Código > `Assets/RollerDerby/CHANGELOG_V*_ES.md` más reciente > `README.md`. El `README.md` de la raíz describe la v29 y tiene partes viejas: dice que el menú se construye en runtime, pero desde la v32 está serializado.

- Menú y liga: serializados en escenas y prefabs.
- HUD y objetos del partido: creados por código al iniciar la escena.

## Verificar

Después de cambiar C#, usá la skill `verificar`. Compilación rápida, que funciona con el Editor abierto:

```
dotnet build RollerDerbyUnityPrototype29.sln -m -nologo -v q
```

Unity genera los `.csproj`: un `.cs` recién creado no se compila ahí hasta que el Editor refresque. `dotnet build` tampoco prueba escenas, prefabs ni comportamiento.

No digas que algo funciona si solo compiló. Indicá qué se probó y qué falta probar en Play Mode.

## Convenciones

- Namespace `RollerDerby`; `RollerDerby.League` para el núcleo de la liga.
- Código y comentarios en inglés. Textos del juego, logs y changelogs en español rioplatense.
- `Rigidbody2D.linearVelocity`, no `velocity`.
- Textos con `UnityEngine.UI.Text` y `LegacyRuntime.ttf`. No agregues TextMeshPro, Input System ni otros paquetes sin que se pida.
- Compras reales solo bajo `#if UNITY_ANDROID && !UNITY_EDITOR`.

## Cuidado

- No crees ni edites archivos `.meta`: los genera Unity. Al mover o renombrar un asset, llevá su `.meta` con él para no romper referencias.
- `Tools > Roller Derby > Install League UI` con "Regenerar" y `Create Demo Scene` pisan prefabs o escenas. No los ejecutes sin que se pida.
- Renombrar un campo serializado borra su valor en escenas y prefabs. Usá `[FormerlySerializedAs]`.
- El Editor puede tener cambios sin guardar. Antes de editar una escena o prefab en disco, confirmá que no esté abierto con cambios.
- `LegacyRuntimeFontMigration` corre sola al cargar el Editor y puede modificar escenas y prefabs. Un diff inesperado de fuentes viene de ahí.

## Contexto

- Buscá dentro de `Assets/`. Entrá a `Library/PackageCache` solo para consultar la API de un paquete.
- No leas entero `RollerDerbyDatabase.json` (281 KB): usá la skill `catalogo`.
- No leas enteras `MainMenu.unity` ni `LeaguePanels.prefab`: buscá el objeto por nombre y leé ese tramo.
- Los changelogs viejos son historia. Leé uno solo si hace falta saber por qué algo es como es.
