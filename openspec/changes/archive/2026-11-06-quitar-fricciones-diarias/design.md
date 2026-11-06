# Design

## Context

Ver proposal.md (Why). Todo el cambio vive en el frontend. Estado actual relevante:

- `App.tsx` tiene una ruta comodín `*` que lleva a `/`. Por eso los enlaces viejos `/repaso` y `/rondas` caen en el tablero sin aviso.
- `StudyPage` ya lee `?subject=` y se lo pasa a `SetupForm` como `subjectIdInicial`. El tema empieza vacío.
- `StudyPage` consulta `/pendiente` antes de mostrar el formulario, así que un pomodoro pendiente ya tiene prioridad sobre el Setup.
- `SetupForm` ya recuerda el modo (temporizador/cronómetro) en `localStorage`. Este change copia ese patrón para el tamaño de ronda.
- "Practicar de nuevo" (`POST /api/rondas/{id}/repetir`, barajado en el backend) solo se muestra dentro de `RoundReviewWithAi`, y solo cuando `importado` es verdadero.

## Goals / Non-Goals

**Goals:** quitar la fricción mecánica sin tocar backend, esquema ni API, y sin quitar ninguna decisión que sea aprendizaje.

**Non-Goals:** arrancar el foco sin pasar por el Setup; recordar los temas de la ronda; "Saltar descanso"; cambiar los endpoints `/api/rondas` (son valores congelados).

## Decisions

1. **Redirección con un componente que conserva la query.** Las rutas `/repaso` y `/rondas` se declaran explícitamente y montan un pequeño `LegacyRedirect to="/mezclas"`, que reenvía `location.search` con `<Navigate replace>`. Un `<Navigate>` estático perdería los parámetros. *Alternativa descartada:* quitar la ruta comodín, porque una ruta desconocida dejaría una pantalla en blanco.
2. **El tema prellenado se valida contra los temas cargados.** `SetupForm` recibe `topicIdInitial`. Cuando llegan los temas de la materia, lo aplica solo si pertenece a ella; si no, el tema queda vacío y no se muestra ningún error. Se aplica una sola vez, para que después el usuario pueda cambiarlo libremente. Así se respeta la regla existente de que el atajo marcado deja de verse marcado si se cambia el tema.
3. **No auto-arrancar.** Decisión tomada con Irving en explore: el clic de "Empezar" es fricción útil (panel hard-start, LHTL ficha 19; objetivo de Trabajo).
4. **"Practicar de nuevo" sube al cierre de ronda.** La acción y su aviso se mueven al bloque del cierre en `RoundsPage` (siempre visible con la ronda cerrada) y se quita la condición `importado` de `RoundReviewWithAi`, para que el botón no aparezca dos veces. Reutiliza `roundsService.repeat`.
5. **Tamaño de ronda en `localStorage`** con su propia clave, leído con un valor por defecto de 15 y normalizado a 10|15 (si el valor guardado es inválido, se usa 15). Guardado por navegador: no hace falta esquema.
6. **Renombre a "Interrumpir".** Se cambian el botón y el `confirmLabel` del diálogo ("Sí, interrumpir"). Los comentarios que citan el nombre viejo se actualizan. La terminología de la UI se revisa contra `GLOSARIO.md`.

## Risks / Trade-offs

- [El botón de la ronda repetida aparece sin haber descansado y puede invitar a la práctica en bloque] → Se conserva el aviso "mejor tras un descanso o mañana", y la ronda nueva se baraja.
- [Tests existentes que buscan "Terminar/emergencia" por nombre] → Se actualizan en la misma tarea del renombre, primero en rojo.
- [El `topic` prellenado llega antes de que carguen los temas] → Se aplica en el efecto que carga los temas, no en el estado inicial.
