# ui-language Specification

## Purpose

Define el tono y la redacción de los textos de la interfaz de Chunker: un español neutro y consistente, sin jerga interna, y con acciones que digan qué va a pasar.

## Requirements

### Requirement: Español neutro con "tú"

Todo texto visible de la interfaz SHALL estar en español neutro, tratando al usuario de "tú". La interfaz NO SHALL usar voseo ni regionalismos (por ejemplo "empezá", "elegí", "podés", "acá").

#### Scenario: Llamado a estudiar en el tablero

- **WHEN** el usuario ve el tablero sin una materia reciente
- **THEN** la acción principal invita a empezar con formas neutras (por ejemplo "Empieza a estudiar: elige una materia")

#### Scenario: Texto explicativo de una fase

- **WHEN** el usuario entra a Practicar o al repaso espaciado
- **THEN** el texto explicativo no contiene formas de voseo

### Requirement: Sin jerga interna en la interfaz

La interfaz NO SHALL mostrar referencias internas del proyecto o de su documentación, como números de ficha ("LHTL ficha 7"). Cuando un texto explica el porqué de una práctica, SHALL hacerlo con palabras comprensibles sin conocer esa documentación.

#### Scenario: Explicación del repaso mezclado

- **WHEN** el usuario lee por qué se recomienda repasar todo mezclado
- **THEN** la explicación no menciona números de ficha

### Requirement: Restricciones de formato explicadas

Cuando un campo tiene una restricción real de formato, la interfaz SHALL explicar la restricción y su motivo en lenguaje claro, en lugar de mostrar solo el símbolo prohibido. En particular, el campo de pregunta de una tarjeta SHALL indicar que no se usa `::` porque ese símbolo separa pregunta y respuesta al importar.

#### Scenario: Crear una tarjeta

- **WHEN** el usuario va a escribir la pregunta de una tarjeta nueva
- **THEN** la indicación del campo explica que `::` no se usa porque separa pregunta y respuesta

### Requirement: Acciones deshabilitadas que dicen qué falta

Un botón deshabilitado por falta de datos SHALL indicar qué falta para habilitarlo, en lugar de mostrar marcadores sin significado.

#### Scenario: Empezar una ronda sin temas

- **WHEN** el usuario está en Practicar sin ningún tema elegido
- **THEN** el botón para empezar la ronda indica que falta elegir al menos un tema
