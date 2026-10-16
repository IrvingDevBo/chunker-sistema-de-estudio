# Spec Delta

## MODIFIED Requirements

### Requirement: Fondo derivado del acento con escalera de luz

El fondo SHALL llevar un tinte sutil del acento y SHALL mantener una escalera de luz creciente página → tarjeta/pantalla → caja interna, de modo que cada contenedor se distinga del que lo contiene.

#### Scenario: Las cajas no se funden con el fondo

- **WHEN** se muestra una tarjeta con una caja interna sobre el fondo de la página
- **THEN** la página, la tarjeta y la caja interna SHALL tener niveles de luz distintos y distinguibles entre sí

#### Scenario: El tinte se conserva en las superficies de modo claro

- **WHEN** la app se muestra en modo claro y se ven la página, la tarjeta y la caja interna
- **THEN** las tres superficies SHALL conservar un tinte perceptible del acento (no SHALL lavarse a blanco neutro) manteniendo igual la escalera de luz distinguible entre niveles
