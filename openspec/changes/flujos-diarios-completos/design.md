# Design

> Escrito para que se pueda ejecutar sin tomar decisiones de diseño: nombres, rutas, firmas, textos visibles y trampas conocidas están fijados aquí. Si algo de este documento choca con el código real, PARAR y avisar a Irving; no improvisar.

## Context

Lo que ya existe y NO se rehace:

- `PomodoroStatus` (`backend/Chunker.Domain/Entities/PomodoroSession.cs`) modela los estados finales. Métricas, stats y puente cuentan solo `Status == Complete` (B1).
- `Card.ReviewRequestedAt` + `Card.IsReviewRequestOpen` (derivada, no persistida) guardan la marca "revisar" (B5).
- `ImportService` reconcilia por `^marker` sin tocar la agenda; `CardUpdateImportService` crea `^nueva-de` en práctica (B6).
- Turbo e Intercalado (2–3 temas) ya son modos de `/practicar` (`RoundMode`).
- El repaso ya tiene atajos de teclado (spec `review-session`). No se agregan ni se quitan.
- "Revisar con IA" (`RoundReviewWithAi`, nota, panel) ya usa el protocolo de tutor. Solo `RoundEvaluationPrompt` (exportación de ronda) no lo sigue.
- **B2 en `/estudiar` ya funciona:** al restaurar un estado `sinPantalla` vencido, el efecto de `StudyPage.tsx` (~líneas 142–171) llama a `pomodoroService.complete` y a `timer.terminarCiclo()`. Lo que falta es el tablero (paso 0 de D1).
- **El parámetro de regreso NO existe** en ninguna pantalla: se introduce en este change (D10).
- La pantalla final del pomodoro es el bloque `estado.phase === 'terminado'` de `StudyPage.tsx` (~líneas 385–440). `CierrePhase.tsx` es el **cierre de Trabajo**: no se toca salvo vocabulario.
- El hard-start ya prellena materia y tema dentro de `SetupForm` (C1 solo falta en la página de la materia).
- `FLUJOS.md` no existe: no se crea.

Restricciones: sin migraciones de BD, sin librerías nuevas, `CONTRATO-PUENTE.md` intacto (no referencia `/intercalar`). Identificadores en inglés; textos visibles, comentarios y títulos de tests en español. Los DTO crecen solo con parámetros **opcionales al final** (patrón ya usado en `CardDto`/`DueCardDto`).

## Goals / Non-Goals

**Goals:** una acción principal correcta en el tablero y en cada final de sesión; ver el estado real de cada tarjeta para enfocar la práctica; que el panel de reportadas vea el repaso; cerrar los callejones (descanso perdido desde el tablero, "Atrás", regreso validado).

**Non-Goals:** móvil y sincronización (BACKLOG); atajos nuevos; FSRS; rediseño de marca; generación automática de tarjetas; C2 (BACKLOG).

## Decisions

### D1. Deshacer calificación sin esquema

- `CardService.ReviewAsync` captura ANTES de `Sm2Scheduler.Apply` una copia de `Interval`, `EaseFactor`, `Repetitions`, `NextReview`, `LastResult`, y devuelve dos campos opcionales nuevos al final de `CardDto`: `Guid? ReviewLogId = null` y `ScheduleSnapshotDto? PreviousSchedule = null`.
- `public record ScheduleSnapshotDto(int Interval, double EaseFactor, int Repetitions, DateTime NextReview, string? LastResult);` en `CardDtos.cs`.
- Endpoint nuevo en `CardsController`: `POST api/cards/{id:guid}/review/undo` con body `UndoReviewDto(Guid ReviewLogId, ScheduleSnapshotDto Previous)`. Devuelve `CardDto`.
- `CardService.UndoReviewAsync(Guid cardId, UndoReviewDto dto)`: 404 si la tarjeta o el log no existen; `ConflictException` (409) si el log no pertenece a la tarjeta, si NO es el log más reciente de la tarjeta, o si `DateTime.UtcNow - log.Date > 60 s`. Si pasa: borra el log y copia el snapshot a `card.Schedule`. Un solo `SaveChangesAsync`.
- Frontend (`ReviewPage.tsx`): tras `cardsService.review`, guardar `{ card: actual, reviewLogId, previous, grade }` y mostrar el aviso 5 s: `Calificada «{grado}»` + botón `Deshacer`. **Trampa:** con "Otra vez" la tarjeta se reencola al final de la cola del día (~línea 91). Al deshacer hay que QUITAR esa copia reencolada, volver a poner la tarjeta al frente sin revelar y restar 1 a `hechas`.
- *Descartado:* marcar el log como revertido (columna nueva y filtro en cada consulta).

### D2. Una sola noción de "falla" y de "acierto"

- **Falla** = `RoundAnswer.Result == RoundResult.Missed` o `ReviewLog.Grade == "otraVez"`, posterior a `Card.UpdatedAt ?? Card.CreatedAt`.
- **Acierto** = `RoundAnswer.Result == RoundResult.Correct` o `ReviewLog.Grade` en `"dificil" | "bien" | "facil"`, con el mismo corte.
- Fecha de cada evento: `ReviewLog.Date`; para rondas, `RoundAnswer.CreatedAt` (es la fecha en que se armó la ronda; aproximación ya aceptada en el código, ver el comentario de `StudyRepository.GetCardsFailedSinceEditAsync`).
- **Trampa:** `ReviewLog.Grade` se guarda en camelCase (`"otraVez"`); comparar con lo que produce `Sm2Scheduler.Serialize`, no con literales inventados.
- `GetCardsFailedSinceEditAsync` suma las dos fuentes en el mismo agrupamiento; `CardFailCount.MissedSinceEdit` cuenta ambas; `LastFailAt` = máximo de ambas.

### D3. Panel de reportadas con orígenes

- `ReportedCardDto` gana al final `List<string>? Origins = null`, con valores congelados en inglés: `"Round"` (marca de problema en práctica), `"ReviewFlag"` (marca "revisar" abierta), `"Fails"` (3+ fallas).
- `StudyService.GetReportedCardsAsync`: además de marcas y fallas, agrega las tarjetas con la marca "revisar" abierta. Método nuevo `IStudyRepository.GetOpenReviewRequestsAsync()` que devuelve la misma proyección que `CardFailCount` pero con la fecha de la marca. Unión por `CardId`; una fila por tarjeta; `Origins` sin duplicados, en el orden Round, ReviewFlag, Fails; `LastFlaggedAt` = la fecha más reciente entre las fuentes.
- UI (panel de reportadas en `BanksPage.tsx`): etiquetas literales `⚠️ Marcada en práctica`, `🔁 Marcada para revisar`, `📉 Falló 3 veces`.

### D4. Nivel del mapa (función pura en backend)

- `backend/Chunker.Application/Services/CardLevelCalculator.cs`, `public static class CardLevelCalculator` con `public static CardLevel Compute(CardLevelInput input, DateTime nowUtc, TimeZoneInfo localZone)`.
- `public enum CardLevel { Due, Failed3, Failed2, Failed1, Remembered, Unpracticed, InProgress }`; en el DTO viaja como texto con el nombre del miembro.
- `public record CardLevelInput(bool Approved, bool IsDue, int FailsSinceEdit, IReadOnlyList<DateTime> HitDatesUtcSinceEdit);` `IsDue` lo calcula quien llama con EL MISMO criterio que la cola `reviews/due` (leer `GetDueAsync` antes de implementar y reutilizar su predicado).
- Regla, en este orden (el primero que aplique):
  1. `Approved && IsDue` → `Due`.
  2. `FailsSinceEdit >= 3` → `Failed3`; `== 2` → `Failed2`; `== 1` → `Failed1`.
  3. Sin aciertos (y sin fallas) → `Unpracticed`.
  4. `hits >= 3` y días locales distintos `>= 2` y `nowUtc - lastHit > 24 h` y (`Approved` o `nowUtc - lastHit <= 30 días`) → `Remembered`.
  5. Si no → `InProgress`.
- Constantes con nombre en la clase: `MinHits = 3`, `MinDistinctDays = 2`, `MinHoursSinceLastHit = 24`, `PracticeExpiryDays = 30`.
- "Días distintos" = `DateOnly` de cada acierto convertido a `localZone`. En producción, `TimeZoneInfo.Local`; en tests se inyecta una zona fija (`UTC-6`).

### D5. DTO de estado y vista por tema

- `PracticeCardStateDto` gana al final: `string? Level = null`, `int HitsSinceEdit = 0`, `int DistinctHitDays = 0`, `DateTime? LastHitAt = null`, `DateTime? NextReview = null`.
- `CardService.GetPracticeStateByNoteAsync` calcula `Level` con D4. El armado se extrae a un método privado reutilizable.
- Nuevo `CardService.GetPracticeStateByTopicAsync(Guid topicId)` + endpoint `GET api/topics/{topicId:guid}/cards/practice-state` en `CardsController` (404 si el tema no existe). Mismo DTO.
- Repositorio: un método que traiga por lote los eventos (fecha y si es acierto o falla) desde la edición para un conjunto de `CardId`. Sin N+1.

### D6. Acción principal compartida (`useNextAction`)

- `frontend/src/features/subjects/hooks/useNextAction.ts`, devuelve `{ kind, label, to }` con `kind`: `'pending' | 'review' | 'plan' | 'continue' | 'start'`.
- Entradas: si hay pomodoro pendiente de cierre (mismo origen que usa hoy `StudyPage`/`pendingFlow.ts`), `dueCount` (de `reviews/due-count`), plan de hoy (ya lo carga `DashboardPage`), última materia (`destinoContinuar` actual).
- Textos literales:
  - pending → `Cerrar bloque pendiente` → `/estudiar`
  - review → `Repasar {n} · ~{m} min`; si `dueCount > 20`: `Repasar 20 de {total} · ~{m} min`; `m = Math.max(1, Math.ceil(n * 0.5))` con `n` = las que se van a repasar → `/repaso-espaciado?limit=20`
  - plan → `▶ Estudiar: {topicName}` → `/estudiar?subject={id}&topic={id}` (primer ítem del plan de hoy con tema)
  - continue → `▶ Continuar: {subjectName}` (comportamiento actual)
  - start → `Empieza a estudiar: elige una materia` (comportamiento actual)
- `limit`: agregar `[FromQuery] int? limit` a `GET reviews/due`; si viene y es > 0, `Take(limit)` DESPUÉS de barajar. `ReviewPage` lo lee de la URL y lo pasa a `cardsService.getDue` (parámetro nuevo opcional al final).
- La usan `DashboardPage` y las pantallas finales sin fallas (D7).

### D7. `FinalScreen` común

- `frontend/src/shared/components/FinalScreen.tsx`. Props: `{ icon?: ReactNode; title: string; summary: ReactNode; primary: FinalAction; secondary?: FinalAction[]; children?: ReactNode }` con `type FinalAction = { label: ReactNode; to?: string; onClick?: () => void; small?: boolean }`. `children` va entre el resumen y la principal (avisos, guía de IA).
- Siempre muestra `Volver al tablero` como último secundario.
- Usuarios: bloque `terminado` de `StudyPage.tsx`, final de ronda en `RoundsPage.tsx` (`ronda.closedAt`, ~línea 426), final de `ReviewPage.tsx` (~línea 173).
- Regla de la principal (cada página la decide):
  - Pomodoro: estudio con nota → `Crear las tarjetas de esta nota`; si no, `Otro pomodoro` / `Otro bloque` (A4 vigente, no cambia).
  - Ronda: si hay respuestas `Missed` o marcadas → `Revisar con IA ({n})` (abre `RoundReviewWithAi` con esa selección); si no → `useNextAction`.
    - La ronda NO ofrece "calificar en repaso": la decisión 6 de `separar-practica-y-repaso-espaciado` lo retiró (calificar con memoria fresca infla los intervalos, LHTL ficha 6) y el código ya no lo tiene. Secundarias de la ronda: `Practicar de nuevo`, `Repasar todo` (cola global sin filtro, solo tarjetas aprobadas y vencidas) y `Volver al tablero`. Se detectó al aplicar 5.3, donde la spec todavía lo describía.
  - Repaso: si hubo "Otra vez" o marcas "revisar" en la sesión → `Revisar con IA ({n})`; si no → `useNextAction`.
- Textos del repaso:
  - título `Cola completada`; resumen `Repasaste {n} {tarjeta|tarjetas} · {m} con «Otra vez»` (sin la segunda parte si m = 0).
  - vacío con agenda: título `Nada vence hoy`; resumen `Próximo repaso: {fecha larga local} ({k})`; principal `Ir a Practicar` → `/practicar`.
  - vacío sin agenda: título `Nada que repasar`; resumen `Todavía no hay tarjetas agendadas: se agendan al aprobar un tema.`; principal `Ir a Practicar`.
  - adelanto (mismas condiciones que hoy): enlace pequeño `Seguir con las de mañana` + texto `Adelantar acorta el beneficio del espaciado. Úsalo solo si mañana no podrás repasar.`
- Próximo vencimiento: endpoint nuevo `GET api/reviews/next` → `NextReviewDto(DateTime Date, int Count)` o 204 sin contenido si no hay tarjetas aprobadas con agenda futura. `Count` = tarjetas aprobadas que vencen ese mismo día local.
- Pomodoro: el título actual se conserva; la frase "El hábito se construye cerrando ciclos" queda como resumen; "¿Cierras por hoy? Planifica…" y "Ver estimado vs. real" pasan a secundarios pequeños.

### D8. Descanso vencido desde el tablero (paso 0)

- Extraer de `StudyPage.tsx` la llamada `pomodoroService.complete(...)` con su payload a `completeCycle(estado)` en `features/pomodoro/utils/completeCycle.ts`, y usarla en los dos lugares.
- Exportar de `usePomodoroTimer.ts` la fórmula de duración del descanso (hoy `duracionFaseMs`, privada) para reutilizarla.
- `DashboardPage` al montar: leer el estado guardado (clave `chunker_pomodoro`) con el validador de `savedState.ts`; si `phase === 'sinPantalla'` y `Date.now() - phaseStartMs >= duración del descanso`, llamar a `completeCycle`, reescribir el estado guardado con `phase: 'terminado'`, `phaseStartMs: Date.now()` y `completed + 1`, y mostrar `Tu bloque de {topicName} se guardó como completo.` Si `complete` responde 409, borrar el estado guardado sin mostrar error.
- **Trampa:** al quedar `terminado`, el efecto de `StudyPage` no vuelve a llamar a `complete` (solo dispara en `foco` y `sinPantalla`).

### D9. "Atrás" = pausa

- En `StudyPage.tsx`, solo mientras `estado.phase === 'foco'`: al entrar, `window.history.pushState({ chunkerGuard: true }, '')`; listener `popstate` que llama a la MISMA función que el botón Pausar y vuelve a empujar la entrada. Al salir de `foco`, se quita el listener; la entrada centinela que quede es inocua.
- **Trampa:** los botones propios (Interrumpir, Cancelar, Pausar) usan estado o `navigate`, que no disparan `popstate`: no deben verse afectados.

### D10. Parámetro de regreso `returnTo`

- Nombre: `returnTo` (los parámetros de consulta existentes están en inglés: `subject`, `topic`, `note`, `card`). En la UI el botón dice `Volver`.
- `frontend/src/shared/navigation/safeReturnPath.ts`: `export function safeReturnPath(raw: string | null | undefined): string`. Devuelve `raw` solo si empieza con `/`, no empieza con `//`, no contiene `\` y `new URL(raw, 'http://chunker.local').origin === 'http://chunker.local'`. En cualquier otro caso devuelve `/`.
- C5: el enlace `Crear las tarjetas de esta nota` agrega `&returnTo=%2Festudiar` y **deja de llamar a `timer.salir()`**, para que el estado `terminado` siga guardado y `/estudiar` lo restaure. `LibraryPage` muestra un botón `Volver` (destino = `safeReturnPath(returnTo)`) cuando hay `returnTo`.
- **Trampa de C5:** al pulsar `Otro pomodoro` o `Terminar por hoy` el estado se limpia como hoy; solo el enlace a la nota deja de limpiarlo.
- C6: el enlace del panel de reportadas agrega `&returnTo=%2Fbancos&reported=1`. Con `reported=1`, el editor de esa tarjeta en `LibraryPage` muestra `Guardar y siguiente`: guarda, vuelve a pedir `study/tarjetas-reportadas` y navega a la primera de la lista que no sea la recién guardada; si no queda ninguna, navega a `safeReturnPath(returnTo)`.

### D11. Prompt de evaluación de ronda (B7)

- Reescribir `RoundEvaluationPrompt.Compose`. Secciones, en este orden:
  1. Papel: tutor, no autor; las respuestas finales las escribo yo.
  2. Por cada respuesta mía: qué está bien, qué falta, qué está mal. **Sin escribir la respuesta correcta completa.**
  3. Pedirme que reescriba las falladas, una por una, y verificar cada versión hasta que esté bien.
  4. Si una pregunta conviene partirla, decir cómo y pedirme que escriba las dos.
  5. Sugerir preguntas faltantes **solo con el texto de la pregunta**; yo escribo la respuesta.
  6. Si no está segura de algo, decirlo explícitamente en lugar de afirmarlo.
  7. Al final, armar el bloque `---`/`===` con `^marcador` (o `^nueva-de`) usando MIS respuestas, sin cambiar mis palabras.
- Se mantienen "Cómo leer las marcas" y la regla de no penalizar respuestas vacías. Se quitan "nota de 1 a 5", "Conteo final" y "Preguntas nuevas (3–5) … con respuesta".
- Los tests existentes del texto del prompt se actualizan a las frases nuevas.

### D12. Guía tras copiar (`CopyForAiGuide`)

- `frontend/src/shared/components/CopyForAiGuide.tsx`. Props: `{ buildText: () => Promise<string> | string; buttonLabel?: ReactNode; children?: ReactNode }` (`children` = el área de "Actualizar preguntas" que ya monta cada pantalla). Usa `copiarAlPortapapeles` de `shared/utils/clipboard.ts`.
- Tras copiar con éxito muestra `Copiado ✓` y la lista ordenada literal:
  1. `Abre claude.ai y pega el texto (Ctrl+V).`
  2. `Estudia con Claude las tarjetas y escribe tú las respuestas; Claude las verifica.`
  3. `Al final, Claude te arma el bloque de tarjetas. Cópialo.`
  4. `Pégalo aquí abajo y revisa la vista previa antes de guardar.`
  Debajo, `children` y un `<details>` (cerrado) con `<summary>Ver lo que se copió ({n} caracteres)</summary>` y un `<pre>` con el texto exacto.
- Si la copia falla, se mantiene el manejo de error actual de cada pantalla.
- Se usa en: `RoundReviewWithAi`, "Revisar con IA" de la nota (`NoteDetail`), panel de reportadas (`BanksPage`) y el final del repaso.

### D13. Retiro de `/intercalar`

- `App.tsx`: `<Route path="/intercalar" element={<LegacyRedirect to="/practicar" />} />` (mismo componente que `/rondas`), quitando la ruta a `InterleavePage`.
- Quitar el ítem de `AppNavigation.tsx`, el enlace de `DashboardPage.tsx` (~línea 534) y cambiar los enlaces de `MethodologyPage.tsx` (~líneas 155 y 280) a `/practicar`.
- Borrar `InterleavePage` y sus tests. `studyService.getInterleaved` del frontend se borra si queda sin uso. El endpoint de backend `study/interleaved` **se mantiene** (no romper la API ni sus tests).

### D14. "Más" agrupado

- `AppNavigation.tsx`: reemplazar el arreglo plano por grupos `[{ heading: 'Contenido', items: [Bancos, Importar, Videos] }, { heading: 'Seguimiento', items: [Planificar, Métricas, Puente] }, { heading: 'Sistema', items: [Metodología, Ajustes] }]`. El encabezado se ve pero no es clicable ni enfocable; cada grupo es un `role="group"` con `aria-label` igual al encabezado. "Más" sigue marcándose activo para todas las rutas de los grupos.

### D15. Indicador de pestaña

- `frontend/src/features/pomodoro/hooks/useTabIndicator.ts`: `useTabIndicator(phase: Phase | null)`. `foco` → `document.title = 'Foco · Chunker'` e ícono `/favicon-focus.svg`; `pausado` → `'En pausa · Chunker'` e ícono `/favicon-paused.svg`; cualquier otra o `null` → restaura el título y el `href` del `<link rel="icon">` guardados al montar. Sin `setInterval`, sin animaciones.
- Dos SVG estáticos nuevos en `frontend/public/`: círculo del color de acento (foco) y círculo gris (pausa).

### D16. Recordatorios (C11)

- `useRemindersWatcher`: guardar el tipo del último recordatorio disparado. `new Notification(...)` recibe `onclick = () => { window.focus(); navigate(dest) }`. El banner de `RemindersWatcher.tsx` pasa a ser un enlace al mismo destino.
- Destinos: `RepasoNocturno` → `/mezclas`; `SesionDiaria` → `/estudiar?subject={id}&topic={id}` del primer ítem con tema del plan de hoy, o `/estudiar` si no hay plan.

### D17. Registro con interrumpidos (B1)

- `JournalEntryDto` gana al final `string? Status = null` con el valor persistido del estado (el de `EnumPersistence`, p. ej. `"Incompleto"`). El filtro de `JournalRepository` no cambia.
- UI del registro: si `Status === 'Incompleto'`, chip `interrumpido`.

### D18. C1: "Estudiar" en la fila del tema

- `SubjectPage.tsx`, en cada fila de tema: enlace `Estudiar` → `/estudiar?subject={subject.id}&topic={t.id}` (el mismo prellenado que ya usa el plan de hoy). Va antes de "Renombrar" y lejos de "Borrar". En Trabajo el mismo enlace sirve: el Setup ya decide la apertura por el tipo de la materia.

### D19. Vista previa

- Antes de codificar los grupos 4 en adelante, se publica UN artefacto (mockup HTML estático, plan B de `panel-variantes-en-vivo`) con: tablero (5 situaciones), pantallas finales (pomodoro, ronda con y sin fallas, repaso con fallas, repaso vacío), mapa de tarjetas con leyenda, guía tras copiar y "Más" agrupado. Parar para la aprobación de Irving. Si algo cambia, `/opsx:update`.

### D20. Resolver un pendiente limpia el estado guardado

- Hallazgo N1 de `medicion.md`. Hoy `StudyPage` pasa a `PendingClosurePhase` un `onResuelto={() => setPendiente(null)}` que no toca el estado guardado: si al montar había un estado local `pausado` y el servidor devolvió `PendienteDeCierre`, tras resolver reaparecía "PAUSADO · Reanudar" de una sesión ya cerrada. `reanudar`, `terminarEmergencia` y `terminarConflicto` sí llaman a `timer.salir()`; esta ruta de entrada era la única que no.
- Cambio: `onResuelto` llama a `timer.salir()` y después a `setPendiente(null)`, **solo si** `estado?.sessionId === pendiente.id`. Cubre las tres vías (`cerrarSinNota`, `completarConNota`, `completarConBitacora`).
- **Trampa:** si el estado guardado es de otra sesión, no se borra.
- La verificación en vivo solo reprodujo "Cerrar sin nota"; "Crear la nota" y la bitácora de Trabajo se confirmaron por lectura de código y quedan cubiertas por el test de 9.5.

## Textos del mapa de tarjetas (literales)

| Nivel | Marca | Etiqueta | Explicación al pasar el puntero |
|---|---|---|---|
| Failed3 | `!!!` | Fallada 3+ | Fallaste 3 o más veces desde que la editaste. Puede estar mal formulada. |
| Failed2 | `!!` | Fallada 2 | Fallaste 2 veces desde que la editaste. |
| Failed1 | `!` | Fallada 1 | Fallaste 1 vez desde que la editaste. |
| Due | `~` | Toca repasar | Aprobada y le toca repasar hoy: el repaso espaciado te la pide. |
| Unpracticed | `?` | Sin practicar | Todavía no la intentaste desde que la creaste o la editaste. |
| InProgress | `.` | En camino | Tiene aciertos, pero pocos o muy recientes para contar como recuerdo. |
| Remembered | `+` | La recuerdas | 3 aciertos en 2 días distintos, el último hace más de un día. Se pierde si fallas, si la editas o cuando le toca repasar. |

- Orden de grupos en la vista por tema: Failed3, Failed2, Failed1, Due, Unpracticed, InProgress, Remembered (plegado). Cada encabezado de grupo muestra `({n})`.
- Colores: tokens existentes del tema (peligro, advertencia, info, neutro). Solo Remembered usa el verde/éxito. Sin ✓.
- Consejo literal: `Practicar es intentar recordar antes de ver. Empieza por las que fallas: releer lo que ya sabes se siente bien, pero no fija.`
- Desplegable `¿Qué significan?`: `Los niveles describen lo que pasó, no prometen lo que recordarás. Por eso el verde se gana con aciertos espaciados y se pierde con el tiempo.` + enlace `Ver en Metodología` → `/metodologia#estados-tarjeta`.
- Práctica: botón `No me acuerdo` + microtexto `¿No te acuerdas? Está bien: intentar y fallar también ayuda a fijar.`

## Risks / Trade-offs

- [Contar "Otra vez" infla el panel con tarjetas que solo cuestan] → umbral 3 y reinicio al editar; revisar en la medición "después".
- [El verde da falsa seguridad] → regla con espaciado, se pierde al vencer o fallar, sin ✓ ni "dominada".
- [Repasar primero como procrastinación] → tope de 20 y la principal cambia sola al terminar.
- [La fecha de una respuesta de ronda es la del armado de la ronda] → aproximación aceptada; documentada en D2.
- [El snapshot del cliente permite escribir cualquier agenda] → solo el último log, de esa tarjeta, con menos de 60 s. App local de un usuario.
- [La entrada centinela de "Atrás"] → solo en `foco`; test de que los botones propios no quedan atrapados.

## Migration Plan

Sin migraciones de BD. DTOs con campos opcionales al final. `/intercalar` sigue resolviendo por redirección. Despliegue normal con `deploy.ps1`; rollback = revertir el commit.

## Open Questions

Ninguna que cambie lo que se construye. El criterio de "vencida" de D4 se toma de `GetDueAsync` (ya indicado).
