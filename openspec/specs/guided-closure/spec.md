# guided-closure Specification

## Purpose

Define los pasos que CIERRAN cada ciclo de estudio: tras escribir una nota en un
pomodoro, convertirla en tarjetas; tras una ronda de práctica, calificar en repaso.
La app guía esos pasos en el momento en que son naturales, de forma prominente pero
sin obligar, para que la práctica de recuperación —el pago del método— ocurra en vez
de depender de que el usuario los recuerde.

## Requirements

### Requirement: Cierre guiado tras un pomodoro de estudio

Al terminar un pomodoro de estudio (no de trabajo), la pantalla de cierre SHALL
ofrecer una acción prominente para crear las tarjetas de la nota recién escrita, que
lleva directamente a esa nota. La acción SHALL ser la más destacada de la pantalla,
sin eliminar ni ocultar las otras opciones ("otro pomodoro", "terminar"). El paso NO
SHALL ser obligatorio: el usuario puede continuar o cerrar sin crear las tarjetas.

#### Scenario: Ofrecer crear tarjetas al terminar

- **WHEN** termina un pomodoro de estudio que dejó una nota
- **THEN** la pantalla de cierre muestra, como acción prominente, "crear las
  tarjetas de esta nota"

#### Scenario: La acción de cierre no obliga

- **WHEN** la pantalla de cierre ofrece crear las tarjetas
- **THEN** también siguen disponibles "otro pomodoro" y "terminar", y el usuario
  puede elegirlas sin crear las tarjetas

#### Scenario: Lleva a la nota recién escrita

- **WHEN** el usuario elige crear las tarjetas desde la pantalla de cierre
- **THEN** llega a la nota de esa sesión, lista para crear sus tarjetas

### Requirement: Pantalla final común

Toda sesión (pomodoro, ronda de práctica y repaso) SHALL terminar en una pantalla final con la misma anatomía: arriba un título y un resumen de 1–2 líneas con números concretos; debajo UNA acción principal destacada; y más abajo, en tamaño menor, las acciones secundarias y "Volver al tablero". El término de la interfaz y de la documentación es "pantalla final"; "cierre" queda solo para el cierre de una sesión de Trabajo.

#### Scenario: Misma forma en las tres sesiones

- **WHEN** el usuario termina un pomodoro, una ronda y un repaso
- **THEN** las tres pantallas finales muestran resumen arriba, una sola acción destacada y las secundarias debajo

#### Scenario: Vocabulario

- **WHEN** el usuario termina una ronda
- **THEN** ningún texto visible llama "cierre" a esa pantalla

### Requirement: La acción principal de la pantalla final

En la pantalla final, si en la sesión hubo tarjetas falladas o marcadas, la acción principal SHALL ser revisarlas ("Revisar con IA"). Si no las hubo, SHALL ser la acción de la propia sesión cuando existe (crear las tarjetas de la nota en un pomodoro de estudio con nota) o, en otro caso, la acción principal que el tablero propondría en ese momento. Ninguna acción es obligatoria.

#### Scenario: Ronda con fallas

- **WHEN** una ronda de 15 tarjetas termina con 4 falladas
- **THEN** la acción principal es "Revisar con IA" sobre esas 4

#### Scenario: Ronda sin fallas

- **WHEN** una ronda termina sin fallas ni marcas y hay 12 repasos vencidos
- **THEN** la acción principal es repasar esas tarjetas

#### Scenario: Pomodoro con nota

- **WHEN** termina un pomodoro de estudio que dejó una nota
- **THEN** la acción principal es crear las tarjetas de esa nota

#### Scenario: No obliga

- **WHEN** la pantalla final muestra su acción principal
- **THEN** el usuario puede elegir cualquier acción secundaria o volver al tablero

### Requirement: Volver a la pantalla final tras crear tarjetas

Al elegir crear las tarjetas desde la pantalla final del pomodoro, la nota SHALL abrirse con un "Volver" que regresa a esa pantalla final.

#### Scenario: Crear y volver

- **WHEN** el usuario va a crear las tarjetas desde la pantalla final, guarda y pulsa "Volver"
- **THEN** regresa a la pantalla final del pomodoro

### Requirement: Pantalla final de una ronda de práctica

En la pantalla final de una ronda, además de la exportación para evaluación, la UI SHALL explicar que practicar no mueve el calendario del repaso y que aprobar el tema se hace desde su materia. NO SHALL ofrecer calificar en repaso las tarjetas recién practicadas (decisión 6 de `separar-practica-y-repaso-espaciado`). Las secundarias son "Practicar de nuevo" y "Repasar todo"; la principal la fija la regla de la pantalla final. Ninguna es obligatoria.

#### Scenario: La pantalla final explica el calendario

- **WHEN** el usuario cierra una ronda
- **THEN** ve que practicar no mueve el calendario del repaso y que aprobar el tema
  se hace desde su materia

#### Scenario: No se ofrece calificar lo recién practicado

- **WHEN** el usuario ve la pantalla final de una ronda
- **THEN** no hay ninguna acción para calificar en repaso las tarjetas de esa ronda

#### Scenario: La pantalla final no obliga

- **WHEN** la pantalla final muestra su acción principal
- **THEN** el usuario puede elegir "Practicar de nuevo", "Repasar todo" o volver al
  tablero sin aprobar nada

#### Scenario: Mensaje de metodología en la pantalla final de la ronda

- **WHEN** el usuario ve la pantalla final de una ronda
- **THEN** ve un mensaje breve y calmo: enfocar por tema tiene sentido mientras se está
  entendiendo; una vez sólido, la metodología sugiere repasar todo mezclado (repaso
  espaciado e intercalado)

#### Scenario: Opción de repasar todo sin filtro de tema

- **WHEN** el usuario ve la pantalla final de la ronda
- **THEN** hay una acción secundaria "Repasar todo" que lleva a repaso sin filtro de tema

#### Scenario: Filtro de repaso por tema

- **WHEN** se pide la cola de repaso con `topics` (ids de tema)
- **THEN** solo entran las vencidas de esos temas; combinado con `subjects` es la
  intersección; sin el parámetro el comportamiento no cambia; `topics` sin ningún id
  válido devuelve cola vacía
