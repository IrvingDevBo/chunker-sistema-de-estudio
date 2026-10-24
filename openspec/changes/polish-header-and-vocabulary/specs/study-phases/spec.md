## MODIFIED Requirements

### Requirement: Aviso cuando la ronda pedida supera las tarjetas disponibles

Si el tamaño de ronda elegido es mayor que la cantidad de tarjetas disponibles en los temas elegidos, la pantalla SHALL avisar cuántas preguntas tendrá realmente la ronda antes de empezarla, y el botón para empezarla SHALL indicar ese número real. El botón NO SHALL deshabilitarse por esa diferencia, porque una ronda más corta es válida.

#### Scenario: Pedir 15 preguntas con 3 tarjetas

- **WHEN** el usuario elige un tema con 3 tarjetas y un tamaño de 15 preguntas
- **THEN** la pantalla avisa que la ronda tendrá 3 preguntas

#### Scenario: El botón dice el tamaño real

- **WHEN** el usuario elige un tema con 3 tarjetas y un tamaño de 15 preguntas
- **THEN** el botón para empezar indica que la ronda tendrá 3 preguntas y sigue habilitado
