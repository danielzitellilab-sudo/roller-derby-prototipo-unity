# Roller Derby 2D — Cambios v8

## Corrección de la defensa del pack

- Se corrigió la formación defensiva rival que concentraba a las cuatro blockers en una misma coordenada X y las hacía solaparse físicamente.
- Las blockers ahora mantienen dos columnas alternadas y cuatro carriles distribuidos a lo ancho de la pista.
- La blocker más cercana al carril previsto de la jammer puede avanzar hacia esa trayectoria; las demás conservan sus carriles para no abrir huecos ni colapsar unas sobre otras.
- La pared rival permanece formada también después de una pasada. La detección de amenaza ajusta la anticipación, pero no desactiva la formación defensiva.
- Se corrigieron las posiciones iniciales para que los colliders no nazcan superpuestos.
- Los contactos accidentales entre compañeras ya no consumen stamina. Los contactos contra rivales siguen aplicando su coste normal.
- La separación física entre blockers elimina las colisiones repetidas entre compañeras que podían agotar su stamina y dejarlas inmóviles.

## Jammer rival: giro continuo

- Se eliminó el respawn que teletransportaba a la jammer rival detrás del pack, desactivaba su collider y la hacía reaparecer.
- Después de completar su pasada, la jammer rival describe una curva ovalada hacia el lado posterior del pack.
- El centro de esa curva sigue al pack de forma gradual si el pack avanza mediante el efecto de pista circular.
- La jammer vuelve a entrar desde atrás y comienza una nueva pasada.
- El sprite se orienta durante el giro y conserva el aro amarillo y el rótulo `RIVAL JAMMER`.
- La transición de giro solo termina cuando la jugadora alcanza el punto final de la curva, evitando cortar el movimiento antes de llegar.

## Notas

- Se conserva el movimiento, el sistema de stamina, el gesture, el breakthrough, el pase de Pivot de un solo uso y el reloj de partido.
- La versión fue revisada estructuralmente y los ZIP fueron generados; hace falta abrirla en Unity 2022.3 LTS para comprobar compilación y comportamiento físico real.
