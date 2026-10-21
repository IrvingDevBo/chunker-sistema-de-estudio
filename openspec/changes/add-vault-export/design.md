# Design

## Context

Ver `proposal.md` (Why) y los requisitos en `specs/vault-export/spec.md`. El lado de
entrada del contrato compartido vive en `CONTRATO-SECOND-BRAIN.md` (Parte 1; cerrado,
no se modifica). El molde arquitectónico es el puente de Google Calendar ya en
producción: `CalendarSynchronizer` (Application), `ICalendarProvider` (puerto),
`GoogleCalendarProvider` (Infrastructure), `CalendarEvent` (entidad de rastreo),
`GoogleSettings` (Options). El puente al vault calca esa forma, **simplificada**: no
hay credenciales, OAuth ni estado cifrado — solo escribir archivos en una carpeta.

Restricción de datos: el `Note.ContentHash` actual solo cubre `Title+Body+Metaphor`
([NoteService.ComputeContentHash](../../../backend/Chunker.Application/Services/NoteService.cs)),
así que **no sirve** para idempotencia del puente. Y `NoteMarkdownExporter` emite
`#flashcards`, `::`, `^marker` y metáfora — formato prohibido por las reglas
inviolables 2 y 4 del contrato —, así que **no se reusa**.

## Goals / Non-Goals

**Goals:**
- Calcar la idempotencia del puente de Google (entidad de rastreo + hash) pero
  **por nota** y **sin barrido de reconciliación** (no hay "borrar lo que sobra": el
  vault nunca borra; regla inviolable 7).
- Mantener la lógica (compuerta, hash, idempotencia) en Application, testeable contra
  un doble de `IVaultWriter`, igual que `CalendarSynchronizer` contra `ICalendarProvider`.
- Una sola migración para todo el crecimiento de esquema.

**Non-Goals:**
- `transcript` y `worklog` (Fase 2), import Flujo B (Fase 3), backfill de notas
  existentes.
- Cualquier lectura del vault o espera de respuesta (es "deja el archivo y olvídate").

## Decisions

### D1 — Marca de nota de referencia: `bool Note.IsReference`
Un booleano en `Note` (por defecto `false`). `false` → se emite `recalled-chunk`;
`true` → `reference`. **Alternativas:** un `enum NoteKind` (más extensible pero el
contrato solo distingue dos clases emitibles desde una nota, y `transcript`/`worklog`
nacen de otras entidades, no de `Note`); una entidad aparte (sobra). El booleano es
lo mínimo fiel al contrato. Reversible a enum si una fase futura lo pide.

### D2 — Entidad de rastreo `VaultExport` (análoga a `CalendarEvent`)
Campos: `Id`, `SourceKind` (texto: `recalled-chunk`/`reference`; preparada para
`transcript`/`worklog` futuros), `SourceId` (Guid = el guid del `origin_id`; para
Fase 1 es `Note.Id`), `OriginId` (`chunker-<SourceId>`), `ExportHash`, `FileName`
(último nombre escrito, para la limpieza al renombrar), `ExportedAt`. Polimórfica por
`(SourceKind, SourceId)` para no crear tres tablas cuando lleguen las otras clases.
Es detalle de sincronización, **no conocimiento**: no viaja al `.md` ni se muestra
como logro (igual que el comentario de `CalendarEvent`).

### D3 — `ExportHash` propio, determinista
SHA-256 sobre una serialización **canónica** de TODO lo emitido: cuerpo, metáfora,
tags (ordenados), `course_url`, materia/tema, enlaces `chunker_links` (ordenados), y
el conjunto de tarjetas (ordenadas por id) con `id` + pregunta + respuesta. El orden
se fija para que el hash sea estable entre corridas. Vive en `VaultExport`, no en
`Note` (es propiedad del envío, no de la nota). El estado de UI sale de comparar el
hash actual de la nota contra `VaultExport.ExportHash`.

### D4 — Puerto `IVaultWriter` (Application) + `FileSystemVaultWriter` (Infrastructure)
El puerto define: escribir atómico (`temp .md.tmp` → `rename .md`) y quitar/renombrar
un archivo previo (best-effort, tolera ausencia — como `DeleteEventAsync` tolera el
evento ya borrado). La lógica de HTTP/FS queda en Infrastructure; `VaultExportService`
se prueba con un doble en memoria. La escritura atómica se hace escribiendo el nuevo
primero y quitando el viejo después.

### D5 — Exportador de markdown nuevo y puro: `VaultSourceWriter`
Función pura `static string Generate(Note note)` (misma forma que
`NoteMarkdownExporter`, clase estática, sin estado) que **ramifica** por
`note.IsReference`: frontmatter común + `## Content` siempre; `## Metaphor` y
`## Q&A` (lista inerte `id/Q/A` con el GUID completo de cada tarjeta) solo para
`recalled-chunk`; `## References` opcional. Campos opcionales (`course_url`) se
**omiten** si no hay dato. **Alternativa:** dos clases (`RecalledChunkWriter` /
`ReferenceWriter`); se descarta porque comparten casi todo el frontmatter — una clase
con rama y un helper de frontmatter es menos duplicación.

### D6 — Compuerta
`VaultExportService` decide exportabilidad con
`note.Cards.All(c => c.ApprovedAt != null)` (con 0 tarjetas, `All` es `true` → pasa).
El servicio recibe la hora/estado como parámetro donde aplique, para ser determinista
(misma disciplina que `CalendarSynchronizer.SyncAsync(ahora)`).

### D7 — `VaultSettings` (Options), sin estado cifrado
Sección `"Vault"` con `InboxPath`. `IsConfigured` = ruta presente y escribible. No hay
`StateStore` cifrado ni `EstadoGoogle`: el estado (hash, nombres) vive en la BD porque
no es una credencial. Registro en `Infrastructure.DependencyInjection` igual que
`GoogleSettings`; `VaultExportService` en `Application.DependencyInjection` igual que
`CalendarSynchronizer`.

### D8 — Superficie de API
`POST /notes/{id}/vault-export` dispara la exportación (409/validación si la compuerta
está cerrada o no hay ruta). El **estado de exportación** (uno de los tres) se expone
en el modelo de lectura de la nota para que la lista/hub lo muestre sin una llamada
extra por nota.

## Risks / Trade-offs

- **Renombrado al cambiar el título deja huérfano** si el vault ya procesó el archivo
  viejo → limpieza best-effort que tolera ausencia; si el vault ya lo movió, aplica su
  regla 1.4 (`(source v2)` + `supersedes`). Documentado, no es error.
- **Ruta del vault inválida o sin permisos** → `IsConfigured` guarda y la exportación
  se muestra "no disponible"; nunca tumba el resto de la app (igual que el puente de
  Google cuando no está configurado).
- **Hash no determinista** si no se fija el orden de tags/tarjetas/links → serialización
  canónica con orden explícito (D3).
- **Falacia del coleccionista** (LHTL): archivar puede *sentirse* como estudiar. →
  Mitigación: exportar NO cuenta como logro (sin rachas/stats/pomodoros); el repaso
  sigue solo en Chunker y el material sale inerte. El estado de export es informativo.
- **Confundir `ContentHash` con `ExportHash`** → son distintos y viven en sitios
  distintos; `ContentHash` se deja intacto.

## Migration Plan

Una sola migración de EF Core:
- `Note.IsReference` (bool, default `false`, no nulo).
- `Subject.CourseUrl` (texto, nullable).
- `VideoReference.VideoLocation` (texto, nullable).
- Tabla `VaultExports` (entidad `VaultExport`).

**Sin backfill**: Irving resetea la base tras construir el puente; el puente solo
maneja notas nuevas. `Down` revierte columnas y tabla.

## Open Questions

- ¿Editar una tarjeta pone su `ApprovedAt` a null (y por tanto cierra la compuerta de
  su nota)? Se verifica en el apply mirando `CardService`; no cambia specs ni enfoque:
  si hoy no la desaprueba, el comportamiento de la compuerta sigue siendo correcto
  (todas aprobadas → exportable) y se decide por separado si una edición debería
  reabrir la aprobación.
