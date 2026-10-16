# note-card-authoring Specification

## Purpose

Define cómo se crean las tarjetas de una nota con la nota como protagonista: ver su
texto completo, crear tarjetas una a una o pegando un lote que el usuario revisa
antes de guardar, ver el estado de cierre de la nota, y crear notas nuevas en una
materia sin pasar por un pomodoro (para quien estudió offline).

## Requirements

### Requirement: La nota es protagonista al crear sus tarjetas

Al entrar a crear las tarjetas de una nota, la UI SHALL presentar el texto completo
de la nota (con su formato) como el elemento protagonista, con la creación de
tarjetas como acción principal a su lado, y las tarjetas ya existentes de esa nota
como una lista calma de estado. La acción de copiar la nota (su markdown) SHALL
estar disponible pero subordinada a la creación de tarjetas.

#### Scenario: Ver la nota al crear tarjetas

- **WHEN** el usuario entra a crear las tarjetas de una nota
- **THEN** ve el texto completo de la nota como protagonista y la creación de
  tarjetas como acción principal

#### Scenario: Tarjetas existentes como estado calmo

- **WHEN** la nota ya tiene tarjetas
- **THEN** se listan de forma calma (estado), sin presentarse como un logro ni un
  contador destacado

### Requirement: Estado de cierre de la nota en etapas

La vista de autoría SHALL mostrar el estado de cierre de la nota como etapas
—estudiada, nota escrita, tarjetas pendientes o hechas—. El estado SHALL expresarse
como etapas de lo que falta cerrar, NO como una barra de progreso ni un porcentaje
de avance.

#### Scenario: Nota sin tarjetas

- **WHEN** una nota no tiene tarjetas
- **THEN** su estado muestra la etapa de tarjetas como pendiente

#### Scenario: El estado no es una barra de progreso

- **WHEN** se muestra el estado de cierre de la nota
- **THEN** se ve como etapas de cierre, no como barra de progreso ni porcentaje

### Requirement: Pegar un lote de tarjetas con revisión previa

La vista de autoría SHALL permitir pegar varias tarjetas de una sola vez en el
formato `pregunta :: respuesta`. Antes de guardarlas, la UI SHALL mostrar lo que se
va a crear para que el usuario lo revise, y SHALL crear las tarjetas solo tras su
confirmación. Las entradas que no cumplan el formato SHALL señalarse sin crear nada
inválido.

#### Scenario: Pegar y revisar antes de guardar

- **WHEN** el usuario pega varias líneas `pregunta :: respuesta`
- **THEN** la UI muestra las tarjetas que se van a crear para revisarlas
- **AND** no se crea ninguna hasta que el usuario confirma

#### Scenario: Línea con formato inválido

- **WHEN** una de las líneas pegadas no tiene el separador `::`
- **THEN** la UI la señala como inválida y no la crea

### Requirement: Crear una nota nueva en una materia

La UI SHALL permitir crear una nota nueva directamente en una materia/tema, sin
tener que pasar por un pomodoro. La nota creada así SHALL quedar disponible para
crear sus tarjetas igual que una nota escrita durante un pomodoro.

#### Scenario: Crear una nota fuera del pomodoro

- **WHEN** el usuario crea una nota nueva en un tema de una materia
- **THEN** la nota queda guardada en ese tema y lista para crear sus tarjetas

#### Scenario: Materia con notas importadas o manuales

- **WHEN** el usuario ya estudió offline y crea sus notas a mano en la materia
- **THEN** esas notas aparecen en la materia como cualquier otra, con su estado de
  cierre

### Requirement: Importar notas y tarjetas desde una materia

La página de una materia SHALL ofrecer "Importar notas y tarjetas", que carga un
archivo o texto en el formato de `FORMATO-CARGA-IA.md` (temas > notas > tarjetas
`pregunta :: respuesta`). Todo lo importado SHALL quedar asociado a LA MATERIA ACTUAL,
ignorando el nombre `materia:` del encabezado. La UI SHALL mostrar el resumen de
conteos (temas, notas, tarjetas) o, si el formato es inválido, el motivo del rechazo
sin crear nada.

#### Scenario: Todo queda en la materia actual

- **WHEN** el usuario importa desde una materia un archivo cuyo encabezado nombra otra materia
- **THEN** los temas, notas y tarjetas quedan en la materia actual
- **AND** no se crea ni se usa la materia nombrada en el archivo
- **AND** se muestra el resumen de conteos

#### Scenario: Formato inválido no crea nada

- **WHEN** el archivo importado tiene un formato inválido
- **THEN** la UI muestra el motivo del rechazo
- **AND** no se crea ningún tema, nota ni tarjeta
