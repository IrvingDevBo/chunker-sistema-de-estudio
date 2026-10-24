# Spec Delta

## MODIFIED Requirements

### Requirement: Los menús de la barra se cierran sin elegir

El menú "Más" y el menú colapsado SHALL cerrarse al pulsar Escape o al hacer clic fuera de ellos. Al cerrarse con Escape, el foco SHALL volver al botón que los abrió, aunque el navegador no le haya dado el foco al hacer clic, como pasa en Safari.

#### Scenario: Cerrar "Más" con Escape

- **WHEN** el menú "Más" está abierto y el usuario pulsa Escape
- **THEN** el menú se cierra y el foco vuelve al botón "Más"

#### Scenario: Cerrar "Más" con clic fuera

- **WHEN** el menú "Más" está abierto y el usuario hace clic en otra parte de la página
- **THEN** el menú se cierra

#### Scenario: Escape cuando el clic no dio foco al botón

- **WHEN** el menú "Más" se abrió con un clic que no dejó el foco en el botón y el usuario pulsa Escape
- **THEN** el foco vuelve al botón "Más", no al cuerpo de la página
