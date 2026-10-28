# Spec Delta

## MODIFIED Requirements

### Requirement: Sección activa visible

La barra SHALL indicar cuál es la sección en la que está el usuario, de forma perceptible sin depender solo del color: el ítem activo SHALL marcarse con una señal de **forma** (no solo de tono) y SHALL exponer su estado de forma accesible mediante `aria-current`. El indicador NO SHALL leerse como un botón flotante ni como un subrayado encerrado en un recuadro. La señal de forma del ítem activo SHALL ser coherente entre los enlaces de primer nivel de la barra y las opciones del menú "Más"; el desplegable NO SHALL marcar su opción activa con un subrayado propio.

#### Scenario: Estar en la Biblioteca

- **WHEN** el usuario está en la Biblioteca
- **THEN** la entrada "Biblioteca" de la barra se muestra como activa

#### Scenario: Estar en una sección del menú "Más"

- **WHEN** el usuario está en una sección del menú "Más"
- **THEN** la barra indica que la sección activa está dentro de "Más"

#### Scenario: El estado activo no depende solo del color

- **WHEN** el usuario está en una sección de la barra
- **THEN** el ítem activo se distingue por algo más que el tono (una señal de forma y el peso del texto), de modo que se perciba sin necesidad de distinguir colores

#### Scenario: El indicador del menú "Más" es coherente con la barra

- **WHEN** el usuario está en una sección del menú "Más" y abre el desplegable
- **THEN** la opción activa usa la misma señal de forma que un enlace activo de primer nivel, no un subrayado encerrado en el desplegable
