# subject-study-overview Specification

## Purpose
Expone, por cada materia, el estado de estudio que el hub muestra en su tarjeta:
cuántos repasos tiene pendientes, cuándo toca el próximo, cuándo fue la última
actividad y qué tan urgente es repasarla. Es la fuente de datos "por materia" del
hub y prerrequisito del plan de repaso por materia (Fase 13).

## Requirements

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
POR TARJETA: cada tarjeta vencida se compara con SU propio umbral, el 30% de su
intervalo (piso de 1 día), y un grupo (tema) es vencido si alguna de sus tarjetas
supera su umbral o tiene señal de ilusión. El
colapso SHALL considerar TODOS los temas de la materia que tengan tarjetas: un
tema dominado aporta urgencia opcional y un tema no dominado sin atraso urgente
aporta urgencia aTiempo, de modo que la materia solo reporta "opcional" cuando
TODOS sus temas están dominados. La señal sirve como sugerencia de "qué materia
conviene repasar"; NO restringe qué materia puede elegir el usuario.

#### Scenario: Materia con un repaso muy atrasado

- **WHEN** el atraso de una tarjeta de un grupo supera el umbral proporcional a
  su propio intervalo
- **THEN** la materia reporta urgencia de repaso alta (vencida)

#### Scenario: Tarjeta de intervalo chico atrasada dentro de un grupo con intervalo grande

- **WHEN** un grupo tiene una tarjeta de intervalo 2 con 1 día de atraso y otra
  de intervalo 60 sin atraso relevante
- **THEN** el grupo reporta urgencia vencida, porque la tarjeta de intervalo 2
  superó su propio umbral
- **AND** la tarjeta de intervalo grande ya no tapa a la urgente

#### Scenario: Tarjeta de intervalo grande con atraso chico

- **WHEN** la única tarjeta vencida de un grupo tiene intervalo 60 y 5 días de
  atraso (umbral 18)
- **THEN** el grupo reporta urgencia normal (aTiempo)

#### Scenario: Materia al día

- **WHEN** una materia solo tiene tarjetas dentro de su ventana prevista (sin
  atraso que supere el umbral)
- **THEN** la materia reporta urgencia de repaso normal, no alta

#### Scenario: La urgencia no bloquea la elección

- **WHEN** una materia reporta urgencia baja u OnTime
- **THEN** el usuario igualmente puede pedir repasar esa materia (la señal es
  sugerencia, no restricción)

#### Scenario: Materia con un tema dominado vencido y otro tema no dominado sin vencidas

- **WHEN** una materia tiene un tema dominado con tarjetas vencidas y, además,
  otro tema NO dominado cuyas tarjetas no están vencidas
- **THEN** la materia reporta urgencia aTiempo (no opcional), porque el tema no
  dominado aporta aTiempo al colapso
- **AND** "opcional" a nivel materia solo aplica cuando TODOS los temas de la
  materia están dominados

#### Scenario: Tema sin ninguna tarjeta no afecta la urgencia

- **WHEN** una materia tiene un tema sin ninguna tarjeta de repaso
- **THEN** ese tema se ignora en el colapso de urgencia (no hay nada que repasar
  en él)

### Requirement: Último tema estudiado por materia

La materia SHALL exponer el nombre (y el identificador) del tema del pomodoro más
reciente registrado en ella —el mismo pomodoro que define la última actividad—.
Si la materia nunca tuvo un pomodoro, el último tema SHALL ser nulo. Este dato
permite sugerir "dónde lo dejó" el usuario; NO altera la agenda de repaso de
ninguna tarjeta ni obliga a elegir ese tema.

#### Scenario: Materia con pomodoros en distintos temas

- **WHEN** una materia tuvo su pomodoro más reciente en el tema "Hooks"
- **THEN** su último tema es "Hooks" (el tema de ese pomodoro más reciente)

#### Scenario: Materia sin pomodoros

- **WHEN** una materia nunca tuvo un pomodoro
- **THEN** su último tema es nulo (sin error)

#### Scenario: Coherencia con la última actividad

- **WHEN** se piden la última actividad y el último tema de una materia
- **THEN** ambos provienen del mismo pomodoro: el de `StartedAt` más reciente
