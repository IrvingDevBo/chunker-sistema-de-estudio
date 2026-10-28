# note-origin Specification

## Purpose
Una nota registra de qué pomodoro nació (o de ninguno) y muestra esa procedencia al verla, sin exponer estadísticas de tiempo.

## Requirements

### Requirement: Una nota registra el pomodoro en que nació

Una nota creada durante la fase de notas de un pomodoro SHALL quedar asociada a esa sesión de pomodoro. La asociación SHALL fijarse en el momento de crear la nota y no cambiar después, aunque la nota se edite más tarde. SHALL guardarse solo la referencia a la sesión; NO SHALL guardarse ninguna medida de tiempo (minutos de foco, de notas ni duración) por nota.

#### Scenario: Crear una nota dentro de un pomodoro

- **WHEN** el usuario escribe y guarda una nota en la fase de notas de un pomodoro en curso
- **THEN** la nota queda asociada a esa sesión de pomodoro

#### Scenario: Editar la nota no cambia su origen

- **WHEN** el usuario edita una nota que nació en un pomodoro
- **THEN** la nota sigue asociada a la misma sesión de pomodoro que al crearla

### Requirement: Una nota creada fuera de un pomodoro no registra origen

Una nota creada por cualquier vía distinta a la fase de notas de un pomodoro (a mano en la Biblioteca, importación de notas/tarjetas, carga en bloque de curso) SHALL quedar sin asociación a ninguna sesión. Las notas existentes anteriores a este cambio SHALL quedar también sin asociación, sin reconstruir su historial.

#### Scenario: Crear una nota a mano en la Biblioteca

- **WHEN** el usuario crea una nota nueva en una materia desde la Biblioteca, fuera de un pomodoro
- **THEN** la nota queda sin asociación a ninguna sesión de pomodoro

#### Scenario: Importar notas

- **WHEN** el usuario importa notas por carga de curso o importación de materia
- **THEN** las notas importadas quedan sin asociación a ninguna sesión de pomodoro

### Requirement: La nota muestra su origen al verla

Al ver una nota, el sistema SHALL mostrar su procedencia. Si la nota nació en un pomodoro, SHALL indicar que se creó en un pomodoro, con la fecha de la sesión y el tema estudiado. Si la nota no tiene asociación, SHALL indicar que se creó sin pomodoro. El origen NO SHALL exponer minutos ni estadísticas de tiempo.

#### Scenario: Ver una nota nacida en un pomodoro

- **WHEN** el usuario abre una nota asociada a una sesión de pomodoro
- **THEN** ve que se creó en un pomodoro, con la fecha de la sesión y el tema

#### Scenario: Ver una nota sin origen

- **WHEN** el usuario abre una nota sin asociación a ninguna sesión (creada a mano, importada o anterior al cambio)
- **THEN** ve que se creó sin pomodoro

#### Scenario: El origen no muestra tiempos

- **WHEN** el usuario ve el origen de cualquier nota
- **THEN** no aparece ningún dato de minutos ni duración de la sesión
