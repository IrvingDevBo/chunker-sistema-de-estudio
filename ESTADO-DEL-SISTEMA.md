# 📋 Estado del sistema — Chunker (para generar PRDs)

> **Propósito de este documento:** dar contexto completo del sistema tal como está construido hoy, para poder escribir PRDs de nuevas funcionalidades que encajen con lo existente. Pégalo o adjúntalo al inicio de un chat nuevo antes de pedir features.
>
> **Fecha de corte:** 2026-10-26 · **Versión:** v0.13 (MVP Fases 0–4 + Fase 5 salvo 5.5 + Fases 6 a 12 + change `study-core-ai-tutor-loop-and-pause`)
>
> ⚠️ **Mantener al día:** este documento es un SNAPSHOT (no es aditivo como README/CONCEPTOS). Al cerrar cada fase, actualízalo — si envejece, los PRDs nuevos propondrán reconstruir lo ya hecho.
>
> **Jerarquía con `specs/` (OpenSpec):** `specs/` es la fuente de verdad del comportamiento a medida que se puebla, capacidad por capacidad. Este documento es el MAPA — arquitectura, stack, estado por fases — y apunta a `specs/` para el detalle en vez de duplicarlo. Cuando se escribió este corte, `specs/` estaba vacío (los primeros cambios archivados fueron refactors, `skip_specs: true`), así que §6 (Superficie de API), §7 (Rutas del frontend) y §9 (Formato de exportación) eran el registro del detalle. **Nota (2026-12-17):** hoy `openspec/specs/` ya tiene 31 capacidades; para el comportamiento vigente, la spec manda sobre este documento. Cuando una propuesta nueva genere spec de una capacidad que ya esté descrita aquí, esa sección se reemplaza por un puntero a `specs/<capacidad>` en vez de mantener las dos copias.

---

## 1. Qué es el producto

**Chunker** es una aplicación web personal para estudiar cualquier materia aplicando la metodología del curso *Learning How to Learn* (Barbara Oakley / Terrence Sejnowski). No es "otra app de notas": fuerza las condiciones neurológicas del aprendizaje —alternancia foco/difuso, recuerdo activo, espaciado, chunking— y deja como subproducto un *second brain* reutilizable en Obsidian.

- **Uso:** personal y local (un solo usuario con login JWT; no colaborativo, no multi-tenant).
- ⚠️ **Los datos NO están scoped por usuario**: el login es una puerta, pero todas las cuentas ven las mismas materias/notas/recordatorios. Relevante al probar.
- **Local-first:** corre sin nube, base de datos en un archivo SQLite.
- **Idioma:** UI en español; dictado configurado a `es-*`.

---

## 2. Estado por fases

| Fase | Contenido | Estado |
|---|---|---|
| 0 | Fundaciones + Auth JWT + CRUD materias | ✅ |
| 1 | Ciclo Pomodoro (25/5/3) + notas por voz | ✅ |
| 2 | Chunking (temas, notas, enlaces, tags) + exportación Obsidian | ✅ |
| 3 | Repaso espaciado con tarjetas (SM-2) | ✅ |
| 4 | Round-trip Obsidian + videos + rachas/estadísticas | ✅ |
| 5.1 | Refuerzo pedagógico visible (`<WhyBox>`, microtextos, prompt Feynman) | ✅ |
| 5.2 | Señales de hábito y recordatorios | ✅ |
| 5.3 | Planner nocturno | ✅ |
| 5.4 | Práctica inteligente (deliberada, hard-start, interleaving, anti-ilusión) | ✅ |
| 5.6 | Modo "siempre encendido" (Servicio de Windows) | ✅ |
| **5.5** | **FSRS + vista de grafo** | 🔒 **BLOQUEADA**: requiere autorización de librerías (D-29 FSRS, D-30 grafo) y semanas de `ReviewLog` real |
| 6 | Bancos de preguntas de entrevista + rondas de práctica (carga masiva, rondas con mi respuesta, exportación para evaluación externa, señal de dominio, Turbo) | ✅ |
| 7 | Modo cronómetro (Flowtime), transición manual foco→notas, tiempos reales, descanso calculado, metáfora en tarjetas, render de código | ✅ |
| 8 | **Modo Trabajo**: tipo de materia (Estudio/Proyecto), apertura con objetivo+estimación, cierre con bitácora, pendientes persistentes, métricas estimado-vs-real, página /metodologia (8.5) | ✅ |
| 9 | **Puente a Google Calendar** (una vía): OAuth, calendario dedicado "Chunker", envío idempotente de los repasos de 14 días, envío nocturno opcional | ✅ código; ⏳ falta que Irving cree las credenciales y conecte su cuenta (INSTALACION.md Parte 6) |
| 10 | **API de puente al planificador** (solo lectura): `GET /api/puente` con evidencia del día y sugerencias del siguiente, con su `motivo` ya redactado; página `/puente` de vista previa | ✅ |
| 12 | **Bitácora de Estudio + exportación por materia**: una sesión de Estudio puede cerrarse guardando lo que hiciste (sin crear nota, con el tiempo contado); panel y exportación de bitácora por materia; exportar todas las notas de una materia | ✅ |
| 11 | **Cerrar la fuga entre estudiar y repasar**: señal de notas sin tarjeta, marcar problemas dentro de la ronda, panel de tarjetas reportadas, prompt de evaluación copiable, ritual documentado en `/metodologia#flujos` | ✅ |
| Puente al vault, Fase 1 (change `add-vault-export`) | Exportación MANUAL y unidireccional de notas verificadas a la carpeta de entrada del Second Brain (artefacto `type: source` con `source_kind` `recalled-chunk` o `reference`), idempotente por hash y `origin_id`; estado de exportación por nota; `course_url` de la materia y marca de referencia editables. No cuenta como estudio (no toca rachas ni pomodoros). Contrato en `CONTRATO-SECOND-BRAIN.md` | 🚧 en implementación: grupos 1 a 6 hechos (backend con tests y frontend con tests y build); falta la verificación integral API + navegador (tarea 7.1) |
| Carga en bloque (change `carga-en-bloque-de-curso`) | Carga de un curso estudiado offline desde un `.md`: crea materia → tema → nota → tarjeta (crear o reutilizar materia y tema por nombre), con el primer repaso anclado a la fecha de estudio (`fecha-estudio` + 1 día, sin historial fabricado). Trabajo crea jerarquía sin repasos. Spec `course-bulk-import` | ✅ |
| Hub con jerarquía y cierre guiado (change `ui-hub-jerarquia-y-cierre-guiado`) | Hub con "Continuar" dominante, tarjeta de materia calma + modal informativo; cierre guiado tras pomodoro/ronda; etapas de cierre por nota; lote de tarjetas con preview; importar a una materia existente (`subjectId`). Backend: último tema por materia, `/reviews/due?topics=`, `RoundDto.TopicIds`. Implementado, testeado y verificado en navegador contra la base aislada (escritorio y móvil, contraste AA en ambos temas). Archivado el 2026-10-16. Sin verificar visualmente: el cierre de estudio tras un pomodoro real (solo por tests) | ✅ |
| **Quitar fricciones diarias** (change `quitar-fricciones-diarias`, solo frontend): redirecciones `/repaso` y `/rondas`, "Interrumpir" en vez de "Terminar/emergencia", Setup prellenado por `?topic=` y desde el plan de hoy (sin auto-arrancar), "Practicar de nuevo" en el cierre de ronda, tamaño de ronda recordado. Verificado contra base aislada (navegador) el 2026-11-06 | ✅ |
| **Lazo de tutor con la IA, pausa y urgencia por tarjeta** (change `study-core-ai-tutor-loop-and-pause`, bloques G/F/A/B) | **A (núcleo):** el **lazo de tutor** — `Note.Resource` (fuente por nota, fuera del repaso), "Revisar con IA" (prompts de nota y de selección, la IA valida y pide reformular, NO reescribe), importador **"Actualizar preguntas"** por `^marcador` global (actualiza/crea/parte con `^nueva-de`, todo-o-nada, marcador desconocido = error), elegir tarjeta por tarjeta en la práctica + "Practicar de nuevo", **preguntas de conexión/búsqueda profunda** en un tema propio (`Topic.IsConnections`), **mezclas por tema** de varias materias, marca "revisar" y autoreporte a las 3 fallas (derivados). SM-2 "Difícil" ≥ +1 día; `Parse` sin mayúsculas. **B:** pausar materia (ACTIVA→EN PAUSA→REGRESO) con regreso escalonado (tope 20/día, más riesgo primero), urgencia **por tarjeta** (no por grupo) + consulta liviana, orden del hub por urgencia. **G:** día local (no UTC), cancelar pomodoro en el servidor, `build-web.ps1` corta si falla, `tone.test` ampliado, carrera de temas. **F:** pulidos de UI (botón que baja de línea, fila del tema, salida terciaria, foco de menús, flecha propia de los combos). Implementado (modo C inline), suites verdes y verificado contra la base aislada (API 24/24 + navegador en los dos temas) el 2026-10-26 | ✅ |
| **Flujos diarios completos** (change `flujos-diarios-completos`) | Tablero con UNA acción principal por prioridad (bloque pendiente → repasar N con tope de 20 → estudiar el tema del plan → continuar) y avisos (reportadas, notas sin tarjeta, planificar mañana de noche); descanso vencido que se completa solo al abrir el tablero; **deshacer** la última calificación (5 s, sin esquema); **pantalla final común** (`FinalScreen`) en pomodoro, ronda y repaso, con "Revisar con IA (n)" como principal si hubo fallas; repaso vacío con próximo vencimiento; **mapa de tarjetas** por tema (7 niveles con marca y color) y "No me acuerdo"; panel de reportadas con orígenes (ronda, revisar, 3 fallas) y "Otra vez" del repaso sumando a las fallas; `/intercalar` retirado (redirige a `/practicar`) y menú "Más" agrupado; prompt de ronda con protocolo de tutor y guía tras copiar; "Atrás" pausa el foco y la pestaña lo indica; `returnTo` validado, "Guardar y siguiente" en reportadas, recordatorios con destino; registro con sesiones interrumpidas; pausa fantasma corregida (N1). **Cero migraciones.** Implementado con TDD; verificación en navegador contra la base aislada; medición antes/después en `openspec/changes/flujos-diarios-completos/medicion.md`. Sin verificar en vivo: el tope "20 de 45" y "Planificar mañana" de noche (solo por tests) | ✅ |

**Todo el MVP, la personalización, los bancos/rondas, los dos modos de cronometraje, el modo trabajo, los dos puentes (Google Calendar y planificador), el cierre de ciclo de la Fase 11 y la bitácora de Estudio de la Fase 12 están hechos.** Lo único pendiente del PRD de Fase 5 es la 5.5.

---

## 3. Stack técnico

**Backend** — .NET 10 (el PRD pedía 8; se autorizó 10):
- Clean Architecture en 4 capas: `Domain` → `Application` → `Infrastructure` → `API`.
- EF Core 10 + **SQLite** (Code First, migraciones que se aplican solas al arrancar).
- **JWT** (hash PBKDF2), **FluentValidation**, middleware global de excepciones, **Swagger** con Authorize.
- **BackgroundService** (`ReminderBackgroundService`) + **health checks** + `UseWindowsService()`.
- Patrones: Repository (genérico + específicos), Unit of Work, DTOs con mapeo manual, Options.

**Frontend** — React 19 + Vite + TypeScript:
- **Feature folders** (`src/features/<feature>/`) + `src/shared/`.
- **axios** central con interceptores; **`baseURL: '/api'` (ruta RELATIVA)**.
- Estado de sesión con **Context API**; rutas protegidas; timer del Pomodoro por timestamps.
- APIs nativas del navegador (sin librerías): Web Speech (dictado), Web Audio (beep), Notifications (recordatorios), Clipboard.

---

## 4. Arquitectura y regla de oro

Dependencias **siempre hacia adentro**: `API → Infrastructure → Application → Domain`. `Domain` sin dependencias externas. Toda lógica de selección/ponderación/agenda vive en **Application** (servicios de dominio, varios como funciones puras: `Sm2Scheduler`, `NoteMarkdownExporter`, `MarkdownParser`, `IllusionDetector`). `Program.cs` es el único composition root.

---

## 5. Modelo de datos (entidades actuales)

```
User            (Id, Email, PasswordHash, Name, CreatedAt)
Subject         (Id, Name, Description?, Color?, CreatedAt, Type,              — Materia. Fase 8: Type ∈ {Estudio, Trabajo}
                 PausedAt?, PauseReason?, PauseUntil?, ResumedAt?)               (Trabajo ⇒ la UI dice Proyecto/Tarea y cambia el ciclo).
                                                                                  Pausa (change study-core, B1): PausedAt ≠ null = EN PAUSA
                                                                                  (fuera de "repasar hoy", del rojo y de sugerencias; las
                                                                                  fechas SM-2 NO se tocan). PauseUntil = fecha de fin opcional;
                                                                                  ResumedAt = inicio del regreso escalonado
Topic           (Id, SubjectId, Name, Difficulty?, CreatedAt,                  — Tema/Tarea. Difficulty alimenta hard-start;
                 EstimatedTimeMin?, IsConnections)                               EstimatedTimeMin (Fase 8.4) alimenta /metricas.
                                                                                  IsConnections (change study-core, A2f): marca interna del
                                                                                  tema "Conexiones y escenarios" (se reconoce por la marca,
                                                                                  no por el nombre; Chunker lo crea la 1.ª vez que hace falta)
Note            (Id, TopicId, Title, Body, Metaphor?, Difficulty?,            — Nota/chunk. Resource (change study-core, A2a): fuente libre
                 CreatedAt, UpdatedAt?, ContentHash, Resource?)                  de ESA nota; alimenta al tutor (recolección por tema/materia);
                                                                                  NO se muestra en el repaso ni se exporta al vault
Tag             (Id, Name)                            — N:N con Note (tabla NoteTags, skip navigation)
NoteLink        (Id, FromNoteId, ToNoteId)            — enlace dirigido nota→nota (self-ref)
PomodoroSession (Id, SubjectId, TopicId, FocusPhaseMin, NotesPhaseMin,           — Fase 7: Mode ∈ {Temporizador, Cronometro};
                 OffScreenPhaseMin, StartedAt, CompletedAt?,                            Fase*PhaseMin = lo PLANEADO (0 en cronómetro),
                 Mode, ActualFocusSec?, ActualNotesSec?,                               ActualFocusSec/ActualNotesSec = lo que realmente duró.
                 Goal?, EstimatedMin?, Achieved?, Journal?,                         Fase 8: Goal/EstimatedMin/Achieved solo en Trabajo.
                 Status, PausedAt?)                                                 Fase 12: Journal la escriben AMBOS modos (≤8000):
                                                                                  bitácora NO implica Trabajo (enmienda a D-56).
                                                                                  Pausar/terminar pomodoro: Status ∈ {EnCurso, Pausado,
                                                                                  PendienteDeCierre, Completo, Incompleto, Cancelado} es
                                                                                  la FUENTE DE VERDAD del ciclo (ya NO se deriva de
                                                                                  CompletedAt, que se conserva solo como marca de tiempo
                                                                                  del cierre — también la tienen los Incompleto).
                                                                                  PausedAt = instante en que se pausó (null si nunca o ya
                                                                                  se reanudó). Migración con backfill: todo lo viejo con
                                                                                  CompletedAt → Completo, sin CompletedAt → Cancelado;
                                                                                  NINGUNA fila histórica queda PendienteDeCierre.
Distraction     (Id, PomodoroSessionId, Text, CreatedAt)
Card            (Id, NoteId, Question, Answer, Metaphor?,                        — Marker = 8 hex del Id (calculado)
                 CreatedAt, UpdatedAt?, ApprovedAt?,                               Metaphor (Fase 7.5) NO se exporta al .md
                 ReviewRequestedAt?)                                               ApprovedAt: nulo = EN PRÁCTICA (fuera del repaso
                                                                                  espaciado y sus conteos), con fecha = APROBADA.
                                                                                  El estado vive en la TARJETA (no en el tema) para que
                                                                                  lo nuevo nazca siempre en práctica (change
                                                                                  separar-practica-y-repaso-espaciado).
                                                                                  ReviewRequestedAt (change study-core, A2e): marca "revisar";
                                                                                  abierta si > UpdatedAt (editar la tarjeta la cierra).
                                                                                  El autoreporte a las 3 fallas se DERIVA de RoundAnswer
                                                                                  (Missed con CreatedAt > UpdatedAt?? CreatedAt), sin columna
ReviewSchedule  (Id, CardId, Interval, EaseFactor, Repetitions,                — agenda SM-2 (1:1 con Card)
                 NextReview, LastResult?)
ReviewLog       (Id, CardId, Date, Grade)                                     — historial; INSUMO de la Fase 5.4
VideoReference  (Id, Url, Title, Platform?, Transcript?, CreatedAt)           — N:N con Note
ImportLog       (Id, FileName, Date, NotesUpdated, …)                         — bitácora de reimportaciones
Reminder        (Id, Type, Time, IsActive, CreatedAt)     — Fase 5.2. Type ∈ {RepasoNocturno, SesionDiaria}, único por tipo
DailyPlan       (Id, Date, CreatedAt)                     — Fase 5.3. Único por fecha
PlanItem        (Id, DailyPlanId, Text, SubjectId?, TopicId?)  — 1–3 por plan; anclas con SetNull
PracticeRound   (Id, Date, Mode, CreatedAt, ClosedAt?)        — Fase 6. Mode ∈ {PorTema, Intercalada, Turbo}; ClosedAt null = abierta/retomable
RoundTopic      (Id, PracticeRoundId, TopicId?)               — Fase 6. Ancla de alcance (1..3); SetNull al borrar el tema
RoundAnswer     (Id, PracticeRoundId, CardId?, Order,         — Fase 6. Fila pendiente (MyAnswer null) hasta responder;
                 MyAnswer?, Result?, CreatedAt,                  Result ∈ {Saque, Falle} opcional; CardId con SetNull.
                 QuestionFlagged, MetaphorFlagged,             Fase 11: marcas de que la TARJETA está mal + Remark
                 Remark?, FlaggedAt?)                          (≤500) + CUÁNDO se marcó (CreatedAt es cuándo se ARMÓ
                                                                    la ronda, que puede ser días antes — ver D-93)
CalendarEvent   (Id, CardId, GoogleEventId, TargetDate,       — Fase 9. Mapea 1:1 una Card que vence ↔ su evento en Google.
                 UpdatedAt)                                    Índice ÚNICO en CardId (imposible duplicar); CASCADA con Card.
                                                                   Es la MEMORIA que hace idempotente la sincronización
ActionItem      (Id, TopicId, Text, CreatedInSessionId?,      — Fase 8.3. Cabo suelto de un tema/tarea. CASCADA con el
                 CreatedAt, ResolvedAt?)                           tema (le pertenece); SetNull con la sesión (solo traza).
                                                                   ResolvedAt null = abierto. Disponible en AMBOS tipos
```

**21 entidades** (más la tabla puente `NoteTags`, que no es entidad). *El conteo decía 17 desde la Fase 6 y se había quedado atrás: se corrigió contando los `DbSet<>` reales del contexto.* **Jerarquía del chunking:** Materia → Tema → Nota → (0..N Tarjetas). Los `Id` son **GUID estables** (ancla del round-trip con Obsidian). Cascada en la jerarquía; **SetNull** en las anclas de `PlanItem`, `RoundTopic` y `RoundAnswer`. Los bancos de entrevista NO son entidad nueva: una pregunta ES una `Card` (D-43).

**Mezclas de repaso** (familia `ReviewMix` → `ReviewMixSubject` + `ReviewMixTopic`): una mezcla guarda materias completas (`ReviewMixSubject`) o **temas sueltos de varias materias** (`ReviewMixTopic`, change study-core A1b; cascada al borrar el tema o la mezcla). No puede mezclar materias y temas a la vez.

**Migraciones:** `InitialCreate`, `Fase1Pomodoro`, `Fase2Chunking`, `Fases3y4RepasoYRoundTrip`, `Fase53Planner`, `Fase52Recordatorios`, `Fase6Rondas`, `Fase7CronometroYMetafora`, `Fase8ModoTrabajo`, `Fase9PuenteCalendario`, `Fase11MarcasDeRonda`, `AddReviewMixes`, `AprobacionDeTarjetaConBackfill`, `EstadoDePomodoroConBackfill`, `AddNoteResource`, `AddCardReviewRequestedAt`, `AddTopicIsConnections`, `AddReviewMixTopics`, `AddSubjectPause` (las 5 últimas, del change study-core: columnas nullables sin backfill, salvo `IsConnections` con default `false`). (La Fase 5.1, 5.4 y 5.6 **no** llevaron migración; la 6 sí, por las 2 entidades nuevas. El límite de `Card.Answer` subió a 8000 pero SQLite no reescribe la tabla. `AprobacionDeTarjetaConBackfill` agrega `Card.ApprovedAt` y **sella TODAS las tarjetas existentes como aprobadas** —ancladas a su `CreatedAt`— para que el repaso no se vacíe el día del despliegue. `EstadoDePomodoroConBackfill` agrega `PomodoroSession.Status`/`PausedAt` y **sella todo el histórico** en `Completo`/`Cancelado` según tenía o no `CompletedAt`, para que ninguna sesión vieja reaparezca como pendiente de cierre el día del despliegue.)

---

## 6. Superficie de API

Todo bajo `/api` (salvo `/health` y `/admin/*`), protegido con JWT salvo auth y health. Errores uniformes `{ mensaje, errores? }` (400/401/404/409).

**Auth** · `POST /auth/register` · `POST /auth/login`

**Materias / Temas / Notas**
- `GET/POST /subjects` · `GET/PUT/DELETE /subjects/{id}`
- `GET/POST /subjects/{subjectId}/topics` · `PUT/DELETE /topics/{id}` *(el PUT fija `Difficulty`)*
- `GET /topics/{topicId}/notes` · `GET /notes/{id}` · `POST /notes` · `PUT/DELETE /notes/{id}`
- `PUT /notes/{id}/tags` · `POST/DELETE /notes/{id}/links[/{toNoteId}]`
- **Puente al vault (Fase 1):** `POST /notes/{id}/vault-export` (200 `Escrito` | `SinCambios`; 409 si hay tarjetas sin aprobar; 422 si falta configurar la carpeta del vault). `GET /topics/{id}/notes` trae `vaultStatus` (`NuncaExportada` | `AlDia` | `ConCambios`) y `vaultExportedAt`, solo en la lista. `PUT /subjects/{id}` acepta `courseUrl` ("" lo borra; omitido lo conserva) y `PUT /notes/{id}` acepta `isReference` (omitido lo conserva)

**Pomodoro** · `POST /pomodoros` (acepta `modo`; 409 si queda un pendiente de cierre sin resolver) · `POST /pomodoros/{id}/complete` (acepta `{focoRealSeg?, notasRealSeg?}`; cuerpo opcional; resuelve tanto el ciclo normal como un pendiente de cierre) · `GET /pomodoros/descanso?trabajadoSeg=` (tabla Flowtime, Fase 7.4) · `POST/GET /pomodoros/{id}/distractions`
- **Pausar/terminar (interrupción y reanudación):** `POST /pomodoros/{id}/pause` (EnCurso → Pausado) · `POST /pomodoros/{id}/resume` (Pausado → EnCurso; si ya pasaron más de 10 min desde que se pausó, pasa a PendienteDeCierre en vez de reanudar) · `POST /pomodoros/{id}/terminate` (EnCurso o Pausado → PendienteDeCierre, sin perder el foco ya hecho; salida de emergencia) · `GET /pomodoros/pendiente` (devuelve el ciclo activo —EnCurso/Pausado/PendienteDeCierre— más reciente, 204 si no hay ninguno; re-evalúa el límite de pausa antes de responder) · `POST /pomodoros/{id}/close-without-note` (cierra un pendiente SIN nota → Incompleto)

**Tarjetas / Repaso**
- `GET/POST /notes/{noteId}/cards` · `PUT/DELETE /cards/{id}`
- `GET /reviews/due` · `GET /reviews/due-count` · `POST /cards/{id}/review` (`otraVez|dificil|bien|facil`)
- **Flujos diarios (change `flujos-diarios-completos`):** `GET /reviews/due?limit=N` recorta la cola ya barajada (N <= 0 se ignora) · `POST /cards/{id}/review` devuelve además `reviewLogId` y `previousSchedule` · `POST /cards/{id}/review/undo { reviewLogId, previous }` (restaura la agenda y borra el log; 404 si no existen, 409 si el log es de otra tarjeta, no es el último o pasaron más de 60 s) · `GET /reviews/next` → `{ date, count }` del próximo repaso de tarjetas APROBADAS (204 si no hay agenda futura) · `GET /topics/{id}/cards/practice-state` (lo mismo que por nota, para todo el tema; 404 si no existe) y el estado por tarjeta trae `level` (`Due|Failed3|Failed2|Failed1|Remembered|Unpracticed|InProgress`), `hitsSinceEdit`, `distinctHitDays`, `lastHitAt`, `nextReview` — nunca la respuesta · `GET /study/tarjetas-reportadas` trae `origins` (`Round|ReviewFlag|Fails`) y suma las tarjetas con la marca "revisar" abierta · una falla cuenta un "fallé" de ronda o un "Otra vez" del repaso desde la última edición · `GET /subjects/{id}/bitacora` trae `status` (`Completo|Incompleto`).

**Práctica inteligente (5.4)**
- `GET /reviews/deliberate` — cola due ordenada por tasa de fallo
- `GET /study/hard-start` — temas por `Difficulty` desc
- `GET /study/interleaved?temas=id1,id2,id3` — 2–3 temas alternados (auto-sugiere si se omite)
- *(la señal `ilusionCompetencia` viaja como flag calculado en `DueCardDto`)*

**Exportación / Round-trip** · `GET /notes/{id}/markdown` · `GET /topics/{topicId}/markdown` · **`GET /subjects/{subjectId}/notes/markdown`** (Fase 12.2: todas las notas de la materia, un .md por nota) · `POST /import/markdown` · **`POST /import/course`** (carga en bloque de un curso desde un `.md`; un archivo rechazado responde 200 con `rejectionReason`, no 400)

**Videos** · `GET/POST /videos` · `PUT/DELETE /videos/{id}` · `POST/DELETE /notes/{noteId}/videos/{videoId}`

**Recordatorios (5.2)** · `GET/POST /reminders` · `PUT/DELETE /reminders/{id}`

**Planner (5.3)** · `GET /plans/today` · `GET /plans?fecha=YYYY-MM-DD` · `POST/PUT/DELETE /plans[/{id}]`

**Google Calendar (Fase 9)** — todo bajo JWT salvo el callback
- `GET /google/estado` → `{ configurado, conectado, email?, envioNocturno }`
- `GET /google/conectar` → `{ url }` de la pantalla de consentimiento (con `state` de un solo uso)
- `GET /google/callback` (**anónimo**, lo abre Google) → canjea el código y redirige a `/ajustes?google=…`
- `POST /google/desconectar` · `POST /google/sincronizar` → `{ creados, actualizados, borrados }` · `POST /google/envio-nocturno`

**Modo trabajo (Fase 8)**
- `POST /pomodoros` acepta `objetivo` y `estimadoMin` (OBLIGATORIOS si la materia es de tipo Trabajo → 409 si faltan; ignorados en Estudio)
- `POST /pomodoros/{id}/complete` acepta además `logrado` y `bitacora`
- `POST/PUT /subjects` aceptan `tipo`; `PUT` SIN tipo conserva el actual
- `POST/PUT /topics` aceptan `tiempoEstimadoMin` (1–6000)
- `GET/POST /topics/{topicId}/pendientes` (`?abiertos=true`) · `POST /pendientes/{id}/resolver` · `DELETE /pendientes/{id}`
- `GET /metricas/{subjectId}` — por tema: estimado, real derivado, bloques y logros + totales

**Bancos y rondas (Fase 6)**
- `POST /topics/{topicId}/cards/lote` — carga masiva: crea la nota contenedora + sus tarjetas
- `GET /study/dominio` — señal de rotación: temas dominados + tarjetas atascadas

**Cierre de ciclo (Fase 11)** — ambos derivados, sin estado propio
- `GET /study/notas-sin-tarjetas` → `{ total, notas[] }`. Notas con CERO tarjetas, de días anteriores a hoy, dentro de 14 días y **solo de materias de tipo Estudio**
- `GET /study/tarjetas-reportadas` → tarjetas marcadas en alguna ronda y **aún no editadas**. Una tarjeta marcada en varias rondas sale UNA vez (booleanos con OR, observaciones apiladas). El reporte se cierra solo cuando `Card.UpdatedAt > RoundAnswer.FlaggedAt`
- `POST /rondas` (crea con alcance+turbo+tamaño) · `GET /rondas` · `GET /rondas/{id}` · `GET /rondas/abierta` (204 si no hay)
- `POST /rondas/{id}/respuestas` (guarda mi respuesta + auto-marcado; **Fase 11**: acepta `preguntaConProblema`, `metaforaConProblema`, `observacion` ≤500) · `POST /rondas/{id}/cerrar`
- `GET /rondas/{id}/markdown[?conPrompt=true]` — **Fase 11**: cada pregunta lleva su `^marker`, las marcas salen como `⚠️`/`📌`, y con `conPrompt` el texto viene precedido por el prompt de evaluación (que vive SOLO en el backend)

**Puente al planificador (Fase 10)** — SOLO LECTURA, no escribe nada
- `GET /puente?evidenciaDe=YYYY-MM-DD&sugerenciasPara=YYYY-MM-DD&incluirEvidencia=&incluirSugerencias=`
- Sin parámetros: evidencia de **hoy** + sugerencias para **mañana**, en fecha **local**
- 400 si se piden las dos mitades en `false`, si la evidencia es de un día futuro, o si las sugerencias son de un día pasado
- Respuesta: `{ generadoEn, version, evidencia?, sugerencias? }`. Cada sugerencia trae `tipo` (`repaso|temaDificil|pendiente|estimadoSinConsumir`), `urgencia` (`vencido|aTiempo|opcional`), `minutosEstimados`, `descartable`, `tecnica` y **`motivo` ya redactado en español** — el planificador lo muestra tal cual, NO lo interpreta
- `sugerencias.velocidadRepaso` declara de dónde salen los minutos: `origen: "derivado"` (mediana de tu `ReviewLog`) o `"respaldo"` (30 s genéricos)
- El contrato completo vive en `CONTRATO-PUENTE.md` (raíz del repo), compartido con el otro proyecto

**Bitácora por materia (Fase 12.3)** — sirve a Estudio y a Trabajo con la misma implementación
- `GET /subjects/{subjectId}/bitacora` → entradas con fecha, tema, minutos de foco y contenido, más recientes primero. `objetivo`/`logrado` solo vienen con valor en Trabajo
- `GET /subjects/{subjectId}/bitacora/markdown` → UN documento (no una lista: la bitácora se lee como un diario)
- El filtro por `SubjectId` es lo que impide **por construcción** que la bitácora de Estudio y la de Trabajo se mezclen
- `POST /pomodoros/{id}/complete` acepta `bitacora` en **cualquier** tipo de materia, y ahora la valida (≤8000 — antes no había validación real)

**Lazo de tutor, práctica y pausa (change `study-core-ai-tutor-loop-and-pause`)**
- **Recurso de la nota:** `PUT /notes/{id}` acepta `resource` (omitido lo conserva; vacío lo borra). `GET /topics/{id}/resources` · `GET /subjects/{id}/resources` → Markdown con un `## {título}` por nota con Recurso
- **Revisar con IA:** `GET /notes/{id}/tutor-review` (prompt de nota: Recurso + tarjetas con `^marcador` + protocolo + preguntas faltantes) · `POST /tutor-review { cardIds }` (prompt de selección: solo recursos implicados, pide `^nueva-de`) · `POST /subjects/{id}/connection-prompt { topicIds? }` (conexión con temas, o búsqueda profunda con la materia entera)
- **Actualizar preguntas (importador por marcador global, todo-o-nada):** `POST /card-updates/preview` (no escribe; `{updates, creates, unchanged, errors}`) · `POST /card-updates/apply` (400 + nada escrito si hay un error). Contexto `nota` / `seleccion` / `connection`; `^marcador` desconocido = error (no duplica)
- **Práctica por tarjeta:** `GET /notes/{noteId}/cards/practice-state` (estado por tarjeta SIN la respuesta) · `POST /rondas` acepta `cardIds` (ronda `Seleccion`) · `POST /rondas/{id}/repetir` ("Practicar de nuevo": baraja las vivas)
- **Marca "revisar" y autoreporte:** `PUT /cards/{id}/review-request { requested }` (no toca `UpdatedAt`) · `GET /study/tarjetas-reportadas` ahora añade `failedThreeTimes` (3 `Missed` desde la última edición, derivado)
- **Mezclas por tema:** `GET/POST /review-mixes` (acepta `topicIds` de varias materias) · `DELETE /review-mixes/{id}`
- **Pausa de materia:** `POST /subjects/{id}/pause { reason?, until? }` · `POST /subjects/{id}/resume` (regreso escalonado, tope 20/día, más riesgo primero). `GET /reviews/due[-count]` sin filtros excluye las materias en pausa y aplica la cuota del regreso (`continueReturn=true` entrega las de mañana); con `?subjects=` explícito la materia en pausa sí entrega. El DTO de materia expone `pausedAt`, `pauseUntil`, `pauseReason` y `returnPlan`
- **Cancelar pomodoro:** `POST /pomodoros/{id}/cancel` (→ Cancelado; 409 si ya estaba completo o cancelado; no sale en `pendiente` ni cuenta en estadísticas)
- Nota: la **urgencia** ahora se calcula **por tarjeta** (cada una con su intervalo), con una consulta liviana (`ListUrgencyInputsAsync`). Es algoritmo interno; `CONTRATO-PUENTE.md` no cambia

**Seguimiento / Sistema** · `GET /stats` · `GET /health` (anónimo) · `POST /admin/shutdown` (autenticado)

---

## 7. Rutas del frontend

- `/login`, `/register` — públicas
- `/` — tablero (materias + stats + plan de hoy + accesos)
- `/estudiar` — ciclo de estudio (+ panel ⛰️ hard-start). **Fase 7:** al iniciar se elige **⏲️ Temporizador** o **⏱️ Cronómetro (Flowtime)**; la máquina de estados es `foco → esperandoNota → notas → sinPantalla → terminado` (el reloj de notas NO corre hasta pulsar "📝 Crear nota"; las notas cuentan hacia arriba; en cronómetro el descanso lo calcula la tabla Flowtime)
- `/estudiar`: durante el foco hay **tres salidas** — Cancelar (descarta el bloque), **⏸ Pausar** (detiene el reloj, retomable; si la pausa supera 10 min se interrumpe sola y pide resolver el pendiente, anti-"snooze") y **🚨 Interrumpir** (antes "Terminar/emergencia"; cierra el bloque sin perder el foco hecho, queda **pendiente de cierre**). El estado del ciclo vive en el SERVIDOR (`PomodoroSession.Status`), no solo en `localStorage`: al entrar a `/estudiar` se consulta `GET /pomodoros/pendiente` y, si hay un pendiente de cierre, se obliga a resolverlo (crear la nota — o la bitácora, si la materia es de Trabajo — o cerrar sin nota → Incompleto) antes de dejar empezar otro pomodoro; esto reaparece igual tras reloguear o reconectar con el servidor
- `/estudiar?subject=&topic=`: acepta materia **y tema** por enlace y deja el Setup prellenado (el tema se aplica una vez, solo si es de la materia; el foco **no arranca solo**). Lo usa el acceso **"Estudiar"** de cada ítem del plan de hoy anclado a un tema. Un pendiente de cierre sigue teniendo prioridad sobre el formulario. *(change quitar-fricciones-diarias)*
- Rutas viejas: `/repaso` → `/mezclas` y `/rondas` → `/practicar` redirigen conservando la query (antes caían en el tablero). *(change quitar-fricciones-diarias)*
- `/biblioteca` — Materia→Tema→Notas; tags, enlaces, tarjetas, videos, copiar markdown, **dificultad del tema**. Acepta `?subject=&topic=`
- `/repaso-espaciado` — **Repaso espaciado** (ex `/repaso`): fase de RETENCIÓN, trae solo tarjetas **aprobadas** cuando el espaciado lo calcula (+ toggle 🎯 práctica deliberada, 💡 señal anti-ilusión). Al calificar muestra cuándo vuelve la tarjeta. *(change separar-practica-y-repaso-espaciado)*
- `/intercalar` — **retirada** (change `flujos-diarios-completos`): redirige a `/practicar` conservando la query; `/practicar` ya mezcla 2–3 temas y tiene Turbo
- `/planificar` — planner nocturno (1–3 temas para mañana)
- `/practicar` — **Practicar y mejorar tarjetas** (ex `/rondas`): fase de ADQUISICIÓN; configurar/retomar, practicar (mi respuesta → revelar → auto-marcado), cerrar, exportar, historial. **No mueve el calendario**; al cerrar guía a aprobar el tema (ya no empuja a calificar) y ofrece **Practicar de nuevo** (con el aviso "mejor tras un descanso o mañana"), haya importado mejoras o no. El **tamaño de ronda** (10/15) se recuerda por navegador (`localStorage`); los temas no. *(changes separar-practica-y-repaso-espaciado y quitar-fricciones-diarias)*
- `/bancos` — carga masiva de tarjetas (pegar banco + previsualizar) + panel de señales de dominio (Fase 6)
- `/metricas` — estimado vs. real por materia/proyecto (Fase 8.4), con vistas "Progreso" y "Comparar". Acepta `?subject=`
- `/metodologia` — el porqué de cada mecánica de ambos modos (Fase 8.5): 14 mecánicas con enlace a su pantalla + referencias con atribución. Texto 100% paráfrasis propia. Soporta anclas (`#estudio`, `#trabajo`, `#referencias`); la apertura de trabajo enlaza a `#trabajo`
- `/estudiar`: al terminar el foco hay **DOS salidas** (Fase 12.1) — "📝 Crear nota" (*aprendí algo, lo recuerdo de memoria*) y "📋 Guardar en bitácora" (*no fue estudio, registro lo que hice*). La segunda abre un área de texto, no crea ninguna `Note` y el tiempo **se cuenta igual**. El texto se captura ahí y viaja en el `complete` del final del ciclo
- `/biblioteca` incluye "📦 Exportar todas las notas" de la materia (12.2) y el panel **📋 Bitácora** con su exportación (12.3)
- `/biblioteca` acepta además **`?note=&card=`** (Fase 11.3): despliega esa nota, hace scroll hasta la tarjeta, la abre **en edición** y la resalta ~2 s. Tolerante: si los ids no existen, carga hasta donde pueda sin error
- `/bancos` incluye el panel **⚠️ Tarjetas reportadas** (Fase 11.3), junto al de señales de dominio
- `/` incluye el panel **📝 Notas sin tarjeta** (Fase 11.1, solo si hay) y el enlace discreto "¿Cómo se usa esto?" → `/metodologia#flujos`
- `/metodologia#flujos` — **Cómo se usa esto** (Fase 11.5): los 9 flujos operativos con su paso de cierre destacado + tabla de las 6 señales del sistema
- `/puente` — vista previa del puente (Fase 10): las sugerencias de mañana con su motivo completo y la evidencia de hoy, más "📋 Copiar JSON". **Solo lectura a propósito**: aquí no se acepta ni se descarta nada — quien decide es el planificador
- `/ajustes` — recordatorios + apagar servidor
- `/videos`, `/importar`

**Flujos diarios (change `flujos-diarios-completos`):** `/` muestra UNA acción principal (`useNextAction`: pendiente → repasar N · ~X min → estudiar el tema del plan → continuar), avisos debajo (máximo 3) y completa solo el ciclo con el descanso vencido; `/repaso-espaciado?limit=20`; las pantallas finales de pomodoro, ronda y repaso usan `FinalScreen`; `/practicar` → "Elegir tarjetas" ofrece la vista por tema con el mapa de niveles; `/biblioteca` acepta `?returnTo=` (solo rutas internas, `safeReturnPath`) y `&reported=1` ("Guardar y siguiente"); el menú "Más" agrupa Contenido / Seguimiento / Sistema; `/metodologia#estados-tarjeta` explica los niveles.

Componentes transversales montados en `ProtectedRoute`: `<RemindersWatcher>` (banner) y `<ServerStatusIndicator>`.

**Barra de navegación** (`AppNavigation`, change `polish-header-and-vocabulary`): color "pizarra" propio (`--nav-*`, igual en ambos temas), **fija arriba** al hacer scroll (`position: sticky`) y, bajo 768 px, colapsada en un **menú hamburguesa** (un solo render de las secciones, reubicado por CSS). "Más" y la hamburguesa se cierran con Escape y con clic fuera (`useDismiss`). La barra **se oculta** mientras hay una sesión en curso — pomodoro (`/estudiar`), repaso espaciado, intercalar y una ronda de práctica abierta — y reaparece al elegir o terminar; repaso e intercalar ofrecen "Salir de la sesión" y la práctica ya tenía "Terminar y cerrar ahora". Una fase desconocida del ciclo de estudio muestra la barra, para no dejar al usuario sin salida.

---

## 8. Cómo se levanta (DOS modos)

**Desarrollo** (dos procesos):
```powershell
dotnet run --project backend\Chunker.Api --launch-profile http   # :5225
cd frontend; npm run dev                                          # :5173 (proxy /api,/health,/admin → :5225)
```

**Producción local — "siempre encendido"** (un proceso, Servicio de Windows):
```powershell
.\scripts\build-web.ps1                                    # web → backend/Chunker.Api/wwwroot
dotnet publish backend\Chunker.Api -c Release -o C:\chunker\publish
sc.exe create ChunkerApi binPath= "C:\chunker\publish\Chunker.Api.exe" start= auto
sc.exe start ChunkerApi                                    # :5225 sirve API + web
.\scripts\deploy.ps1                                       # (admin) actualizar: build+publish+reinicio
```
- BD del servicio: **ruta absoluta** `C:\chunker\chunker.db` vía `appsettings.Production.json`.
- `scripts/`: `build-web.ps1`, `deploy.ps1`, `iniciar-chunker.bat`, `detener-chunker.bat`.
- Trampas resueltas (ver COMANDOS #8/#9): ruta absoluta del SQLite, `"Urls"` en appsettings (launchSettings no se publica), `ContentRootPath = AppContext.BaseDirectory`, y `sc` es alias de `Set-Content` en PowerShell (usar `sc.exe`).

**Verificación (modo unificado, base descartable)** — vía OFICIAL desde el change `aislar-base-de-prueba`, reemplaza el truco manual de env vars:
```powershell
.\scripts\build-web.ps1                                                       # web → wwwroot
dotnet run --project backend\Chunker.Api --launch-profile test                # :5226, entorno Testing, chunker-test.db
```
- Entorno `Testing` (`appsettings.Testing.json`): `Data Source=chunker-test.db` + puerto `5226`, gitignored, se puede borrar entre corridas.
- `TestingDatabaseGuard` (Program.cs) **aborta el arranque** si la cadena de conexión resolviera a `C:\chunker` o a `chunker.db` — la aislación queda forzada por código, no por convención.
- ⚠️ El proxy de Vite (`vite.config.ts`) apunta fijo a `:5225`: para verificar con navegador NO se usa `vite dev` (pegaría a la base real si el servicio está corriendo), se usa el modo unificado de arriba en `:5226`.

---

## 9. Formato de exportación a Obsidian (contrato del round-trip)

```markdown
---
id: <GUID>                    ← ancla de la nota al reimportar
titulo: "..."
materia: ... / tema: ... / tags: [a, b] / fecha: YYYY-MM-DD / tecnica: recuerdo-activo
---
# Título
Body...
**Metáfora:** ...
## Conecta con           ← wikilinks (NO se reimportan)
- [[Otra nota]]
## Referencia de video   ← solo enlace; la transcripción vive en el sistema
---
#flashcards              ← compatible con el plugin Spaced Repetition
Pregunta :: Respuesta ^<marker>   ← ^marker (8 hex del GUID) conserva el repaso al reimportar
```

Al reimportar: nota por `id`, tarjeta por `^marker` (actualiza Q/A **sin resetear SM-2**), tarjeta sin marker → nueva. Si difiere, **gana el `.md`** (con confirmación).

> **Puente al vault (Fase 1):** su artefacto `type: source` NO es este formato. No usa `#flashcards` ni `::` (las tarjetas viajan como lista inerte) y su contrato vive en `CONTRATO-SECOND-BRAIN.md`.

---

## 10. Decisiones de alcance ya tomadas (no re-litigar)

El apéndice de `CONCEPTOS.md` tiene **74 decisiones registradas**. Las que más condicionan PRDs nuevos:

- **.NET 10**; nombre **Chunker**; un `.md` **por nota**; **mapeo manual** (sin AutoMapper); **Context API** (sin Redux/Zustand).
- **SM-2** vigente; **FSRS es 5.5 y está bloqueada** (D-29).
- **Copiar/pegar** para Obsidian; sync automática del vault = futuro.
- Prompt **Feynman sin persistir** (D-27); toast de Windows por **WinRT/PowerShell sin librería** (D-28).
- **D-31**: producción local unifica backend+frontend en un proceso/puerto; desarrollo sigue separado con proxy.
- Recordatorios: **uno por tipo**; disparo cliente (app abierta) + server-side (servicio).
- Planner: **1–3 ítems** (memoria de trabajo), planifica **mañana**, "hoy" en fecha local.
- 5.4 **sin migración**: todo es política sobre `ReviewLog` y `Difficulty` existentes.
- **Fase 9 (D-66…D-74):** puente **de una sola vía** a Google Calendar (Chunker escribe en SU calendario, NUNCA lee el tuyo); ventana de **14 días**; eventos de **día completo y tentativos** (Chunker sugiere el día, el usuario decide la hora); idempotencia garantizada por `EventoCalendario` + índice único; el refresh token vive **cifrado en un archivo, fuera de la BD**; cifrado con **ASP.NET Data Protection** (NO DPAPI directo: ese tipo exige un paquete NuGet en net10) y llavero a nivel de máquina; scopes `calendar.app.created` + `openid email`; OAuth publicado "en producción/no verificado" para que el token no caduque a los 7 días.
- **Fase 12 (D-94…D-98):** una sesión de **Estudio** puede cerrarse como **bitácora** en vez de como nota — *enmienda explícita a D-56*, que asumía "bitácora ⟹ Trabajo". Motivo: en un curso mixto no sabes si un video es conceptual o procedimental hasta terminar el foco, y las dos salidas que había (inventar una nota falsa o abandonar y perder el tiempo) eran malas. **Sin entidad ni campo nuevo**: se reutiliza `PomodoroSession.Journal`, subida a 8000 (metadato + validación; **cero migraciones** — verificado con `has-pending-model-changes`). La exportación de bitácora es **por materia**, y eso es lo que impide por construcción que Estudio y Trabajo se mezclen; de paso cumple el candidato anotado en la Fase 8. **No se añade "tipo de tiempo"**: el desglose estudio-vs-procedimiento se deriva de `Subject.Type` + presencia de `Journal`. El botón se llama "📋 Guardar en bitácora" con subtítulo aclaratorio, emparejado con "📝 Crear nota".
- ⏳ **Pendiente futuro (Fase 12, no hecho):** **renombrar "bitácora"** por una palabra más cotidiana. Es transversal (UI, campo `Journal`, fase `cierre`, rutas `/subjects/{id}/bitacora`, docs) y no se hace suelto: candidato a una fase de pulido.
- **Fase 11 (D-83…D-93):** la conversión nota → tarjeta sigue siendo **manual y deliberada** (el sistema AVISA, nunca genera: decidir qué merece recuperarse es parte del estudio); la señal de notas sin tarjeta tiene ventana de **14 días** y **excluye las materias de Trabajo** (ahí la nota es bitácora, no material de repaso); las marcas de problema aparecen **solo después de revelar** la respuesta; el reporte se cierra **por derivación** (`Card.UpdatedAt` posterior a la marca), sin botón de resolver; las marcas manuales `[?]`/`[META]`/`[SUG]` quedan **derogadas** (las genera el exportador); un reportado se corrige **navegando a /biblioteca con enlace profundo** (`?note=&card=`), no con un editor propio en /bancos; la exportación lleva el **`^marker`** de cada tarjeta; el prompt de evaluación vive **una sola vez en el backend** y **no es editable**; los flujos se documentan dentro de `/metodologia#flujos`, sin ruta nueva. **D-93:** hizo falta una columna `FlaggedAt` que el PRD no previó — `RoundAnswer.CreatedAt` es cuándo se ARMÓ la ronda, no cuándo se marcó, y usarla habría cerrado reportes que nunca llegaron a verse.
- **Fase 10 (D-75…D-82):** el puente es **de una sola vía y SOLO LECTURA** (el planificador jamás escribe en Chunker); **sin migración** — todo se deriva de datos que ya existían; el `motivo` viaja **ya redactado en español** y el planificador lo muestra **tal cual, sin interpretarlo** (así el algoritmo puede cambiar por dentro —p. ej. FSRS en la 5.5— sin romper al otro lado); los minutos de repaso se derivan de la **mediana** de los huecos entre filas de `ReviewLog` (200 muestras, huecos de 2 s a 5 min, mínimo 20 muestras) con **respaldo de 30 s** declarado en `velocidadRepaso.origen`; la urgencia `vencido` es **proporcional**, no un umbral fijo de días: `atraso > max(1 día, 30 % del intervalo SM-2)` — un 2 días y un 60 días no se tratan igual; los timestamps de la BD **están en UTC** y el servicio traduce los bordes del **día local** a UTC antes de consultar (sin eso, todo lo estudiado después de las 20:00 contaría como del día siguiente); los valores de `tipo` y `urgencia` van en **camelCase** según `CONTRATO-PUENTE.md`, traducidos en un único sitio (`ContractNames`) para que renombrar un enum de C# no rompa al otro proyecto en silencio.
- **Fase 8 (D-56…D-65):** el **TIPO de la materia decide el flujo** (Estudio/Trabajo) — sin ruta `/trabajar` ni entidades paralelas; el caso mixto se resuelve con DOS materias; `cierre` es la fase nueva (gemela de `esperandoNota`), la `apertura` es solo el formulario; objetivo/estimación obligatorios en Trabajo y validados en el SERVICIO (dependen del tipo); el **tiempo real se DERIVA** del foco (nunca se captura) y la estimación del proyecto tampoco se almacena; los pendientes CASCADEAN con su tema y están en AMBOS tipos; gráficos con divs y CSS, sin librería.
- **Fase 7 (D-49…D-55):** los DOS modos de cronometraje conviven (el temporizador NO se reemplaza); paso intermedio `esperandoNota` (el reloj de notas no corre sin ti); notas ascendentes en ambos modos y se persisten `ActualFocusSec`/`ActualNotesSec` (los `Fase*Min` siguen siendo lo PLANEADO); la **tabla Flowtime existe una sola vez** en `BreakCalculator` y el front la consulta por API; el tercer segmento del lote usa **`---`, no `::`**; `Card.Metaphor` **no** se exporta a Obsidian (⏳ pendiente decidir cómo); render de código **sin librería** y sin `dangerouslySetInnerHTML`.
- **Fase 6 (D-43…D-48):** los bancos de entrevista reutilizan `Card`+jerarquía (sin entidad nueva de pregunta); alcance de ronda como tabla `RoundTopic` (SetNull); umbrales de dominio ≥3 repasos/≥90%; carga masiva en `/bancos`; `Card.Answer` a 8000; las rondas persisten su set como filas `RoundAnswer` pendientes y **NUNCA califican SM-2**.

---

## 11. Forma de trabajo del proyecto (importante para los PRDs)

1. **Código como material de estudio:** comentarios que explican QUÉ concepto (técnico y/o de LHTL) y POR QUÉ.
2. **Pedir autorización antes de:** librerías externas, cambios de alcance, features extra, cambios en la máquina del usuario.
3. ⭐ **CADENCIA (corregida 2026-07-14):** si un PRD tiene varias sub-fases, se implementan **AGRUPADAS** — todo el código de corrido y **UNA SOLA pasada de verificación + documentación al final**, con **un** checkpoint. NO verificar/parar sub-fase por sub-fase (así se hizo la Fase 5 y el ritmo fue demasiado lento). Solo se para para pedir autorización o si algo se rompe. **Sigue siendo obligatorio verificar EJECUTANDO** (API + navegador escritorio y móvil), solo que agrupado al final. Detalle en `METODOLOGIA-PROYECTOS.md`.
4. **Documentación aditiva** en los 4 documentos ("Novedades vX.Y"); **este ESTADO es la excepción: se actualiza**.
5. **Datos de prueba:** emails `*@test.local`, notas/materias con prefijo `[TEST]`; limpiar al cerrar. **Nunca tocar `test@test.com`** ni la materia real "Aprender a aprender".
6. **Verificar** con `dotnet run --project backend\Chunker.Api --launch-profile test` (entorno `Testing`, `:5226`, base descartable `chunker-test.db`) — ver §8. Nunca contra la base real, y nunca con `vite dev` (su proxy apunta fijo a `:5225`).

---

## 12. Documentos de referencia en el repo

- `GUIA-TECNICA.md` (antes `README.md`) — levantar/probar + "Novedades" por fase. El `README.md` actual es la presentación del proyecto.
- `INSTALACION.md` — instalar en otra PC (desarrollo y Servicio de Windows), traslado de datos, errores reales y soluciones.
- `CONCEPTOS.md` — patrones, conceptos y librerías + apéndice de 42 decisiones + **11 bugs instructivos**.
- `ARQUITECTURA.md` — diagramas Mermaid (capas, ER, flujos, despliegue).
- `COMANDOS.md` — comandos en orden, incluidos los fallidos y su corrección.
- `EVALUACION-PRINCIPIOS-LHTL.md` — contraste del sistema contra las 20 herramientas del curso (con su estado tras la Fase 5).
- `CONTRATO-PUENTE.md` — **frontera entre Chunker y el planificador** (Fase 10): quién es dueño de qué, qué viaja en `GET /api/puente`, las reglas que el planificador debe respetar y la transición de Google Calendar. Documento COMPARTIDO con el otro proyecto: si cambia, cambia en los dos.
- `PRD-FASE-5.md` / `INSTRUCCIONES-CLAUDE-CODE.md` — encargo de la Fase 5 (histórico).

---

## 13. Ideas candidatas y huecos — ver BACKLOG.md

Las ideas candidatas y los huecos conocidos viven en `BACKLOG.md` (raíz del repo). Lo que queda acá son los **guardrails**: qué fase ya cubrió qué (para no volver a proponerlo) y qué dejó fuera **a propósito** (para no proponerlo como si faltara por descuido). Son contexto directo para el chat que escribe PRDs nuevos; por eso se quedan en este documento en vez de mudarse al backlog.

⚠️ **Descartada a propósito — Fase 13 "Plan de repaso/trabajo por materia" (explore 2026-10-16, no volver a proponer):** la idea era un timeline de fechas por materia enviado a Google Calendar. Se descartó al ver que **para estudio ya está todo cubierto y automático**: SM-2 calcula las fechas de repaso solo (1 → 6 → ~15 → ~37 días) y la Fase 9 ya las envía a Google Calendar; un timeline manual sería redundante, frágil (cada calificación corre las fechas) y empujaría al framing producto/deadline que la app evita (LHTL ficha 14). **La planificación de TRABAJO/proyectos** (el único caso sin repetición espaciada, y por tanto el único hueco real) **vive en el planificador externo**, no en Chunker. Si reaparece la necesidad, es del otro proyecto, no de una fase acá.

**Ya cubierto por los changes de datos por materia (2026-10-15, no volver a proponer):** repasos pendientes y próximo repaso por materia, última actividad por materia (fecha del último pomodoro), urgencia de repaso colapsada a nivel materia (considerando todos los temas), filtro de materia en la cola de repaso (`reviews/due`/`reviews/due-count`) y mezclas guardadas de materias, filtro de materia en videos (`GET /videos`), UI del hub con repaso filtrado y mezclas.

⚠️ **Y lo que esos changes dejaron FUERA a propósito:** racha por materia — la racha queda **global** (recompensa del hábito, "don't break the chain" — LHTL ficha 13); las estadísticas por materia son solo informativas.

**Ya cubierto por la Fase 12 (no volver a proponer):** cerrar una sesión de Estudio como bitácora sin crear nota, exportar la bitácora de una materia/proyecto a markdown, panel de bitácora, exportar todas las notas de una materia.

⚠️ **Y lo que la Fase 12 dejó FUERA a propósito:** generar notas o tarjetas desde la bitácora; re-importar bitácora desde markdown; la vista "diario del día" cruzando las bitácoras de TODAS las materias (se descartó a propósito para no mezclar Estudio y Trabajo — sigue siendo candidato); y un "tipo de tiempo" almacenado.

**Ya cubierto por la Fase 11 (no volver a proponer):** aviso de notas sin tarjetas, marcar pregunta/metáfora como problemática durante la ronda, panel de tarjetas reportadas, cierre automático del reporte al editar, enlace profundo hasta una tarjeta concreta, edición de tarjetas en la Biblioteca, `^marker` en la exportación de rondas, prompt de evaluación copiable desde la app, documentación de los flujos y las señales.

⚠️ **Y lo que la Fase 11 dejó FUERA a propósito:** generar tarjetas automáticamente desde una nota (ni con IA ni con heurística); re-importar la evaluación externa de una ronda; y el **puente ronda → repaso** (llevar a `/repaso` precargadas las tarjetas falladas en la ronda) — se discutió y se pospuso a propósito: primero conviene ver si el panel de reportadas ya genera suficiente tracción. Candidato en `BACKLOG.md`. (Dato histórico: `PUT /cards/{id}` existía desde la Fase 3 pero ninguna pantalla lo usaba hasta que la 11.3 añadió la edición en línea en la Biblioteca — variante del bug #11: un endpoint que nada llamaba.)

**Ya cubierto por la Fase 10 (no volver a proponer):** endpoint de puente con la evidencia del día y las sugerencias del siguiente, motivos redactados, velocidad de repaso derivada del historial, minutos totales del día sugerido, página `/puente` de vista previa con copiar JSON.

⚠️ **Y lo que la Fase 10 dejó FUERA a propósito:** que el planificador ESCRIBA en Chunker (aceptar/descartar sugerencias, resolver pendientes, calificar tarjetas); persistir las sugerencias generadas; agendar horas concretas; y cualquier estado de "sugerencia aceptada". Una sugerencia ignorada **no genera deuda**: si sigue haciendo falta, mañana reaparece con más urgencia. Si algo de esto hiciera falta, se rediscute la frontera de `CONTRATO-PUENTE.md`; no se improvisa un endpoint.

**Ya cubierto por la Fase 9 (no volver a proponer):** enviar repasos a Google Calendar, OAuth con Google, calendario dedicado, envío manual y nocturno, mapeo idempotente de eventos.

⚠️ **Y lo que la Fase 9 dejó FUERA a propósito** (no proponerlo como si faltara por descuido): nada bidireccional (no leer el calendario), no agendar horas del día, no empujar pendientes de trabajo ni follow-ups, no registrar sesiones pasadas como eventos, no Google Tasks / Microsoft / CalDAV.

**Ya cubierto por la Fase 8 (no volver a proponer):** modo trabajo/proyectos, objetivo y estimación por bloque, bitácora, pendientes persistentes por tarea, métricas estimado-vs-real con sus dos vistas, % de bloques logrados, página de metodología con el porqué de ambos modos.

**Ya cubierto por la Fase 7 (no volver a proponer):** modo cronómetro/Flowtime, botón manual para iniciar las notas, registro de tiempos reales, descanso proporcional a lo trabajado, metáfora en tarjetas (con su carga por lote y su desplegable en repaso), render de bloques de código.

**Ya cubierto por la Fase 6 (no volver a proponer):** bancos de preguntas de entrevista, carga masiva de tarjetas, rondas de práctica con mi respuesta, exportación de la ronda para evaluación externa, modo Turbo (cram pre-evento), señal de "banco dominado / tarjeta atascada".
