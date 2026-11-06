## ADDED Requirements

### Requirement: Las rutas renombradas redirigen a su destino actual

Las rutas que la app usó antes de renombrarse SHALL redirigir a la ruta que hoy cumple esa función, en lugar de caer en el tablero por la ruta comodín: `/repaso` lleva a `/mezclas` y `/rondas` lleva a `/practicar`. La redirección SHALL conservar los parámetros de consulta.

#### Scenario: Enlace viejo al repaso

- **WHEN** el usuario abre `/repaso`
- **THEN** la app muestra `/mezclas`, no el tablero

#### Scenario: Enlace viejo a las rondas con parámetros

- **WHEN** el usuario abre `/rondas?subject=abc`
- **THEN** la app muestra `/practicar?subject=abc`

#### Scenario: Una ruta desconocida sigue yendo al tablero

- **WHEN** el usuario abre una ruta que nunca existió
- **THEN** la app lo lleva al tablero
