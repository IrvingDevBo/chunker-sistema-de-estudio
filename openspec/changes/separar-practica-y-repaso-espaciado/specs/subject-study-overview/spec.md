# subject-study-overview Specification (delta)

## MODIFIED Requirements

### Requirement: Repasos pendientes por materia

La materia SHALL exponer cuántas de sus tarjetas **aprobadas** tienen repaso
vencido (próximo repaso en el momento actual o antes). El conteo cuenta solo
tarjetas de esa materia (vía nota → tema → materia). Las tarjetas en práctica NO
SHALL contarse como repasos pendientes, porque todavía no están en la fase de
retención.

#### Scenario: Materia con tarjetas vencidas

- **WHEN** se piden las materias y una materia tiene 3 tarjetas aprobadas cuyo
  próximo repaso ya venció y 2 aprobadas que vencen en el futuro
- **THEN** esa materia reporta 3 repasos pendientes

#### Scenario: Materia sin tarjetas vencidas

- **WHEN** una materia no tiene ninguna tarjeta aprobada con repaso vencido
- **THEN** esa materia reporta 0 repasos pendientes

#### Scenario: Materia con todas sus tarjetas en práctica

- **WHEN** una materia tiene tarjetas vencidas pero todas están en práctica
- **THEN** esa materia reporta 0 repasos pendientes

### Requirement: Próximo repaso por materia

La materia SHALL exponer la fecha del próximo repaso más cercano entre sus
tarjetas **aprobadas** (el menor próximo repaso). Si la materia no tiene tarjetas
aprobadas con agenda, el próximo repaso SHALL ser nulo.

#### Scenario: Materia con tarjetas agendadas

- **WHEN** una materia tiene tarjetas aprobadas que vencen en fechas distintas
- **THEN** su próximo repaso es la fecha más temprana entre esas tarjetas

#### Scenario: Materia sin tarjetas agendadas

- **WHEN** una materia no tiene ninguna tarjeta aprobada con agenda de repaso
- **THEN** su próximo repaso es nulo

#### Scenario: El próximo repaso ignora las tarjetas en práctica

- **WHEN** una materia tiene una tarjeta en práctica que vence mañana y una tarjeta
  aprobada que vence en diez días
- **THEN** su próximo repaso es la fecha de la tarjeta aprobada
