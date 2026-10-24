# date-display Specification

## Purpose

Define cómo se muestran las fechas y horas en la interfaz de Chunker: siempre en la hora local del usuario y con un único criterio, para que una nota, una tarjeta o un plan nunca aparezcan con un día corrido.

## Requirements

### Requirement: Fechas en hora local del usuario

Toda fecha u hora que la interfaz muestra SHALL corresponder a la hora local del usuario. Un instante registrado de noche NO SHALL mostrarse con la fecha del día siguiente por haberse guardado en UTC.

#### Scenario: Nota creada de noche

- **WHEN** el usuario, en una zona UTC-4, crea una nota el 23 de octubre a las 20:30 hora local
- **THEN** la Biblioteca muestra la nota con fecha 23 de octubre

#### Scenario: Tarjeta vencida hoy

- **WHEN** una tarjeta vence hoy en hora local
- **THEN** la lista de tarjetas muestra su próximo repaso con la fecha de hoy, no la de mañana

### Requirement: Instantes enviados con zona horaria explícita

Los instantes que la API entrega a la interfaz SHALL indicar explícitamente que están en UTC, de modo que cualquier cliente los convierta sin ambigüedad a su hora local. Los formatos de fecha del puente con el planificador NO SHALL cambiar.

#### Scenario: Leer un instante de la API

- **WHEN** la interfaz recibe la fecha de creación de una nota
- **THEN** el valor indica su zona UTC y se convierte a la hora local del usuario

#### Scenario: El puente no cambia

- **WHEN** el planificador consulta el puente después de este cambio
- **THEN** recibe las fechas con el mismo formato que antes

### Requirement: Un mismo día se muestra igual en todas las pantallas

Una misma fecha SHALL mostrarse con el mismo día en todas las pantallas donde aparece (tablero, detalle de materia, Biblioteca, repaso, planificación).

#### Scenario: Próximo repaso en el tablero y en la Biblioteca

- **WHEN** el próximo repaso de una materia es el 25 de octubre en hora local
- **THEN** el tablero, el detalle de la materia y la lista de tarjetas muestran 25 de octubre

### Requirement: Fecha legible al planificar

La pantalla de planificación SHALL mostrar el día que se está planificando en lenguaje natural (por ejemplo, "mañana, viernes 24 de octubre"), no en formato técnico AAAA-MM-DD.

#### Scenario: Planificar mañana

- **WHEN** el usuario abre Planificar el jueves 23 de octubre
- **THEN** ve que está planificando "mañana, viernes 24 de octubre"
