# Design

## Context

Ver proposal.md (Why). Estado actual relevante:

- `RoundService.Seleccionar` ordena las tarjetas de cada tema por prioridad SM-2 y toma las primeras `Size` (round-robin si son 2–3 temas). Es determinista, y la práctica no toca `ReviewSchedule`: dos rondas seguidas con los mismos temas dan las mismas tarjetas.
- `RoundsPage` ya tiene la pantalla final (`FinalScreen`) con "Practicar de nuevo" (`roundsService.repeat`, que crea una ronda en modo Selección) y "Repasar todo" como secundarias.
- `RoundDetail.topicIds` ya trae los temas ancla; `HardStartTopic.cards` trae el total de tarjetas por tema.
- `ExceptionHandlingMiddleware` traduce `ConflictException` a 409 con su mensaje.

## Goals / Non-Goals

**Goals:** recorrer los temas de una práctica sin repetir tarjetas, en la misma visita, con el criterio de orden de siempre.

**Non-Goals:** persistir la cadena (ni en BD ni en `localStorage`); cambiar el orden de selección; tocar Turbo, la selección a dedo ni "Practicar de nuevo"; mover la agenda SM-2.

## Decisions

1. **Excluir en el backend, antes de `Seleccionar`.** `CreateRoundDto` gana `ExcludeCardIds` (opcional, `null` por defecto). `CrearAsync` filtra `cards` con él justo después de cargarlas; si queda vacío, lanza `ConflictException("Ya recorriste todas las tarjetas de estos temas.")`. Si había tarjetas pero no se excluyó nada, se conserva el mensaje actual ("Esos temas no tienen tarjetas…"). *Alternativa descartada:* armarla en el frontend con `cardIds` — la ronda pasaría a modo Selección, perdería el orden SM-2 y el intercalado por tema, y quedaría en el historial con otro modo. Se ignora en el modo Selección (`CardIds`), donde no tiene sentido.
2. **La cadena vive en el estado de `RoundsPage`.** Un estado `cadena: { topicIds, size, vistas: Set<cardId> } | null`.
   - Se inicia al cerrar una ronda por temas si no hay cadena (cubre también una ronda retomada del historial): `topicIds` de la ronda, `vistas` = sus tarjetas.
   - "Otra ronda" crea la ronda con `excludeCardIds = vistas` y suma sus tarjetas a `vistas`.
   - "Practicar de nuevo" no la toca (repite tarjetas ya vistas).
   - Se descarta al volver a la configuración o al armar una ronda eligiendo tarjetas. Nada se guarda: D7 sigue intacta.
3. **N sin ver se calcula en el frontend:** suma de `cards` de los temas de la cadena menos `vistas.size`. Es un dato de interfaz; la verdad sobre "no queda ninguna" la tiene el backend (409). Si el 409 llega igual (p. ej. se borraron tarjetas), la pantalla pasa al estado "Ya recorriste todas…" en vez de mostrar error.
4. **Visibilidad:** solo si la ronda cerrada es `PorTema` o `Intercalada`, o si es una repetición (Selección) dentro de una cadena ya iniciada. Nunca en Turbo ni en selección a dedo sin cadena.
5. **Aviso de ronda corta:** si N < tamaño, la ronda nueva muestra "Quedan N sin ver" (mismo estilo que el aviso del setup).
6. **Fix del test intermitente.** `GetNota_Con_Sesion_Cuyo_Tema_Ya_No_Existe_Expone_Solo_La_Fecha` deja de usar `SeedAsync` (que guarda DESPUÉS de la lambda) y siembra con su propio scope: abrir conexión → `PRAGMA foreign_keys = OFF` → `SaveChangesAsync` → `PRAGMA foreign_keys = ON` en `finally`. Así la conexión vuelve al pool con la FK activa y el `SET NULL` de `Borrar_La_Sesion_…` se cumple siempre.

## Risks / Trade-offs

- [`HardStartTopic.cards` cuenta distinto que la consulta del backend] → N sería aproximado. Mitigación: el 409 manda; el test de endpoint fija que excluir todas las tarjetas del tema da 409.
- [Lista de exclusión larga en el body] → una cadena recorre como mucho los temas elegidos (decenas o pocos cientos de ids); aceptable.
- [Encadenar rondas sin pausa = práctica masiva (ficha 1)] → botón secundario, final natural de la cadena y el aviso existente "Mejor tras un descanso o mañana".
- [El 409 nuevo se ve como "No se pudo conectar…"] → no aplica aquí: la pantalla lo intercepta (decisión 3). El problema general de los 4xx sigue en BACKLOG 1b.
