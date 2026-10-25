# Tasks

> Bloques G → F → A → B. Los grupos de A y B van en orden de dependencia: el importador (5) antes que los prompts (6); la selección (7) antes que "Practicar de nuevo"; la urgencia por tarjeta (10) antes que el regreso escalonado (11), que reutiliza su medida de riesgo.
> En cada slice, primero se escribe el test en ROJO desde el escenario de la spec y después el código en VERDE. La caracterización de algo existente es la única que nace en verde.
> La verificación con API + navegador es ÚNICA, en el grupo 12, contra la base aislada (`:5226`) con datos `[TEST]` / `*@test.local`.

## 1. G · Higiene técnica

- [x] 1.1 G1: correr `npm audit fix` en `frontend/` sin `--force`. Verificar que `npm audit` no reporta vulnerabilidades altas, que `package.json` no cambia de versión mayor, y que `npm test` y `npm run build` pasan.
- [x] 1.2 G2: hacer que `scripts/build-web.ps1` revise `$LASTEXITCODE` después de `npm run build` y corte con `exit 1` sin limpiar ni copiar a `wwwroot`. Verificar rompiendo el build a propósito (error de TS temporal): el script sale con código ≠ 0, no imprime "OK" y `wwwroot` queda intacto.
- [x] 1.3 G3, test en rojo: `LocalDay.UtcRange`/`LocalDay.Today` con zona UTC-4 simulada (spec `study-stats`). Crear `Chunker.Application/Common/LocalDay.cs`, hacer que `EvidenceService.LocalDayUtcRange` delegue en ella y borrar la copia de `StudyService`. Verificar que pasan el test nuevo y `EvidenceServiceRangeTests` sin cambios.
- [x] 1.4 G3, test en rojo (spec `study-stats`): un pomodoro completado a las 20:00 locales en UTC-4 cuenta en "hoy". Cubrir también los repasos de hoy y la racha sin cortes falsos. Reescribir `StatsRepository.GetStatsAsync` con rangos UTC del día local, agrupando en memoria (design D2). Verificar los tests y `StatsPendingReviewsConsistencyTests`.
- [x] 1.5 G3, test en rojo (spec `course-bulk-import`): `fecha-estudio` = mañana local a las 21:00 en UTC-4 se rechaza, y la de hoy local se acepta. Pasar `LocalDay.Today` en `CourseImportService`. Verificar los tests nuevos y los de `CourseImport*`.
- [x] 1.6 G4, tests en rojo (spec `pomodoro`): `POST /api/pomodoros/{id}/cancel` deja el estado `Cancelled`, responde 409 si ya estaba completo o cancelado, y después `GET pendiente` no lo devuelve ni las estadísticas lo cuentan. Implementar servicio + endpoint (design D3) y verificar.
- [x] 1.7 G4, test en rojo (frontend): al cancelar el foco se llama a `cancel` antes de limpiar el estado guardado; si falla, se avisa y el estado se conserva. Implementar en `pomodoroService`/`StudyPage` y verificar.
- [x] 1.8 G5: ampliar `frontend/src/shared/tone.test.ts` con los imperativos del voseo (vení, decime, ponete, dale, mirá, fijate, andá, contame…) e ignorar `'vencido'` solo como valor de datos. Verificar que el test detecta un caso de voseo puesto a propósito y que no da falso positivo con `title="vencido"`. Después quitar el caso puesto a propósito.
- [x] 1.9 G6: pasar los dos `it.fails` de `LibraryPage.bordes.test.tsx` y `SetupForm.bordes.test.tsx` a `it`, y verificar que quedan en ROJO. Agregar un test en rojo para la carrera del `updateNote` de `LibraryPage`. Corregir con el guard de la materia vigente (design D13) y verificar que los tres pasan.
- [x] 1.10 Correr la suite completa (`dotnet test` y `npm test`) en verde, sin "expected fail".

## 2. F · Pulido de UI

- [x] 2.1 F1, test en rojo (spec `visual-theme`, "El texto de un botón no se sale de su caja"): la regla de `.boton-link` no tiene `white-space: nowrap` y sí tiene corte de línea (test de CSS como los de `pageWidths.test.ts`). Corregir `index.css` y verificar.
- [x] 2.2 F2, test en rojo (spec `subject-study-ui`, "Fila del tema"): la fila del tema usa `.tema-fila`, ya no `.plan-hoy-lista`, y "Borrar" va en un contenedor separado. Implementar la clase con flex, gap y wrap, y revisar el estilo en reposo de "Renombrar". Verificar el test y `SubjectPage.temas*.test.tsx`.
- [x] 2.3 F3, tests en rojo (spec `visual-theme`, "Salir de la sesión es una acción terciaria"): en `ReviewPage` e `InterleavePage`, el enlace "Salir de la sesión" tiene `ghost pequeno` y está en un contenedor centrado. Implementar y verificar los tests nuevos y los de `*.navegacion.test.tsx`.
- [x] 2.4 F5: mover `tabId`/`panelId` a `shared/components/tabIds.ts` y actualizar los imports. Verificar que `npm run lint` no da el aviso `react/only-export-components` y que pasan los tests de `Tabs`.
- [x] 2.5 F6, test en rojo (spec `app-navigation`, "Escape cuando el clic no dio foco al botón"): abrir "Más" sin que el botón tenga foco, pulsar Escape, y el foco debe volver al botón. Agregar `triggerRef` a `useDismiss` (design D12) y verificar `useDismiss*.test.tsx` y `AppNavigation*.test.tsx`.
- [x] 2.6 F7, test en rojo (spec `visual-theme`, "Flecha propia de los combos"): la regla global `select` tiene `appearance: none`, el chevron a 12 px y un token de color por tema. Implementar en `index.css` y verificar el test. Revisar a ojo 2 combos en cada tema durante la verificación final (12.3).

## 3. A · Agendador SM-2 (A3, A4)

- [x] 3.1 A3, tests en rojo (spec `spaced-repetition-scheduling`): con "Difícil", 0→1, 1→2, 2→3, 8→10 y 10→12. Cambiar el caso `Hard` de `Sm2Scheduler.Apply` a `max(Interval+1, round(Interval×1.2))` con un mínimo de 1, y actualizar su comentario. Verificar los tests nuevos y `Sm2SchedulerTests`. Revisar que el preview de intervalo (`CardDueIntervalPreviewTests`) siga coherente.
- [x] 3.2 A4, tests en rojo: `Parse("Bien")`, `Parse(" OTRAVEZ ")` y `Parse("regular") == null`. Normalizar con `Trim()` y comparación sin mayúsculas, y verificar.

## 4. A · Recurso de la nota (A2a, A2b)

- [x] 4.1 Test en rojo de esquema: `Note.Resource` existe, es nullable, y las notas previas quedan con null (spec `note-resource`, "Notas existentes tras desplegar"). Agregar la propiedad, la migración `AddNoteResource`, y el campo en `NoteDto`/`UpdateNoteDto` con su validador. Verificar el test y que la migración aplica sobre la base de prueba.
- [x] 4.2 Test en rojo (endpoint): guardar y releer el Recurso de una nota lo devuelve igual. Verificar también que `NoteMarkdownExporter` y el export del vault NO incluyen el Recurso, con un test de caracterización de `VaultExport*` en verde.
- [x] 4.3 Tests en rojo (frontend): `NoteDetail` muestra y edita el Recurso, y `ReviewPage`/`RoundsPage` no lo muestran. Implementar y verificar.
- [x] 4.4 Tests en rojo (backend): `GET /api/topics/{id}/resources` y `GET /api/subjects/{id}/resources` devuelven un Markdown con un `## {título}` por cada nota con Recurso, en orden, y omiten las notas sin Recurso. Implementar en `TutorPrompts`/servicio (design D5) y verificar.
- [x] 4.5 Tests en rojo (frontend): "Recolectar recursos" en el tema y en la materia copia el Markdown y confirma la cantidad; sin recursos, avisa y no copia. Implementar y verificar.

## 5. A · Importador "Actualizar preguntas" (A2d)

- [x] 5.1 Tests en rojo de `CardUpdateParser` (spec `card-update-import`, "Formato…"): separadores `---`/`===`, metáfora opcional, multilínea con código, primera línea `^xxxxxxxx` y `^nueva-de xxxxxxxx`, y errores numerados por tarjeta mal formada. Implementar el parser puro y verificar.
- [x] 5.2 Tests en rojo del plan (servicio): un marcador de otra nota se actualiza (búsqueda global); un marcador desconocido, uno repetido o uno ambiguo dan error; una tarjeta sin metadatos se crea en la nota de destino, y sin destino da error; `^nueva-de` crea en la nota de la original; una tarjeta "sin cambios" no toca `UpdatedAt`. Implementar `CardUpdateImportService.PlanAsync` y verificar.
- [x] 5.3 Tests en rojo (endpoints): `POST /api/card-updates/preview` no escribe nada; `apply` con un error responde 400 sin escribir nada; `apply` válido aplica todo en un solo `SaveChanges`. La tarjeta actualizada conserva `ApprovedAt` y su agenda, y la nueva nace en práctica. Implementar (design D4) y verificar.
- [x] 5.4 Tests en rojo (frontend): el componente `CardUpdateImport` pega el texto, muestra "N se actualizan, M se crean, K sin cambios" y los errores, bloquea "Confirmar" si hay errores, y al confirmar llama a `apply`. Montarlo en `NoteDetail` (contexto nota). Implementar y verificar.
- [x] 5.5 Documentar el formato (metadatos `^marcador` / `^nueva-de`) en `FORMATO-CARGA-IA.md` o en una sección nueva enlazada, y agregar los términos a `GLOSARIO.md`. Verificar que el ejemplo del documento pasa por `preview` sin errores (test con el ejemplo literal).

## 6. A · Revisar con IA, marca "revisar" y autoreporte (A2c, A2e, A2h)

- [x] 6.1 Tests en rojo de `TutorPrompts` (spec `ai-tutor-review`): el prompt de nota incluye el Recurso, las tarjetas con `^marcador`, el protocolo de tutor y las preguntas faltantes de una en una; el de selección incluye solo los recursos de las notas implicadas, pide `^nueva-de` para partir y NO pide preguntas faltantes. Implementar y verificar.
- [x] 6.2 Tests en rojo (endpoints): `GET /api/notes/{id}/tutor-review` y `POST /api/tutor-review { cardIds }`. Implementar y verificar.
- [x] 6.3 Tests en rojo de esquema y de endpoint: `Card.ReviewRequestedAt` (migración `AddCardReviewRequestedAt`); `PUT /api/cards/{id}/review-request` pone y quita la marca sin tocar `UpdatedAt`; editar la tarjeta cierra la marca (derivación, design D6); calificar en el repaso NO toca `UpdatedAt`. Implementar y verificar.
- [ ] 6.4 Tests en rojo (autoreporte, spec "Autoreporte a las 3 fallas"): 3 "fallé" desde la última edición la suman al panel con `FailedThreeTimes`; las fallas anteriores a una edición no cuentan. Antes de escribirlos, resolver qué fecha de `RoundAnswer` se usa (design D6, pregunta abierta) y anotarlo en design.md. Extender `GetReportedCardsAsync` y verificar los tests nuevos y los de reportadas existentes.
- [x] 6.5 Tests en rojo (frontend): "Revisar con IA" en `NoteDetail` copia el texto y avisa si no hay Recurso; en `ReviewPage` aparece "Marcar para revisar" tras revelar, sin cambiar la calificación; en `RoundsPage`, al cerrar, la selección empieza con las falladas y las marcadas, se puede editar, copia y monta `CardUpdateImport` con contexto selección; el panel de reportadas ofrece "Revisar con IA". Implementar y verificar.
- [x] 6.6 Revisar `EVALUACION-PRINCIPIOS-LHTL.md` y actualizar la ficha 17 (elaboración / enseñar) con el lazo de tutor. Verificar que el documento lo menciona.

## 7. A · Elegir tarjeta por tarjeta y Practicar de nuevo (A1a, A2g)

- [x] 7.1 Tests en rojo (backend): `CreateRoundDto.CardIds` crea una ronda `Selection` con exactamente esas tarjetas, que se persiste como `"Seleccion"`, no toca la agenda (`PracticaNoTocaAgendaTests`) y deriva `RoundTopic`. Agregar el valor a `RoundMode`/`EnumPersistence` y `"Seleccion"` a GLOSARIO §B. Verificar.
- [x] 7.2 Tests en rojo: `GET /api/notes/{id}/cards/practice-state` devuelve por tarjeta la pregunta, aprobada/en práctica, las fallas desde la edición, marcada y reportada, SIN la respuesta (spec `practice-card-selection`). Implementar y verificar.
- [x] 7.3 Tests en rojo: `POST /api/rondas/{id}/repetir` crea una ronda `Selection` barajada con las tarjetas vivas de la original y omite las borradas. Implementar y verificar.
- [x] 7.4 Tests en rojo (frontend): en `RoundsPage`, el modo "Elegir tarjetas" (materia → nota → tarjeta) tiene los atajos "solo falladas", "toda la nota" y "limpiar", muestra los estados sin la respuesta, y el modo por temas sigue igual. Implementar y verificar los tests nuevos y los `RoundsPage.*.test.tsx` existentes.
- [x] 7.5 Tests en rojo (frontend): después de un `apply` desde la práctica aparece "Practicar de nuevo" con el aviso "mejor tras un descanso o mañana", que no bloquea. Implementar y verificar.

## 8. A · Preguntas de conexión y escenarios (A2f)

- [x] 8.1 Test en rojo de esquema: `Topic.IsConnections` (migración `AddTopicIsConnections`, default `false`). Test en rojo del servicio: obtener o crear el tema de conexiones de una materia crea uno solo, lo encuentra aunque se haya renombrado y nunca crea dos. Implementar y verificar.
- [x] 8.2 Tests en rojo de `TutorPrompts`: el prompt de conexión nombra los temas elegidos y el de búsqueda profunda pide escenarios y fuentes. Los dos invierten el protocolo (el usuario responde primero) y piden `# título` + `## Fuentes` + tarjetas. Endpoint `POST /api/subjects/{id}/connection-prompt`. Implementar y verificar.
- [x] 8.3 Tests en rojo del importador con contexto `connection`: crea una nota con el título, pone las fuentes en el Recurso y crea las tarjetas en práctica; sin título, o sin fuentes en una búsqueda profunda, da error y no crea nada. Extender el parser y el plan, y verificar.
- [x] 8.4 Tests en rojo (frontend): "Crear preguntas de conexión con IA" en `RoundsPage` copia el prompt según la selección y monta `CardUpdateImport` con contexto conexión; al abrir el tema de conexiones aparece el texto explicativo. Implementar y verificar.

## 9. A · Mezclas por tema (A1b)

- [x] 9.1 Test en rojo de esquema: la tabla `ReviewMixTopics` (migración `AddReviewMixTopics`, cascada al borrar el tema o la mezcla), como `ReviewMixSchemaTests`. Implementar la entidad y la configuración, y verificar.
- [x] 9.2 Tests en rojo (spec `scoped-review`): crear una mezcla con `TopicIds` de dos materias; rechazar una mezcla vacía o con materias y temas a la vez; listarla con la materia de cada tema; borrar un tema la deja con los restantes. Implementar `ReviewMixService`/validador y verificar los tests nuevos y `ReviewMix*Tests`.
- [x] 9.3 Tests en rojo (frontend): en `ReviewLaunchPage` se crea una mezcla de temas, y al usarla se navega a `/repaso-espaciado?topics=…` (no `subjects`). Implementar y verificar los tests nuevos y los existentes.

## 10. B · Urgencia por tarjeta, consulta liviana y orden del tablero (B4, B5, B3)

- [x] 10.1 Antes de cambiar nada, medir el tiempo de `GET /api/subjects` sobre la base de prueba con datos `[TEST]` voluminosos (script en `scripts/` o comando documentado) y anotar la cifra en el design.
- [x] 10.2 Tests en rojo (spec `subject-study-overview`): una tarjeta de intervalo 2 con 1 día de atraso, junto a otra de intervalo 60, hace vencido al grupo; una de intervalo 60 con 5 días de atraso queda aTiempo. Actualizar `ReviewUrgencyCalculatorTests` y `SuggestionUrgencyCharacterizationTests`, porque la limitación documentada desaparece. Cambiar `ReviewUrgencyCalculator` a criterio por tarjeta sobre `CardUrgencyInput` y corregir su comentario (design D9). Verificar.
- [x] 10.3 Test en rojo: `ICardRepository.ListUrgencyInputsAsync` devuelve solo `CardId`/`TopicId`/`SubjectId`/`NextReview`/`Interval` de las aprobadas. `SubjectService` y `SuggestionService` la usan en lugar de las consultas completas. Verificar `SubjectServiceOverviewTests`, `SubjectAggregate*` y los tests del puente.
- [x] 10.4 Volver a medir `GET /api/subjects` igual que en 10.1 y anotar el antes y el después en el design. Verificar que no empeora.
- [x] 10.5 B3, tests en rojo (spec `subject-study-ui`, "Orden del hub por urgencia"): una opcional con `reviewsDue > 0` se ordena junto a las aTiempo, y una pausada va al final. Extraer la función pura de orden de `DashboardPage`, implementarla y verificar los tests nuevos y `DashboardPage.test.tsx`.

## 11. B · Pausar una materia y regreso escalonado (B1)

- [x] 11.1 Test en rojo de esquema: `Subject.PausedAt`/`PauseReason`/`PauseUntil`/`ResumedAt` (migración `AddSubjectPause`, nullables). Implementar y verificar.
- [x] 11.2 Tests en rojo (spec `subject-pause`): `POST /api/subjects/{id}/pause` con y sin motivo o fecha no cambia ningún `NextReview`; `resume` con 55 vencidas deja la materia en regreso con un plan de 3 días × ~20, y con 8 la deja activa. Implementar (design D10) y verificar.
- [x] 11.3 Tests en rojo de `ReturnPlan` (función pura): ordena por riesgo (atraso / intervalo), toma `20 − repasadas hoy` (día local), "continuar" entrega las siguientes en el mismo orden, y el regreso termina el día en que las vencidas caben en el tope. Implementar y verificar.
- [x] 11.4 Tests en rojo (cola): `GET /api/reviews/due` y `due-count` sin filtros excluyen las materias en pausa y aplican la cuota a las que están en regreso; con `?subjects=` explícito la materia en pausa sí entrega sus tarjetas; `continueReturn=true` funciona. Test de caracterización: las sugerencias del puente no cambian por la pausa. Implementar y verificar.
- [x] 11.5 Tests en rojo: el DTO de materia expone `pausedAt`, `pauseUntil`, `pauseReason` y `returnPlan`. Implementar y verificar.
- [x] 11.6 Tests en rojo (frontend): en `SubjectPage`, "Pausar materia" abre la pregunta con la fecha opcional, y "Retomar" muestra el motivo; en el tablero aparece el chip "En pausa desde el {fecha}" sin estado atrasado, "¿Retomas {materia}?" desde la fecha de fin y el aviso suave a los 30 días sin fecha; en el repaso aparecen el plan de regreso y "seguir con las de mañana". Revisar los textos con `tone.test.ts`. Implementar y verificar.

## 12. Cierre: tester, tutor y verificación única

- [ ] 12.1 `tester`: una pasada independiente de casos borde sobre los grupos 1–11 (modo B). Los tests nuevos quedan en verde, o se corrige lo que encuentren.
- [ ] 12.2 `tutor`: revisar que Chunker sigue siendo material de estudio (LHTL: tutor y no autor, el Recurso fuera del repaso, la pausa sin culpa, "Practicar de nuevo" con aviso). Aplicar o anotar sus observaciones.
- [ ] 12.3 Verificación API + navegador ÚNICA contra la base aislada (`:5226`) con `[TEST]` / `*@test.local`:
  - lazo completo nota → Revisar con IA → Actualizar preguntas (con un marcador desconocido que da error);
  - práctica por tarjetas → marcar → revisar → partir con `^nueva-de` → Practicar de nuevo;
  - conexiones y búsqueda profunda;
  - mezcla de temas;
  - pausa → retomar con más de 20 vencidas;
  - cancelar un pomodoro;
  - estadísticas a una hora tardía;
  - F1 a 400 px, F3, F6 y F7 en los dos temas;
  - el tiempo del tablero antes y después.
- [ ] 12.4 Documentación de cierre: actualizar `ESTADO-DEL-SISTEMA.md` (snapshot); borrar de `BACKLOG.md` la sección "Analizado en explore (2026-10-24)" salvo lo que queda fuera (G7 prioritario, A5, y B2 + puente para el planificador), y anotar el aviso de B4 para el planificador. Verificar que `openspec validate study-core-ai-tutor-loop-and-pause --strict` pasa.
- [ ] 12.5 Limpiar los datos `[TEST]` y `*@test.local` de la base de prueba, y verificar que no queda ninguno (consulta por prefijo).

## Workflow follow-up

- Irving revisa y commitea cada grupo según la cadencia elegida.
- `/opsx:archive` al terminar, con la sincronización de specs.
