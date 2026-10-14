# markdown-import Specification

## Purpose

Define cómo Chunker reimporta notas `.md` de Obsidian (el round-trip, PRD §5.9):
cómo reconoce cada archivo contra la base por el `id` del frontmatter y qué
resultado reporta por archivo, de modo que un dato corrupto nunca se traduzca en
pérdida silenciosa de ediciones ni en notas duplicadas.

## Requirements

### Requirement: Clasificación del `id` del frontmatter

Al reimportar cada archivo, el sistema SHALL clasificar el `id` de su frontmatter
en exactamente uno de tres casos —clave ausente; clave presente pero inutilizable
(valor vacío o no parseable como GUID); o GUID válido— y producir un resultado por
archivo distinto. Una clave `id` presente pero inutilizable NO SHALL tratarse como
ausente, ni siquiera cuando su valor está vacío.

#### Scenario: Sin clave `id`

- **WHEN** el frontmatter no incluye una clave `id`
- **THEN** el archivo se reporta con status `sin-id`
- **AND** no se modifica ninguna nota ni tarjeta por ese archivo

#### Scenario: `id` presente pero no es un GUID

- **WHEN** el frontmatter incluye `id` con un valor que no se parsea como GUID
  (p. ej. `id: no-es-un-guid`)
- **THEN** el archivo se reporta con status `id-invalido`
- **AND** no se modifica ninguna nota ni tarjeta por ese archivo

#### Scenario: Clave `id` presente pero vacía

- **WHEN** el frontmatter incluye la clave `id` sin valor (p. ej. `id: `)
- **THEN** el archivo se reporta con status `id-invalido` (no `sin-id`)
- **AND** no se modifica ninguna nota ni tarjeta por ese archivo

#### Scenario: `id` GUID válido de una nota inexistente

- **WHEN** el frontmatter incluye un `id` GUID válido que no corresponde a ninguna
  nota de la base
- **THEN** el archivo se reporta con status `no-encontrada`
- **AND** no se modifica ninguna nota ni tarjeta por ese archivo

#### Scenario: `id` GUID válido de una nota existente

- **WHEN** el frontmatter incluye un `id` GUID válido que corresponde a una nota
  existente
- **THEN** el archivo se reconcilia contra esa nota (status `actualizada` o
  `sin-cambios` según si hubo cambios)

### Requirement: Solo la clave `id` ausente puede encabezar con "crear la nota"

Para no inducir a duplicar una nota que ya existe, únicamente el caso de clave `id`
ausente (status `sin-id`) SHALL encabezar su detalle aconsejando crear la nota. El
detalle del status `id-invalido` (clave presente pero vacía o corrupta) NO SHALL
encabezar aconsejando crear la nota. SHALL nombrar el problema (el `id` está corrupto
o vacío y no se modificó nada) y ofrecer reexportar desde la app como remedio cuando
la nota ya existe; crear una nueva solo si de verdad no existe.

#### Scenario: Detalle del archivo con status `id-invalido`

- **WHEN** un archivo se reporta con status `id-invalido` (por `id` vacío o corrupto)
- **THEN** su detalle nombra el problema (el `id` está corrupto o vacío) y ofrece
  reexportar desde la app como remedio cuando la nota ya existe
- **AND** su detalle no encabeza aconsejando crear la nota

#### Scenario: Detalle del archivo con status `sin-id`

- **WHEN** un archivo se reporta con status `sin-id` (sin clave `id`)
- **THEN** su detalle sí puede aconsejar crear la nota en la app y reexportarla

### Requirement: Aislamiento por archivo dentro de un lote

Un archivo rechazado (incluido `id-invalido`) NO SHALL impedir que los demás
archivos del mismo lote se importen; la reconciliación es independiente por archivo.

#### Scenario: Lote con un archivo corrupto entre archivos sanos

- **WHEN** un lote contiene un `.md` con `id` inválido junto a otros `.md` con `id`
  válido de notas existentes
- **THEN** el archivo corrupto se reporta con status `id-invalido`
- **AND** los archivos sanos se reconcilian normalmente y aportan sus contadores al
  resumen del lote
