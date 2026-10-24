# Spec Delta

## MODIFIED Requirements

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
