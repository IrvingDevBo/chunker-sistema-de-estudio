# Tasks

Cada slice va primero con su test en ROJO y luego con el código en VERDE (Vitest + Testing Library, títulos de tests en español).

## 1. Rutas viejas redirigen (B8)

- [ ] 1.1 Test en rojo: `/repaso` muestra `/mezclas`, `/rondas?subject=abc` muestra `/practicar?subject=abc` y una ruta inexistente sigue yendo al tablero (spec app-navigation). Verificar: el test falla.
- [ ] 1.2 Agregar `LegacyRedirect` y las dos rutas en `App.tsx`; corregir el texto de `BanksPage.tsx` que menciona `/rondas`. Verificar: el test de 1.1 pasa y `npm test` queda en verde.

## 2. "Interrumpir" en lugar de "Terminar/emergencia" (B3)

- [ ] 2.1 Test en rojo: en `FocusPhase.confirmaciones.test.tsx` y `StudyPage.navegacion.test.tsx`, buscar "Interrumpir" y comprobar que en el foco en cronómetro solo un botón contiene "Terminar" (spec pomodoro). Verificar: falla.
- [ ] 2.2 Renombrar el botón y el `confirmLabel` en `FocusPhase.tsx` y actualizar los comentarios que citan el nombre viejo (`FocusPhase`, `PendingClosurePhase`). Verificar: los tests de 2.1 pasan.

## 3. Setup prellenado desde un enlace y desde el plan de hoy (C1)

- [ ] 3.1 Test en rojo (`SetupForm`): con `subjectIdInitial` y `topicIdInitial` válidos, el formulario muestra los dos elegidos y no arranca; con un tema que no es de la materia, el tema queda vacío (spec study-session-setup). Verificar: falla.
- [ ] 3.2 `StudyPage` lee `?topic=` y `SetupForm` aplica `topicIdInitial` una sola vez, cuando cargan los temas. Verificar: el test de 3.1 pasa, y los tests existentes de atajos (`SetupForm.atajos.test.tsx`) siguen en verde.
- [ ] 3.3 Test en rojo (`StudyPage`): con un pendiente de cierre y parámetros en la URL, se muestra la resolución del pendiente, no el formulario. Verificar: el test pasa ya en verde (caracterización) o falla y se corrige.
- [ ] 3.4 Test en rojo (`DashboardPage`): un ítem del plan anclado a un tema ofrece "Estudiar" que apunta a `/estudiar?subject=&topic=`; un ítem sin tema no lo ofrece. Verificar: falla.
- [ ] 3.5 Agregar el acceso "Estudiar" al ítem del plan de hoy, conservando el enlace a la Biblioteca. Verificar: el test de 3.4 pasa.

## 4. Cierre de ronda y tamaño recordado (C2, D7)

- [ ] 4.1 Test en rojo (`RoundsPage`): con una ronda cerrada y sin importar mejoras, el cierre muestra "Practicar de nuevo" una sola vez; al pulsarlo se llama a `repeat` y se ve el aviso "mejor tras un descanso o mañana" (spec practice-card-selection). Verificar: falla.
- [ ] 4.2 Mover la acción "Practicar de nuevo" al bloque del cierre en `RoundsPage` y quitar la condición `importado` de `RoundReviewWithAi`. Verificar: los tests de 4.1 y los existentes de `RoundReviewWithAi` pasan.
- [ ] 4.3 Test en rojo: tras elegir 10 y volver a montar `RoundsPage`, el tamaño propuesto es 10; sin nada guardado (o con un valor inválido) es 15; ningún tema viene preseleccionado (spec study-phases). Verificar: falla.
- [ ] 4.4 Guardar y leer el tamaño de ronda en `localStorage`, siguiendo el patrón de `MODO_KEY`. Verificar: el test de 4.3 pasa.

## 5. Verificación integral y documentación

- [ ] 5.1 Verificación única ejecutando (API + navegador) contra una BD aislada con datos `[TEST]`: `/repaso` y `/rondas` redirigen; el foco muestra "Interrumpir"; el plan de hoy y la URL con `?topic=` prellenan el Setup sin arrancar; "Practicar de nuevo" aparece al cerrar una ronda; el tamaño se recuerda. Limpiar los datos `[TEST]`. Verificar: todo se observa en el navegador.
- [ ] 5.2 Actualizar `ESTADO-DEL-SISTEMA.md` con el comportamiento nuevo (`FLUJOS.md` no existe en el repo; no se crea), y marcar en `SUGERENCIAS-FLUJOS.md` el estado de cada punto (✅/🔄/❌) según la auditoría. Verificar: los documentos reflejan lo implementado.

## Workflow follow-up

- Pasada del `tester` y del `tutor` según el modo de ejecución elegido.
- Archivar el change tras la revisión de Irving.
