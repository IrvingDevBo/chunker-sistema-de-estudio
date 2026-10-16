# Design

## Context

Ver `proposal.md` — Why. Estado actual relevante:

- `MarkdownParser.Parse(content)` (en `Chunker.Application/Services`) parsea **una
  sola nota** de Obsidian: frontmatter `id/titulo/tags`, cuerpo, `**Metáfora:**`,
  y flashcards `pregunta :: respuesta ^marker`. No entiende materia/tema ni varias
  notas por archivo. Es función pura (texto → `ParsedNote`).
- `ImportService.ImportAsync` es **round-trip**: reconoce la nota por el GUID del
  frontmatter, exige que exista, y nunca crea jerarquía.
- `Sm2Scheduler.CreateInitial(cardId)` crea la agenda con `Interval=0`,
  `EaseFactor=2.5`, `Repetitions=0`, `NextReview=DateTime.UtcNow`. Es la única vía
  por la que nacen las agendas (la usan `CardService.CreateAsync` y `CreateLoteAsync`).
- La jerarquía se crea con `SubjectService.CreateAsync` (acepta `Type` como texto
  "Estudio"/"Trabajo"), `TopicService.CreateAsync(subjectId, ...)`,
  `NoteService.CreateAsync(CreateNoteDto{ TopicId, Title, Body, ... })`, y tarjetas
  vía `CardService`.
- El formato del archivo está acordado en `FORMATO-CARGA-IA.md`.

## Goals / Non-Goals

**Goals:**
- Una vía nueva, separada del round-trip, que cree Materia → Tema → Nota → Tarjeta
  de un `.md` jerárquico.
- Anclar el primer repaso a la fecha de estudio sin fabricar historial.
- Reutilizar materia/tema existentes por nombre; no duplicarlos.

**Non-Goals (de diseño):**
- No tocar `MarkdownParser` ni `ImportService` (el round-trip queda intacto).
- No reconciliar notas por GUID en esta vía (siempre crea notas nuevas).
- No fabricar aciertos ni calificaciones previas (anti-ilusión).
- No exponer estos hitos al Puente ni tocar `CONTRATO-PUENTE.md`.

## Decisions

### D1 — Parser nuevo (`CourseMarkdownParser`), no extender el de una nota

El parser round-trip es función pura de una nota y su contrato (reconocer `id`,
distinguir `IdInvalido`) es carga del round-trip. El formato de curso es otra
gramática (frontmatter de materia + N temas + N notas + flashcards). Un parser
nuevo que devuelva algo como `ParsedCourse { Subject, Type, StudyDate?, Tags[],
Topics[] { Name, Notes[] { Title, Body, Metaphor?, Cards[] } } }` mantiene cada
parser simple y testeable por separado.
- **Alternativa descartada:** generalizar `MarkdownParser` con un modo "jerárquico".
  Mezclaría dos contratos distintos en una función que hoy es clara; más riesgo de
  romper el round-trip que valor.
- Se reutiliza la **convención** `pregunta :: respuesta` (misma que el round-trip),
  pero sin esperar `^marker` (contenido nuevo).

### D2 — Backdating: solo se corre `NextReview`, el resto de la agenda queda como un alta normal

La agenda de una tarjeta importada por Estudio se crea igual que una nueva
(`Interval=0`, `EaseFactor=2.5`, `Repetitions=0`) **salvo** `NextReview`, que pasa a
ser `fecha-estudio + primer intervalo SM-2`. "Primer intervalo SM-2" = **1 día** (el
primer salto de un acierto `Bien` en `Sm2Scheduler`).
- **Por qué solo la fecha:** `Repetitions=0` garantiza que el **primer repaso real
  sigue siendo el primero** para SM-2 (progresión normal 1 → 6 → ×ease) y que el
  detector de ilusión de competencia funciona (no hay calificaciones fabricadas).
  Lo único retrodatado es *cuándo asoma* la tarjeta.
- **Por qué `+1 día` y no `fecha-estudio` a secas:** la exposición inicial ya ocurrió
  al estudiar offline (equivale al repaso inmediato del alta normal, que cae "hoy").
  El primer repaso *espaciado* es el día siguiente. Anclarlo a la fecha de subida
  perdería el espaciado real; volcarlo todo como vencido "hoy" fabricaría urgencia
  falsa.
- **Implementación:** una forma nueva en `Sm2Scheduler` que tome la fecha ancla,
  p. ej. `CreateInitial(Guid cardId, DateTime firstReview)`, y `CreateInitial(cardId)`
  existente delega con `UtcNow + 0` (comportamiento idéntico al de hoy). El cálculo
  `fecha-estudio + 1 día` lo arma el servicio de carga, no el scheduler (el scheduler
  recibe la fecha ya resuelta, para seguir siendo determinista y testeable).
- **Alternativa descartada:** setear `Repetitions=1`/`Interval=1` para "simular" que
  ya se repasó una vez. Fabricaría historial y rompería el anti-ilusión.

### D3 — Servicio de carga nuevo (`CourseImportService`) que orquesta crear-o-reutilizar

Un servicio nuevo recibe el `ParsedCourse` y orquesta: resolver materia (buscar por
nombre → crear si no está), resolver cada tema (por nombre dentro de la materia),
crear notas y, si es Estudio, crear tarjetas con la agenda retrodatada. Reutiliza
los servicios de alta existentes donde encajan; todo bajo una sola unidad de
trabajo (un archivo que falla a mitad no deja jerarquía a medias). Devuelve un
`CourseImportSummaryDto`.
- **Materia/tema "por nombre":** coincidencia exacta de nombre dentro del ámbito
  (tema dentro de su materia). Es lo que dice `FORMATO-CARGA-IA.md`.

### D4 — Endpoint nuevo en `ImportController`

`POST /api/import/course` con el contenido del `.md` (mismo patrón copiar/pegar que
`/import/markdown`: el cliente manda el contenido, no hay acceso al vault). Devuelve
`CourseImportSummaryDto`. No se mezcla con `/import/markdown` para no confundir dos
semánticas (reconciliar vs. crear).

### D5 — UI en la página Importar

Un control de subida de archivo de curso separado del de round-trip, que muestre el
resumen (materia nueva/reutilizada + conteos) o el motivo de rechazo. Reutiliza el
estilo del resumen de importación existente.

## Risks / Trade-offs

- **[Nombres duplicados reutilizan por error]** Dos materias con el mismo nombre, o
  dos temas homónimos en una materia, harían que "reutilizar por nombre" acople
  contenido que el usuario quería separado. → En una base personal de un usuario el
  riesgo es bajo; el resumen informa "materia reutilizada" para que se note. Si
  molesta, un futuro change puede ofrecer "crear nueva igual" explícito.
- **[`fecha-estudio` muy vieja ⇒ muchas vencidas de golpe]** Cargar un curso de hace
  semanas vuelca varias vencidas a la cola. → Es el comportamiento correcto (están
  realmente atrasadas) y el intercalado global las mezcla; no se fabrica urgencia,
  solo se refleja el atraso real.
- **[Archivo grande / parseo parcial]** Un `.md` mal formado podría crear parte de la
  jerarquía. → Una sola unidad de trabajo: o entra todo o no entra nada; el rechazo
  por frontmatter inválido ocurre antes de escribir.
- **[Zona horaria de la fecha]** `fecha-estudio` es una fecha sin hora; el repaso usa
  UTC. → Se interpreta como medianoche y se suma el intervalo en días; un desfase de
  horas no afecta la cola (que trabaja por día de vencimiento).

## Migration Plan

Aditivo: nuevo parser, nuevo servicio, nuevo endpoint, sobrecarga nueva en
`Sm2Scheduler`. Nada de lo existente cambia de comportamiento, así que no hay
migración de datos ni rollback especial: revertir el change quita la vía nueva sin
afectar notas/tarjetas ya creadas.
