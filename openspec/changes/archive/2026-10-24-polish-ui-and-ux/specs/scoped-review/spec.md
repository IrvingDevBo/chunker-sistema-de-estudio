# Spec Delta

## ADDED Requirements

### Requirement: El contador global del tablero coincide con la cola

El número de repasos pendientes que muestra el tablero (en sus estadísticas y en la acción de repasar todo) SHALL contar solo las tarjetas **aprobadas** y vencidas, con el mismo criterio que la cola de repaso sin filtro. Las tarjetas en práctica NO SHALL sumarse aunque su agenda esté vencida.

#### Scenario: Tarjeta en práctica con agenda vencida

- **WHEN** hay 4 tarjetas aprobadas vencidas y 1 tarjeta en práctica con agenda vencida
- **THEN** el tablero muestra 4 repasos pendientes
- **AND** la cola de repaso sin filtro entrega esas mismas 4 tarjetas

#### Scenario: Suma de las materias

- **WHEN** cada materia del tablero muestra sus tarjetas para repasar hoy
- **THEN** el total de repasos pendientes del tablero es igual a la suma de esas cantidades
