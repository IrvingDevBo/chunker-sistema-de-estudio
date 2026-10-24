## MODIFIED Requirements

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
