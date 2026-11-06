# Tasks

Reglas para todas las tareas:
- Cada slice: primero el test en ROJO (correrlo y ver que falla por la razón esperada), luego el código en VERDE. xUnit en `backend/Chunker.Tests`; Vitest + Testing Library junto al componente (`*.test.tsx`). Títulos de tests en español.
- Los nombres, rutas, firmas y textos visibles están fijados en `design.md` (D1–D20 y "Textos del mapa"). Copiarlos tal cual. Si algo no coincide con el código real, PARAR y avisar; no improvisar.
- DTOs: campos nuevos SOLO como parámetros opcionales al final.
- Comandos: backend `dotnet test backend/Chunker.Tests`; frontend `npm test` dentro de `frontend/`.
- Datos de prueba con prefijo `[TEST]` y emails `*@test.local`, siempre en una BD aislada. Nunca tocar `C:\chunker\chunker.db`, `test@test.com` ni la materia "Aprender a aprender".

## 1. Línea base (PARADA al final)

- [x] 1.1 Levantar el backend en `http://localhost:5226` con una BD temporal (cadena de conexión a un `.db` en la carpeta temporal) y el frontend apuntando a ese backend; sembrar los datos `[TEST]` de SUGERENCIAS-FLUJOS.md §0.1 (materia de Estudio y de Trabajo con 3+ temas, temas en práctica y aprobados, 10+ tarjetas vencidas hoy y otras para otro día, una nota sin tarjetas de hace 2–3 días, una tarjeta marcada en ronda, otra con 3 "fallé", un plan de hoy con 1–3 ítems, una mezcla guardada). Verificar: el tablero muestra las materias `[TEST]`, el contador de repasos y el plan de hoy.
- [x] 1.2 Medir T1–T15 en escritorio (clics, teclas de control, pantallas, decisiones, fricción útil o inútil, hallazgos) y probar en vivo "pausar el foco, cerrar la pestaña más que el límite de pausa y volver → aparece el pendiente". Verificar: tabla "antes" en `openspec/changes/flujos-diarios-completos/medicion.md`, con una fila por tarea y el resultado de la prueba de pausa.
- [x] 1.3 Revisión heurística breve (10 de Nielsen) del tablero, `/estudiar` (cada fase), `/mezclas`, `/repaso-espaciado`, `/practicar`, la pantalla final de ronda, `/biblioteca` y `/bancos`; anotar solo las heurísticas que fallan, con su descripción. Listar los hallazgos nuevos. Verificar: secciones "Heurísticas" y "Hallazgos" en `medicion.md`. PARAR: Irving decide qué hallazgo entra y cuál va a `BACKLOG.md`.

## 2. Estados: fallas, "revisar", deshacer y registro

- [x] 2.1 Test en rojo (`backend/Chunker.Tests/FailsSinceEditTests.cs`): con una tarjeta creada el día 1 y sin ediciones, 2 `ReviewLog` "otraVez" + 1 `RoundAnswer` `Missed` → `GetCardsFailedSinceEditAsync(3)` la devuelve con `MissedSinceEdit = 3`; con la tarjeta editada después de esas 3 fallas y 1 "otraVez" posterior → no la devuelve con umbral 3; un `ReviewLog` "bien" no cuenta (D2). Verificar: falla.
- [x] 2.2 Modificar `StudyRepository.GetCardsFailedSinceEditAsync` para sumar `ReviewLog` con `Grade == "otraVez"` posteriores a `UpdatedAt ?? CreatedAt` (D2). Verificar: 2.1 pasa y `AutoReportFailsTests` sigue en verde.
- [x] 2.3 Test en rojo (`backend/Chunker.Tests/ReportedCardsOriginsTests.cs`): tarjeta con `ReviewRequestedAt` y sin `UpdatedAt` posterior → aparece en `GetReportedCardsAsync` con `Origins = ["ReviewFlag"]`; con la marca y además 3 fallas → una sola fila con `["ReviewFlag","Fails"]`; con marca de ronda abierta + marca "revisar" → `["Round","ReviewFlag"]`; tras editarla (`UpdatedAt` posterior) → no aparece (D3). Verificar: falla.
- [x] 2.4 Agregar `GetOpenReviewRequestsAsync` a `IStudyRepository`/`StudyRepository`, `Origins` al final de `ReportedCardDto` y la unión en `StudyService.GetReportedCardsAsync` (D3). Verificar: 2.3 pasa.
- [x] 2.5 Test en rojo (`BanksPage`): una reportada con `origins: ['ReviewFlag','Fails']` muestra `🔁 Marcada para revisar` y `📉 Falló 3 veces`. Verificar: falla.
- [x] 2.6 Mostrar las etiquetas de origen en el panel de reportadas de `BanksPage.tsx` y agregar `origins` al tipo del frontend. Verificar: 2.5 pasa.
- [x] 2.7 Test en rojo (`backend/Chunker.Tests/UndoReviewTests.cs`): calificar "facil" una tarjeta con `Interval=3, EaseFactor=2.5, Repetitions=2` → la respuesta trae `ReviewLogId` y `PreviousSchedule` con esos valores; `UndoReviewAsync` con ellos restaura los 5 campos y borra el log; con un log que no es el último → 409; con `log.Date` hace 61 s → 409; con un `cardId` de otra tarjeta → 409 (D1). Verificar: falla.
- [x] 2.8 Implementar `ScheduleSnapshotDto`, `UndoReviewDto`, los campos al final de `CardDto`, la captura en `ReviewAsync`, `UndoReviewAsync` y `POST api/cards/{id:guid}/review/undo` (D1). Verificar: 2.7 pasa y los tests de repaso existentes siguen en verde.
- [x] 2.9 Test en rojo (`ReviewPage`, con timers falsos de Vitest): tras calificar "Bien" aparece `Calificada «Bien»` con `Deshacer`; al pulsarlo se llama a `cardsService.undoReview(cardId, { reviewLogId, previous })`, la misma tarjeta vuelve sin revelar y el progreso retrocede; a los 5 s el botón desaparece; con "Otra vez" + deshacer, la cola no queda con la tarjeta duplicada (D1). Verificar: falla.
- [x] 2.10 Implementar `cardsService.undoReview` y el aviso con temporizador en `ReviewPage.tsx` (D1). Verificar: 2.9 pasa.
- [x] 2.11 Test en rojo: backend, una sesión `Incomplete` con `Journal` aparece en el registro con `Status = "Incompleto"`; frontend, la entrada muestra el chip `interrumpido` y una `Completo` no (D17). Verificar: fallan.
- [x] 2.12 Agregar `Status` al final de `JournalEntryDto`, llenarlo en `JournalRepository` y mostrar el chip en la UI del registro (D17). Verificar: 2.11 pasa; `dotnet test` y `npm test` completos en verde.

## 3. Vista previa (PARADA antes del grupo 4)

- [x] 3.1 Publicar UN artefacto (mockup HTML estático) con: tablero en sus 5 situaciones (paso 0, pendiente, repasar 12, repasar 20 de 45, estudiar tema del plan, continuar), pantallas finales (pomodoro con nota, ronda con 4 fallas, ronda sin fallas, repaso con 3 "Otra vez", repaso vacío con próximo vencimiento), mapa de tarjetas con leyenda y consejo, guía tras copiar y "Más" agrupado. Usar los textos literales de `design.md` (D19). Verificar: Irving aprueba o pide cambios; si cambia algo de specs o design, aplicar `/opsx:update` antes de seguir.

## 4. Tablero "¿qué hago ahora?" y accesos

- [x] 4.1 Test en rojo (`backend`): `GET api/reviews/due?limit=20` con 45 vencidas devuelve 20; sin `limit`, 45; `limit=0` se ignora (D6). Verificar: falla.
- [x] 4.2 Agregar `limit` opcional a `GET reviews/due` (después de barajar) y a `cardsService.getDue`; `ReviewPage` lo lee de la URL (D6). Verificar: 4.1 pasa y los tests de `cardsService.getDue` siguen en verde.
- [x] 4.3 Test en rojo (`useNextAction.test.ts`): pendiente + 12 vencidas → `Cerrar bloque pendiente`; sin pendiente y 12 → `Repasar 12 · ~6 min` a `/repaso-espaciado?limit=20`; 45 → `Repasar 20 de 45 · ~10 min`; 0 vencidas y plan con tema "Chunking" → `▶ Estudiar: Chunking` a `/estudiar?subject=…&topic=…`; nada de lo anterior → `▶ Continuar: {materia}` o `Empieza a estudiar: elige una materia` (D6). Verificar: falla.
- [x] 4.4 Implementar `useNextAction` y usarlo como acción primaria en `DashboardPage.tsx` (D6). Verificar: 4.3 pasa y los tests existentes del tablero siguen en verde (ajustar solo los que afirmaban la etiqueta vieja).
- [x] 4.5 Test en rojo (`DashboardPage`): con 2 reportadas y 1 nota sin tarjetas se ven esos dos avisos con su número; a las 21:00 (reloj falso) sin plan de mañana se ve `Planificar mañana`, a las 10:00 no; nunca más de 3 avisos (spec subject-study-ui). Verificar: falla.
- [x] 4.6 Implementar los avisos y quitar del tablero el enlace a `/intercalar`. Verificar: 4.5 pasa.
- [x] 4.7 Test en rojo: `completeCycle` envía el mismo payload que hoy envía `StudyPage`; en `DashboardPage`, con un estado guardado `sinPantalla` cuyo descanso venció, se llama a `pomodoroService.complete` una vez, el estado guardado pasa a `terminado` y se ve `Tu bloque de {tema} se guardó como completo.`; con el descanso aún corriendo, no se llama; si `complete` devuelve 409, se borra el estado y no hay error visible (D8). Verificar: falla.
- [x] 4.8 Extraer `completeCycle`, exportar la duración del descanso y agregar la comprobación al tablero (D8). Verificar: 4.7 pasa y `StudyPage.*.test.tsx` siguen en verde.
- [x] 4.9 Test en rojo (`SubjectPage`): cada fila de tema muestra `Estudiar` con `href` `/estudiar?subject={id}&topic={id}` y separado de "Borrar" (spec subject-study-ui, D18). Verificar: falla.
- [x] 4.10 Agregar el enlace en la fila del tema de `SubjectPage.tsx` (D18). Verificar: 4.9 pasa.

## 5. Pantalla final común

- [x] 5.1 Test en rojo (`FinalScreen.test.tsx`): muestra título, resumen, `children`, una sola acción con estilo principal, secundarias debajo y `Volver al tablero` al final (D7). Verificar: falla.
- [x] 5.2 Crear `frontend/src/shared/components/FinalScreen.tsx` y usarlo en el bloque `terminado` de `StudyPage.tsx`, conservando la regla de A4 (D7). Verificar: 5.1 pasa y `StudyPage.cierre.test.tsx` sigue en verde.
- [x] 5.3 Test en rojo (`RoundsPage`): ronda cerrada con 4 `Missed` → principal `Revisar con IA (4)`; sin fallas ni marcas y 12 vencidas → principal `Repasar 12 · ~6 min`; "Practicar de nuevo" y "Repasar todo" visibles como secundarias; NO hay ninguna acción "calificar en repaso" (decisión 6 de separar-practica-y-repaso-espaciado); ningún texto visible contiene "cierre" (spec guided-closure). Verificar: falla.
- [x] 5.4 Llevar el final de la ronda a `FinalScreen` en `RoundsPage.tsx` (D7). Verificar: 5.3 pasa y los tests de `RoundsPage`/`RoundReviewWithAi` siguen en verde.
- [x] 5.5 Test en rojo (`backend`): `GET api/reviews/next` con 5 aprobadas que vencen el jueves y 2 el viernes → `{ date: jueves, count: 5 }`; sin aprobadas con agenda futura → 204 (D7). Verificar: falla.
- [x] 5.6 Implementar `NextReviewDto` y `GET api/reviews/next` (D7). Verificar: 5.5 pasa.
- [x] 5.7 Test en rojo (`ReviewPage`): al terminar 12 con 3 "Otra vez" → `Cola completada`, `Repasaste 12 tarjetas · 3 con «Otra vez»` y principal `Revisar con IA (3)`; sin fallas → la de `useNextAction`; cola vacía con próximo → `Nada vence hoy`, `Próximo repaso: …(5)`, `Ir a Practicar`; sin agenda → `Nada que repasar`; `Seguir con las de mañana` es un enlace pequeño con el texto de advertencia (spec review-session, D7). Verificar: falla.
- [x] 5.8 Implementar el final y el vacío del repaso con `FinalScreen` (D7). Verificar: 5.7 pasa.

## 6. Mapa de tarjetas y "No me acuerdo"

- [x] 6.1 Test en rojo (`backend/Chunker.Tests/CardLevelCalculatorTests.cs`, zona fija UTC-6, "ahora" = miércoles 10:00 local): aciertos lunes 10:00, lunes 18:00, martes 09:00 → `Remembered`; los mismos con el último hace 10 min → `InProgress`; sin eventos → `Unpracticed`; 1 falla → `Failed1`; 2 → `Failed2`; 4 → `Failed3`; aprobada y vencida → `Due` (aunque tenga fallas); en práctica con el último acierto hace 31 días → `InProgress`; aprobada con el último acierto hace 31 días y no vencida → `Remembered`; 3 aciertos el mismo día local → `InProgress` (D4). Verificar: falla.
- [x] 6.2 Implementar `CardLevel`, `CardLevelInput` y `CardLevelCalculator` (D4). Verificar: 6.1 pasa.
- [x] 6.3 Test en rojo (`backend`): `GET api/notes/{id}/cards/practice-state` trae `Level`, `HitsSinceEdit`, `DistinctHitDays`, `LastHitAt`, `NextReview`; `GET api/topics/{id}/cards/practice-state` trae las tarjetas de todas las notas del tema; tema inexistente → 404; ninguna respuesta incluye la respuesta de la tarjeta (D5). Verificar: falla.
- [x] 6.4 Implementar los campos del DTO, el lote de eventos en el repositorio, `GetPracticeStateByTopicAsync` y el endpoint (D5). Verificar: 6.3 pasa y los tests de estado por nota siguen en verde.
- [x] 6.5 Test en rojo (`CardPicker`): en la vista por tema los grupos aparecen en el orden de `design.md` con `({n})`; "La recuerdas" empieza plegado y, al desplegarlo, sus tarjetas se pueden marcar; cada fila muestra su marca (`!!!`, `+`, …) y su etiqueta; la leyenda y el consejo están visibles; el `title` de cada marca tiene la explicación literal; "¿Qué significan?" enlaza a `/metodologia#estados-tarjeta`; ninguna fila muestra la respuesta (spec practice-card-selection). Verificar: falla.
- [x] 6.6 Implementar la vista por tema y el mapa en `CardPicker.tsx` con los textos literales de `design.md`, y la sección con `id="estados-tarjeta"` en `MethodologyPage.tsx` con la tabla de niveles. Verificar: 6.5 pasa.
- [x] 6.7 Test en rojo (`RoundsPage`): con una tarjeta esperando respuesta se ve `No me acuerdo` y el microtexto literal; al pulsarlo con el campo vacío se muestra la respuesta oficial y se llama a marcar `Falle` una sola vez (spec study-phases). Verificar: falla.
- [x] 6.8 Implementar `No me acuerdo` en `RoundsPage.tsx` reutilizando `revelar` y `marcar('Falle')`. Verificar: 6.7 pasa.

## 7. Navegación: retirar Intercalar y agrupar "Más"

- [x] 7.1 Test en rojo: en `App.redirecciones.test.tsx`, `/intercalar?x=1` muestra `/practicar?x=1`; en el test de `AppNavigation`, "Más" muestra los encabezados `Contenido`, `Seguimiento` y `Sistema` con sus ítems (D14) y ningún `Intercalar` (spec app-navigation). Verificar: falla.
- [x] 7.2 Redirigir `/intercalar`, agrupar "Más", cambiar los enlaces de `MethodologyPage.tsx` a `/practicar` y borrar `InterleavePage` y sus tests (D13, D14). Verificar: 7.1 pasa; `npm test` y `dotnet test` completos en verde; una búsqueda de `/intercalar` en `frontend/src` solo encuentra la redirección y su test.

## 8. Revisar con IA: prompt de tutor y guía tras copiar

- [x] 8.1 Test en rojo (`backend`): el texto de `RoundEvaluationPrompt.Compose` contiene las 7 secciones de D11 (buscar frases clave: "no escribas la respuesta", "solo el texto de la pregunta", "si no estás segura", "con mis palabras") y ya no contiene "nota de 1 a 5" ni "Preguntas nuevas (3–5)" (spec ai-tutor-review). Verificar: falla.
- [x] 8.2 Reescribir `RoundEvaluationPrompt.Compose` según D11 y actualizar los tests viejos del texto del prompt. Verificar: 8.1 pasa y los tests de `RoundMarkdownExporter` siguen en verde.
- [x] 8.3 Test en rojo (`CopyForAiGuide.test.tsx`, con `copiarAlPortapapeles` simulado): tras pulsar, se ven `Copiado ✓`, los 4 pasos literales en orden, los `children` y un `<details>` cerrado cuyo `<pre>` tiene el texto exacto y cuyo resumen dice `Ver lo que se copió ({n} caracteres)`; si la copia falla, no aparecen los pasos (D12). Verificar: falla.
- [x] 8.4 Crear `CopyForAiGuide.tsx` y usarlo en `RoundReviewWithAi`, `NoteDetail`, el panel de `BanksPage` y el final del repaso (D12). Verificar: 8.3 pasa y los tests existentes de esas pantallas siguen en verde.

## 9. Pomodoro: "Atrás", la pestaña y el estado tras un pendiente

- [x] 9.1 Test en rojo (`StudyPage`): con el foco en curso, disparar `popstate` deja el bloque en pausa y muestra la pantalla de pausa; en la fase de notas, `popstate` no pausa nada; pulsar Interrumpir sigue funcionando igual (spec pomodoro, D9). Verificar: falla.
- [x] 9.2 Implementar la entrada centinela y el listener en `StudyPage.tsx` (D9). Verificar: 9.1 pasa.
- [x] 9.3 Test en rojo (`useTabIndicator.test.ts`): `foco` → título `Foco · Chunker` e ícono `/favicon-focus.svg`; `pausado` → `En pausa · Chunker` e ícono `/favicon-paused.svg`; el título nunca contiene dígitos; al pasar a `terminado` o desmontar se restauran el título y el ícono originales (D15). Verificar: falla.
- [x] 9.4 Implementar `useTabIndicator`, crear los dos SVG en `frontend/public/` y usar el hook en `StudyPage.tsx` (D15). Verificar: 9.3 pasa.
- [x] 9.5 Test en rojo (`StudyPage`): con un estado guardado `pausado` de la sesión S y el servidor devolviendo S como `PendienteDeCierre`, resolver con "Cerrar sin nota", con "Crear la nota" o con la bitácora borra el estado guardado y deja de mostrar la pausa; con un estado guardado de otra sesión, no se borra (D20). Verificar: falla.
- [x] 9.6 Pasar a `PendingClosurePhase` el `onResuelto` de D20 en `StudyPage.tsx`. Verificar: 9.5 pasa y los tests de `StudyPage.*.test.tsx` siguen en verde.

## 10. Regreso, reportadas en cadena, recordatorios y vocabulario

- [x] 10.1 Test en rojo (`safeReturnPath.test.ts`): `/estudiar` → `/estudiar`; `/biblioteca?note=1` → igual; `https://ejemplo.com`, `//ejemplo.com`, `/\ejemplo.com`, `javascript:alert(1)`, `''`, `null` → `/` (D10). Verificar: falla.
- [x] 10.2 Implementar `frontend/src/shared/navigation/safeReturnPath.ts` (D10). Verificar: 10.1 pasa.
- [x] 10.3 Test en rojo: en la pantalla final del pomodoro, el enlace `Crear las tarjetas de esta nota` incluye `returnTo=%2Festudiar` y no borra el estado guardado; `LibraryPage` con `returnTo=/estudiar` muestra `Volver` hacia `/estudiar`; con `returnTo=https://x.com` el `Volver` va a `/` (spec guided-closure, D10). Verificar: falla.
- [x] 10.4 Implementar C5 en `StudyPage.tsx` y `LibraryPage.tsx` (D10). Verificar: 10.3 pasa y `StudyPage.cierre.test.tsx` se ajusta solo en el `href` esperado.
- [x] 10.5 Test en rojo: con 3 reportadas, abrir la primera desde el panel (`reported=1&returnTo=%2Fbancos`) y pulsar `Guardar y siguiente` guarda y navega a la segunda; en la última, guarda y navega a `/bancos` (spec app-navigation, D10). Verificar: falla.
- [x] 10.6 Implementar C6 en `BanksPage.tsx` (enlace) y `LibraryPage.tsx` (botón) (D10). Verificar: 10.5 pasa.
- [x] 10.7 Test en rojo (`useRemindersWatcher`): al disparar `SesionDiaria` con un plan de hoy cuyo primer tema es T, el `onclick` de la notificación y el enlace del banner llevan a `/estudiar?subject=…&topic=T`; sin plan, a `/estudiar`; `RepasoNocturno` → `/mezclas` (spec app-navigation, D16). Verificar: falla.
- [x] 10.8 Implementar los destinos en `useRemindersWatcher.ts` y `RemindersWatcher.tsx` (D16). Verificar: 10.7 pasa.
- [x] 10.9 Vocabulario (B4): buscar "cierre"/"Cierre" en los textos visibles del final del pomodoro de estudio, de la ronda y del repaso, y cambiarlos a "pantalla final" o reformular; el cierre de Trabajo (`CierrePhase`) conserva su nombre. Verificar: la búsqueda en esos componentes solo deja comentarios o el cierre de Trabajo; `npm test` en verde.

## 11. Verificación integral, medición y documentación

- [x] 11.1 Verificación única ejecutando (API + navegador) sobre la BD aislada con los datos `[TEST]`: tablero en cada prioridad, paso 0 con descanso vencido, deshacer, panel con orígenes, mapa por tema y "No me acuerdo", finales de pomodoro/ronda/repaso, `/intercalar` → `/practicar`, "Más" agrupado, guía tras copiar, "Atrás" en foco, pestaña, `returnTo` externo rechazado, "Guardar y siguiente", "Estudiar" desde la materia. Verificar: todo se observa en el navegador; tabla "después" junto a la "antes" en `medicion.md`, explicando cualquier tarea que empeoró.
- [x] 11.2 Limpiar los datos `[TEST]` y borrar la BD temporal. Verificar: no quedan registros `[TEST]`; `test@test.com` y la materia real no se tocaron.
- [x] 11.3 Registrar en `CONCEPTOS.md` las decisiones del change numeradas desde D-68 (una por decisión de `design.md` que tenga porqué), y actualizar `ESTADO-DEL-SISTEMA.md` y la tabla "Estado de cada punto" de `SUGERENCIAS-FLUJOS.md` (C1 ✅, C2 → BACKLOG, D5 descartado, D10 → BACKLOG, el resto según lo implementado). Verificar: los tres documentos reflejan lo implementado.

## Workflow follow-up

- Pasada del `tester` y del `tutor` según el modo de ejecución elegido.
- Archivar el change tras la revisión de Irving (sincroniza las specs).
