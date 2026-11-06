# Design

## Context

El change cierra lo que queda de SUGERENCIAS-FLUJOS.md. La auditoría en código durante el explore mostró que parte ya existía:

- `PomodoroStatus` ya modela los estados finales y las métricas cuentan solo `Complete` (B1).
- `Card.ReviewRequestedAt` ya guarda la marca "revisar" (B5).
- La reimportación por `^marker` y `^nueva-de` ya conserva el estado (B6).
- Turbo ya es un modo de `/practicar`.
- El repaso ya tiene atajos de teclado.
- El protocolo de tutor ya rige "Revisar con IA". Solo el prompt de exportación de ronda (`RoundEvaluationPrompt`) no lo sigue.

Restricciones: sin migraciones de BD, sin librerías nuevas, `CONTRATO-PUENTE.md` intacto (no referencia `/intercalar`). Identificadores en inglés y UI en español.

## Goals / Non-Goals

**Goals:** una acción principal correcta en el tablero y en cada final de sesión; ver el estado real de cada tarjeta para enfocar la práctica; que el panel de reportadas vea el repaso; cerrar los callejones (descanso perdido, "Atrás", `volver`).

**Non-Goals:** móvil y sincronización (BACKLOG); atajos nuevos; FSRS; rediseño de marca; generación automática de tarjetas.

## Decisions

**D1. Deshacer calificación sin esquema.** El frontend guarda en memoria el `ReviewSchedule` previo (intervalo, facilidad, repeticiones, próximo repaso, último resultado) antes de calificar. "Deshacer" llama a un endpoint nuevo (`POST /api/cards/{id}/review/undo` (junto al `POST cards/{id}/review` existente)) con ese snapshot y el id del `ReviewLog` creado. El backend borra la fila y restaura la agenda solo si ese log es el último de la tarjeta y tiene menos de 60 s (margen sobre los 5 s de la UI). Si no, devuelve 409.
*Alternativa descartada:* marcar el log como revertido. Agrega una columna y obliga a filtrar en cada consulta; una calificación deshecha es ruido, no historial.

**D2. Una sola noción de "falla".** `StudyRepository.GetCardsFailedSinceEditAsync` suma `RoundAnswer.Result == Missed` y `ReviewLog.Grade == "otraVez"` posteriores a `UpdatedAt ?? CreatedAt`. El mismo conteo alimenta el panel (umbral 3), `PracticeCardStateDto.FailsSinceEdit` y el mapa. El panel de reportadas agrega las tarjetas con `IsReviewRequestOpen` y el DTO gana una lista de orígenes (`Round`, `ReviewFlag`, `Fails`). Los valores son congelados en inglés; las etiquetas, en español en la UI.

**D3. El nivel del mapa se calcula en el backend.** `PracticeCardStateDto` gana `Level` (`Due`, `Failed3`, `Failed2`, `Failed1`, `Remembered`, `Unpracticed`, `InProgress`) y los datos que lo explican (aciertos, días distintos, último acierto, próximo repaso). Así la regla vive en un solo lugar (una función pura, testeable) y la leyenda muestra el porqué. Aciertos = `RoundResult.Correct` + `ReviewLog` en `bien|facil|dificil`, posteriores a la última edición. "Días distintos" se cuenta en la hora local. Umbrales como constantes: 3 aciertos, 2 días, más de 1 día desde el último, 30 días en práctica.
*Alternativa:* calcularlo en el frontend. Se descarta porque duplicaría la regla en el conteo del tema.

**D4. Vista por tema.** El picker gana un modo "por tema" que usa un endpoint `GET /api/topics/{id}/practice-state` (mismo DTO que el de nota, agregado). Se agrupa y ordena en el frontend según el orden de niveles de la spec. El modo por nota sigue igual.

**D5. Acción principal compartida.** Un hook `useNextAction()` calcula la acción del tablero a partir de lo que el tablero ya carga (pendiente, `stats.pendingReviews`, plan de hoy, última materia). Lo usan `DashboardPage` y el componente `FinalScreen` (D4/C7/C8) cuando la sesión no tuvo fallas. Así "lo siguiente" es idéntico en los dos lugares. El tope de 20 se pasa a la cola como `?limit=20` (si la cola no lo soporta, se agrega el parámetro opcional al endpoint).

**D6. `FinalScreen` común.** Un componente presentacional: `title`, `summary`, `primary`, `secondary[]`. Lo usan `CierrePhase` (pomodoro), el final de `RoundsPage` y el final de `ReviewPage`. La lógica de qué es principal vive en cada página siguiendo la regla de la spec.

**D7. Descanso vencido (B2).** Al restaurar el ciclo guardado en `StudyPage`, si `phase` es descanso y `inicioDescanso + duración < ahora`, se llama a `complete` y se muestra un aviso. El tablero monta la misma comprobación (paso 0 de D1) leyendo el estado guardado. Se reutiliza el endpoint `complete` existente; si la sesión ya no está `InProgress`, se descarta el estado sin error.

**D8. "Atrás" = pausa (C13).** Durante el foco, `StudyPage` empuja una entrada de historial "centinela". El evento `popstate` llama a la misma función que el botón Pausar y vuelve a empujar la centinela. Solo activo en la fase de foco.

**D9. Indicador de pestaña (D8).** Un hook `useTabIndicator(phase)` cambia `document.title` y el `<link rel="icon">` por dos SVG estáticos (foco y pausa). Al desmontar restaura los originales. Sin intervalos ni parpadeo.

**D10. `volver` validado.** Una función `safeReturnPath(raw): string` en `shared/navigation` acepta solo `^/(?!/)` sin `\` ni esquema; en otro caso devuelve `/`. Las ~9 pantallas que leen `volver` pasan a usarla.

**D11. Prompt de ronda.** `RoundEvaluationPrompt` se reescribe con el protocolo de tutor: explicar errores, pedir que el usuario reescriba, verificar, decir cuándo no está segura, preguntas nuevas solo como pregunta y bloque final en formato `---`/`===` con `^marcador`. Los tests de texto del prompt se actualizan.

**D12. Guía tras copiar (D9).** Un componente `CopyForAiGuide` envuelve el botón de copiar existente: tras `copiarAlPortapapeles` exitoso muestra los pasos, el `<details>` con el texto copiado y el área de "Actualizar preguntas" ya existente. Se usa en la nota, el final de ronda, el final de repaso y el panel de reportadas.

**D13. Retiro de `/intercalar`.** La ruta pasa a `LegacyRedirect to="/practicar"`. Se quitan el ítem de "Más", el enlace del tablero y el enlace de Metodología (que pasa a apuntar a `/practicar`). `InterleavePage` y su servicio se borran si no los usa nadie más (`studyService.getInterleaved` y el endpoint quedan si los tests de backend los cubren; se decide al borrar, sin romper la API).

**D14. Recordatorios (C11).** `useRemindersWatcher` asigna `notification.onclick` → `window.focus()` + navegar según el tipo. La sesión diaria usa el primer ítem del plan de hoy con tema (`/estudiar?subject=&topic=`).

**D15. Vista previa.** Antes de codificar el tablero, `FinalScreen`, el mapa de tarjetas y `CopyForAiGuide`, se publica un mockup como artefacto (plan B de la skill `panel-variantes-en-vivo`, elegido por costo de tokens) y se para para que Irving apruebe. La inyección en la pestaña solo se usa si el mockup deja una duda de contexto. Si algo cambia, se ajusta con `/opsx:update`.

## Risks / Trade-offs

- [Contar "Otra vez" infla el panel con tarjetas que solo cuestan] → umbral de 3 y reinicio al editar; se revisa en la medición "después".
- [El verde da falsa seguridad] → regla con espaciado, se pierde al vencer o fallar, sin ✓ ni "dominada".
- [Repasar primero como forma de procrastinar] → tope de 20 y la acción principal cambia sola al terminar.
- [El historial centinela de "Atrás" choca con la navegación interna del ciclo] → activo solo en foco; test de que salir por los botones normales no queda atrapado.
- [Deshacer con un snapshot del cliente permite escribir cualquier agenda] → el backend solo acepta deshacer el último log reciente de esa tarjeta del mismo usuario. Es una app de un solo usuario local; el riesgo es bajo.
- [Medición antes/después con datos sembrados] → mismos datos `[TEST]` en las dos, en una BD aislada.

## Migration Plan

Sin migraciones de BD. Los cambios de DTO son aditivos (campos nuevos al final). `/intercalar` sigue resolviendo por redirección. Despliegue normal con `deploy.ps1`; rollback = revertir el commit.

## Open Questions

- Si `GET` de la cola de repaso no acepta `limit`, se agrega como parámetro opcional (decisión menor en el apply).
- Si la medición inicial revela que "pausar, cerrar la pestaña y volver" no lleva al pendiente, entra como bug al grupo 1.
