# Spec Delta

## ADDED Requirements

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

## MODIFIED Requirements

### Requirement: Cierre guiado tras una ronda de práctica

En la pantalla final de una ronda, además de la exportación para evaluación que
ya existe, la UI SHALL mostrar la secuencia de pasos que cierran la ronda, con el
paso de calificar en repaso accionable (lleva a repaso acotado a los temas de la
ronda, mediante el filtro opcional `topics` de la cola de repaso) como acción
secundaria: la acción principal la fija la regla de la pantalla final. El paso NO
SHALL ser obligatorio. La ronda por sí sola no escribe en la agenda de repaso; la
señal deja claro que sin calificar en repaso ese trabajo no entra en la agenda.

#### Scenario: Secuencia de cierre visible al cerrar la ronda

- **WHEN** el usuario cierra una ronda
- **THEN** la pantalla muestra la secuencia de pasos con "calificar en repaso"
  como acción secundaria

#### Scenario: Calificar en repaso lleva a los temas de la ronda

- **WHEN** el usuario elige "calificar en repaso" desde la pantalla final de la ronda
- **THEN** llega a repaso acotado a los temas de esa ronda

#### Scenario: El cierre de ronda no obliga

- **WHEN** la pantalla final muestra la secuencia
- **THEN** el usuario puede salir sin calificar en repaso (la señal no bloquea)

#### Scenario: Mensaje de metodología en el cierre de ronda

- **WHEN** el usuario ve la pantalla final de una ronda
- **THEN** ve un mensaje breve y calmo: enfocar por tema tiene sentido mientras se está
  entendiendo; una vez sólido, la metodología sugiere repasar todo mezclado (repaso
  espaciado e intercalado)

#### Scenario: Opción de repasar todo sin filtro de tema

- **WHEN** el usuario ve la pantalla final de la ronda
- **THEN** junto a "calificar en repaso" hay una acción secundaria "Repasar todo"
  que lleva a repaso sin filtro de tema

#### Scenario: Filtro de repaso por tema

- **WHEN** se pide la cola de repaso con `topics` (ids de tema)
- **THEN** solo entran las vencidas de esos temas; combinado con `subjects` es la
  intersección; sin el parámetro el comportamiento no cambia; `topics` sin ningún id
  válido devuelve cola vacía
