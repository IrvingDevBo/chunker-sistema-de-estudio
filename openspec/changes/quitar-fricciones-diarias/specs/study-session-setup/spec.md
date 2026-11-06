## ADDED Requirements

### Requirement: El formulario llega prellenado desde un enlace

`/estudiar` SHALL aceptar la materia (`subject`) y el tema (`topic`) por parámetros de consulta y mostrar el formulario con ambos ya elegidos. El pomodoro NO SHALL arrancar solo: el usuario sigue viendo el formulario (con los atajos de temas difíciles y, en Trabajo, el objetivo) y lo empieza a mano.

#### Scenario: Materia y tema por enlace

- **WHEN** el usuario abre `/estudiar?subject=<materia>&topic=<tema>`
- **THEN** el formulario muestra esa materia y ese tema elegidos
- **AND** el foco no ha empezado

#### Scenario: Tema que no pertenece a la materia

- **WHEN** el parámetro `topic` no corresponde a un tema de la materia indicada
- **THEN** el formulario deja la materia elegida y el tema sin elegir

#### Scenario: Hay un pomodoro pendiente

- **WHEN** el usuario abre `/estudiar` con parámetros pero tiene un pomodoro pendiente de cierre
- **THEN** ve primero la resolución del pendiente, no el formulario

### Requirement: El plan de hoy lleva a estudiar su tema

Cada ítem del plan de hoy anclado a un tema SHALL ofrecer un acceso "Estudiar" que abre `/estudiar` con su materia y su tema prellenados. El acceso existente a ese tema en la Biblioteca se conserva.

#### Scenario: Ítem del plan con tema

- **WHEN** el plan de hoy tiene un ítem anclado al tema "Árboles AVL"
- **THEN** el ítem ofrece "Estudiar", que abre el formulario con Árboles AVL y su materia elegidos

#### Scenario: Ítem sin tema

- **WHEN** un ítem del plan no está anclado a un tema
- **THEN** no ofrece el acceso "Estudiar"
