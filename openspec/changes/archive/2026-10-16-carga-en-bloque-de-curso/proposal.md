# Proposal

## Why

Hoy no hay forma de volcar a Chunker un curso que estudiaste **sin la app** (de
viaje, en otra computadora). La importación actual (`/import/markdown`) es
*round-trip*: reconoce cada nota por el GUID de su frontmatter, exige que la nota
**ya exista** en la base y no crea jerarquía nueva; además, toda tarjeta nueva
entra agendada "hoy" (`Sm2Scheduler.CreateInitial` usa `DateTime.UtcNow`), sin
forma de reflejar que el estudio ocurrió días atrás. El caso "estudié offline y lo
cargo al volver" no tiene camino: ni crear Materia → Tema → Notas → Tarjetas de un
tirón, ni **anclar el repaso a la fecha real de estudio**.

## What Changes

- Un **parser nuevo de jerarquía** que lee un `.md` con el formato acordado en
  `FORMATO-CARGA-IA.md`: frontmatter de materia (`materia`, `tipo`,
  `fecha-estudio`, `tags`) + `## Tema:` + `### Nota:` (cuerpo, `**Metáfora:**`) +
  `#flashcards` (tarjetas `pregunta :: respuesta`). Es distinto del parser
  round-trip de una sola nota (`MarkdownParser`), que no se toca.
- Un **endpoint nuevo** de carga en bloque que, a partir de ese archivo, **crea la
  jerarquía completa**: materia (se crea si no existe, se reutiliza si ya existe),
  temas (crear-o-reutilizar por nombre dentro de la materia), notas y tarjetas.
  Contenido NUEVO: las tarjetas no llevan `^marker` ni `id` (los genera Chunker).
- **Backdating del repaso**: las tarjetas creadas por esta vía siembran su
  `NextReview` desde la **fecha de estudio** (`fecha-estudio + primer intervalo
  SM-2`), no desde la fecha de subida. NO fabrica historial de aciertos
  (`Repetitions` sigue en 0) ni vuelca todo como vencido: el primer recuerdo real
  lo hace el usuario (anti-ilusión, LHTL).
- **Materia de tipo Trabajo**: se crea la jerarquía (proyecto/tareas/notas) pero
  **no se generan tarjetas ni repasos** (no aplica repetición espaciada).
- **UI en la página Importar**: subir el `.md` de curso y ver el resumen de lo
  creado (materia, temas, notas, tarjetas) o el motivo de rechazo.

## Capabilities

### New Capabilities
- `course-bulk-import`: carga en bloque de un curso estudiado offline — parseo del
  `.md` jerárquico, creación de la jerarquía Materia → Tema → Nota → Tarjeta
  (crear-o-reutilizar materia y tema), backdating del primer repaso desde la fecha
  de estudio, y la regla de que Trabajo no genera repasos.

### Modified Capabilities
<!-- Ninguna. El round-trip (markdown-import) no cambia: esta es una vía nueva y
     separada. El backdating se agrega SIN alterar el comportamiento de
     Sm2Scheduler.CreateInitial existente (se añade una sobrecarga/parámetro). -->

## Impact

- **Backend nuevo:** parser de jerarquía (nuevo, p. ej. `CourseMarkdownParser`);
  servicio de carga en bloque (nuevo); endpoint nuevo en `ImportController`
  (p. ej. `POST /api/import/course`); DTOs de request/resumen.
- **Backend tocado (aditivo, sin romper lo existente):** `Sm2Scheduler` gana una
  forma de crear la agenda anclada a una fecha de estudio; `CardService` /
  `CourseImportService` la usan para las tarjetas importadas por esta vía. El
  `CreateInitial` actual (hoy) sigue igual para el alta normal.
- **Reutiliza:** `SubjectService.CreateAsync`, `TopicService.CreateAsync`,
  `NoteService.CreateAsync`, `CardService` (patrón de alta de tarjetas), y la
  convención de tarjetas `pregunta :: respuesta`.
- **Frontend:** página Importar — control de subida del `.md` de curso + vista del
  resumen del resultado.
- **Dependencias:** ninguna librería nueva. La verificación se hace contra la
  **base de prueba aislada** (ya disponible, change `aislar-base-de-prueba`).
- **No toca:** `markdown-import` (round-trip), `CONTRATO-PUENTE.md`, SM-2 como
  algoritmo (solo cambia la fecha de arranque de la agenda, no el cálculo).
