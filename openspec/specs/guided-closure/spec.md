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

### Requirement: Cierre guiado tras una ronda de práctica

En la pantalla de cierre de una ronda, además de la exportación para evaluación que
ya existe, la UI SHALL mostrar la secuencia de pasos que cierran la ronda, con el
paso final —calificar en repaso— destacado y accionable (lleva a repaso acotado a
los temas de la ronda, mediante el filtro opcional `topics` de la cola de repaso). El paso NO SHALL ser obligatorio. La ronda por sí sola no
escribe en la agenda de repaso; la señal deja claro que sin calificar en repaso ese
trabajo no entra en la agenda.

#### Scenario: Secuencia de cierre visible al cerrar la ronda

- **WHEN** el usuario cierra una ronda
- **THEN** la pantalla muestra la secuencia de cierre con "calificar en repaso"
  como paso final destacado

#### Scenario: Calificar en repaso lleva a los temas de la ronda

- **WHEN** el usuario elige "calificar en repaso" desde el cierre de la ronda
- **THEN** llega a repaso acotado a los temas de esa ronda

#### Scenario: El cierre de ronda no obliga

- **WHEN** la pantalla de cierre muestra la secuencia
- **THEN** el usuario puede salir sin calificar en repaso (la señal no bloquea)

#### Scenario: Mensaje de metodología en el cierre de ronda

- **WHEN** el usuario ve la pantalla de cierre de una ronda
- **THEN** ve un mensaje breve y calmo: enfocar por tema tiene sentido mientras se está
  entendiendo; una vez sólido, la metodología sugiere repasar todo mezclado (repaso
  espaciado e intercalado)

#### Scenario: Opción de repasar todo sin filtro de tema

- **WHEN** el usuario ve el cierre de la ronda
- **THEN** junto a la acción principal acotada hay una acción secundaria "Repasar todo"
  que lleva a repaso sin filtro de tema

#### Scenario: Filtro de repaso por tema

- **WHEN** se pide la cola de repaso con `topics` (ids de tema)
- **THEN** solo entran las vencidas de esos temas; combinado con `subjects` es la
  intersección; sin el parámetro el comportamiento no cambia; `topics` sin ningún id
  válido devuelve cola vacía
