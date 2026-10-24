## MODIFIED Requirements

### Requirement: Acento teal racionado a la acción principal

El acento SHALL ser teal (oscuro `#0d9488`, claro `#0f766e`). El acento **sólido** SHALL reservarse a la acción principal y a los enlaces. Los controles secundarios PUEDEN llevar un tinte diluido del acento (como máximo un 15 %) para mostrar que se pueden pulsar, pero NUNCA el acento sólido ni más peso visual que la acción principal. El acento NO SHALL usarse como decoración generalizada.

#### Scenario: Acción principal frente a controles secundarios

- **WHEN** una pantalla muestra una acción principal junto a controles secundarios
- **THEN** solo la acción principal y los enlaces SHALL llevar el acento teal sólido; los controles secundarios SHALL ser neutros o llevar como máximo un tinte diluido del acento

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

### Requirement: Tres niveles de botón reconocibles

Los botones SHALL distinguirse en tres niveles, en ambos temas. El primario (la acción principal) usa el acento sólido con relieve y SHALL tener el mayor peso visual. El secundario SHALL verse pulsable, con relieve y un tinte diluido del acento, y con menos peso que el primario. El terciario lleva solo borde.

#### Scenario: El primario destaca sobre el secundario

- **WHEN** el tablero muestra "Continuar" junto a "Videos"
- **THEN** "Continuar" tiene el acento sólido con relieve y "Videos" un tinte diluido, con menos peso visual

#### Scenario: El secundario se ve pulsable

- **WHEN** se muestra "Repasar hoy" en el panel lateral del tablero
- **THEN** tiene fondo con tinte, borde de al menos 3:1 contra la tarjeta y relieve, y no se ve como un recuadro plano

### Requirement: Los botones responden al puntero

Al pasar el puntero, un botón primario o secundario SHALL cambiar de forma perceptible en ambos temas. Al pulsarlo, SHALL dar la sensación de hundirse. Si el usuario pidió reducir el movimiento, esos cambios NO SHALL desplazar el botón.

#### Scenario: Hover visible en modo oscuro

- **WHEN** la app está en modo oscuro y el usuario pasa el puntero sobre un botón secundario
- **THEN** el botón se ilumina de forma perceptible y su texto sigue cumpliendo contraste AA

#### Scenario: Movimiento reducido

- **WHEN** el sistema pide reducir el movimiento y el usuario pasa el puntero sobre un botón
- **THEN** el botón cambia de color o de sombra, pero no se desplaza

### Requirement: La tarjeta de materia reacciona al puntero

La tarjeta de materia del tablero SHALL mostrar que se puede abrir: al pasar el puntero SHALL elevarse y su borde SHALL teñirse, sin perder el color de identidad de la materia. Su nombre NO SHALL quedar con una mancha oscura detrás al pasar el puntero.

#### Scenario: Pasar el puntero por una tarjeta

- **WHEN** el usuario pasa el puntero sobre la tarjeta de una materia
- **THEN** la tarjeta se eleva, su borde se tiñe y conserva el tinte de su materia

#### Scenario: El nombre sigue legible

- **WHEN** el usuario pasa el puntero sobre el nombre de una materia en su tarjeta
- **THEN** el nombre se subraya sobre el mismo fondo de la tarjeta, sin un fondo oscuro detrás
