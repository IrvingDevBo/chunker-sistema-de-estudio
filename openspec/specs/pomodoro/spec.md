# pomodoro Specification

## Purpose

Define el ciclo de estudio de Chunker (foco, notas, descanso sin pantalla y cierre) y
qué pasa con su estado guardado en el navegador al volver a la página de estudio: se
restaura solo si es válido, y se descarta en otro caso, sin dejar la pantalla vacía.

## Requirements

### Requirement: Restaurar un ciclo guardado válido

Al entrar a la página de estudio, si el navegador tiene un ciclo guardado con la forma
actual y una fase reconocida, el sistema SHALL restaurar ese ciclo en la fase en la que
estaba, sin pedir configurarlo de nuevo.

#### Scenario: Ciclo de foco guardado con la forma actual

- **WHEN** el usuario entra a `/estudiar` y el estado guardado tiene `phase` igual a
  `foco` y los campos del ciclo con los nombres actuales
- **THEN** la página muestra la fase de foco de ese ciclo
- **AND** no muestra el formulario de setup

### Requirement: Descartar un estado guardado con forma no reconocida

Si el estado guardado no tiene la forma actual (fase desconocida, o nombres de campos de
una versión anterior) o no se puede leer, el sistema SHALL borrarlo y mostrar el
formulario de setup. El sistema NO SHALL migrar ese estado.

#### Scenario: Ciclo guardado con los nombres de una versión anterior

- **WHEN** el estado guardado usa nombres en español (por ejemplo `fase`,
  `subjectNombre`, `focoMin`) y no tiene `phase`
- **THEN** el sistema borra el estado guardado
- **AND** muestra el formulario de setup en `/estudiar`

#### Scenario: Estado guardado con una fase desconocida

- **WHEN** el estado guardado tiene `phase` con un valor que no es una fase del ciclo
- **THEN** el sistema borra el estado guardado
- **AND** muestra el formulario de setup en `/estudiar`

#### Scenario: Estado guardado que no es JSON válido

- **WHEN** el valor guardado no se puede leer como JSON
- **THEN** el sistema borra el estado guardado
- **AND** muestra el formulario de setup en `/estudiar`

### Requirement: La pantalla de estudio nunca queda vacía

Si la página de estudio no reconoce la fase del ciclo que tiene en memoria, el sistema
SHALL mostrar el formulario de setup en lugar de una pantalla sin contenido.

#### Scenario: Fase no reconocida en memoria

- **WHEN** la página de estudio tiene un ciclo en memoria cuya `phase` no corresponde a
  ninguna fase renderizable
- **THEN** la página muestra el formulario de setup
- **AND** no queda ningún contenedor vacío visible

### Requirement: La preferencia de modo guardada se valida al leerla

Al preparar un ciclo, el sistema SHALL usar la modalidad guardada del navegador solo si
es una modalidad conocida; si el valor guardado no es una modalidad conocida, SHALL caer
a la modalidad por defecto en lugar de usar el valor guardado tal cual.

#### Scenario: Preferencia de modo con un valor no reconocido

- **WHEN** la preferencia de modo guardada tiene un valor que no es una modalidad conocida
- **THEN** el formulario de preparación usa la modalidad por defecto
- **AND** no arrastra el valor no reconocido a la sesión que se crea

### Requirement: Un estado descartado no afecta la sesión del backend

Descartar el estado guardado en el navegador SHALL NOT modificar ni completar la sesión
registrada en el backend con ese ciclo.

#### Scenario: Descarte de un ciclo cuya sesión ya existe en el backend

- **WHEN** el sistema descarta un estado guardado que referencia una sesión en el backend
- **THEN** la sesión en el backend queda como estaba
- **AND** el sistema no envía ninguna petición de completar o cancelar esa sesión
