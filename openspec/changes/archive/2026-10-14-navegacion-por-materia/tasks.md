# Tasks

> Cambio de navegación/UI, `skip_specs`, **sin TDD de unidad** (no hay lógica de
> dominio nueva). Verificación **VISUAL + prueba manual de flujos**. Usa solo
> endpoints existentes. Mapa y guardrails: `design.md`. Baseline previo en
> `docs/ui-baseline/` (capturar "antes" de las pantallas que cambian).

## 1. Hub: materias y proyectos

- [x] 1.1 Capturar baseline "antes" del tablero actual (hub) en `docs/ui-baseline/`.
  Verificación: existen los `.jpg`.
  Resultado: tomado del tablero post move (b) (`move-b/pad-small/dashboard-*-DESPUES.jpg`),
  copiado a `docs/ui-baseline/hub-antes/` (`tablero-arriba.jpg`, `tablero-abajo.jpg`).
  No se recapturó: el navegador no respondió a las capturas en esta sesión.
- [x] 1.2 Selector segmentado **Materias | Proyectos** con contador; recuerda la
  última pestaña (localStorage, tolerante a fallo). Verificación: alterna las dos
  listas; el contador coincide con la cantidad real.
  Implementado en `DashboardPage.tsx`: `vista-toggle` (mismo patrón que métricas),
  contadores derivados de la misma lista que se muestra, `leerPestana` con try/catch.
  `tsc -b` y `vite build` pasan. Verificación visual pendiente de revisión de Irving
  (dev server en :5173; requiere login en ese origen).
- [x] 1.3 **Tarjetas en grilla** (2–3 col escritorio, 1 móvil) con nombre, color,
  pomodoros (`/stats`), estimado-vs-real (`/api/metricas/{id}`), crear y borrar.
  Verificación: se ven las materias con sus datos; crear/borrar siguen funcionando.
  Implementado en `DashboardPage.tsx` (`ListaSubjects` como grilla `subjects-grid`,
  `subject-card`) y `index.css` (grilla con `auto-fill` minmax 15rem; se borró
  `.subject-list`, que solo usaba el tablero). Limitaciones: pomodoros se cruzan por
  NOMBRE (el DTO de /stats no trae id); estimado-vs-real hace una petición por
  materia (tolerante: si falla, muestra "—"). `tsc -b` y `vite build` pasan.
  Verificación visual pendiente de tu revisión (dev server en :5173).
- [x] 1.4 Botón de inicio directo en la tarjeta (empezar sin entrar). Verificación:
  lleva al setup con la materia preseleccionada.
  Implementado: la tarjeta tiene `▶ Empezar` → `/estudiar?subject=<id>`; `StudyPage`
  lee el parámetro y lo pasa a `SetupForm` (`subjectIdInicial`, estado inicial de la
  materia). Mismo parámetro que ya usan métricas y biblioteca. Si el id no existe, el
  selector queda sin materia (como hoy). `tsc -b` y `vite build` pasan. Verificación
  visual pendiente de tu revisión (dev server en :5173).

## 2. Hub: bloque global y "Otros" — NINGÚN PANEL HUÉRFANO

- [x] 2.1 Bloque global compacto: racha, pomodoros hoy, repasos hoy,
  **Repasar hoy (todo)**, **Intercalar**, **Planificar mañana**. Verificación:
  "Repasar hoy" abre la cola global (mezcla materias) — guardrail de intercalado.
  Implementado: `section.card.hoy-global` con las 4 cifras de `/stats` y las 3
  entradas. Las entradas van FUERA del bloque de stats: siguen visibles si `/stats`
  falla. Se quitaron del muro "Repasar", "Intercalar" y "Planificar" (no se duplican).
  Se quitó la línea de pomodoros por materia (ya está en cada tarjeta) y su CSS
  `.stats-materias`. Rondas, Bancos, Biblioteca, Videos, Métricas, Importar, Puente,
  Metodología y Ajustes siguen en el muro: se mueven en 2.4 y 3.2 (ver nota abajo).
  Verificación visual pendiente de tu revisión (dev server en :5173).
- [x] 2.2 **Plan de hoy** reubicado en el bloque global. Verificación: si hay plan,
  se ve con sus accesos directos a temas.
  Implementado: el bloque "Tu plan para hoy" pasó de su tarjeta propia a
  `hoy-global` (antes de las entradas), con la misma lógica (solo si hay ítems)
  y los mismos enlaces a la biblioteca. Se quitó `.plan-hoy-card` (sin uso).
  Verificación visual pendiente de tu revisión (requiere un plan para hoy).
- [x] 2.3 **Notas sin tarjeta** reubicado en el bloque global. Verificación: si hay
  notas sin tarjeta, el panel aparece — guardrail de cierre de ciclo (Fase 11.1).
  Implementado: el panel pasó de tarjeta propia a `hoy-global` (tras el plan de hoy),
  con la misma condición (solo si `total > 0`), el mismo tope de 3 notas y su `WhyBox`.
  La señal ámbar de la tarjeta se conserva como filete lateral (`.notas-sin-tarjeta-bloque`);
  se quitó `.notas-sin-tarjeta-card` (sin uso). Verificación visual pendiente (requiere notas sin tarjeta).
- [x] 2.4 Sección **"Otros"**: Metodología, Ajustes, Puente, Importar. Verificación:
  las cuatro rutas siguen accesibles.
  Implementado: `section.card.otros` al final del tablero, con los cuatro enlaces
  (mismas rutas). Se quitaron del muro. Puente se explica como vista para el planificador
  externo (CONTRATO-PUENTE.md). Comprobado: las 15 rutas de `App.tsx` siguen enlazadas desde
  el tablero. Quedan en el muro Rondas, Bancos, Biblioteca, Videos y Métricas (pasan a la
  pantalla de materia en 3.2).
- [x] 2.5 **Verificación VISUAL + checklist de huérfanos (una sola, al final):**
  confirmar que Plan de hoy, Notas sin tarjeta y las stats globales tienen hogar y
  que ninguna ruta del tablero viejo quedó sin enlace.
  Checklist (automatizado en el código): las 16 rutas de `App.tsx` tienen al menos un
  enlace; Plan de hoy, Notas sin tarjeta y las cifras globales están en `hoy-global`;
  Otros tiene sus 4 enlaces; "Planificar" desde el cierre del pomodoro (`StudyPage`) y
  los enlaces de Metodología siguen vivos. `tsc -b` y `vite build` pasan.
  Verificación VISUAL pendiente de Irving en http://localhost:5173 (requiere login en ese origen).

## 3. Pantalla de materia

- [x] 3.1 Ruta nueva de detalle de materia; **"Empezar a estudiar"** con la materia
  ya seleccionada (sin reelegir). Verificación: el setup llega con la materia fijada.
  Implementado: ruta `/materia/:id` (`SubjectPage.tsx`, dentro de la sesión protegida),
  que carga la materia con `subjectsService.getById` (`GET /subjects/{id}`, ya existente).
  El nombre de la tarjeta enlaza ahí (solo materias; los proyectos esperan su pantalla en 4.1).
  "Empezar a estudiar" lleva a `/estudiar?subject=<id>`, el mismo mecanismo de 1.4.
  `tsc -b` y `vite build` pasan. Verificación visual pendiente de revisión (requiere login en :5173).
- [x] 3.2 Accesos de esa materia: Repasar, Rondas, Bancos, Biblioteca, Métricas,
  Videos. Verificación: cada uno abre su pantalla en el contexto de la materia
  (Biblioteca con `?subject=`). El botón "Repasar esta materia" sigue la decisión
  de `design.md` (global o deshabilitado con motivo).
  Implementado en `SubjectPage` ("En esta materia"):
  - Rondas, Bancos, Biblioteca y Métricas abren con `?subject=`. Rondas y Bancos lo
    leen ahora (Rondas filtra sus temas por materia; Bancos preselecciona la materia).
    Biblioteca y Métricas ya lo leían.
  - **Repasar esta materia** y **Videos** quedan DESHABILITADOS con motivo (backend
    pendiente, ver BACKLOG). Decisión de `design.md` (opción "deshabilitado con motivo").
  - En el tablero salieron del muro Rondas, Bancos, Biblioteca y Métricas. **Videos se
    queda en el muro** para que `/videos` no quede sin enlace hasta tener "Videos por materia".
  Verificación visual pendiente de revisión (requiere login en :5173).
- [x] 3.3 Estadísticas informativas de la materia (pomodoros, estimado-vs-real).
  Verificación: se ven; **sin** métricas de producto (guardrail ficha 14).
  Implementado en `SubjectPage` ("Estadísticas (informativas)"): 🍅 pomodoros completados
  (de `/stats`, cruzado por nombre como en las tarjetas), ⏱ minutos de foco reales frente a
  los estimados (de `/metricas/{id}`) y bloques de foco. Cada fuente tolera su fallo por
  separado ("—"). No muestra métricas de producto (temas dominados, % completado).
  Verificación visual pendiente de revisión.

## 4. Pantalla de proyecto

- [x] 4.1 Ruta de detalle de proyecto; **"Empezar bloque"** con el flujo de trabajo
  existente (objetivo + estimado). Verificación: el bloque exige objetivo y estimado,
  como hoy.
  Implementado: la misma ruta `/materia/:id` (`SubjectPage`) muestra la vista de PROYECTO
  según `type === 'Trabajo'`. "Empezar bloque" lleva a `/estudiar?subject=<id>`; el setup
  de trabajo ya exige objetivo y tiempo estimado (sin cambios). El nombre de cada proyecto
  en el tablero también enlaza ahí.
  Verificación visual pendiente de revisión.
- [x] 4.2 Accesos del proyecto: Bitácora, Pendientes, Métricas, Biblioteca.
  Verificación: abren en el contexto del proyecto.
  Implementado con DOS accesos: "📋 Bitácora y pendientes" (→ `/biblioteca?subject=<id>`) y
  "📊 Métricas" (→ `/metricas?subject=<id>`). Decisión: la bitácora (por proyecto) y los
  pendientes (por tarea) hoy viven en Biblioteca; separarlos en dos pantallas es un cambio
  mayor y no se hace aquí. Biblioteca no se repite como acceso aparte.

## 5. Enlaces críticos y verificación final

- [x] 5.1 Confirmar enlaces que son mecánica de aprendizaje: **Planificar desde el
  cierre del pomodoro** (`CierrePhase`) y los enlaces de **Metodología** a
  `/intercalar`, `/importar`, `/planificar`, `/puente`. Verificación: los enlaces
  existen y navegan.
  Comprobado en el código: "Planificar" desde el cierre está en `StudyPage` (el cierre
  de sesión se renderiza ahí, no en `CierrePhase`); Metodología enlaza a sus 4 rutas. Ninguno
  se tocó. La navegación en vivo queda para la verificación final (5.2).
- [x] 5.2 **Verificación VISUAL + de flujos (una sola, al final):** recorrer
  entrar-a-materia → empezar, "Repasar hoy", "Notas sin tarjeta", y la ruta de
  proyecto; comparar con el baseline donde aplique. Sin rutas rotas ni paneles
  perdidos.

## 6. Pendientes a BACKLOG (no se implementan aquí)

- [x] 6.1 Agregar a `BACKLOG.md`: repasos pendientes y próximo repaso por materia;
  filtro de materia en la cola de repaso; orden por última actividad; videos por
  materia; sugerencia de "qué materia repasar después". Verificación: los 5 ítems
  figuran en `BACKLOG.md` marcados como backend + spec/TDD.
  Comprobado: sección "Datos por materia para el hub (backend — spec + TDD)", con los 5 ítems
  y el descarte de la racha por materia (quedó en el commit del propose).

## Workflow follow-up

- Estos pendientes (§6) son un change de **backend** posterior, con spec y TDD
  (tocan `reviews/due`, stats por materia, videos). No se abren hasta cerrar éste.
- Racha por materia queda **descartada a propósito** (racha global, LHTL ficha 13).
