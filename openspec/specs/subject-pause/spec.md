# subject-pause Specification

## Purpose

Pausar una materia a conciencia y volver a ella sin que el atraso se presente como deuda. Ciclo ACTIVA → EN PAUSA → REGRESO → ACTIVA. Pausar la app no pausa el olvido: lo que cambia es cómo se presenta el repaso, no las fechas SM-2.

## Requirements

### Requirement: Pausar una materia completa

El usuario SHALL poder pausar una materia completa desde su página; los temas sueltos no se pausan. Al pausar, la UI SHALL preguntar brevemente "¿por qué la pausas?" y ofrecer una fecha de fin opcional. Las dos respuestas son opcionales: la pausa nunca se bloquea. Pausar NO SHALL modificar ninguna fecha de repaso.

#### Scenario: Pausar con motivo y fecha de fin

- **WHEN** el usuario pausa "C#" con el motivo "priorizo el examen de SQL" y fin el 15 de noviembre
- **THEN** la materia queda en pausa con ese motivo y esa fecha
- **AND** las fechas de próximo repaso de sus tarjetas no cambian

#### Scenario: Pausar sin responder

- **WHEN** el usuario pausa una materia sin escribir motivo ni fecha
- **THEN** la materia queda en pausa igual

### Requirement: Una materia en pausa sale del repaso diario y del rojo

Mientras está en pausa, la materia NO SHALL aportar tarjetas a la cola global "Repasar hoy" ni a su contador, y NO SHALL mostrarse como atrasada en el tablero. Su tarjeta SHALL mostrar el chip "En pausa desde el {fecha}". El usuario SHALL poder repasarla igual desde su página: la pausa no bloquea.

#### Scenario: Cola global sin la materia en pausa

- **WHEN** "C#" está en pausa con 30 tarjetas vencidas
- **THEN** "Repasar hoy" y su contador no incluyen esas 30 tarjetas

#### Scenario: Chip de pausa

- **WHEN** el usuario ve el tablero con "C#" pausada el 1 de noviembre
- **THEN** la tarjeta de "C#" muestra "En pausa desde el 1 nov" y no aparece como atrasada

#### Scenario: Repasar a propósito una materia en pausa

- **WHEN** el usuario pide repasar "C#" desde su página mientras está en pausa
- **THEN** recibe sus tarjetas vencidas normalmente

### Requirement: Aviso para retomar

Si la pausa tiene fecha de fin, desde ese día el tablero SHALL preguntar "¿Retomas {materia}?", con las opciones de retomar o seguir en pausa. Chunker NO SHALL reanudar la materia solo. Si la pausa no tiene fecha y supera los 30 días, el tablero SHALL mostrar un aviso suave de que la pausa se alarga. Ningún aviso bloquea nada.

#### Scenario: Llega la fecha de fin

- **WHEN** hoy es la fecha de fin de la pausa de "C#"
- **THEN** el tablero pregunta "¿Retomas C#?" y la materia sigue en pausa hasta que el usuario elija

#### Scenario: Pausa larga sin fecha

- **WHEN** "C#" lleva 31 días en pausa sin fecha de fin
- **THEN** el tablero muestra un aviso suave de que la pausa lleva más de 30 días

### Requirement: Regreso escalonado con tope diario

Al retomar una materia con más tarjetas vencidas que el tope diario (20), la materia SHALL entrar en REGRESO. El sistema reparte las vencidas en días: ⌈vencidas / 20⌉. Lo muestra como plan, por ejemplo "Regreso de C#: 3 días, ~20 por día", no como deuda. Si al retomar las vencidas caben en el tope, la materia vuelve directo a ACTIVA.

#### Scenario: Retomar con 55 vencidas

- **WHEN** el usuario retoma "C#" con 55 tarjetas vencidas
- **THEN** la materia entra en regreso y la UI muestra "Regreso de C#: 3 días, ~20 por día"

#### Scenario: Retomar con pocas vencidas

- **WHEN** el usuario retoma una materia con 8 tarjetas vencidas
- **THEN** la materia queda activa, sin plan de regreso

### Requirement: En el regreso, las de más riesgo primero y el tope solo reparte

Durante el regreso, cada día la cola global SHALL incluir de esa materia hasta 20 tarjetas, menos las ya repasadas hoy. Van primero las de más riesgo, es decir, las de mayor atraso en proporción a su intervalo. Al terminar las del día, la UI SHALL ofrecer seguir con las de mañana. Cada día el plan se recalcula con lo que queda. La materia vuelve a ACTIVA el primer día en que sus vencidas caben en el tope.

#### Scenario: Cuota del día

- **WHEN** "C#" está en regreso con 55 vencidas y hoy no se repasó ninguna
- **THEN** la cola global incluye las 20 de "C#" con mayor atraso relativo a su intervalo

#### Scenario: Seguir con las de mañana

- **WHEN** el usuario termina las 20 del día y pulsa "seguir con las de mañana"
- **THEN** recibe las siguientes tarjetas vencidas de "C#" en el mismo orden de riesgo

#### Scenario: Fin del regreso

- **WHEN** al empezar un día "C#" tiene 15 tarjetas vencidas
- **THEN** la materia vuelve a activa y sus tarjetas entran a la cola sin tope

### Requirement: El puente no cambia con la pausa

La pausa y el regreso NO SHALL alterar lo que Chunker expone al planificador por el puente en este cambio. La regla del puente para materias en pausa queda pendiente para cuando exista el planificador.

#### Scenario: Sugerencias de una materia en pausa

- **WHEN** "C#" está en pausa y el planificador pide las sugerencias del día
- **THEN** recibe las mismas sugerencias que recibiría si "C#" estuviera activa
