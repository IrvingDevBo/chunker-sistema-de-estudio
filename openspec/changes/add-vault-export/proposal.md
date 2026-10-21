# Proposal

## Why

Chunker produce conocimiento verificado (notas con tarjetas aprobadas por recuerdo
activo), pero hoy ese material se queda encerrado en Chunker. El Second Brain (vault
de Obsidian) es la biblioteca que archiva y cruza dominios, y el contrato de
integración entre ambos sistemas ya está cerrado y alineado de los dos lados
(`CONTRATO-SECOND-BRAIN.md`, v1). Falta construir el lado de Chunker: un puente
unidireccional que deposite el material verificado en el vault, bajo control manual
de Irving, sin convertir a Chunker en un servicio que "llama y espera respuesta".

## What Changes

- **Nueva acción de exportar una nota al vault**, con disparo **MANUAL** y una
  **compuerta**: solo se habilita cuando la nota está verificada (todas sus tarjetas
  existentes aprobadas; una nota sin tarjetas pasa la compuerta).
- **Dos artefactos `type: source`** emitidos como archivos `.md` planos en la carpeta
  de entrada del vault, diferenciados por `source_kind`:
  - `recalled-chunk`: nota dictada de memoria, con Q&A inerte y metáfora embebidas.
  - `reference`: nota de referencia/configuración sin recuerdo activo, sin Q&A ni
    metáfora.
- **Escritura atómica** al vault: archivo temporal con extensión no-`.md`, luego
  `rename` al `.md` final (el vault indexa cualquier `.md` en cuanto aparece).
- **Idempotencia y reexportación**: rastreo propio de envíos con un hash de
  exportación que cubre TODO lo emitido. Reexportar una nota modificada reescribe el
  mismo `origin_id`; si cambió el título (y el nombre de archivo), se limpia el
  depósito viejo del inbox best-effort.
- **Estado de exportación por nota (tres estados)** visible en la UI: nunca
  exportada / exportada y al día / exportada con cambios pendientes. Exportar al
  vault **no** cuenta como logro de estudio (sin rachas, stats ni pomodoros).
- **Campos nuevos** para documentar mejor el material: `course_url` a nivel de
  materia y ubicación física del video a nivel de `VideoReference` (este último se
  emitirá en una fase posterior; la columna entra ahora).
- **Marca de nota de referencia**: un modo para que una nota se exporte como
  `reference` en lugar de `recalled-chunk`.
- Configuración de la **ruta de la carpeta de entrada del vault** (patrón Options).
- Alcance acotado a **Fase 1**: NO incluye `transcript` ni `worklog` (Fase 2) ni la
  importación del Flujo B (Fase 3). NO hay backfill: el puente solo maneja notas
  nuevas (Irving reseteará la base tras construir el puente).

## Capabilities

### New Capabilities
- `vault-export`: depósito unidireccional, manual y con compuerta de notas
  verificadas de Chunker hacia la carpeta de entrada del Second Brain, como
  artefactos `type: source` (`recalled-chunk` y `reference`), con escritura atómica,
  idempotencia por `origin_id` + hash de exportación, y estado de exportación por
  nota.

### Modified Capabilities
<!-- Ninguna: las capacidades de notas/materias/videos existentes no cambian su
     comportamiento especificado; solo se agregan campos y una capability nueva. -->

## Impact

- **Dominio**: nueva entidad `VaultExport` (rastreo de envíos); campos nuevos
  `Subject.CourseUrl` y `VideoReference.VideoLocation`; marca de nota de referencia
  en `Note`. Migración de EF Core (una sola).
- **Application**: nuevo puerto `IVaultWriter`; `VaultExportService` (compuerta +
  hash + idempotencia); exportador(es) de markdown nuevo(s) y puros por `source_kind`
  (NO se reusa `NoteMarkdownExporter`, que emite formato de estudio prohibido por el
  contrato); `VaultSettings` (Options). Hash de exportación propio (el
  `Note.ContentHash` actual no sirve: solo cubre Title+Body+Metaphor).
- **Infrastructure**: implementación de `IVaultWriter` con `System.IO` (escritura
  atómica temp→rename, renombrado best-effort); registro de `VaultSettings`;
  repositorio de `VaultExport`.
- **API**: endpoint para exportar una nota y endpoint/estado de exportabilidad.
- **Frontend**: acción de exportar por nota según los tres estados; UI para llenar
  `course_url` de la materia y marcar una nota como referencia.
- **Contrato compartido**: implementa el lado de entrada de `CONTRATO-SECOND-BRAIN.md`
  (Parte 1). No se modifica el contrato (ya está cerrado).
- **Molde de referencia**: calca el puente de Google Calendar (`CalendarSynchronizer`
  + `CalendarEvent` + `GoogleSettings`/Options), simplificado (sin credenciales).
