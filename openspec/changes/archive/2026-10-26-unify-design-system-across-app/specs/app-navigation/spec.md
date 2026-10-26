# Spec Delta — app-navigation

## MODIFIED Requirements

### Requirement: Sección activa visible

La barra SHALL indicar cuál es la sección en la que está el usuario, de forma perceptible sin depender solo del color: el ítem activo SHALL marcarse con una señal de **forma** (no solo de tono) y SHALL exponer su estado de forma accesible mediante `aria-current`. El indicador NO SHALL leerse como un botón flotante ni como un subrayado encerrado en un recuadro.

#### Scenario: Estar en la Biblioteca

- **WHEN** el usuario está en la Biblioteca
- **THEN** la entrada "Biblioteca" de la barra se muestra como activa

#### Scenario: Estar en una sección del menú "Más"

- **WHEN** el usuario está en una sección del menú "Más"
- **THEN** la barra indica que la sección activa está dentro de "Más"

#### Scenario: El estado activo no depende solo del color

- **WHEN** el usuario está en una sección de la barra
- **THEN** el ítem activo se distingue por algo más que el tono (una señal de forma y el peso del texto), de modo que se perciba sin necesidad de distinguir colores

## ADDED Requirements

### Requirement: El menú "Más" se lee con los colores del tema

El panel desplegable del menú "Más" SHALL usar los colores de superficie y de texto del tema activo, de modo que sus opciones sean legibles con contraste AA en modo claro y en modo oscuro. NO SHALL mostrarse como texto claro sobre un fondo claro.

#### Scenario: Abrir "Más" en modo claro

- **WHEN** el usuario abre el menú "Más" en modo claro
- **THEN** el panel se ve como una superficie clara con texto oscuro legible, no como texto blanco sobre fondo blanco

#### Scenario: Abrir "Más" en modo oscuro

- **WHEN** el usuario abre el menú "Más" en modo oscuro
- **THEN** el panel usa una superficie oscura con texto claro legible

### Requirement: Los ítems de la barra se alinean entre sí

Todos los ítems de la barra de navegación (los enlaces de sección y el botón "Más") SHALL compartir la misma línea base de texto, sin que ninguno quede más arriba o más abajo que los demás, pese a que unos sean enlaces y otro un botón.

#### Scenario: "Más" alineado con los enlaces

- **WHEN** se muestra la barra con las secciones y el botón "Más"
- **THEN** el texto de "Más" queda a la misma altura que el de "Biblioteca" y las demás secciones
