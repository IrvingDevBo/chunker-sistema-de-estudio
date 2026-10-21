# Tasks

## 1. Guarda del tag `flashcards` en el export al vault (backend)

- [ ] 1.1 (ROJO) Test en `VaultSourceWriterTests` (o `VaultCamposEditablesTests`): una
  nota con tags `flashcards` y `python` se exporta con una línea `tags:` que incluye
  `python` y NO incluye `flashcards`; incluir un caso con mayúsculas (`Flashcards`)
  que también se omite. El test falla contra el código actual.
- [ ] 1.2 (VERDE) En `VaultSourceWriter.WriteFrontmatter` filtrar los tags cuyo nombre
  sea `flashcards` (comparación insensible a mayúsculas) antes de emitir la línea
  `tags:`. Verificación: el test 1.1 pasa y el resto de `VaultSourceWriterTests` sigue
  en verde.
- [ ] 1.3 (CARACTERIZACIÓN, nace en verde) Test: un cuerpo con `std::vector` y un
  bloque ` ```mermaid ` con `:::` se emite verbatim dentro de `## Content` (sin
  alterar esos caracteres). Documenta el escenario "El código del cuerpo viaja sin
  alterarse" de la spec; debe pasar sin tocar código.

## 2. Render de código y Mermaid en el cuerpo de la nota (frontend)

- [ ] 2.1 (ROJO) Test en `NoteDetail.test.tsx`: dada una nota cuyo cuerpo tiene un
  bloque ` ```python `, un bloque ` ```mermaid ` y un `` `inline` ``, al mostrar la
  nota (modo lectura) se renderizan como bloques de código con su etiqueta de
  lenguaje, el inline como código, y NO se ven los backticks crudos; el bloque
  `mermaid` aparece como código (etiqueta `mermaid`), no como imagen/diagrama. Falla
  contra el `<p>{nota.body}</p>` actual.
- [ ] 2.2 (VERDE) En `NoteDetail.tsx` reemplazar `<p className="nota-cuerpo
  nota-protagonista">{nota.body}</p>` por `<TextWithCode texto={nota.body}
  className="nota-cuerpo nota-protagonista" />`, ajustando el CSS de `.nota-cuerpo`/
  `.nota-protagonista` si algún estilo asumía el elemento `<p>` (márgenes, saltos de
  línea). Verificación: el test 2.1 pasa y el resto de `NoteDetail.test.tsx` sigue en
  verde.

## 3. Verificación final (única, API + navegador)

- [ ] 3.1 Correr la suite afectada (tests de export del backend y de `notes` en el
  frontend) en verde, y en el navegador abrir una nota de prueba (`[TEST]`) cuyo
  cuerpo tenga un bloque de código y un bloque ` ```mermaid `: confirmar que el código
  se ve formateado, el Mermaid se ve como código copiable (no renderizado), y el
  cuerpo multilínea se ve igual que antes. Limpiar los datos de prueba al cerrar.
