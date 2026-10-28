# Proposal

## Why

Hoy no hay forma de saber si una nota nació durante un pomodoro o se creó a mano / se importó. Esa procedencia es útil al revisar la Biblioteca (ubicar de qué sesión de estudio salió una idea), y es información que el sistema ya tiene a la mano en el momento de crear la nota pero descarta. Se captura SOLO el origen, nunca minutos ni estadísticas de tiempo por nota (eso alimentaría la ilusión de productividad, LHTL ficha 14).

## What Changes

- Una nota creada en la fase de notas de un pomodoro SHALL quedar asociada a esa sesión de pomodoro.
- Una nota creada por cualquier otra vía (a mano en la Biblioteca, importación de notas/tarjetas, carga en bloque de curso) SHALL quedar sin asociación.
- Al ver una nota, SHALL mostrarse su origen: "Creada en un pomodoro del {fecha} ({tema})" o "Creada sin pomodoro".
- Las notas existentes (anteriores a este cambio) SHALL mostrarse como "Creada sin pomodoro", sin reconstruir su historial.
- **Fuera de alcance (explícito):** minutos o estadísticas de tiempo por nota. Solo se guarda el origen.

## Capabilities

### New Capabilities
- `note-origin`: una nota registra de qué pomodoro nació (o de ninguno) y muestra esa procedencia al verla, sin exponer estadísticas de tiempo.

### Modified Capabilities
<!-- Ninguna: el estampado y el despliegue del origen son behavior nueva, cohesiva en note-origin. -->

## Impact

- **Backend (dominio/datos):** campo nuevo nullable `Note.PomodoroSessionId` (`Guid?`) en `Chunker.Domain/Entities/Note.cs`; migración EF Core sin backfill (las notas existentes quedan en `null`).
- **Backend (API):** el endpoint de creación de notas acepta un `pomodoroSessionId` opcional; el DTO de lectura de la nota expone el origen (fecha + tema de la sesión, o nada).
- **Frontend (creación):** `NotesPhase.tsx` pasa `estado.sessionId` al crear la nota (ese id ya está disponible ahí); las demás vías de creación no lo envían.
- **Frontend (despliegue):** la vista de nota (`NoteDetail` / Biblioteca) muestra la línea de origen.
- **Sin cambios de contrato:** no toca `CONTRATO-PUENTE.md` ni `CONTRATO-SECOND-BRAIN.md`; el origen no viaja al export de Obsidian.
