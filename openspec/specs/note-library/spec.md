# note-library Specification

## Purpose

Define cómo se exploran las notas y sus tarjetas en la Biblioteca: el contenido va primero, hay un punto de partida útil sin selección, se puede abarcar una materia completa y las respuestas no se exponen a la relectura pasiva.

## Requirements

### Requirement: Las notas son lo primero en la Biblioteca

Con una materia elegida, la Biblioteca SHALL mostrar la lista de notas antes que cualquier control de configuración. La configuración propia de la materia (tipo materia/proyecto y URL del curso) NO SHALL estar en la Biblioteca; vive en la página de la materia.

#### Scenario: Elegir una materia

- **WHEN** el usuario elige una materia en la Biblioteca
- **THEN** la lista de notas aparece antes que los controles de la materia o del tema

#### Scenario: La configuración de la materia no está en la Biblioteca

- **WHEN** el usuario tiene una materia elegida en la Biblioteca
- **THEN** no ve los controles de tipo materia/proyecto ni de URL del curso

### Requirement: Notas de toda la materia sin elegir tema

Con una materia elegida y sin tema elegido, la Biblioteca SHALL mostrar las notas de todos los temas de esa materia, indicando el tema de cada una. Elegir un tema SHALL acotar la lista a ese tema.

#### Scenario: Llegar desde la página de una materia

- **WHEN** el usuario abre la Biblioteca desde la página de una materia con dos temas que tienen notas
- **THEN** ve las notas de ambos temas, cada una con el nombre de su tema

#### Scenario: Acotar a un tema

- **WHEN** el usuario elige uno de los temas
- **THEN** la lista muestra solo las notas de ese tema

### Requirement: Estado vacío útil

Sin materia elegida, la Biblioteca SHALL ofrecer un punto de partida con contenido (las materias disponibles o las notas recientes) en lugar de mostrar solo los selectores vacíos.

#### Scenario: Entrar sin selección

- **WHEN** el usuario abre la Biblioteca sin materia elegida y existen materias con notas
- **THEN** ve materias o notas recientes a las que puede ir directamente

### Requirement: Respuestas de tarjetas ocultas por defecto

En la Biblioteca, las tarjetas de una nota SHALL mostrar la pregunta y ocultar la respuesta por defecto. La respuesta SHALL revelarse solo cuando el usuario lo pide para esa tarjeta, y junto a la opción de revelar SHALL invitarse a intentar recordarla primero. Una respuesta revelada SHALL poder volver a ocultarse. Editar una tarjeta SHALL mostrar su respuesta para poder modificarla. Esto evita la relectura pasiva de pregunta y respuesta (ilusión de competencia).

#### Scenario: Ver las tarjetas de una nota

- **WHEN** el usuario abre una nota con tarjetas en la Biblioteca
- **THEN** cada tarjeta muestra su pregunta y no su respuesta

#### Scenario: Invitación a recordar antes de revelar

- **WHEN** una tarjeta muestra la opción de revelar su respuesta
- **THEN** junto a ella se lee "Intenta recordarla primero"

#### Scenario: Revelar una respuesta

- **WHEN** el usuario pide ver la respuesta de una tarjeta
- **THEN** se muestra la respuesta de esa tarjeta y las demás siguen ocultas

#### Scenario: Volver a ocultar una respuesta

- **WHEN** el usuario reveló la respuesta de una tarjeta y pide ocultarla
- **THEN** la respuesta vuelve a ocultarse y reaparece la opción de revelarla

#### Scenario: Editar una tarjeta

- **WHEN** el usuario edita una tarjeta
- **THEN** ve y puede modificar su respuesta

### Requirement: Estimación del tema con etiqueta visible

Con un tema elegido, el campo de estimación de tiempo del tema (minutos que el usuario cree que tomará, usado por Métricas) SHALL tener una etiqueta visible que lo identifique aunque el campo tenga un valor.

#### Scenario: Tema con estimación cargada

- **WHEN** el usuario elige un tema que ya tiene una estimación de 50 minutos
- **THEN** el campo muestra 50 junto a una etiqueta visible que dice que es la estimación en minutos

### Requirement: Cantidades con singular y plural correctos

Las acciones y textos de la Biblioteca que incluyen una cantidad SHALL usar singular cuando la cantidad es 1 y plural en los demás casos.

#### Scenario: Copiar una sola nota

- **WHEN** el tema elegido tiene una sola nota
- **THEN** la acción de copiar dice "Copiar la nota" (o equivalente en singular), no "Copiar las 1 notas"
