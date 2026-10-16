# subject-appearance Specification

## Purpose

Define cómo una materia expresa su identidad visual: un color propio elegido de una paleta segura para daltonismo, mostrado como filete y tinte, para distinguir materias de un vistazo sin romper el contraste ni confundirse con los estados.

## Requirements

### Requirement: Presets de color Okabe-Ito en el alta de materia

Al crear o editar una materia, el usuario SHALL elegir su color de un conjunto fijo de 7 presets (paleta Okabe-Ito, segura para daltonismo). El selector de color libre (cualquier hex) SHALL dejar de ofrecerse.

#### Scenario: Elegir el color de una materia

- **WHEN** el usuario crea una materia
- **THEN** SHALL poder elegir solo entre los 7 presets, no un color hexadecimal arbitrario

### Requirement: Identidad de materia como filete y tinte

El color de una materia SHALL mostrarse como filete lateral más un tinte suave de fondo en sus tarjetas, NO como un punto de 14px.

#### Scenario: Tarjeta de materia en el hub

- **WHEN** se muestra la tarjeta de una materia
- **THEN** su color SHALL aparecer como filete lateral con un tinte suave de fondo, no como un punto

### Requirement: Colores existentes mapeados al preset más cercano

Las materias con un color libre previo SHALL mostrarse con el preset Okabe-Ito más cercano a ese color, sin requerir migración de base de datos ni edición manual del usuario.

#### Scenario: Materia con un color viejo que no es preset

- **WHEN** se muestra una materia cuyo color guardado no coincide con ningún preset
- **THEN** SHALL pintarse con el preset Okabe-Ito más cercano a ese color
