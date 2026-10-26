# course-bulk-import Specification

## Purpose

Define cómo Chunker carga en bloque un curso estudiado offline: a partir de un
`.md` jerárquico (materia → temas → notas → tarjetas) crea la jerarquía que no
existía y ancla el primer repaso a la fecha real de estudio, sin fabricar
historial de aciertos.

## Requirements

### Requirement: Parsear un curso jerárquico

El sistema SHALL parsear un `.md` de curso con frontmatter de materia (`materia`,
`tipo`, `fecha-estudio`, `tags` opcional), secciones `## Tema: <nombre>`, notas
`### Nota: <título>` con su cuerpo y `**Metáfora:**` opcional, y bloques
`#flashcards` con tarjetas `pregunta :: respuesta` (una por línea). El parseo es
una función de texto a estructura y NO escribe en la base.

#### Scenario: Archivo con materia, temas, notas y tarjetas

- **WHEN** se parsea un `.md` con frontmatter de materia, dos temas, varias notas
  y sus flashcards
- **THEN** el resultado refleja la materia, sus temas en orden, las notas de cada
  tema con su cuerpo y metáfora, y las tarjetas de cada nota

#### Scenario: Tarjeta en una sola línea con `::`

- **WHEN** una nota tiene `#flashcards` con líneas `pregunta :: respuesta`
- **THEN** cada línea produce una tarjeta con su pregunta y su respuesta
- **AND** no se espera ni se exige `^marker` ni `id` (es contenido nuevo)

#### Scenario: Metáfora opcional de la nota

- **WHEN** una nota incluye una línea `**Metáfora:** <texto>`
- **THEN** ese texto queda como metáfora de la nota, separado del cuerpo

### Requirement: Frontmatter obligatorio del curso

El sistema SHALL exigir `materia`, `tipo` (`Estudio` o `Trabajo`) y, para
`Estudio`, `fecha-estudio` en formato `YYYY-MM-DD`. Un archivo que carezca de un
campo obligatorio, o cuyo `tipo` o `fecha-estudio` sea inválido, SHALL rechazarse
sin escribir nada y reportar el motivo. "Hoy", para decidir si `fecha-estudio` es
futura, SHALL ser el día LOCAL del usuario, no el día UTC.

#### Scenario: Falta un campo obligatorio

- **WHEN** el frontmatter no incluye `materia` o `tipo`
- **THEN** el archivo se rechaza con un motivo que nombra el campo faltante
- **AND** no se crea ninguna materia, tema, nota ni tarjeta

#### Scenario: `fecha-estudio` inválida o ausente en Estudio

- **WHEN** el tipo es `Estudio` y `fecha-estudio` falta o no es una fecha
  `YYYY-MM-DD` válida
- **THEN** el archivo se rechaza con un motivo que nombra la fecha
- **AND** no se crea nada

#### Scenario: `fecha-estudio` en el futuro

- **WHEN** el tipo es `Estudio` y `fecha-estudio` es posterior a hoy
- **THEN** el archivo se rechaza con un motivo (no se puede retrodatar desde el
  futuro)
- **AND** no se crea nada

#### Scenario: `fecha-estudio` de hoy local cuando en UTC ya es mañana

- **WHEN** el usuario, en UTC-4, carga a las 21:00 locales un curso con
  `fecha-estudio` igual a la fecha local de hoy
- **THEN** la fecha se acepta (no es futura en el día local)

#### Scenario: `fecha-estudio` de mañana local cuando en UTC ya es mañana

- **WHEN** el usuario, en UTC-4, carga a las 21:00 locales un curso con
  `fecha-estudio` igual a la fecha local de mañana
- **THEN** el archivo se rechaza por fecha futura

### Requirement: Crear o reutilizar la jerarquía

El sistema SHALL crear la materia si no existe (por nombre) y reutilizarla si ya
existe, agregándole los temas del archivo; dentro de la materia SHALL crear cada
tema si no existe (por nombre) y reutilizarlo si existe, agregándole las notas. Las
notas y sus tarjetas SHALL crearse siempre como contenido nuevo (no se reconcilian
contra notas existentes por GUID: esta vía NO es el round-trip).

#### Scenario: Materia nueva

- **WHEN** se carga un curso cuya `materia` no existe en la base
- **THEN** se crea la materia con su tipo, y debajo sus temas, notas y tarjetas

#### Scenario: Materia existente

- **WHEN** se carga un curso cuya `materia` ya existe
- **THEN** no se duplica la materia; sus temas (nuevos) se agregan bajo la materia
  existente

#### Scenario: Tema existente dentro de la materia

- **WHEN** el archivo trae un tema cuyo nombre ya existe en esa materia
- **THEN** no se duplica el tema; las notas del archivo se agregan bajo el tema
  existente

#### Scenario: Notas siempre nuevas

- **WHEN** el archivo trae una nota con el mismo título que una nota ya existente
- **THEN** se crea una nota nueva de todos modos (esta vía no reconcilia por GUID)

### Requirement: Backdating del primer repaso desde la fecha de estudio

Para una materia de `Estudio`, cada tarjeta creada por esta vía SHALL agendar su
primer repaso en `fecha-estudio + primer intervalo SM-2` en lugar de la fecha de
subida. La agenda NO SHALL fabricar historial: las repeticiones arrancan en cero y
no se registra ninguna calificación previa. Si la fecha resultante ya pasó, la
tarjeta simplemente queda vencida y aparece en la cola; si aún no llegó, aparecerá
cuando corresponda.

#### Scenario: Estudio reciente

- **WHEN** `fecha-estudio` es ayer y el primer intervalo SM-2 es 1 día
- **THEN** el primer repaso de cada tarjeta cae hoy (ayer + 1 día)
- **AND** las repeticiones de la tarjeta están en cero (sin historial fabricado)

#### Scenario: Estudio de hace una semana

- **WHEN** `fecha-estudio` fue hace 7 días
- **THEN** el primer repaso cae en el pasado y la tarjeta queda vencida (aparece
  en la cola)
- **AND** no se marca ninguna calificación previa ni se vuelca como "ya repasada"

#### Scenario: El primer recuerdo sigue siendo real

- **WHEN** el usuario repasa por primera vez una tarjeta cargada por esta vía
- **THEN** SM-2 la trata como primer repaso real (progresión normal de intervalos
  desde repeticiones cero), no como si ya tuviera aciertos acumulados

### Requirement: Trabajo no genera repasos

Para una materia de `tipo` `Trabajo`, el sistema SHALL crear la jerarquía
(proyecto, tareas y notas) pero NO SHALL generar tarjetas ni agendas de repaso: no
aplica la repetición espaciada a la ejecución de un proyecto.

#### Scenario: Curso de tipo Trabajo

- **WHEN** se carga un archivo con `tipo: Trabajo` que incluye secciones
  `#flashcards`
- **THEN** se crean la materia (proyecto), temas (tareas) y notas
- **AND** no se crea ninguna tarjeta ni agenda de repaso

### Requirement: Resumen del resultado de la carga

El sistema SHALL devolver un resumen de lo creado por la carga: la materia (y si
fue nueva o reutilizada), cuántos temas, notas y tarjetas se crearon, y, cuando el
archivo se rechaza, el motivo. El resumen SHALL permitir a la UI mostrar qué entró
o por qué no entró nada.

#### Scenario: Carga exitosa

- **WHEN** un archivo válido de Estudio se carga correctamente
- **THEN** el resumen reporta la materia y los conteos de temas, notas y tarjetas
  creados

#### Scenario: Carga rechazada

- **WHEN** un archivo se rechaza (frontmatter inválido o no parseable)
- **THEN** el resumen reporta el motivo del rechazo
- **AND** los conteos de creados son cero
