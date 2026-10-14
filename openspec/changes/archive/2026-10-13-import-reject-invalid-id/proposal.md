# Proposal

## Why

Al reimportar un `.md` de Obsidian, un `id:` corrupto en el frontmatter (p. ej.
`id: no-es-un-guid`) es hoy **indistinguible de un `.md` sin `id`**: `MarkdownParser`
hace `Guid.TryParse`, el `case` no matchea y `Id` queda `null` sin dejar rastro.
El import lo reporta como `sin-id` con el mensaje *"El frontmatter no tiene 'id':
crea la nota en la app y vuelve a exportarla."* — mensaje **falso** (el id sí está,
solo corrupto) que, si el usuario lo sigue sobre una nota que ya existe, lo lleva a
**crear un duplicado a mano**. Mientras tanto, las ediciones hechas en Obsidian sobre
esa nota **se pierden en silencio** porque nunca se reconcilian. Es una bomba de
integridad de datos latente.

## What Changes

- `MarkdownParser` distingue **tres casos** del `id` del frontmatter, no dos:
  (1) clave `id` ausente, (2) clave `id` presente pero con valor no parseable como
  GUID, (3) `id` válido. Hoy (2) colapsa en (1).
- El import trata el id corrupto como un **rechazo por archivo** con un status
  nuevo `id-invalido` (reusando `ImportFileResultDto`), con un mensaje que **apunta
  al remedio correcto** ("revisá el frontmatter; el id debe ser el GUID de la app, o
  reexportá desde la app") y que **NO sugiere crear la nota**.
- El rechazo es **por archivo**: el resto del lote se importa normal. Un `.md`
  corrupto no bloquea a los sanos del mismo batch.
- El frontend agrega `id-invalido` a la unión de status; el render ya es genérico
  (muestra status + detail).
- **Fuera de alcance:** detectar/limpiar notas duplicadas que este bug haya podido
  dejar en datos viejos (queda como investigación aparte en el backlog).

## Capabilities

### New Capabilities
- `markdown-import`: la reimportación (round-trip) de notas `.md` de Obsidian — cómo
  se parsea el frontmatter y el cuerpo, y cómo el import reconcilia cada archivo
  contra la base (reconocer por `id`, reportar por archivo, crear/actualizar
  tarjetas por `^marker`). Esta es la primera capacidad que puebla `specs/`.

### Modified Capabilities
<!-- Ninguna: markdown-import es nueva. -->

## Impact

- **Backend — comportamiento:**
  `backend/Chunker.Application/Services/MarkdownParser.cs` (distinguir el id inválido
  del ausente) y `backend/Chunker.Application/Services/ImportService.cs` (ramificar al
  nuevo status con mensaje correcto).
- **Backend — DTO:** `backend/Chunker.Application/DTOs/Import/ImportDtos.cs` agrega
  `id-invalido` al comentario de status de `ImportFileResultDto`.
- **Frontend — tipos:** `frontend/src/features/import/services/importService.ts`
  agrega `'id-invalido'` a la unión `status`. El render de `ImportPage.tsx` ya es
  genérico (opcional: clase CSS `estado-id-invalido` a juego con las otras).
- **Tests:** `backend/Chunker.Tests/MarkdownParserTests.cs` ya caracteriza el
  comportamiento VIEJO (id corrupto → `Id` null); ese test se actualiza al nuevo
  contrato. Se agregan tests del import para los tres casos y para el batch mixto.
- **Sin cambios de contrato externo:** no toca el frontmatter de Obsidian (sección B
  del GLOSARIO), ni rutas, ni el puente, ni el esquema de BD.
