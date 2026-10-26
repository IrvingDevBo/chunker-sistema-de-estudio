# card-update-import Specification

## Purpose

Un solo importador, "Actualizar preguntas", para crear y actualizar tarjetas desde el texto que sale de la revisión con la IA. Reconoce cada tarjeta por su marcador, nunca duplica en silencio y guarda todo o nada después de una vista previa.

## Requirements

### Requirement: Formato de tarjetas con metadatos opcionales

El importador SHALL aceptar el formato de Bancos: las tarjetas se separan con una línea `===`, y dentro de cada una, una línea `---` separa pregunta, respuesta y metáfora opcional. Cada segmento puede tener varias líneas y bloques de código. La PRIMERA línea de una tarjeta MAY ser una línea de metadatos: `^<marcador>` o `^nueva-de <marcador>`, donde `<marcador>` son los 8 caracteres hex de la tarjeta.

#### Scenario: Tarjeta con marcador

- **WHEN** el texto contiene una tarjeta que empieza con `^abc12345` seguida de pregunta `---` respuesta
- **THEN** el importador la interpreta como la versión nueva de la tarjeta `abc12345`

#### Scenario: Respuesta multilínea con código

- **WHEN** la respuesta de una tarjeta tiene varias líneas y un bloque de código
- **THEN** la respuesta se guarda completa, con sus saltos de línea y el código intacto

#### Scenario: Tarjeta mal formada

- **WHEN** una tarjeta no tiene el separador `---` entre pregunta y respuesta, o tiene la pregunta o la respuesta vacía
- **THEN** la vista previa la señala como error con su número de tarjeta

### Requirement: Con marcador, actualiza buscando en toda la base

Una tarjeta con `^<marcador>` SHALL actualizar la tarjeta existente con ese marcador, esté en la nota que esté. La búsqueda NO se limita a la nota de origen. La tarjeta actualizada conserva su nota, su estado de aprobación y su agenda de repaso.

#### Scenario: Actualizar una tarjeta de otra nota

- **WHEN** se importa desde una práctica que mezcla dos notas y una tarjeta trae el marcador de una tarjeta de la segunda nota
- **THEN** se actualiza esa tarjeta en la segunda nota
- **AND** su agenda de repaso y su aprobación no cambian

#### Scenario: Tarjeta sin cambios

- **WHEN** una tarjeta con marcador trae exactamente la misma pregunta, respuesta y metáfora que la guardada
- **THEN** no se modifica y la vista previa la cuenta como "sin cambios"
- **AND** su fecha de última edición no cambia

### Requirement: Un marcador desconocido es un error, nunca un duplicado

Si una tarjeta trae un marcador que no existe en la base, el importador SHALL reportarlo como error. NO SHALL crear una tarjeta nueva en su lugar. Un mismo marcador repetido dos veces en el texto también SHALL ser un error.

#### Scenario: Marcador inexistente

- **WHEN** una tarjeta trae `^ffffffff` y no existe ninguna tarjeta con ese marcador
- **THEN** la vista previa muestra un error que nombra el marcador
- **AND** no se crea ninguna tarjeta

#### Scenario: Marcador repetido

- **WHEN** el texto trae dos tarjetas con `^abc12345`
- **THEN** la vista previa muestra un error por marcador repetido

### Requirement: Sin marcador, crea en la nota de destino

Una tarjeta sin línea de metadatos SHALL crearse como tarjeta nueva en la nota de destino del importador. Solo hay nota de destino cuando se importa desde una nota. Desde la práctica, el repaso o el panel de reportadas, una tarjeta sin metadatos SHALL ser un error. Toda tarjeta nueva nace en práctica, como cualquier tarjeta nueva.

#### Scenario: Crear desde la nota

- **WHEN** se importa desde una nota un texto con una tarjeta sin marcador
- **THEN** la tarjeta se crea en esa nota, en práctica

#### Scenario: Tarjeta sin destino desde la práctica

- **WHEN** se importa desde una práctica un texto con una tarjeta sin metadatos
- **THEN** la vista previa muestra un error que dice que la tarjeta no tiene nota de destino

### Requirement: Partir una tarjeta crea la nueva en la misma nota

Una tarjeta con `^nueva-de <marcador>` SHALL crearse como tarjeta nueva en la nota de la tarjeta indicada. Si ese marcador no existe, SHALL ser un error. No hacen falta marcadores de nota.

#### Scenario: Partir una tarjeta desde la práctica

- **WHEN** se importa desde una práctica una tarjeta `^nueva-de abc12345`
- **THEN** se crea una tarjeta nueva, en práctica, en la nota donde vive `abc12345`

#### Scenario: Partir de un marcador inexistente

- **WHEN** una tarjeta trae `^nueva-de ffffffff` y ese marcador no existe
- **THEN** la vista previa muestra un error que nombra el marcador

### Requirement: Vista previa y guardado todo o nada

Antes de guardar, el importador SHALL mostrar una vista previa con cuántas tarjetas se actualizan, se crean y quedan sin cambios, y la lista de errores. Con algún error, NO SHALL permitirse guardar. Al confirmar, los cambios SHALL aplicarse todos juntos o ninguno.

#### Scenario: Vista previa sin errores

- **WHEN** el usuario pega un texto válido con 2 tarjetas modificadas y 1 nueva
- **THEN** la vista previa dice "2 se actualizan, 1 se crea" y permite confirmar
- **AND** no se guarda nada hasta que el usuario confirma

#### Scenario: Un error bloquea todo el lote

- **WHEN** el texto tiene 5 tarjetas válidas y 1 con marcador desconocido
- **THEN** no se puede confirmar y no se guarda ninguna de las 6

#### Scenario: Falla al guardar

- **WHEN** el guardado falla a mitad del lote
- **THEN** ninguna tarjeta del lote queda creada ni modificada
