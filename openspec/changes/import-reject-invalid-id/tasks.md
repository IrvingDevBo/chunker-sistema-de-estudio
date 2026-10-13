# Tasks

Cadencia (CLAUDE.md): un commit por tarea al aprobarla. Las tareas 1–3 las
implementa el coder con verificación local barata (compila / razonamiento); los
tests (grupo 4) los escribe el tester; la verificación ejecutando (API +
navegador) es **una sola, al final** (tarea 5.1).

## 1. Parser distingue los tres casos del `id`

- [x] 1.1 En `MarkdownParser.Parse`, agregar al `ParsedNote` un flag
  `bool IdInvalido` y setearlo en `true` **siempre que la clave `id` aparece y su
  valor no es un GUID válido, incluido el valor vacío** (`id: `); `Id` sigue siendo
  `Guid?` (null en ese caso). Clave `id` ausente → `IdInvalido == false`. (Decisión
  D1 del design.) **Verificar:** compila; `id: no-es-un-guid` → `IdInvalido==true,
  Id==null`; `id: ` vacío → `IdInvalido==true, Id==null`; sin clave `id` →
  `IdInvalido==false, Id==null`; `id` GUID válido → `Id!=null`.

## 2. Import ramifica al status `id-invalido`

- [x] 2.1 En `ImportService.ImportFileAsync`, **antes** del check `parsed.Id is null`,
  ramificar `parsed.IdInvalido` → devolver `ImportFileResultDto(archivo.Name,
  "id-invalido", <mensaje>, 0, 0)` sin tocar BD. El `<mensaje>` **encabeza** con el
  remedio sin inducir a duplicar (p. ej. "el id del frontmatter está vacío o
  corrupto; si la nota ya existe, reexportala desde la app o corregí el id; creala
  solo si es nueva") y **no encabeza** aconsejando crear la nota. **Verificar:** un
  archivo con id inválido (corrupto o vacío) devuelve status `id-invalido` y no
  modifica nota ni tarjeta; un `.md` sin la clave `id` sigue devolviendo `sin-id` con
  su mensaje actual (que sí puede aconsejar crear).
- [x] 2.2 Actualizar el comentario de status de `ImportFileResultDto` en
  `ImportDtos.cs` para incluir `"id-invalido"`. **Verificar:** el comentario lista el
  nuevo status junto a los existentes.

## 3. Frontend conoce el nuevo status

- [ ] 3.1 Agregar `'id-invalido'` a la unión `status` de `ImportFileResult` en
  `frontend/src/features/import/services/importService.ts`. (El render de
  `ImportPage.tsx` ya es genérico: muestra `status` + `detail`.) Opcional: regla CSS
  `.estado-id-invalido` a juego con las otras. **Verificar:** `tsc`/build del
  frontend sin errores de tipo.

## 4. Tests (tester)

- [x] 4.1 Actualizar `backend/Chunker.Tests/MarkdownParserTests.cs`: el caso
  `id: no-es-un-guid` pasa de caracterizar `Id==null` (contrato viejo) a esperar
  `IdInvalido==true && Id==null`; agregar casos de `id: ` vacío (`IdInvalido==true`),
  de clave `id` ausente (`IdInvalido==false`) y de `id` GUID válido. **Verificar:**
  `dotnet test` verde.
- [x] 4.2 Agregar tests de `ImportService` con **fakes escritos a mano** dentro de
  `Chunker.Tests` (sin paquete nuevo y sin base de datos: `ImportService` solo depende
  de interfaces —`INoteRepository`, `IRepository<T>`, `INoteService`, `ICardService`,
  `IUnitOfWork`, `IValidator<ImportRequestDto>`—, así que los datos `[TEST]` de la
  base real no aplican aquí). Cubrir los resultados por archivo —`sin-id`,
  `id-invalido` (corrupto **y** vacío), `no-encontrada`, `actualizada`/`sin-cambios`—
  y el **lote mixto**:
  un `.md` con id inválido junto a uno sano; el inválido reporta `id-invalido` y deja
  la BD intacta, el sano se reconcilia y suma sus contadores al resumen.
  **Verificar:** `dotnet test` verde.

## 5. Verificación final (una sola, ejecutando)

- [ ] 5.1 Levantar API + frontend y, desde `ImportPage` (`/importar`), importar en un
  mismo lote un `.md` con `id` corrupto y uno sano de una nota existente. **Verificar:**
  la fila del corrupto muestra `id-invalido` con el mensaje de remedio (sin sugerir
  crear nota) y no cambia la nota; la fila del sano muestra `actualizada`/`sin-cambios`
  y el resumen refleja solo los cambios del sano. Limpiar los datos `[TEST]` al cerrar.
