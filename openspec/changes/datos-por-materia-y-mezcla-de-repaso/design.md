# Design

## Context

Ver `proposal.md` — Why. Estado actual relevante:

- `GET /subjects` arma el `SubjectDto` con el repositorio GENÉRICO
  `IRepository<Subject>` (`SubjectService`); no hay `ISubjectRepository`. Para
  los agregados por materia no alcanza el genérico.
- La cadena de datos para "due por materia" es `Card.NoteId → Note.TopicId →
  Topic.SubjectId`. `CardRepository.ListDueAsync`/`CountDueAsync` ya navegan
  `Note→Topic→Subject`, pero sin filtro de materia; `CountDueAsync` cuenta
  directo sobre `ReviewSchedules`.
- "Última actividad" sale de `PomodoroSession` (`SubjectId`, `StartedAt`). Igual
  patrón que `StatsRepository` (GROUP BY por materia traducido a SQL).
- La urgencia de repaso ya existe por TEMA en `SuggestionService` (umbral
  proporcional al intervalo, `FraccionAtrasoUrgente = 0.30`, piso de 1 día, con
  señal de ilusión y de dominio). Hay que colapsarla por materia sin duplicar el
  algoritmo.
- Videos: `VideoReference` tiene N:N con `Note`; `VideoService.GetAllAsync` usa
  el repo genérico.

## Goals / Non-Goals

**Goals:**
- Exponer los agregados por materia en el `SubjectDto` existente (una sola
  llamada: el hub ya consume `GET /subjects`).
- Filtrar la cola/conteo de repaso por materias **sin cambiar** el default global
  barajado y **sin perder el barajado** dentro del subconjunto.
- Guardar la ELECCIÓN de materias (preset), no el estado del repaso.
- Reutilizar la lógica de urgencia existente, no reimplementarla.

**Non-Goals:**
- No se persiste progreso de repaso ni sesiones (SM-2 ya cubre "continuar").
- No se toca el algoritmo SM-2 ni la bitácora.
- No se exponen datos nuevos al Puente (no se toca `CONTRATO-PUENTE.md`).
- Frontend: fuera de alcance (lo consume un change de UI posterior).

## Decisions

### D1 — Los agregados viajan en `SubjectDto`, no en endpoints nuevos
Se agregan campos `reviewsDue` (int), `nextReview` (DateTime?), `lastActivity`
(DateTime?) y `reviewUrgency` (string/enum) al `SubjectDto`. *Por qué:* el hub ya
hace `GET /subjects`; sumar campos evita N llamadas o un endpoint paralelo que se
desincroniza. *Alternativa descartada:* `GET /subjects/overview` aparte — más
superficie y dos fuentes de verdad para lo mismo.

### D2 — `ISubjectRepository` nuevo con una consulta de agregados
Se introduce `ISubjectRepository` (específico) con un método que devuelve, por
materia, due-count, min(nextReview) y max(lastActivity) resueltos como GROUP BY en
SQL (no traer filas a memoria), al estilo de `StatsRepository`. `SubjectService`
compone eso + la urgencia. *Por qué:* el genérico no expresa agregados; replicar el
patrón ya probado de stats mantiene la consulta en SQLite.

### D3 — La urgencia por materia se extrae a una pieza reutilizable
Se extrae el cálculo de urgencia de `SuggestionService` (hoy por tema) a una
función/servicio que reciba las tarjetas vencidas + dominio + señal de ilusión y
devuelva la urgencia, y se la invoca colapsando por `SubjectId`. `SuggestionService`
pasa a consumir esa misma pieza por tema. *Por qué:* una sola definición de
"urgente" para el Puente y para el hub. *Alternativa descartada:* recomputar aparte
→ dos algoritmos que divergen.

### D4 — Filtro de materias como parámetro opcional, barajado preservado
`ListDueAsync`/`CountDueAsync` (y sus endpoints) reciben `IReadOnlyCollection<Guid>?
subjectIds`. Null/vacío = comportamiento actual idéntico. Con ids, se agrega
`WHERE Topic.SubjectId IN (...)` y **se mantiene el barajado** (el `OrderBy(random)`
de `GetDueAsync`). El endpoint acepta `subjects` como lista de ids separada por coma
(mismo estilo que `study/interleaved?topics=`). *Por qué:* un solo camino de código
para 1 o N materias; "una materia" es el caso de lista de uno.

### D5 — `ReviewMix`: entidad mínima para el preset
Nueva entidad `ReviewMix` (`Id`, `Name`, y la lista de `SubjectId`). La lista de
materias se modela como tabla puente `ReviewMixSubject` (FK a `Subject`) para que
borrar una materia no deje ids colgados (integridad referencial), y borrar un
`ReviewMix` no toca materias ni tarjetas. CRUD mínimo: crear, listar, borrar (sin
editar en v1; editar = borrar y recrear). *Por qué una tabla puente y no un
CSV de ids en una columna:* respeta la integridad y es consultable; el costo es una
migración EF, que de todos modos hace falta por la entidad nueva. *Nombre de ruta:*
`/review-mixes` (valor congelado nuevo — en inglés, como el resto de rutas).

### D6 — "Última actividad" = `StartedAt` del último pomodoro
Se usa `max(StartedAt)`, incluyendo sesiones abandonadas (sin `CompletedAt`):
"actividad" es haber empezado a estudiar la materia, que es lo que el orden del hub
quiere reflejar. *Alternativa descartada:* `CompletedAt` — dejaría "sin actividad"
una materia que arrancaste hoy pero no cerraste, justo la que querés ver arriba.

### D7 — Intención LHTL para el consumidor de UI (habilitada, no implementada aquí)
Este change es backend, pero expone a propósito la señal `reviewUrgency` por
materia para que la futura pantalla pueda ORIENTAR, no solo dejar elegir. El change
de UI que consuma `GET /subjects` SHALL llevar ese empujón metacognitivo: presentar
la cola global barajada como la vía recomendada (intercalado, LHTL ficha 7) y, al
ofrecer mezclas, sugerir agrupar materias RELACIONADAS (que compiten entre sí) en
vez de todas juntas —mezclar dominios ajenos es ruido, no intercalado—. El objetivo
es que abrir la flexibilidad (elegir qué repasar) no haga perder el foco de
aprender-a-aprender: la app enseña el porqué, no solo habilita la opción. Aquí solo
se garantiza que el dato (`reviewUrgency`) esté disponible para ese cartelito.

## Risks / Trade-offs

- **Romper el default de `reviews/due`** (que el filtro cambie el caso sin
  parámetro) → test de caracterización en verde del comportamiento actual antes de
  tocar, y el filtro null/vacío toma exactamente el camino viejo.
- **El filtro por materia invita a práctica en bloque** (tensión interleaving) →
  se preserva el barajado dentro del subconjunto y el default global queda como vía
  recomendada; el porqué queda en la spec `scoped-review`.
- **La urgencia por materia depende del dato más atrasado** → una sola tarjeta muy
  vencida marca la materia como urgente. Es intencional (coherente con el umbral
  proporcional del Puente), pero se documenta para no leerlo como bug.
- **Extraer la urgencia de `SuggestionService`** podría cambiar sin querer el
  comportamiento del Puente → se cubre con los tests existentes del Puente + un test
  de que la urgencia por tema sigue dando lo mismo tras la extracción (refactor
  verde).
- **Migración EF** (tablas `ReviewMix`/`ReviewMixSubject`) → es aditiva (no toca
  tablas existentes); rollback = drop de las tablas nuevas.
