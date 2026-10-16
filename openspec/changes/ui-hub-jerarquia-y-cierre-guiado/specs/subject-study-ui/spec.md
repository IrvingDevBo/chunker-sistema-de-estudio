# Spec Delta

## ADDED Requirements

### Requirement: La acción de estudio domina el hub por jerarquía

El hub SHALL presentar la acción de estudio (empezar/continuar) como el elemento
visualmente dominante: el de mayor tamaño y en la posición de lectura primaria.
Las estadísticas informativas (racha, pomodoros del día, totales) SHALL mostrarse
de forma subordinada —tipografía chica y atenuada— y NUNCA con más peso visual que
la acción de estudio. El hub NO SHALL mostrar las estadísticas como cifras
destacadas que compitan con la acción.

#### Scenario: La acción pesa más que las cifras

- **WHEN** el hub muestra a la vez la acción de estudio y las estadísticas
- **THEN** la acción de estudio es el elemento de mayor peso visual (tamaño y
  posición) y las estadísticas quedan subordinadas, atenuadas

#### Scenario: Las estadísticas no gritan

- **WHEN** el hub muestra racha o pomodoros del día
- **THEN** se presentan en tipografía chica y atenuada, no como el texto más
  grande de la pantalla

### Requirement: El alta de materia no ocupa espacio primario

El formulario de alta de materia SHALL estar colapsado por defecto tras un control
"+ Nueva materia", y SHALL expandirse solo cuando el usuario lo pide. Colapsado, no
SHALL ocupar la columna/posición primaria del hub.

#### Scenario: Alta de materia colapsada por defecto

- **WHEN** el usuario entra al hub
- **THEN** ve un control "+ Nueva materia" en vez del formulario completo

#### Scenario: Expandir el alta de materia

- **WHEN** el usuario activa "+ Nueva materia"
- **THEN** el formulario de alta se despliega para completarlo

### Requirement: Tarjeta de materia calma con estado quieto

La tarjeta de materia en el hub SHALL mostrar, siempre visibles, solo: el nombre
con su color de identidad, la acción "Empezar", y un estado QUIETO. El estado
quieto SHALL incluir un indicio de cierre pendiente ("N sin tarjetas") ÚNICAMENTE
cuando la materia tiene notas sin tarjetas, y el estado de repaso del día cuando lo
hay. La acción "Eliminar" NO SHALL estar en la tarjeta. El cuerpo de la tarjeta
SHALL abrir el detalle informativo de la materia; la acción "Empezar" SHALL
ejecutarse sin abrir ese detalle.

#### Scenario: Materia sin cierre pendiente

- **WHEN** una materia no tiene notas sin tarjetas
- **THEN** su tarjeta no muestra el indicio "sin tarjetas" (queda calma)

#### Scenario: Materia con cierre pendiente

- **WHEN** una materia tiene notas sin tarjetas
- **THEN** su tarjeta muestra un indicio quieto "N sin tarjetas"

#### Scenario: Eliminar no está en la tarjeta

- **WHEN** se muestra la tarjeta de una materia en el hub
- **THEN** no hay una acción "Eliminar" en la tarjeta

#### Scenario: Abrir el detalle vs. empezar

- **WHEN** el usuario toca el cuerpo de la tarjeta
- **THEN** se abre el detalle informativo de la materia
- **WHEN** el usuario toca "Empezar" en esa tarjeta
- **THEN** inicia el estudio de esa materia sin abrir el detalle

### Requirement: Detalle informativo de materia como mirador

El hub SHALL ofrecer un detalle informativo de la materia (solo lectura) que se
abre desde la tarjeta y se cierra al interactuar fuera de él, SIN reemplazar la
página de la materia (que conserva accesos y creación). El detalle SHALL resaltar
lo necesario para retomar —próximo repaso o repasos vencidos, notas sin tarjetas de
la materia, última vez estudiada y último tema— y SHALL mostrar el desglose por
tema (notas y cuántas sin cerrar) y el contexto informativo (pomodoros, bloques,
videos) de forma calma. El detalle NO SHALL ofrecer los accesos accionables de la
materia (repasar, rondas, bancos, biblioteca, métricas); SHALL ofrecer una única
puerta de navegación "Entrar a la materia". El detalle NO SHALL mostrar barras de
progreso ni porcentajes de avance.

#### Scenario: Abrir y cerrar el detalle

- **WHEN** el usuario abre el detalle de una materia y luego interactúa fuera de él
- **THEN** el detalle se cierra y el hub queda como estaba

#### Scenario: El detalle resalta lo de retomar

- **WHEN** una materia tiene repasos pendientes y notas sin tarjetas
- **THEN** el detalle los muestra resaltados como lo prioritario para retomar

#### Scenario: El detalle no tiene los accesos de la materia

- **WHEN** se muestra el detalle informativo
- **THEN** no incluye los accesos accionables (repasar/rondas/bancos/biblioteca/
  métricas); solo una puerta "Entrar a la materia"

#### Scenario: El detalle no es un panel de logros

- **WHEN** se muestra el detalle informativo
- **THEN** no muestra barras de progreso ni porcentaje de avance

### Requirement: Puerta canónica para empezar a estudiar

El hub SHALL ofrecer una única acción primaria para retomar el estudio: cuando hay
una materia estudiada recientemente, "Continuar" con esa materia; cuando no, una
acción de empezar que invita a elegir materia. Las acciones de empezar que existen
en otros lugares (la tarjeta de cada materia, la página de la materia) SHALL tener
etiquetas que indiquen su destino, de modo que no haya dos acciones con la misma
etiqueta y distinto comportamiento.

#### Scenario: Continuar la última materia

- **WHEN** existe una materia con actividad reciente
- **THEN** la acción primaria del hub es "Continuar" con esa materia

#### Scenario: Sin nada que continuar

- **WHEN** no hay ninguna materia con actividad reciente
- **THEN** la acción primaria del hub invita a empezar eligiendo una materia

#### Scenario: Etiquetas sin ambigüedad

- **WHEN** el hub muestra su acción primaria y una tarjeta muestra su "Empezar"
- **THEN** sus etiquetas dejan claro el destino de cada una (no son idénticas con
  comportamiento distinto)
