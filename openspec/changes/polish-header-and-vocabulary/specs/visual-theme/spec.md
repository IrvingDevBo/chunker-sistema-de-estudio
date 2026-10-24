## MODIFIED Requirements

### Requirement: Fondo derivado del acento con escalera de luz

El fondo SHALL llevar un tinte sutil del acento y SHALL mantener una escalera de luz creciente página → tarjeta/pantalla → caja interna, de modo que cada contenedor se distinga del que lo contiene. En modo claro, la tarjeta SHALL quedar claramente más luminosa que la página (sin lavarse a blanco neutro), para que la separación entre niveles sea evidente y no un matiz.

#### Scenario: Las cajas no se funden con el fondo

- **WHEN** se muestra una tarjeta con una caja interna sobre el fondo de la página
- **THEN** la página, la tarjeta y la caja interna SHALL tener niveles de luz distintos y distinguibles entre sí

#### Scenario: El tinte se conserva en las superficies de modo claro

- **WHEN** la app se muestra en modo claro y se ven la página, la tarjeta y la caja interna
- **THEN** las tres superficies SHALL conservar un tinte leve pero perceptible del acento (no SHALL lavarse a blanco neutro) manteniendo igual la escalera de luz distinguible entre niveles

#### Scenario: La tarjeta destaca sobre la página en modo claro

- **WHEN** la app se muestra en modo claro y una tarjeta está sobre el fondo de la página
- **THEN** la tarjeta SHALL ser notoriamente más luminosa que la página, de modo que su borde no sea lo único que la separa del fondo

## ADDED Requirements

### Requirement: Barra de navegación con color de marca neutro

La barra de navegación SHALL tener un fondo de marca oscuro ("pizarra", teal casi negro) igual en ambos temas, distinto del fondo de la página y de las tarjetas. Ese fondo NO SHALL ser el acento teal de la acción principal. Sus textos y controles SHALL usar tonos claros que cumplan contraste AA contra ese fondo.

#### Scenario: La barra se distingue en modo claro

- **WHEN** la app se muestra en modo claro
- **THEN** la barra SHALL verse oscura sobre la página clara, distinta de las tarjetas

#### Scenario: La barra es la misma en ambos temas

- **WHEN** el usuario alterna entre modo claro y oscuro
- **THEN** la barra SHALL conservar el mismo fondo pizarra

#### Scenario: La acción principal sigue siendo el único teal brillante

- **WHEN** el tablero muestra la barra y el botón "Continuar"
- **THEN** solo el botón SHALL llevar el acento teal; la barra NO SHALL usarlo de fondo

#### Scenario: Textos de la barra legibles

- **WHEN** se muestra la barra en cualquier tema
- **THEN** la marca, los enlaces, el saludo y los botones de la barra SHALL cumplir contraste AA contra el fondo pizarra

### Requirement: Sección activa visible sobre la barra de marca

El indicador de la sección activa de la barra SHALL usar un tono que alcance al menos 3:1 de contraste contra el fondo pizarra, en ambos temas.

#### Scenario: Subrayado de la sección activa

- **WHEN** el usuario está en la Biblioteca
- **THEN** el subrayado de "Biblioteca" en la barra alcanza al menos 3:1 contra el fondo de la barra
