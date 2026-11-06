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

Junto a cada tarjeta, la selección SHALL mostrar su pregunta y sus estados: "en práctica" o "aprobada"; "fallada N veces" desde su última edición; "marcada para revisar"; "reportada". NO SHALL mostrar la respuesta.

#### Scenario: Estados visibles

- **WHEN** una tarjeta aprobada falló 2 veces desde su última edición y está marcada para revisar
- **THEN** la fila muestra "aprobada", "fallada 2 veces" y "marcada para revisar"

#### Scenario: La respuesta no se ve

- **WHEN** el usuario recorre la selección de tarjetas
- **THEN** ninguna fila muestra la respuesta de la tarjeta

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
