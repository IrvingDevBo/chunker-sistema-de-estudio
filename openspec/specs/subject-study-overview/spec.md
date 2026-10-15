# subject-study-overview Specification

## Purpose
Expone, por cada materia, el estado de estudio que el hub muestra en su tarjeta:
cuántos repasos tiene pendientes, cuándo toca el próximo, cuándo fue la última
actividad y qué tan urgente es repasarla. Es la fuente de datos "por materia" del
hub y prerrequisito del plan de repaso por materia (Fase 13).

## Requirements

### Requirement: Repasos pendientes por materia

La materia SHALL exponer cuántas de sus tarjetas tienen repaso vencido (próximo
repaso en el momento actual o antes). El conteo cuenta solo tarjetas de esa
materia (vía nota → tema → materia).

#### Scenario: Materia con tarjetas vencidas

- **WHEN** se piden las materias y una materia tiene 3 tarjetas cuyo próximo
  repaso ya venció y 2 que vencen en el futuro
- **THEN** esa materia reporta 3 repasos pendientes

#### Scenario: Materia sin tarjetas vencidas

- **WHEN** una materia no tiene ninguna tarjeta con repaso vencido
- **THEN** esa materia reporta 0 repasos pendientes

### Requirement: Próximo repaso por materia

La materia SHALL exponer la fecha del próximo repaso más cercano entre sus
tarjetas (el menor próximo repaso). Si la materia no tiene tarjetas con agenda,
el próximo repaso SHALL ser nulo.

#### Scenario: Materia con tarjetas agendadas

- **WHEN** una materia tiene tarjetas que vencen en fechas distintas
- **THEN** su próximo repaso es la fecha más temprana entre esas tarjetas

#### Scenario: Materia sin tarjetas agendadas

- **WHEN** una materia no tiene ninguna tarjeta con agenda de repaso
- **THEN** su próximo repaso es nulo

### Requirement: Última actividad por materia

La materia SHALL exponer la fecha de inicio del pomodoro más reciente registrado
en ella. Si la materia nunca tuvo un pomodoro, la última actividad SHALL ser nula.
Este dato permite ordenar el hub por lo estudiado más recientemente; no altera la
agenda de repaso de ninguna tarjeta.

#### Scenario: Materia con pomodoros

- **WHEN** una materia tuvo pomodoros iniciados en distintas fechas
- **THEN** su última actividad es la fecha de inicio del pomodoro más reciente

#### Scenario: Materia sin pomodoros

- **WHEN** una materia nunca tuvo un pomodoro
- **THEN** su última actividad es nula

### Requirement: Urgencia de repaso por materia

La materia SHALL exponer una señal de urgencia de repaso coherente con la lógica
de sugerencias existente (urgencia proporcional al atraso respecto del intervalo
previsto, no un umbral fijo de días), colapsada a nivel materia. El criterio es
POR GRUPO (tema): el atraso considerado es el de la tarjeta más atrasada del
grupo, y el umbral es el 30% del intervalo MAYOR del grupo (piso de 1 día). La
señal sirve como sugerencia de "qué materia conviene repasar"; NO restringe qué
materia puede elegir el usuario.

#### Scenario: Materia con un repaso muy atrasado

- **WHEN** el atraso de la tarjeta más atrasada de un grupo supera el umbral
  proporcional al intervalo mayor de ese grupo
- **THEN** la materia reporta urgencia de repaso alta (vencida)

#### Scenario: Tarjeta de intervalo chico atrasada dentro de un grupo con intervalo grande

- **WHEN** un grupo tiene una tarjeta de intervalo chico con atraso mayor a su
  propio umbral, pero el atraso máximo del grupo no supera el umbral del
  intervalo mayor
- **THEN** el grupo reporta urgencia normal (no vencida)
- **AND** esta es una limitación conocida del criterio por grupo, documentada; no
  se corrige en este change (cambiarla afectaría las sugerencias del Puente y
  requiere negociar `CONTRATO-PUENTE.md`)

#### Scenario: Materia al día

- **WHEN** una materia solo tiene tarjetas dentro de su ventana prevista (sin
  atraso que supere el umbral)
- **THEN** la materia reporta urgencia de repaso normal, no alta

#### Scenario: La urgencia no bloquea la elección

- **WHEN** una materia reporta urgencia baja u OnTime
- **THEN** el usuario igualmente puede pedir repasar esa materia (la señal es
  sugerencia, no restricción)
