# Design

## Context

Ver `proposal.md` — Why. La nota se crea hoy en `NotesPhase.tsx` vía `notesService.create({ topicId, title, body, metaphor, difficulty })`, y en ese punto `estado.sessionId` ya está disponible. `PomodoroSession` tiene `StartedAt`, `TopicId` y `Topic`. `Note` no tiene ninguna referencia a la sesión. Requisitos en `specs/note-origin/spec.md`.

## Goals / Non-Goals

- **Goal:** que la nota guarde una referencia a la sesión en que nació y que al verla se muestre fecha + tema, o "sin pomodoro".
- **Non-Goal:** denormalizar tiempos ni ningún dato de la sesión dentro de la nota; el origen se resuelve por la referencia.

## Decisions

- **Referencia, no copia.** `Note.PomodoroSessionId` (`Guid?`, nullable) como clave foránea a `PomodoroSession`, con propiedad de navegación opcional. Alternativa descartada: copiar fecha y tema a la nota (denormalizar) — se descarta porque duplica datos y el tema podría renombrarse; la referencia siempre refleja la sesión real.
- **Borrado de la sesión → `SET NULL`.** Si alguna vez se borra una sesión de pomodoro, sus notas sobreviven y pasan a "sin pomodoro". Alternativa `RESTRICT`/cascade descartada: una nota no debe desaparecer ni bloquear el borrado por su procedencia.
- **El origen se resuelve en el backend al leer la nota.** El DTO de lectura expone el origen ya armado (fecha de la sesión + nombre del tema, o nada) mediante join; el frontend solo lo renderiza. Alternativa (segunda llamada desde el front para traer la sesión) descartada: mete un round-trip extra para un dato de una línea.
- **Creación: solo la fase de notas envía el id.** El endpoint de creación acepta `pomodoroSessionId` opcional. `NotesPhase` lo manda con `estado.sessionId`; las demás vías (Biblioteca, import de materia, carga de curso) lo omiten → `null`.

## Risks / Trade-offs

- **Tema de la sesión renombrado o borrado** → el join muestra el nombre actual del tema; si el tema ya no existe, el origen cae a solo la fecha ("Creada en un pomodoro del {fecha}"). Aceptable.
- **`pomodoroSessionId` inválido en el create** → se valida que referencie una sesión existente; si no existe, se trata como sin origen (`null`) en vez de fallar la creación de la nota.

## Migration Plan

- Migración EF Core: agregar la columna nullable `PomodoroSessionId` con su FK (`ON DELETE SET NULL`). **Sin backfill**: las notas existentes quedan en `null` → se muestran "Creada sin pomodoro", tal como se decidió (opción B). Rollback: revertir la migración elimina la columna; no hay datos que preservar porque nada hace backfill.
