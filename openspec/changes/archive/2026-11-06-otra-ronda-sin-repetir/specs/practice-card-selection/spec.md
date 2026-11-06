# Spec Delta

## ADDED Requirements

### Requirement: Otra ronda sin repetir tarjetas

Al cerrar una práctica armada por temas (no Turbo, no elegida tarjeta por tarjeta), la pantalla final SHALL ofrecer como acción secundaria "Otra ronda · N sin ver", donde N son las tarjetas de esos temas aún no vistas en la cadena de rondas de esta visita. Crea una ronda con los mismos temas y tamaño que excluye todas las tarjetas ya vistas en la cadena.

#### Scenario: La segunda ronda no repite tarjetas

- **WHEN** un tema tiene 30 tarjetas, el usuario cierra una ronda de 15 y pulsa "Otra ronda · 15 sin ver"
- **THEN** se crea una ronda de 15 tarjetas de ese tema
- **AND** ninguna de ellas estaba en la primera ronda

#### Scenario: La cadena excluye todas las rondas anteriores

- **WHEN** el usuario encadena tres rondas con "Otra ronda"
- **THEN** la tercera no incluye tarjetas de la primera ni de la segunda

#### Scenario: No aparece en Turbo ni en selección de tarjetas

- **WHEN** el usuario cierra una ronda Turbo o una armada eligiendo tarjetas
- **THEN** la pantalla final no ofrece "Otra ronda"

#### Scenario: La cadena no sobrevive a la visita

- **WHEN** el usuario sale de la página de práctica y vuelve a armar una ronda con los mismos temas
- **THEN** la ronda se arma como siempre, sin excluir tarjetas
- **AND** los temas no vienen preseleccionados

### Requirement: Ronda corta cuando quedan pocas sin ver

Si quedan menos tarjetas sin ver que el tamaño de la ronda, "Otra ronda" SHALL crear una ronda solo con las que quedan, sin completar con tarjetas ya vistas, y avisar cuántas quedaban.

#### Scenario: Quedan 5 de 15

- **WHEN** un tema tiene 20 tarjetas, ya se vieron 15 y el usuario pulsa "Otra ronda · 5 sin ver"
- **THEN** se crea una ronda con esas 5 tarjetas
- **AND** se muestra el aviso "Quedan 5 sin ver"

### Requirement: Fin de la cadena

Cuando ya no quedan tarjetas sin ver en los temas de la cadena, la pantalla final SHALL ocultar "Otra ronda" y mostrar "Ya recorriste todas las tarjetas de estos temas".

#### Scenario: Se recorrieron todas

- **WHEN** el usuario cierra la ronda que incluía las últimas tarjetas sin ver
- **THEN** la pantalla final no ofrece "Otra ronda"
- **AND** muestra "Ya recorriste todas las tarjetas de estos temas"

### Requirement: Excluir tarjetas al crear una ronda por temas

Crear una ronda por temas SHALL aceptar opcionalmente una lista de tarjetas a excluir. Las excluidas no entran en la ronda; el resto se elige con el mismo criterio de siempre. Sin la lista, el comportamiento no cambia. Si al excluir no queda ninguna tarjeta, la creación SHALL fallar con un conflicto que lo diga.

#### Scenario: Excluir respeta el orden de siempre

- **WHEN** se crea una ronda por temas de tamaño 10 excluyendo las 10 primeras de la cola
- **THEN** la ronda trae las 10 siguientes, en el mismo orden de prioridad que se usa sin exclusión

#### Scenario: Sin lista, nada cambia

- **WHEN** se crea una ronda por temas sin lista de exclusión
- **THEN** la ronda es idéntica a la que se crearía hoy

#### Scenario: No queda ninguna

- **WHEN** se excluyen todas las tarjetas de los temas pedidos
- **THEN** la creación responde con un conflicto "Ya recorriste todas las tarjetas de estos temas"
- **AND** no se crea ninguna ronda
