# Roller Derby: prototipo en Unity 6

Prototipo de un juego 2D de roller derby para Android, hecho con Unity 6 y C#. Combina partidos arcade de un minuto con gestión de plantel y un modo liga.

> **Estado: en prueba.** Los sistemas principales están armados, pero el balance, el arte y el sonido son provisorios. Todavía no hay una versión publicada.

## Cómo se juega

Controlás a la **jammer** de tu equipo. Cada vez que atravesás a las bloqueadoras rivales, de atrás hacia adelante, sumás un pase. Gana el equipo con más pases al terminar el minuto.

- **Stamina:** los choques con rivales la gastan y patinar sin chocar la recupera. Si se acaba, quedás fuera de acción hasta recuperarte.
- **Gestos:** algunos choques abren un desafío de dibujo. Si lo completás, atravesás el pack; si fallás, recibís un golpe.
- **Pivot:** una vez por partido podés pasarle el rol de jammer a tu Pivot, si está cerca.

### Controles

| Acción | Teclado | Móvil |
|---|---|---|
| Moverse a lo ancho de la pista | `W` / `S` o flechas arriba / abajo | Joystick |
| Acelerar | `Espacio` o flecha derecha | Botón |
| Frenar | `Shift` izquierdo o flecha izquierda | Botón |
| Pasar el rol a la Pivot | `Tab` | Botón |

## Qué incluye

- **Partido:** pista continua por bloques reciclados, contactos con Physics2D, IA de las bloqueadoras y de la jammer rival, HUD y minimapa.
- **Plantel:** 15 jugadoras propias con titulares, reserva y mejoras de fuerza, velocidad, agilidad y stamina.
- **Catálogo:** 50 equipos rivales y 250 jugadoras, definidos en un archivo JSON editable.
- **Liga:** 8 equipos, 7 fechas, tabla de posiciones, simulación de los demás partidos y premios.
- **Economía:** moneda del juego (ruedas), sobres y tienda con Unity IAP.
- **Perfil:** progreso guardado localmente.

## Tecnologías

Unity 6 (6000.0.66f2), C#, uGUI, Physics2D, Unity IAP 5.4.4 y Unity Test Framework (NUnit).

## Cómo abrirlo

1. Cloná el repositorio:

   ```bash
   git clone https://github.com/danielzitellilab-sudo/roller-derby-prototipo-unity.git
   ```

2. Abrí la carpeta desde Unity Hub con **Unity 6000.0.66f2** y esperá a que se instalen los paquetes.
3. Abrí `Assets/RollerDerby/Scenes/Boot.unity` y presioná Play.

El recorrido es `Boot` (carga) → `MainMenu` (menú, plantel, tienda y liga) → `RollerDerbyDemo` (partido).

## Estructura

Todo el código está en `Assets/RollerDerby/`:

| Carpeta | Contenido |
|---|---|
| `Scripts/World`, `Skaters`, `AI`, `Core`, `Input`, `UI` | Partido: pista, física, IA, reglas, controles y HUD |
| `Scripts/League` | Liga. `Core` tiene las reglas en C# puro, sin dependencias de Unity |
| `Scripts/Menu` | Pantalla de carga, menú y tarjetas de jugadoras |
| `Scripts/Meta` | Perfil, economía, catálogo, compras y audio |
| `Resources/RollerDerbyDatabase.json` | Equipos y jugadoras |
| `Tests/EditMode` | Tests de la liga |

El historial de cambios está en los archivos `CHANGELOG_V*_ES.md`.

## Editar el catálogo

En `RollerDerbyDatabase.json`, los equipos están en `teams` y las jugadoras en `players`. Cada jugadora apunta a su equipo con `teamId`. Los `id` tienen que ser únicos y no conviene cambiarlos, porque el perfil guardado los usa.

## Tests

Hay 17 tests sobre las reglas de la liga. Se corren desde `Window > General > Test Runner > EditMode`.

## Pendiente

- Reemplazar el arte provisorio y agregar música y efectos.
- Ajustar el balance de partidos, economía y resultados simulados.
- Sumar tests del partido, que hoy no tiene.
- Antes de publicar: crear los productos en Google Play y validar las compras en un servidor.

---

Desarrollado por [Daniel Zitelli](https://github.com/danielzitellilab-sudo).
