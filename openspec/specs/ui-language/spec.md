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

### Requirement: Un nombre por concepto

Cada concepto de la interfaz SHALL tener un único nombre visible, y ese nombre NO SHALL usarse para otro concepto. Los valores guardados, las rutas, el JSON del puente y los literales de exportación conservan su nombre interno; solo cambia el texto visible.

#### Scenario: El registro de lo que se hizo

- **WHEN** el usuario termina un foco sin haber estudiado, o cierra un bloque de trabajo, o mira lo registrado en la Biblioteca
- **THEN** la interfaz lo llama "Registro" (por ejemplo "Guardar en el registro", "Registro (opcional)", "Registro de sesiones", "Exportar registro") y no muestra la palabra "bitácora"

#### Scenario: La lista de cosas por hacer de un tema

- **WHEN** el usuario ve la lista de cosas por hacer de un tema o de una tarea, con o sin elementos
- **THEN** la interfaz la llama "Pendientes" (por ejemplo "Pendientes de este tema", "sin pendientes abiertos") y no muestra "cabos sueltos"

#### Scenario: Las rutas no cambian

- **WHEN** la Biblioteca carga el registro de una materia
- **THEN** lo pide a la misma ruta de la API de siempre (`/subjects/{id}/bitacora`) aunque el texto visible diga "Registro"

### Requirement: La urgencia se nombra sin sonar a fracaso

La urgencia más alta de una sugerencia SHALL mostrarse como "atrasado", y en una sugerencia de repaso como "Repaso atrasado"; la interfaz NO SHALL mostrar la palabra "vencido". Una tarjeta cuya fecha de repaso ya llegó SHALL describirse como "para repasar hoy", no como "vencida".

#### Scenario: Sugerencia de repaso con urgencia alta

- **WHEN** el Puente muestra una sugerencia de repaso con urgencia `vencido`
- **THEN** su etiqueta dice "Repaso atrasado"

#### Scenario: Otra sugerencia con urgencia alta

- **WHEN** el Puente muestra una sugerencia de un pendiente con urgencia `vencido`
- **THEN** su etiqueta dice "atrasado", sin la palabra "repaso"

#### Scenario: Cola de repaso vacía

- **WHEN** el usuario abre el repaso espaciado sin tarjetas por repasar
- **THEN** el texto explica que ahí aparecerán las tarjetas nuevas y las que toque repasar hoy, sin decir "vencidas"

#### Scenario: El JSON del puente no cambia

- **WHEN** el planificador lee las sugerencias del puente
- **THEN** la urgencia sigue llegando como `vencido`, `aTiempo` u `opcional`
