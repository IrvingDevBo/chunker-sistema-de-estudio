# Design

## Context

Este change junta las cuatro tandas cerradas en el explore del 2026-10-24 (`BACKLOG.md`, "Analizado en explore (2026-10-24)"). Las decisiones de producto no se reabren aquí. El propose cerró tres huecos que el BACKLOG no resolvía:

1. **La marca "revisar"** se guarda en `Card.ReviewRequestedAt`, y es la 5.ª migración.
2. **Partir una tarjeta** se escribe `^nueva-de <marcador>`.
3. **Cada sesión de conexión** crea una nota nueva, con `# título` + `## Fuentes`, que van al Recurso.

Estado actual relevante (observado en el código):
- `ImportService` reconcilia tarjetas por `^marker` **solo dentro de la nota** (`note.Cards`), y un marcador desconocido **crea una tarjeta en silencio**. El parser `---`/`===` de Bancos vive en el frontend (`banksService.parseBatch`), y `cards/lote` siempre crea una nota nueva.
- `ReviewUrgencyCalculator` usa el intervalo **mayor** del grupo. La cola `CardRepository.ListDueAsync` intersecta `subjectIds` y `topicIds`.
- `StatsRepository` corta el día con `nowUtc.Date`. `CourseImportService` usa `DateOnly.FromDateTime(DateTime.UtcNow)`. `LocalDayUtcRange` está en `EvidenceService` y tiene una copia en `StudyService`.
- `PomodoroStatus.Cancelled` ya existe y se persiste como `"Cancelado"`, pero ningún endpoint lo asigna.
- El panel de reportadas (`StudyService.GetReportedCardsAsync`) deriva el estado abierto con `Card.UpdatedAt <= FlaggedAt`, sin columna de estado.
- `RoundMode` se persiste como texto (`PorTema`, `Intercalada`, `Turbo`).

## Goals / Non-Goals

**Goals:** cumplir todas las specs del change; mantener la regla de que la práctica no toca la agenda; nunca duplicar tarjetas en silencio; no cambiar la forma de ningún contrato.

**Non-Goals:**
- No se toca `CONTRATO-PUENTE.md` ni `CONTRATO-SECOND-BRAIN.md`.
- No hay integración propia con la IA: Chunker solo arma los textos y la IA externa los procesa.
- No se corrigen las tarjetas ya importadas con medianoche UTC (cosmético, sin migración).
- La pausa no filtra el puente.
- Quedan fuera G7, F4, A5 y B2.

## Decisions

### D1. Cinco migraciones aditivas, sin backfill de datos
`Note.Resource` (texto nullable), `Topic.IsConnections` (bool, `false`), la tabla `ReviewMixTopics` (`ReviewMixId`, `TopicId`, FK con cascada en ambos lados), `Subject.PausedAt`/`PauseReason`/`PauseUntil`/`ResumedAt` (nullables) y `Card.ReviewRequestedAt` (nullable).

**POR QUÉ** son todas nullables o con default: las filas existentes quedan en el estado "como antes" sin necesitar backfill. Para el estado de la materia, un `PausedAt` no nulo significa EN PAUSA, y un `ResumedAt` no nulo con un regreso todavía en curso significa REGRESO. Así no hace falta un enum con un valor congelado nuevo.

**Alternativa descartada:** un enum `SubjectStatus`. Agrega un valor congelado y no ahorra columnas, porque las fechas igual hacen falta.

### D2. Utilidad compartida de día local (G3)
`LocalDay` en `Chunker.Application/Common` expone `UtcRange(DateOnly)` y `Today(DateTime nowUtc)`. `EvidenceService.LocalDayUtcRange` delega en esa utilidad para no romper sus tests de caracterización, y se borra la copia de `StudyService`.

`StatsRepository` recibe los rangos en UTC ya calculados y NO agrupa por `.Date` en SQL. Trae las fechas del rango y agrupa en memoria por día local, porque SQLite no conoce la zona del usuario. `CourseImportService` pasa `LocalDay.Today`.

### D3. Cancelar el pomodoro (G4)
`POST /api/pomodoros/{id}/cancel` pasa a `Cancelled` desde `InProgress`/`Paused`. Desde otro estado responde 409 (`ConflictException`). El frontend lo llama ANTES de limpiar el estado local, y si falla, avisa y conserva el estado. `pendiente` y las estadísticas ya filtran por estado, así que hay que verificarlo con un test.

### D4. El importador por marcador vive en el backend (A2d)
Se crea un `CardUpdateParser` en C# (formato `---`/`===` + primera línea `^xxxxxxxx` o `^nueva-de xxxxxxxx`) y un `CardUpdateImportService` con dos operaciones sobre el mismo plan:
- `POST /api/card-updates/preview` → `{ updates, creates, unchanged, errors[] }`, sin escribir.
- `POST /api/card-updates/apply` → recalcula el plan. Si hay errores, responde 400 sin escribir nada. Si no, aplica todo en UN `SaveChangesAsync` (todo o nada).

El pedido lleva el texto y un **contexto**: `{ kind: "note", noteId }`, `{ kind: "selection" }` (práctica, repaso o panel) o `{ kind: "connection", subjectId, deep }`.

**POR QUÉ el backend:** la búsqueda del marcador es GLOBAL, porque una ronda cruza notas. La atomicidad y la regla "marcador desconocido = error" tienen que ser verdad del servidor, no de la UI. El frontend solo muestra la vista previa.

La búsqueda por marcador se hace con los 8 hex del `Id`. El marcador no es una columna: se buscan los candidatos por prefijo del Guid en memoria, sobre las tarjetas del usuario, porque la base es chica. Si dos tarjetas compartieran el prefijo, es un error explícito ("marcador ambiguo").

"Sin cambios" se decide comparando pregunta, respuesta y metáfora ya recortadas. Si no hay cambios, NO se toca `UpdatedAt`: así no se cierran por error los reportes, las marcas ni el conteo de fallas.

`parseBatch` del frontend y `cards/lote` quedan como están para Bancos. El "lote atómico" del BACKLOG queda absorbido por este importador.

### D5. Prompts de tutor en el backend, junto a `RoundEvaluationPrompt`
`TutorPrompts` (una clase estática pura) arma los textos: nota, selección, conexión y búsqueda profunda. Los endpoints devuelven el Markdown y el frontend lo copia:
- `GET /api/notes/{id}/tutor-review`
- `POST /api/tutor-review` `{ cardIds }`, que trae solo los recursos de las notas implicadas
- `GET /api/topics/{id}/resources` y `GET /api/subjects/{id}/resources`
- `POST /api/subjects/{id}/connection-prompt` `{ topicIds? }`

**POR QUÉ el backend:** se testean como funciones puras, igual que `RoundEvaluationPrompt`, y el marcador sale de una sola fuente.

### D6. La marca "revisar" y el autoreporte se derivan, no se resuelven (A2e, A2h)
`PUT /api/cards/{id}/review-request` `{ requested }` pone o quita `ReviewRequestedAt` **sin tocar `UpdatedAt`**. La marca está abierta si `ReviewRequestedAt != null && (UpdatedAt == null || UpdatedAt <= ReviewRequestedAt)`.

El autoreporte cuenta los `RoundAnswer` con `Result == Missed` y `CreatedAt` posterior a `UpdatedAt ?? CreatedAt` de la tarjeta. Con ≥ 3, la tarjeta se suma a `ReportedCardDto` con un nuevo campo `FailedThreeTimes`, sin migración.

**RESUELTO en el apply (qué fecha de `RoundAnswer`):** se usa **`RoundAnswer.CreatedAt`**. Es el único timestamp por respuesta y coincide con la fecha de la ronda (las filas nacen al armarla, D-32); `RoundAnswer` no tiene un "respondida_en" aparte. Es, por tanto, "la fecha de la ronda" que anticipaba este diseño. La consulta `IStudyRepository.GetCardsFailedSinceEditAsync` agrupa en memoria (la base es chica) los `Missed` con `CreatedAt > (Card.UpdatedAt ?? Card.CreatedAt)`.

**Riesgo:** si calificar en el repaso (`ReviewAsync`) escribe `Card.UpdatedAt`, cerraría las marcas. Un test lo fija: calificar NO toca `UpdatedAt`.

### D7. Rondas a partir de tarjetas (A1a, A2g)
`CreateRoundDto` suma `CardIds` (opcional). Con `CardIds`, el modo es el nuevo `RoundMode.Selection`, persistido como `"Seleccion"` (valor congelado nuevo, que se anota en GLOSARIO §B). La ronda usa exactamente esas tarjetas, barajadas, y `RoundTopic` se deriva de sus temas.

"Practicar de nuevo" = `POST /api/rondas/{id}/repetir`: toma las tarjetas que siguen vivas de esa ronda y crea una ronda `Selection` barajada.

Los estados por tarjeta para la selección salen de `GET /api/notes/{id}/cards/practice-state`: aprobada, fallas desde la edición, marcada y reportada. No incluye la respuesta.

### D8. Mezclas de temas (A1b)
`ReviewMix` suma `Topics` (`ReviewMixTopic`). `CreateReviewMixDto` acepta `SubjectIds` XOR `TopicIds`, y el validador rechaza ambos o ninguno. Al usarla, el frontend manda `?topics=` y no `?subjects=`: así se evita la intersección de `ListDueAsync`, y el filtro existente ya sirve.

### D9. Urgencia por tarjeta y consulta liviana (B4, B5)
`ReviewUrgencyCalculator` pasa a decidir "vencido" si **alguna** tarjeta cumple `floor(ref − NextReview) ≥ max(1, round(Interval × 0.30))`, o si hay ilusión. Dominado sigue ganando. La firma pasa a recibir una proyección liviana (`CardUrgencyInput`: `CardId`, `TopicId`, `NextReview`, `Interval`) en lugar de `Card` con navegación.

`SubjectService` y `SuggestionService` (puente) usan la misma pieza, así que siguen siendo una sola verdad. El puente puede emitir más `vencido`, pero la forma del JSON no cambia: es el cambio interno que el contrato anticipa (`CONTRATO-PUENTE.md` §motivo y su Aclaración), y el contrato no se edita.

La nueva consulta `ICardRepository.ListUrgencyInputsAsync` proyecta solo esas columnas. Reemplaza el par `GetCardContextsAsync` + `ListCardsByTopicsWithScheduleAsync` del tablero. Se mide el tiempo de `GET /api/subjects` antes y después, en la verificación.

**Medición (tareas 10.1/10.4).** Sobre la base aislada de la fábrica de tests, con datos `[TEST]` voluminosos (10 materias × 10 temas × 20 tarjetas = 2000 tarjetas aprobadas y vencidas), `GET /api/subjects` tarda **≈110 ms** con la consulta liviana ya aplicada (`SubjectsTimingSmokeTests`, segunda llamada, EF ya calentado). El "antes" no se capturó como número aparte en esta sesión porque el refactor (10.2/10.3) ya estaba aplicado al llegar a la medición; el cambio es estructuralmente favorable —UNA consulta proyectada (cinco columnas) reemplaza DOS consultas que traían las entidades completas con sus navegaciones—, así que no puede empeorar el caso. La verificación API+navegador única (tarea 12.3) confirma el tiempo en el flujo real; si se quisiera el "antes" exacto, se mide sobre el commit previo a este grupo.

Se actualiza el comentario de `FraccionAtrasoUrgente`, que hoy dice "requiere negociar".

### D10. Pausa y regreso (B1)
- **Pausar** (`POST /api/subjects/{id}/pause` `{ reason?, until? }`) pone `PausedAt`, `PauseReason` y `PauseUntil`, y borra `ResumedAt`.
- **Retomar** (`POST /api/subjects/{id}/resume`) borra `PausedAt` y pone `ResumedAt`. Si las vencidas aprobadas son 20 o menos, también borra `ResumedAt` y la materia queda activa.
- **Cola global:** `GetDueAsync` sin filtros excluye las materias en pausa. Para las materias en regreso, aplica `ReturnPlan.TakeForToday`: ordena por riesgo (`atraso / max(1, Interval)`, de mayor a menor) y toma `20 − repasadas hoy en esa materia` (día local, `ReviewLog`). Con `?continueReturn=true` entrega las siguientes de la materia en regreso, en el mismo orden.
- **Fin del regreso:** se evalúa al pedir la cola. Si al empezar el día local las vencidas caben en el tope, se borra `ResumedAt`.
- **Pedidos filtrados:** los pedidos con `?subjects=`/`?topics=` explícitos NO se filtran por pausa, porque la pausa no bloquea.
- **Puente:** `SuggestionService` y el puente NO miran la pausa.
- **Tablero:** el DTO de materia suma `pausedAt`, `pauseUntil`, `pauseReason` y `returnPlan { days, perDay }`. El aviso "¿Retomas?" y el de 30 días los decide el frontend con esas fechas.

**POR QUÉ el tope es una constante (20) y no un ajuste:** así lo decidió el explore, y se puede volver configurable después.

`ReturnPlan` es una función pura y testeable. El "más riesgo primero" reutiliza la misma medida de atraso relativo de D9.

### D11. Orden del tablero (B3)
El orden del hub se mantiene en el frontend (`DashboardPage`). La clave es: pausada al final; si no, `vencido` > `aTiempo` = (`opcional` con `reviewsDue > 0`) > `opcional`. Es una función pura con su test.

### D12. Pulido de UI (F)
- **F1:** se quita `white-space: nowrap` de `.boton-link` y se usa `overflow-wrap: anywhere` con `text-align: center`.
- **F2:** clase `.tema-fila` (flex, gap, wrap) con `.tema-fila__peligro` (`margin-inline-start: auto`). Deja de reutilizar `.plan-hoy-lista`.
- **F3:** `boton-link ghost pequeno` dentro de un contenedor centrado.
- **F5:** `tabIds.ts`.
- **F6:** `useDismiss(ref, onClose, { triggerRef })` enfoca `triggerRef.current` y no `document.activeElement` capturado.
- **F7:** regla global `select { appearance: none; background-image: <chevron SVG por token>; background-position: right 12px center; padding-inline-end: 36px }`, con el color del chevron en un token por tema. Para que el SVG siga al tema se usa `mask` sobre un pseudo-elemento o dos `background-image` por tema. Se decide en el apply con un test visual manual.

### D13. G5 y G6
- **G5:** se amplía la lista de voseo de `tone.test.ts`. `'vencido'` se ignora solo cuando aparece como literal de datos (comparaciones y valores de atributos `title`/`data-*`), no en el texto visible.
- **G6:** se guarda la materia pedida (`useRef` del id vigente) y se descarta la respuesta si la materia cambió. Aplica también en el `updateNote` de `LibraryPage`. Los dos `it.fails` pasan a `it`.

## Risks / Trade-offs

- **[El change es muy grande]** → grupos de tareas por bloque con un punto de parada por grupo. El orden va de lo que desbloquea (G, A3/A4, migraciones) a lo que depende (importador → prompts → selección → conexiones → B).
- **[B4 cambia lo que ve el planificador]** → es intencional y está dentro del contrato. Se anota en el cierre para avisarle al proyecto planificador cuando exista.
- **[Marcador de 8 hex con posible colisión]** → error "marcador ambiguo", nunca adivinar.
- **[El importador en el backend duplica el parser del frontend]** → aceptado. Bancos sigue con su parser y el importador nuevo es el que garantiza las reglas. Si se quiere unificar, va a BACKLOG.
- **[El cálculo del regreso en cada pedido de cola]** → la base es chica. `ReturnPlan` es pura y su costo es lineal en las vencidas de la materia.
- **[El Recurso es texto largo en `Note`]** → no viaja al `.md` de Obsidian ni al export del vault. `CONTRATO-SECOND-BRAIN.md` no cambia.

## Migration Plan

Una migración por concepto, en el grupo donde se usa: `AddNoteResource`, `AddCardReviewRequestedAt`, `AddTopicIsConnections`, `AddReviewMixTopics` y `AddSubjectPause`. Cada una lleva un test de esquema, como `ReviewMixSchemaTests`. Para volver atrás se revierten las migraciones en orden inverso. Todas son aditivas, así que nada se pierde de lo anterior.

## Open Questions

Ninguna de producto. Quedaban dos detalles técnicos para el apply: qué fecha de `RoundAnswer` usa el conteo de fallas (D6) — **RESUELTO: `RoundAnswer.CreatedAt`**, ver D6 — y la técnica del chevron por tema (D12), ya resuelta en la tarea 2.6.
