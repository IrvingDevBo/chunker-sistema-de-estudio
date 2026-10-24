# Spec Delta

## ADDED Requirements

### Requirement: Estado de cada tema al armar una ronda

Al elegir temas para una ronda de práctica, cada tema SHALL mostrar si está en práctica (y cuántas tarjetas tiene en práctica) o aprobado, para que el usuario sepa qué está practicando.

#### Scenario: Elegir entre temas aprobados y en práctica

- **WHEN** el usuario arma una ronda y hay un tema aprobado y otro con 2 tarjetas en práctica
- **THEN** el primero se muestra como aprobado y el segundo como "2 en práctica"

### Requirement: Aviso cuando la ronda pedida supera las tarjetas disponibles

Si el tamaño de ronda elegido es mayor que la cantidad de tarjetas disponibles en los temas elegidos, la pantalla SHALL avisar cuántas preguntas tendrá realmente la ronda antes de empezarla.

#### Scenario: Pedir 15 preguntas con 3 tarjetas

- **WHEN** el usuario elige un tema con 3 tarjetas y un tamaño de 15 preguntas
- **THEN** la pantalla avisa que la ronda tendrá 3 preguntas
