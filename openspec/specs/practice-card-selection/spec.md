# practice-card-selection Specification

## Purpose

Armar una práctica eligiendo tarjetas concretas (materia → nota → tarjeta), viendo el estado de cada una sin revelar la respuesta, y volver a practicar el mismo conjunto después de mejorarlo.

## Requirements

### Requirement: Elegir tarjeta por tarjeta

Practicar SHALL ofrecer, además de la forma actual (temas + tamaño), elegir las tarjetas una por una: materia, después nota, después tarjeta. Los atajos permitidos son "solo falladas", "toda la nota" y "limpiar". La ronda se arma con exactamente las tarjetas elegidas, aprobadas o no, y la práctica sigue sin tocar la agenda de repaso.

#### Scenario: Ronda con tarjetas elegidas

- **WHEN** el usuario elige 4 tarjetas de 2 notas distintas y empieza
- **THEN** la ronda tiene exactamente esas 4 tarjetas

#### Scenario: Atajo toda la nota

- **WHEN** el usuario pulsa "toda la nota" en una nota con 6 tarjetas
- **THEN** las 6 quedan elegidas

#### Scenario: Atajo solo falladas

- **WHEN** el usuario pulsa "solo falladas" en una nota
- **THEN** quedan elegidas solo las tarjetas de esa nota con fallas desde su última edición

#### Scenario: La forma por temas sigue igual

- **WHEN** el usuario arma la práctica por temas y tamaño
- **THEN** funciona igual que antes de este cambio

### Requirement: Estado de cada tarjeta al elegir

Junto a cada tarjeta, la selección SHALL mostrar su pregunta y sus estados: "en práctica" o "aprobada"; "fallada N veces" desde su última edición; "marcada para revisar"; "reportada"; y su nivel en el mapa de tarjetas. NO SHALL mostrar la respuesta. Las fallas cuentan los "fallé" de la práctica y los "Otra vez" del repaso.

#### Scenario: Estados visibles

- **WHEN** una tarjeta aprobada falló 2 veces desde su última edición y está marcada para revisar
- **THEN** la fila muestra "aprobada", "fallada 2 veces" y "marcada para revisar"

#### Scenario: La respuesta no se ve

- **WHEN** el usuario recorre la selección de tarjetas
- **THEN** ninguna fila muestra la respuesta de la tarjeta

#### Scenario: Las fallas del repaso se ven al elegir

- **WHEN** una tarjeta recibió "Otra vez" una vez en el repaso desde su última edición
- **THEN** la fila muestra "fallada 1 vez"

### Requirement: Practicar de nuevo tras actualizar

Al cerrar una práctica, la UI SHALL ofrecer "Practicar de nuevo" como acción del cierre, haya importado mejoras o no. Arma una ronda nueva con TODAS las tarjetas de esa práctica, barajadas, con las mejoradas (si las hay) entre las demás, y avisa "mejor tras un descanso o mañana". El aviso no bloquea.

#### Scenario: Ronda nueva con todas las tarjetas

- **WHEN** una práctica de 10 tarjetas tuvo 3 mejoradas y el usuario pulsa "Practicar de nuevo"
- **THEN** se crea una ronda con las 10 tarjetas en orden barajado
- **AND** se muestra el aviso "mejor tras un descanso o mañana"

#### Scenario: Tarjeta borrada desde entonces

- **WHEN** una de las tarjetas de la práctica original fue borrada
- **THEN** la ronda nueva incluye solo las que siguen existiendo

#### Scenario: Cierre sin revisar con IA

- **WHEN** el usuario cierra una práctica y no importa ninguna mejora
- **THEN** el cierre ya ofrece "Practicar de nuevo"

### Requirement: Nivel de cada tarjeta en el mapa

Cada tarjeta SHALL tener un nivel, el primero que aplique: "Toca repasar" (aprobada y vencida); "Fallada 3+", "Fallada 2" o "Fallada 1" (fallas desde la última edición); "La recuerdas" (3 o más aciertos desde la última edición en al menos 2 días distintos, el último hace más de 1 día y, si está en práctica, hace no más de 30 días); "Sin practicar" (sin intentos desde la última edición); "En camino" (el resto).

#### Scenario: Aciertos espaciados

- **WHEN** una tarjeta sin fallas acertó 3 veces en 2 días distintos y el último acierto fue hace 2 días
- **THEN** su nivel es "La recuerdas"

#### Scenario: Aciertos recientes no alcanzan

- **WHEN** una tarjeta acertó 3 veces y el último acierto fue hace 10 minutos
- **THEN** su nivel es "En camino"

#### Scenario: Nunca practicada

- **WHEN** una tarjeta no tiene intentos desde su última edición
- **THEN** su nivel es "Sin practicar", distinto de "En camino"

#### Scenario: Vencida en el repaso

- **WHEN** una tarjeta aprobada que era "La recuerdas" llega a su fecha de repaso
- **THEN** su nivel es "Toca repasar"

#### Scenario: Una falla quita el verde

- **WHEN** una tarjeta "La recuerdas" recibe un "fallé"
- **THEN** su nivel es "Fallada 1"

#### Scenario: Editar reinicia el nivel

- **WHEN** se edita una tarjeta "La recuerdas"
- **THEN** su nivel es "Sin practicar"

#### Scenario: En práctica, 30 días sin verla

- **WHEN** una tarjeta en práctica era "La recuerdas" y su último acierto fue hace 31 días
- **THEN** su nivel es "En camino"

### Requirement: El nivel se lee por forma y color

Cada nivel SHALL mostrarse con una marca de forma propia (`!!!`, `!!`, `!`, `?`, `.`, `+`, `~`) además de su color, de modo que se distinga sin ver colores. Solo "La recuerdas" usa verde. Ningún nivel SHALL llamarse "dominada" ni usar un ✓.

#### Scenario: Sin depender del color

- **WHEN** el usuario mira el mapa en escala de grises
- **THEN** distingue cada nivel por su marca

### Requirement: Vista por tema ordenada por fallas

La selección SHALL ofrecer ver todas las tarjetas de un tema juntas, ordenadas de más a menos falladas: primero "Fallada 3+", luego "Fallada 2", "Fallada 1", "Toca repasar", "Sin practicar", "En camino" y al final "La recuerdas". Cada grupo SHALL mostrar cuántas tarjetas tiene. El grupo "La recuerdas" empieza plegado y se puede elegir igual que los demás.

#### Scenario: Las falladas arriba

- **WHEN** el usuario abre la vista de un tema con tarjetas falladas y tarjetas "La recuerdas"
- **THEN** las falladas aparecen primero y "La recuerdas" al final, plegado

#### Scenario: Nada queda prohibido

- **WHEN** el usuario despliega "La recuerdas" y marca una tarjeta
- **THEN** la tarjeta entra en la ronda

### Requirement: Leyenda y consejo en el momento de elegir

La selección SHALL mostrar una leyenda breve de los niveles, siempre visible; una explicación de una frase de cada nivel al pasar el puntero o tocarlo; y un desplegable "¿Qué significan?" con el porqué y un enlace a la explicación en Metodología. Además SHALL mostrar un consejo breve: practicar es intentar recordar antes de ver, y conviene empezar por las falladas.

#### Scenario: Leyenda visible

- **WHEN** el usuario abre la selección de tarjetas
- **THEN** ve la leyenda de los niveles y el consejo de empezar por las falladas

#### Scenario: Explicación de un nivel

- **WHEN** el usuario pasa el puntero sobre la marca "La recuerdas"
- **THEN** ve una frase que explica cómo se gana y cuándo se pierde

#### Scenario: Estados de una tarjeta en Metodología

- **WHEN** el usuario sigue el enlace del desplegable "¿Qué significan?"
- **THEN** llega a la sección de Metodología que explica los niveles de una tarjeta
