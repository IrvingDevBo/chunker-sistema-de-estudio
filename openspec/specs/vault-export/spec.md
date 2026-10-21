# vault-export Specification

## Purpose

Deposita, de forma unidireccional y bajo control manual, el conocimiento verificado
de Chunker en la carpeta de entrada del Second Brain (vault de Obsidian), como
artefactos `type: source` inertes, con idempotencia por `origin_id` y estado de
exportación visible por nota.

## Requirements

### Requirement: Compuerta de verificación para exportar

Una nota SHALL ser exportable al vault solo cuando TODAS sus tarjetas existentes
estén aprobadas (fecha de aprobación presente). Una nota sin tarjetas SHALL ser
exportable. Si alguna tarjeta de la nota no está aprobada, la exportación NO SHALL
estar habilitada.

#### Scenario: Todas las tarjetas aprobadas

- **WHEN** una nota tiene una o más tarjetas y todas están aprobadas
- **THEN** la exportación al vault está habilitada

#### Scenario: Nota sin tarjetas

- **WHEN** una nota no tiene ninguna tarjeta
- **THEN** la exportación al vault está habilitada

#### Scenario: Alguna tarjeta sin aprobar

- **WHEN** una nota tiene al menos una tarjeta sin aprobar
- **THEN** la exportación al vault NO está habilitada

### Requirement: Disparo manual y unidireccional

La exportación al vault SHALL ocurrir solo cuando el usuario la dispara a mano. El
sistema NO SHALL exportar mediante un trabajo en segundo plano ni leer del vault ni
esperar respuesta de él.

#### Scenario: El usuario dispara la exportación

- **WHEN** el usuario dispara la exportación de una nota exportable
- **THEN** el sistema deposita el artefacto en la carpeta de entrada del vault

#### Scenario: Sin disparo no hay exportación

- **WHEN** una nota se vuelve exportable pero el usuario no la dispara
- **THEN** el sistema no deposita nada en el vault

### Requirement: Dos clases de artefacto fuente

El sistema SHALL emitir la nota como uno de dos `source_kind`: `recalled-chunk`
(nota dictada de memoria, con su Q&A y su metáfora embebidas) o `reference` (nota de
referencia o configuración, sin Q&A ni metáfora). La clase SHALL determinarse por
una marca de la nota: por defecto `recalled-chunk`; `reference` cuando la nota está
marcada como material de referencia.

#### Scenario: Nota normal se emite como recalled-chunk

- **WHEN** se exporta una nota no marcada como referencia
- **THEN** el artefacto declara `source_kind: recalled-chunk` e incluye su Q&A (si
  tiene tarjetas) y su metáfora (si tiene)

#### Scenario: Nota de referencia se emite como reference

- **WHEN** se exporta una nota marcada como referencia
- **THEN** el artefacto declara `source_kind: reference` y no incluye sección de Q&A
  ni metáfora

### Requirement: Texto inerte conforme al contrato

El artefacto emitido SHALL ser texto inerte para el motor de repaso del vault: NO
SHALL contener `#flashcards`, el separador `::` de tarjeta nativa, ni marcadores
`^` **usados como marcadores de repaso** (el tag de flashcards, el separador
`pregunta :: respuesta`, el ancla `^id`). Esta prohibición NO SHALL aplicar a esos
caracteres cuando aparecen de forma legítima dentro del contenido o del código del
cuerpo (por ejemplo `std::vector`, `crate::module`, el `:::` de Mermaid o un `#` de
comentario): ese contenido viaja verbatim. Las tarjetas, cuando existan, SHALL
emitirse como lista de datos (id de la tarjeta, pregunta y respuesta) bajo una
sección de solo-archivo.

#### Scenario: Las tarjetas viajan como datos inertes

- **WHEN** se exporta una nota con tarjetas
- **THEN** sus tarjetas aparecen como lista de id/pregunta/respuesta, sin
  `#flashcards`, sin `::` y sin marcadores `^`

#### Scenario: El código del cuerpo viaja sin alterarse

- **WHEN** el cuerpo de la nota contiene código con `::` (p. ej. `std::vector`) o un
  bloque ` ```mermaid ` con `:::`
- **THEN** ese contenido se emite verbatim en la sección `## Content`
- **AND** no se trata como marcador de repaso ni se modifica

### Requirement: Frontmatter de identidad estable

El artefacto SHALL declarar en su frontmatter `type: source`, `origin: chunker`, un
`origin_id` estable con la forma `chunker-<guid de la nota>`, `lang: und` y
`status: undistilled`. El `origin_id` NO SHALL cambiar entre reenvíos de la misma
nota. Cada tarjeta emitida SHALL identificarse por su GUID estable completo.

#### Scenario: Identidad estable entre reenvíos

- **WHEN** una nota se exporta y más tarde se reexporta
- **THEN** ambos artefactos llevan el mismo `origin_id` `chunker-<guid>`

#### Scenario: Constantes de frontmatter

- **WHEN** se exporta cualquier nota
- **THEN** el frontmatter declara `type: source`, `origin: chunker`, `lang: und` y
  `status: undistilled`

### Requirement: Campos opcionales presentes solo si hay dato

Los campos opcionales del frontmatter (por ejemplo `course_url`) SHALL aparecer solo
cuando exista el dato. Si el dato falta, la línea correspondiente NO SHALL aparecer
en el artefacto (nunca un valor vacío ni un marcador de "no existe").

#### Scenario: Materia con URL de curso

- **WHEN** se exporta una nota cuya materia tiene URL de curso
- **THEN** el frontmatter incluye `course_url` con esa URL

#### Scenario: Materia sin URL de curso

- **WHEN** se exporta una nota cuya materia no tiene URL de curso
- **THEN** el frontmatter no incluye ninguna línea `course_url`

### Requirement: Escritura atómica en la carpeta de entrada

El sistema SHALL escribir el artefacto de forma atómica: primero a un archivo
temporal con extensión distinta de `.md`, y luego renombrarlo al `.md` final. El
vault NO SHALL llegar a ver un `.md` a medio escribir.

#### Scenario: El archivo aparece completo

- **WHEN** el sistema deposita un artefacto en la carpeta de entrada
- **THEN** el `.md` final aparece solo cuando ya está escrito por completo

### Requirement: Nombre de archivo por clase, saneado

El nombre del archivo SHALL derivarse del título de la nota, saneando los caracteres
prohibidos `/ \ : * ? " < > |`, con sufijo según la clase: `(source)` para
`recalled-chunk` y `(reference)` para `reference`.

#### Scenario: Nombre de un recalled-chunk

- **WHEN** se exporta una nota titulada "Hooks de React" como `recalled-chunk`
- **THEN** el archivo se llama `Hooks de React (source).md`

#### Scenario: Título con caracteres prohibidos

- **WHEN** se exporta una nota cuyo título contiene `/` o `:`
- **THEN** esos caracteres se reemplazan en el nombre del archivo

### Requirement: Idempotencia por hash de exportación

El sistema SHALL rastrear cada envío y calcular un hash que cubra TODO lo emitido
(cuerpo, tags, `course_url`, el conjunto de tarjetas con su id/pregunta/respuesta,
metáfora, enlaces y materia/tema). Al disparar la exportación de una nota ya enviada
cuyo contenido no cambió (mismo hash), el sistema NO SHALL reescribir el archivo.

#### Scenario: Reexportar sin cambios no reescribe

- **WHEN** el usuario reexporta una nota cuyo contenido no cambió desde el último envío
- **THEN** el sistema no reescribe el archivo en el vault

#### Scenario: El hash cubre las tarjetas

- **WHEN** cambia una tarjeta de una nota ya exportada (se edita, agrega o borra)
- **THEN** el hash de exportación de la nota cambia

### Requirement: Reexportación con el mismo origin_id

Cuando el contenido de una nota ya exportada cambió, el sistema SHALL reescribir el
artefacto con el MISMO `origin_id`, reflejando el estado actual completo (incluido
el conjunto de tarjetas vigente).

#### Scenario: Reexportar una nota modificada

- **WHEN** el usuario reexporta una nota cuyo contenido cambió
- **THEN** el artefacto se reescribe con el mismo `origin_id` y el contenido actual

### Requirement: Limpieza del depósito propio al cambiar de nombre

Cuando el título de una nota cambia y con él su nombre de archivo, el sistema SHALL,
al reexportar, quitar o renombrar su propio archivo anterior en la carpeta de
entrada para mantener un solo archivo por `origin_id`. Esta limpieza SHALL ser
best-effort y SHALL tolerar que el archivo anterior ya no esté (el vault lo
procesó/movió).

#### Scenario: El archivo viejo se limpia

- **WHEN** se reexporta una nota cuyo título cambió y su archivo anterior sigue en la
  carpeta de entrada
- **THEN** queda un único archivo con ese `origin_id` en la carpeta de entrada

#### Scenario: El archivo viejo ya no está

- **WHEN** se reexporta una nota cuyo título cambió pero el vault ya movió el archivo
  anterior
- **THEN** la reexportación igual deposita el nuevo artefacto sin fallar

### Requirement: Estado de exportación por nota

El sistema SHALL exponer, por nota, uno de tres estados: nunca exportada; exportada y
al día; exportada con cambios pendientes. El estado SHALL derivarse de comparar el
hash de exportación actual contra el del último envío.

#### Scenario: Nunca exportada

- **WHEN** una nota no se ha exportado
- **THEN** su estado es "nunca exportada"

#### Scenario: Exportada y al día

- **WHEN** una nota se exportó y su contenido no cambió desde entonces
- **THEN** su estado es "exportada y al día" con la fecha del envío

#### Scenario: Exportada con cambios pendientes

- **WHEN** una nota se exportó y luego su contenido cambió
- **THEN** su estado es "exportada con cambios pendientes"

### Requirement: Exportar no cuenta como progreso de estudio

Exportar o reexportar al vault NO SHALL contar como actividad de estudio: no SHALL
afectar rachas, estadísticas ni conteos de pomodoros. El estado de exportación es
informativo, no un logro.

#### Scenario: La exportación no toca las métricas de estudio

- **WHEN** el usuario exporta una nota al vault
- **THEN** las rachas, estadísticas y conteos de pomodoros no cambian por ello

### Requirement: Carpeta de entrada configurable

La carpeta de entrada del vault SHALL ser configurable. Si no hay una ruta válida
configurada, la exportación NO SHALL estar disponible y el sistema SHALL indicarlo
sin afectar el resto de la aplicación.

#### Scenario: Sin ruta configurada

- **WHEN** no hay carpeta de entrada del vault configurada
- **THEN** la exportación no está disponible y se indica que falta configurarla

#### Scenario: Con ruta configurada

- **WHEN** hay una carpeta de entrada válida configurada
- **THEN** la exportación deposita los artefactos en esa carpeta

### Requirement: El artefacto nunca incluye un tag llamado flashcards

El artefacto exportado al vault NO SHALL incluir en su frontmatter un tag llamado
literalmente `flashcards`, por ser el único tag que activaría el motor de repaso del
vault. Los demás tags temáticos de la nota SHALL emitirse sin cambios.

#### Scenario: Se omite el tag flashcards

- **WHEN** una nota tiene un tag llamado `flashcards` junto con otros tags
- **THEN** el artefacto emitido no incluye `flashcards` en su lista de tags
- **AND** los demás tags (por ejemplo `python`, `recursion`) sí aparecen

#### Scenario: Tags temáticos intactos

- **WHEN** una nota tiene solo tags temáticos (ninguno llamado `flashcards`)
- **THEN** el artefacto emite todos esos tags sin cambios
