# Design

## Context

Ver `proposal.md` — Why. El punto técnico: hoy `MarkdownParser.Parse` devuelve
`ParsedNote` con `Guid? Id`, y un `id` corrupto cae en el mismo `null` que un `id`
ausente ([MarkdownParser.cs:60](../../../backend/Chunker.Application/Services/MarkdownParser.cs#L60)).
`ImportService` solo ve `parsed.Id is null` y no puede distinguir los dos casos
([ImportService.cs:100](../../../backend/Chunker.Application/Services/ImportService.cs#L100)).
El parser es una función pura y así debe quedar.

## Goals / Non-Goals

- **Goal:** que el parser exprese tres estados del `id` (ausente / inválido /
  válido) y que el import ramifique al status `id-invalido` por archivo.
- **Non-Goal:** cambiar el formato del `.md` o el frontmatter (contrato de Obsidian,
  sección B del GLOSARIO). Solo cambia cómo se *interpreta* un `id` ilegible.
- **Non-Goal:** detectar o limpiar notas duplicadas de datos viejos (backlog).

## Decisions

### D1 — Cómo señala el parser el id inválido

El parser debe distinguir "no vino la clave `id`" de "vino `id` pero no es GUID".

- **Elegida:** agregar un flag explícito al `ParsedNote`, p. ej.
  `bool IdInvalido`, que se pone en `true` **siempre que la clave `id` aparece en el
  frontmatter y su valor no es un GUID válido** — incluido el valor vacío (`id: `).
  `Id` sigue siendo `Guid?`. La distinción clave-ausente vs clave-presente sale del
  propio parser: si nunca se ve la clave `id`, el flag queda `false`; si se ve y no
  parsea (vacía o corrupta), queda `true`. El import decide:
  `IdInvalido` → `id-invalido`; `Id is null && !IdInvalido` → `sin-id`;
  `Id` no nulo → resolver nota. Mantiene el parser puro (sigue siendo texto →
  estructura, sin excepciones) y es trivial de testear.
- **Alternativa A — lanzar excepción en el parser:** el import ya tiene un
  `try/catch` que mapea a status `error`. Rechazada: convierte un dato esperable
  (archivo editado a mano) en flujo de excepción, rompe la pureza del parser y
  lo mezclaría con el status genérico `error` en vez de uno específico.
- **Alternativa B — un enum `IdState { Missing, Invalid, Valid }`:** más expresivo
  pero más ceremonia para tres casos que el flag + `Guid?` ya cubren. Se puede
  adoptar luego si aparece un cuarto caso.

### D2 — Alcance del rechazo: por archivo, no por lote

Se reusa el modelo existente `ImportFileResultDto` (un resultado por archivo) y el
loop de `ImportAsync`. El archivo inválido agrega su `ImportFileResultDto` y sigue;
los demás se procesan igual. No se aborta el `SaveChangesAsync` del lote.

## Risks / Trade-offs

- [El `.md` inválido no deja rastro persistente salvo el resultado en pantalla] →
  el `ImportLog` por archivo ya existe; se puede registrar el archivo inválido ahí
  (`NotesUpdated=0`) para dejar traza auditable. A decidir en tasks si entra.
- [Un `id:` presente pero vacío (`id: `)] → se trata como **`id-invalido`**, no
  `sin-id`: una clave `id` presente casi seguro vino de un export, así que la nota
  probablemente existe y el mensaje no debe encabezar con "creá" (regla de la spec).
  El flag se activa con cualquier valor presente que no parsee, vacío incluido.
  Queda cubierto por los tests.

## Open Questions

Ninguna que cambie specs, enfoque o tareas.

## Nota de metodología (LHTL)

Cambio de integridad de datos del backend; no toca ninguna mecánica de aprendizaje
(repaso espaciado, recuerdo activo, intercalado). No tensiona los principios de
Learning How to Learn.
