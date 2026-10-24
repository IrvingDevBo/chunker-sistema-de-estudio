## ADDED Requirements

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
