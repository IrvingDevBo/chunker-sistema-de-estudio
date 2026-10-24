# Proposal

## Why

El explore del 2026-10-24 (G → F → A → B, registrado en `BACKLOG.md`, sección "Analizado en explore (2026-10-24)") dejó cerradas cuatro tandas de trabajo, y Irving las quiere en un solo change:

- **G, higiene técnica.** Hay deuda que hoy da datos falsos o rompe en silencio: el día se corta en UTC, el foco cancelado no se cierra en el servidor, el build "OK" puede venir de un build fallido y hay 8 vulnerabilidades altas.
- **F, pulido chico de UI.**
- **A, el núcleo de estudio.** Es la prioridad. Hoy el lazo con la IA no versiona las tarjetas: un marcador desconocido duplica la tarjeta en silencio. Además, la IA escribe las tarjetas, lo que genera ilusión de competencia. El principio nuevo es que **Claude actúa como TUTOR y no como autor**.
- **B, pausa y urgencia.** Pausar una materia a conciencia hoy no existe, y la urgencia por tema tapa a las tarjetas urgentes.

## What Changes

**G — Higiene técnica**
- **G1:** `npm audit fix`, sin cambiar versiones mayores, y suite completa en verde.
- **G2:** `scripts/build-web.ps1` se corta si `npm run build` falla y no copia el `dist` viejo.
- **G3:** las estadísticas (hoy, racha, pomodoros de hoy y de la semana, repasos de hoy) y la validación "fecha no futura" de la carga de curso usan el **día local**. `LocalDayUtcRange` pasa a ser una utilidad compartida y se elimina la copia duplicada en `StudyService`.
- **G4:** cancelar el foco cierra el pomodoro en el servidor con `POST /pomodoros/{id}/cancel` (estado `Cancelled`).
- **G5:** `tone.test.ts` detecta los imperativos con voseo comunes e ignora `'vencido'` solo cuando es un valor de datos.
- **G6:** se corrige la carrera de temas en `LibraryPage` (incluido `updateNote`) y en `SetupForm`. Los dos `it.fails` pasan a `it`.

**F — Pulido de UI**
- **F1:** el texto del botón principal del hero baja de línea en pantallas angostas (sin "…").
- **F2:** la fila de cada tema en `SubjectPage` tiene una clase propia, con espacio entre botones y "Borrar" separado.
- **F3:** "Salir de la sesión" (repaso e intercalar) pasa a botón **terciario**, chico y centrado bajo la tarjeta.
- **F5:** `tabId`/`panelId` se mudan a su propio archivo (lint).
- **F6:** `useDismiss` recibe por ref el botón que abrió el menú (Safari).
- **F7:** todos los `<select>` llevan una flecha propia, separada del borde y con el color del tema.

**A — Núcleo de estudio: el lazo con la IA como tutor**
- **A2a:** campo **Recurso** en la nota: texto libre con la fuente de esa nota.
- **A2b:** **"Recolectar recursos"** en el tema y en la materia: copia un Markdown con un título por nota. No es el export al Second Brain.
- **A2c:** **"Revisar con IA" desde la nota.** Copia el recurso, las tarjetas con su marcador y el prompt de tutor (validar, explicar, pedir que reformules, sugerir lo que falta de a una).
- **A2d:** **"Actualizar preguntas"**, un solo importador para crear y actualizar tarjetas.
  - Usa el formato de Bancos (`---`/`===`) más una línea opcional de metadatos.
  - `^marcador` actualiza la tarjeta, buscándola en TODA la base. Sin marcador, crea la tarjeta en la nota de origen. `^nueva-de <marcador>` la crea en la nota de esa tarjeta.
  - Un marcador desconocido o una tarjeta sin destino es un ERROR reportado, nunca un duplicado.
  - Hay vista previa y la importación es todo o nada.
- **A2e:** **marca "revisar" por tarjeta** (`Card.ReviewRequestedAt`) en la práctica y en el repaso espaciado. Se cierra sola al editar la tarjeta. "Revisar con IA" desde la práctica o el repaso copia solo los recursos de las notas de las tarjetas marcadas, con un prompt que aclara y mejora.
- **A2f:** **"Crear preguntas de conexión con IA"** al armar la práctica.
  - Con temas elegidos se arma el prompt de conexión. Con la materia entera, el prompt de búsqueda profunda (escenarios y fuentes citadas).
  - Cada sesión crea una nota nueva en el tema **"Conexiones y escenarios"**. Chunker crea ese tema y lo reconoce por una marca interna (`Topic.IsConnections`).
  - El `.md` trae `# título` + `## Fuentes` (va al Recurso) + las tarjetas.
- **A2g:** **"Practicar de nuevo"** tras actualizar: arma una ronda con todas las tarjetas de esa práctica barajadas, con el aviso de "mejor tras un descanso".
- **A2h:** **autoreporte a las 3 fallas** desde la última edición de la tarjeta. Se suma al panel de tarjetas reportadas, que ofrece "Revisar con IA".
- **A1a:** **elegir tarjeta por tarjeta** en Practicar (materia → nota → tarjeta), con atajos y 4 estados visibles que no revelan la respuesta. Se agregan rondas a partir de tarjetas concretas.
- **A1b:** **mezclas por tema** en el repaso espaciado, con una tabla nueva.
- **A3:** "Difícil" crece ×1.2, pero **al menos +1 día**.
- **A4:** `Sm2Scheduler.Parse` deja de distinguir mayúsculas.

**B — Pausa y urgencia**
- **B1:** **pausar una materia** con el ciclo ACTIVA → EN PAUSA → REGRESO → ACTIVA.
  - Lleva una pregunta "¿por qué la pausas?", una fecha de fin opcional que dispara un aviso y un aviso suave a los ~30 días.
  - El chip dice "En pausa desde el {fecha}". La materia sale de "Repasar hoy" y del rojo del tablero.
  - El regreso es escalonado, con un tope de 20 por día y las tarjetas de más riesgo primero. El tope reparte, no limita.
  - Las fechas SM-2 no se tocan.
- **B3:** en el tablero, una materia con tarjetas para hoy no baja al final aunque sea "opcional".
- **B4:** **urgencia por tarjeta**: cada tarjeta se mide con su propio intervalo.
- **B5:** la consulta del tablero trae solo la fecha y el intervalo. El tiempo de carga se mide antes y después.

**Fuera de alcance:** G7 (remoto de GitHub), F4 (descartado), A5 (en espera), B2 y la regla del puente para materias en pausa (las dos son del planificador). `CONTRATO-PUENTE.md` y `CONTRATO-SECOND-BRAIN.md` no se tocan.

## Capabilities

### New Capabilities
- `note-resource`: el Recurso de la nota y la recolección de recursos por tema o materia (A2a, A2b).
- `card-update-import`: el importador único que crea y actualiza tarjetas por marcador, con vista previa y todo o nada (A2d).
- `ai-tutor-review`: los prompts de tutor (nota, práctica y repaso), la marca "revisar" y el autoreporte a las 3 fallas en el panel de reportadas (A2c, A2e, A2h).
- `connection-questions`: las preguntas de conexión y de escenarios, y el tema "Conexiones y escenarios" (A2f).
- `practice-card-selection`: armar la práctica tarjeta por tarjeta, con sus estados, y "Practicar de nuevo" (A1a, A2g).
- `spaced-repetition-scheduling`: las reglas del agendador SM-2 que cubre este change (Difícil con +1 día, parseo sin mayúsculas) (A3, A4).
- `subject-pause`: el ciclo de pausa y regreso escalonado de una materia (B1).
- `study-stats`: las estadísticas de estudio medidas en el día local (G3).

### Modified Capabilities
- `pomodoro`: cancelar el foco cierra la sesión en el servidor (G4).
- `course-bulk-import`: la fecha "no futura" se juzga en el día local (G3).
- `scoped-review`: mezclas por tema (A1b). Cómo la pausa y el regreso afectan a la cola global vive en `subject-pause`.
- `subject-study-overview`: la urgencia se mide por tarjeta y no por el intervalo mayor del tema (B4).
- `subject-study-ui`: el orden del tablero con tarjetas para hoy y con materias en pausa, pausar y retomar desde la materia, y la fila del tema (B3, B1, F2).
- `visual-theme`: el terciario para salir de la sesión, el texto del botón principal que baja de línea y la flecha propia de los combos (F3, F1, F7).
- `app-navigation`: el foco vuelve al botón que abrió el menú también cuando el navegador no le dio foco al hacer clic (F6).

## Impact

- **Migraciones (5):** `Note.Resource`, `Topic.IsConnections`, la tabla `ReviewMixTopic`, el estado de pausa en `Subject` (`PausedAt`, `PauseReason`, `PauseUntil`, `ResumedAt`) y `Card.ReviewRequestedAt`. La 5.ª se acordó en el propose.
- **Backend:**
  - `Sm2Scheduler`, `ReviewUrgencyCalculator`, `SubjectService` (tablero) y `StatsRepository`.
  - `CourseImportService`, `PomodoroService` y su controller.
  - Un servicio nuevo de importación por marcador, `RoundService` (rondas desde tarjetas), `StudyService` (reportadas) y `ReviewMixService`.
  - Los repositorios de tarjetas y materias.
- **Frontend:**
  - `RoundsPage` (selección, conexiones, "Practicar de nuevo"), `ReviewPage`, `InterleavePage`, `NoteDetail`, `LibraryPage`, `SubjectPage`, `DashboardPage`, `ReviewLaunchPage` y `SetupForm`.
  - `useDismiss`, `Tabs`, `index.css` y `tone.test.ts`.
- **Puente:** la forma del JSON no cambia. Con B4 pueden salir más sugerencias `vencido`: es un cambio interno de algoritmo que el contrato ya anticipa. La pausa NO filtra el puente en este change.
- **Dependencias:** solo las versiones menores o de parche que suba `npm audit fix`.
