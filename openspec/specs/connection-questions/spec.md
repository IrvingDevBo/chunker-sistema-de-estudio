# connection-questions Specification

## Purpose

Preguntas que conectan temas entre sí o los llevan a escenarios reales, creadas con la IA como tutor. Viven en un tema propio por materia, "Conexiones y escenarios", que Chunker crea y reconoce.

## Requirements

### Requirement: Crear preguntas de conexión al armar la práctica

Al armar la práctica SHALL estar disponible "Crear preguntas de conexión con IA". Con temas elegidos, copia el prompt de CONEXIÓN entre esos temas. Con la materia entera, copia el prompt de BÚSQUEDA PROFUNDA: escenarios reales con fuentes externas citadas. La búsqueda la hace la IA externa. Chunker solo arma el prompt.

#### Scenario: Conexión entre temas elegidos

- **WHEN** el usuario elige 2 temas y pulsa "Crear preguntas de conexión con IA"
- **THEN** se copia un prompt de conexión que nombra esos 2 temas

#### Scenario: Búsqueda profunda de la materia

- **WHEN** el usuario elige la materia entera y pulsa el botón
- **THEN** se copia un prompt de búsqueda profunda que pide escenarios reales y fuentes citadas

### Requirement: El usuario responde primero

Los prompts de conexión y de búsqueda profunda SHALL invertir el protocolo de tutor. La IA hace la pregunta, el usuario responde primero, y afinan juntos hasta que la respuesta sale bien. La tarjeta final guarda la respuesta del usuario, no una redactada por la IA.

#### Scenario: El prompt pide la respuesta del usuario

- **WHEN** el usuario copia un prompt de conexión
- **THEN** el prompt pide a la IA preguntar de a una, esperar la respuesta del usuario y ayudar a afinarla, sin dar la respuesta primero
- **AND** pide entregar al final `# título`, `## Fuentes` y las tarjetas en el formato del importador

### Requirement: Tema "Conexiones y escenarios" creado y reconocido por Chunker

Cada materia SHALL tener como máximo un tema "Conexiones y escenarios". Chunker lo crea la primera vez que hace falta y lo reconoce por una marca interna, no por su nombre. Si el usuario lo renombra, sigue siendo ese tema. Al abrirlo, la UI SHALL mostrar un texto que explica qué es y para qué sirve.

#### Scenario: Primera importación de conexión

- **WHEN** se importa la primera sesión de conexión de una materia que no tiene ese tema
- **THEN** Chunker crea el tema "Conexiones y escenarios" en esa materia

#### Scenario: Tema renombrado

- **WHEN** el usuario renombró el tema y luego importa otra sesión de conexión
- **THEN** la nota nueva va a ese mismo tema y no se crea otro

#### Scenario: Texto explicativo

- **WHEN** el usuario abre el tema "Conexiones y escenarios"
- **THEN** ve un texto que explica que reúne preguntas que conectan temas o los llevan a escenarios reales

### Requirement: Cada sesión de conexión crea una nota

Importar una sesión de conexión SHALL crear una nota nueva en el tema "Conexiones y escenarios": el `# título` del texto da el título de la nota y `## Fuentes` va a su Recurso. Las tarjetas se crean en esa nota, en práctica. En la búsqueda profunda las fuentes son obligatorias. Sin título, o sin fuentes en una búsqueda profunda, es un error y no se crea nada.

#### Scenario: Importar una sesión

- **WHEN** el usuario importa un texto con `# Caché y concurrencia`, una sección `## Fuentes` y 3 tarjetas
- **THEN** se crea la nota "Caché y concurrencia" con esas fuentes en su Recurso y sus 3 tarjetas en práctica

#### Scenario: Búsqueda profunda sin fuentes

- **WHEN** se importa una sesión de búsqueda profunda sin `## Fuentes`
- **THEN** la vista previa muestra un error y no se crea ni la nota ni las tarjetas

#### Scenario: Mejorar una conexión después

- **WHEN** el usuario abre una nota de conexión y usa "Revisar con IA"
- **THEN** funciona como en cualquier otra nota
