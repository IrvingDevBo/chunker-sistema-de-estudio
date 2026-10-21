# note-rich-content Specification

## Purpose

Define cómo se presenta el contenido del cuerpo de una nota al leerla: los bloques de
código y los bloques Mermaid se muestran con formato legible (no en crudo), para que
las notas técnicas —con fragmentos de código y diagramas de flujo recreados de
memoria— se lean sin ruido de sintaxis.

## ADDED Requirements

### Requirement: Bloques de código con formato al leer la nota

Al mostrar el cuerpo de una nota, el sistema SHALL presentar cada bloque de código
cercado con ` ``` ` como un bloque de código con formato (monoespaciado, con
scroll horizontal cuando haga falta) y, si el bloque declara lenguaje, SHALL mostrar
una etiqueta con ese lenguaje. Los delimitadores ` ``` ` NO SHALL verse como texto.

#### Scenario: Bloque con lenguaje declarado

- **WHEN** el cuerpo de una nota contiene un bloque ` ```python … ``` `
- **THEN** se muestra en un cuadro de código monoespaciado con la etiqueta `python`
- **AND** los backticks de apertura y cierre no se ven como texto

#### Scenario: Bloque sin lenguaje

- **WHEN** el cuerpo contiene un bloque ` ``` ` sin lenguaje declarado
- **THEN** se muestra en el cuadro de código sin etiqueta de lenguaje

#### Scenario: Bloque sin cerrar no rompe el render

- **WHEN** el cuerpo contiene un ` ``` ` de apertura sin su cierre
- **THEN** el texto restante se muestra como texto normal y no se pierde contenido

### Requirement: Código en línea resaltado

Al mostrar el cuerpo de una nota, el sistema SHALL mostrar el texto entre backticks
simples (`` `code` ``) como código en línea resaltado, distinto de la prosa.

#### Scenario: Fragmento en línea entre backticks

- **WHEN** el cuerpo contiene un fragmento `` `useState` `` entre backticks simples
- **THEN** ese fragmento se muestra como código en línea, no con los backticks como
  texto

### Requirement: Un diagrama Mermaid se muestra como su código fuente

Un bloque ` ```mermaid ` en el cuerpo SHALL mostrarse como su código fuente dentro de
un bloque de código copiable, NO como un diagrama renderizado ni como una imagen. El
usuario dibuja el diagrama en una herramienta externa, pega el código en la nota, y lo
copia para verlo renderizado fuera de Chunker.

#### Scenario: Bloque mermaid se ve como código

- **WHEN** el cuerpo contiene un bloque ` ```mermaid … ``` `
- **THEN** se muestra el código fuente del diagrama en un bloque de código con la
  etiqueta `mermaid`
- **AND** no se renderiza ningún diagrama ni imagen dentro de la nota

#### Scenario: Botón copiar en cada bloque de código

- **WHEN** el cuerpo contiene un bloque de código (con o sin lenguaje, incluido `mermaid`)
- **THEN** el bloque muestra un botón "Copiar" que copia al portapapeles solo el contenido
  del bloque, sin los delimitadores ` ``` `
- **AND** tras copiar, el botón confirma el resultado (p. ej. "Copiado")
