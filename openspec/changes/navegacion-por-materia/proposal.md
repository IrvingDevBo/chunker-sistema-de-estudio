# Proposal

## Why

El tablero de hoy mezcla todo en un muro de ~13 botones planos: funciones que
pertenecen a una materia (repasar, rondas, bancos, biblioteca, videos) conviven
con funciones globales (planificar, intercalar, puente, ajustes) sin jerarquía.
Con pocas materias se tolera; con 20 se vuelve inmanejable y "¿qué toca estudiar
hoy?" deja de ser obvio.

La idea: el tablero pasa a ser un **hub de materias y proyectos**. Entrás a una
materia y recién ahí estudiás, repasás, etc. — con la materia **ya
seleccionada**, sin volver a elegirla. Las funciones que cruzan materias se
quedan en el hub; las globales de utilidad bajan a una sección "Otros".

Es un cambio de **navegación/UI**: no toca comportamiento de dominio ni ningún
endpoint. Usa solo datos que ya existen. Los datos por materia que faltan quedan
listados como pendientes (ver abajo y `BACKLOG.md`), para un change de backend
posterior con spec + TDD.

## What Changes — lo que se hace HOY (solo UI, datos existentes)

- **Tablero = hub.** Selector segmentado **Materias | Proyectos** (con contador,
  ej. "Materias · 20" / "Proyectos · 3"); recuerda la última pestaña. Las
  materias/proyectos se muestran en **tarjetas en grilla** (2–3 por fila en
  escritorio, 1 en móvil), no en una lista larga.
- **Tarjeta de materia** con lo que ya existe: nombre, color, **pomodoros**
  (`/stats`), **estimado vs. real** (`/api/metricas/{id}`), crear y borrar (ya
  existen). Botón chico de inicio directo (empezar sin entrar a la materia).
- **Bloque global compacto** en el hub (más chico que los cuadros actuales):
  racha, pomodoros de hoy, repasos de hoy, **"Repasar hoy (todo)"**,
  **Intercalar**, **Planificar mañana**, **Plan de hoy** y **"Notas sin tarjeta"**.
- **Sección "Otros"** (discreta): **Metodología**, **Ajustes**, **Puente**,
  **Importar**.
- **Pantalla de materia** (materia ya elegida): **"Empezar a estudiar"** sin
  reelegir materia; accesos a **Repasar**, **Rondas**, **Bancos**, **Biblioteca**,
  **Métricas**, **Videos** de esa materia; estadísticas informativas (pomodoros,
  estimado vs. real).
- **Pantalla de proyecto** (mismo patrón): **"Empezar bloque"** con el flujo de
  trabajo que ya existe (objetivo + estimado); **Bitácora**, **Pendientes**,
  **Métricas**, **Biblioteca**.
- **Enlaces que NO se pueden romper** (son mecánica de aprendizaje):
  - "Planificar mañana" desde el **cierre del pomodoro** (`CierrePhase`) — ritual
    nocturno (LHTL ficha 18).
  - Los enlaces de la página de **Metodología** a `/intercalar`, `/importar`,
    `/planificar`, `/puente` — es el índice escrito del sistema.

## What Changes — pendientes (NO en este change → `BACKLOG.md`)

Requieren backend nuevo, con spec + TDD. Se agregan a `BACKLOG.md` para que
tengan lugar:

- **Repasos pendientes por materia** y **próximo repaso por materia** (hoy solo
  global o por tarjeta).
- **Filtro de materia en la cola de repaso** (`reviews/due`, `due-count`) para
  "Repasar esta materia".
- **Orden de tarjetas por última actividad** (fecha del último pomodoro por
  materia).
- **Videos por materia** (`GET /videos` hoy es global).
- **Sugerencia de "qué materia repasar después"** por materia (hoy solo en el
  Puente, en global).

Descartado a propósito (LHTL ficha 13): **racha por materia** — la racha queda
**global** (es la recompensa del hábito, "don't break the chain"); las
estadísticas por materia son solo informativas.

## Capabilities

Reorganización de presentación: no cambia comportamiento de dominio ni
requisitos de ningún endpoint. `.openspec.yaml` declara `skip_specs: true`.

### New Capabilities
- Ninguna.

### Modified Capabilities
- Ninguna.

## Impact

- **Código:** `frontend/src` — `DashboardPage` (se parte en hub), nuevas
  pantallas de materia y de proyecto, enrutado (`App.tsx`), y mover accesos.
  **Sin cambios en el backend.** Sin tocar `CONTRATO-PUENTE.md`.
- **Datos:** solo endpoints existentes (`/stats`, `/api/metricas/{id}`,
  `/subjects`, `/reviews/due`, `/study/notas-sin-tarjetas`, `/plans/today`).
- **Verificación:** VISUAL + prueba manual de los flujos (entrar a materia →
  empezar con materia preseleccionada; "Repasar hoy" y "Notas sin tarjeta"
  siguen accesibles; enlaces críticos vivos). Sin TDD de unidad (no hay lógica
  de dominio nueva).
- **Riesgo principal:** dejar huérfano un panel del tablero actual
  ("Notas sin tarjeta", "Plan de hoy", stats). El `tasks.md` lo cubre con checks
  explícitos de que cada uno tiene nuevo hogar.
