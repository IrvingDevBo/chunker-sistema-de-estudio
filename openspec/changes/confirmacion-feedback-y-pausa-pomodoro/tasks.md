# Tasks

> Orden de los grupos = A, C, D. Los grupos 1 y 3 son comportamiento (test ROJO antes del
> código VERDE, por slice). El grupo 2 es visual puro: sin tests, verificación en navegador.
> La verificación integral API + navegador es ÚNICA, al final (grupo 4).

## 1. Modal de confirmación (grupo A — spec `confirmation-dialog`)

- [ ] 1.1 (ROJO) Escribir los tests de `ConfirmDialog` desde los escenarios de la spec:
  confirmar ejecuta la acción y cierra; cancelar no ejecuta y cierra; variante destructiva
  pinta el botón de confirmar en rojo y la normal no; foco inicial en Cancelar; Escape cierra
  sin ejecutar. Verificar que FALLAN (el componente no existe aún).
- [ ] 1.2 (VERDE) Implementar `ConfirmDialog` (shared) hasta que los tests de 1.1 pasen.
- [ ] 1.3 Reemplazar los 9 `window.confirm` por `ConfirmDialog` (variante destructiva en los
  6 de "borrar X": CardsEditor, NoteDetail, SubjectPage, VideosPage; normal en ImportPage,
  SettingsPage ×2, FocusPhase, NotesPhase). Verificar en navegador que cada acción sigue
  pidiendo confirmación y que confirmar/cancelar se comportan igual que antes.

## 2. Feedback de formularios + etiquetas/unidades (grupo C — visual, sin tests)

- [ ] 2.1 "Empezar foco" (SetupForm), "Crear tema" (SetupForm) y "Guardar nota" (NotesPhase):
  marcar los campos obligatorios y hacer que el botón deshabilitado diga qué falta (patrón de
  `CierrePhase`). Verificar en navegador (escritorio y móvil) que cada botón apagado explica
  qué completar y que NO se toca el apagado por "guardando…".
- [ ] 2.2 Mostrar la unidad "minutos" en los campos de tiempo del SetupForm (foco, notas, sin
  pantalla, estimado). Verificar en navegador que cada campo muestra su unidad.
- [ ] 2.3 Agregar la etiqueta visible "Color" al `SubjectColorPicker`. Verificar en navegador
  que el grupo de colores tiene un rótulo legible (además del `aria-label` actual).

## 3. Interrupción y reanudación del pomodoro (grupo D — spec `pomodoro`)

- [ ] 3.1 (ROJO) Tests del estado explícito: el enum `Status`
  (EnCurso/Pausado/PendienteDeCierre/Completo/Incompleto/Cancelado) y que una sesión nueva
  nace `EnCurso`. Verificar que fallan.
- [ ] 3.2 (VERDE) Agregar `Status` y `PausedAt` (nullable) a `PomodoroSession` + migración EF
  Core con backfill D2 (`CompletedAt != null` → Completo; `== null` → Cancelado; ninguna
  queda PendienteDeCierre). Verificar en la base de prueba aislada que ninguna sesión
  histórica quedó PendienteDeCierre y que la migración aplica limpia.
- [ ] 3.3 (ROJO) Tests de pausar/reanudar: pausar deja `Pausado` con `PausedAt`; reanudar
  dentro del límite vuelve a `EnCurso` sin contar la pausa como foco. Verificar que fallan.
- [ ] 3.4 (VERDE) Implementar `POST /pomodoros/{id}/pause` y `/resume` hasta pasar 3.3.
- [ ] 3.5 (ROJO) Tests de terminar y del límite de pausa: terminar deja `PendienteDeCierre`
  conservando el foco hecho; si `ahora - PausedAt > límite` (10 min) la sesión pasa a
  `PendienteDeCierre` al consultarla. Verificar que fallan.
- [ ] 3.6 (VERDE) Implementar `POST /pomodoros/{id}/terminate` y la evaluación del límite
  (constante única de 10 min) hasta pasar 3.5.
- [ ] 3.7 (ROJO) Tests de la resolución y el bloqueo: `GET /pomodoros/pendiente` devuelve el
  pendiente; resolver creando nota lo cierra; cerrar sin nota lo deja `Incompleto`; con un
  pendiente sin resolver no se puede crear otro pomodoro. Verificar que fallan.
- [ ] 3.8 (VERDE) Implementar el endpoint de pendiente, la resolución (con nota / sin nota →
  Incompleto) y el bloqueo de inicio hasta pasar 3.7.
- [ ] 3.9 Frontend: agregar "Pausar" y "Terminar/emergencia" en la pantalla de estudio (junto
  al "Cancelar" actual, ya con `ConfirmDialog`); al entrar a `/estudiar`, consultar el
  pendiente del servidor y forzar su resolución antes de dejar empezar otro; `localStorage`
  queda como caché subordinada al servidor. Verificar en navegador el flujo completo,
  incluido reloguear con un pendiente abierto.
- [ ] 3.10 Verificar que métricas y el puente siguen contando solo `Completo` (D7) y que
  `CONTRATO-PUENTE.md` NO necesita cambios (si surgiera que sí, PARAR y plantearlo, no
  decidir unilateralmente).
- [ ] 3.11 Actualizar `ESTADO-DEL-SISTEMA.md` con el nuevo modelo de estados del pomodoro y
  las salidas (pausar/terminar/cancelar). Verificar que el doc refleja lo implementado.

## 4. Verificación integral (única, al final)

- [ ] 4.1 Verificación integral API + navegador (escritorio y móvil) de los tres grupos
  contra la base de prueba aislada; limpiar los datos `[TEST]` / `*@test.local` al cerrar.

## Workflow follow-up

- Pasada del `tutor` al cerrar la fase, para que el código nuevo siga siendo material de
  estudio (comentarios QUÉ/POR QUÉ).
- Archivar el change con `/opsx:archive` una vez que Irving haya commiteado.
