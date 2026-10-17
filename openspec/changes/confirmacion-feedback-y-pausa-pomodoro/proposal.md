# Proposal

## Why

Tres pulidos pendientes, agrupados tras revisar el `BACKLOG.md` (2026-10-17), que se
trabajan en una sola tanda: (1) la app depende del cartel `window.confirm` del navegador
para confirmar acciones destructivas —feo, rompe el diseño y bloquea la automatización—;
(2) varios botones deshabilitados y campos de formulario no explican qué falta ni en qué
unidad van; y (3) hoy un pomodoro solo puede **cancelarse** (se pierde todo lo hecho), no
hay forma de pausar ni de salir por una emergencia sin tirar el bloque, y su estado en
curso vive solo en el navegador, así que una recarga en otro dispositivo o una caída del
servidor lo dejan colgado sin posibilidad de cerrarlo.

## What Changes

**Grupo 1 — Modal de confirmación propio (reemplaza `window.confirm`).**
- Un componente `ConfirmDialog` reutilizable sustituye los **9** usos de `window.confirm`
  (borrar tarjeta/nota/materia/video, import, dos de ajustes, cancelar sesión, descartar
  borrador de nota).
- Variante **destructiva** (confirmación en rojo) para los seis casos de "borrar X".
- Accesibilidad: el foco inicial cae en el botón **seguro** (Cancelar), **Esc** cierra sin
  confirmar. El criterio de confirmación (qué se pregunta) no cambia; cambia el envoltorio.

**Grupo 2 — Feedback de formularios + etiquetas/unidades (visual, sin tests).**
- Los botones deshabilitados por falta de datos pasan a **decir qué falta** en su propio
  texto (patrón que ya usa el cierre de bloque), y los campos obligatorios se marcan.
  Alcance: "Empezar foco", "Crear tema" y "Guardar nota".
- Los campos de tiempo muestran su unidad ("minutos").
- El selector de color de la materia gana una etiqueta visible "Color".

**Grupo 3 — Interrupción y reanudación del pomodoro.**
- Dos salidas nuevas además de Cancelar: **Pausar** (suave) y **Terminar/emergencia**.
- **Pausar** detiene el reloj y permite retomar el mismo bloque; si la pausa supera un
  límite (~5–10 min) el bloque se interrumpe solo y pide crear la nota (anti-"snooze").
- **Terminar/emergencia** cierra el bloque pero lo deja **pendiente de cierre**: al volver,
  el sistema obliga a resolverlo (crear nota, o cerrar sin nota → bloque **incompleto**) y
  **no deja empezar otro pomodoro** hasta hacerlo.
- **BREAKING (interno):** el estado del ciclo en curso deja de vivir solo en el navegador y
  pasa a **persistirse en el servidor**, con un estado explícito en `PomodoroSession` que
  reemplaza el binario actual (`CompletedAt` nulo / con fecha). Requiere **migración**.
- Como el estado vive en el servidor, el pendiente de cierre **reaparece al reloguear o al
  reconectar tras una caída del servidor**.

Fuera de alcance (ya decidido): las fugas del round-trip de Obsidian (`---` y tags) se van
al `BACKLOG.md` dentro del estudio de la conexión con Obsidian; no se tocan aquí.

## Capabilities

### New Capabilities
- `confirmation-dialog`: confirmación in-app de acciones irreversibles o de descarte de
  trabajo mediante un modal propio, con variante destructiva y comportamiento de teclado
  (foco inicial seguro, Esc cancela).

### Modified Capabilities
- `pomodoro`: el estado del ciclo en curso se persiste en el servidor (no solo en el
  navegador); se agregan pausa con límite, terminación con pendiente de cierre obligatorio,
  bloqueo de nuevo pomodoro mientras haya uno pendiente, y reanudación del pendiente al
  reloguear o reconectar.

## Impact

- **Frontend:** nuevo `ConfirmDialog` (shared) y sus 9 call sites; `SetupForm`,
  `NotesPhase`, `SubjectColorPicker` (grupo 2); pantalla de estudio (`StudyPage`,
  `FocusPhase`, `NotesPhase`, `EsperandoNotaPhase`), `savedState` y el hook del temporizador
  (grupo 3).
- **Backend:** `PomodoroSession` (estado explícito + campos de pausa/pendiente), su
  servicio y endpoints (pausar, terminar, consultar pendiente de cierre), **migración** EF
  Core con backfill de las sesiones históricas.
- **Specs:** nueva `confirmation-dialog`; modificada `pomodoro`.
- **Contrato del puente:** NO cambia `CONTRATO-PUENTE.md` (a verificar en diseño).
- **Docs:** `BACKLOG.md` (mover el ítem de Obsidian, cerrar el del id corrupto ya resuelto,
  anotar `Grade.Parse` como hueco, quitar el duplicado de "Puente ronda → repaso").
