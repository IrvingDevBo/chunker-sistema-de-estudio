# review-session Specification

## Purpose

Define cómo se maneja una sesión de repaso espaciado tarjeta por tarjeta: revelar y calificar con el teclado, ver el avance de la sesión y, solo en tarjetas nuevas, anticipar cuándo volverá la tarjeta según la calificación elegida.

## Requirements

### Requirement: Revelar la respuesta con el teclado

Durante el repaso, con la pregunta visible y la respuesta oculta, pulsar Espacio o Enter SHALL revelar la respuesta, igual que el botón "Mostrar respuesta".

#### Scenario: Revelar con Espacio

- **WHEN** se muestra la pregunta de una tarjeta y el usuario pulsa Espacio
- **THEN** se revela la respuesta

### Requirement: Calificar con el teclado

Con la respuesta revelada, las teclas 1, 2, 3 y 4 SHALL calificar la tarjeta como Otra vez, Difícil, Bien y Fácil respectivamente, con el mismo efecto que el botón correspondiente. Antes de revelar la respuesta, esas teclas NO SHALL calificar.

#### Scenario: Calificar Bien con la tecla 3

- **WHEN** la respuesta está revelada y el usuario pulsa 3
- **THEN** la tarjeta queda calificada como Bien

#### Scenario: Las teclas no califican antes de revelar

- **WHEN** la respuesta todavía no se reveló y el usuario pulsa 4
- **THEN** la tarjeta no se califica

### Requirement: Los atajos no interfieren con la escritura

Los atajos de teclado del repaso NO SHALL activarse mientras el foco está en un campo donde se puede escribir texto.

#### Scenario: Escribir en un campo durante el repaso

- **WHEN** el foco está en un campo de texto de la página de repaso y el usuario pulsa 1
- **THEN** se escribe el carácter y la tarjeta no se califica

### Requirement: Pista de los atajos

La pantalla de repaso SHALL mostrar de forma discreta qué teclas revelan y califican, junto a los controles correspondientes.

#### Scenario: Ver la pista al revelar

- **WHEN** el usuario revela la respuesta
- **THEN** cada botón de calificación indica su tecla

### Requirement: Progreso de la sesión dentro de la tarjeta

La tarjeta en repaso SHALL mostrar cuántas tarjetas lleva el usuario y cuántas tiene la sesión (por ejemplo "2 de 4"), visible junto a la tarjeta y no solo en la cabecera.

#### Scenario: Avanzar en la sesión

- **WHEN** el usuario califica la primera de 4 tarjetas
- **THEN** la siguiente tarjeta muestra "2 de 4"

### Requirement: Intervalo previsto solo en tarjetas nuevas

Al revelar la respuesta de una tarjeta nueva, cada botón de calificación SHALL mostrar cuándo volvería la tarjeta con esa calificación, calculado con la misma regla de agenda que se aplica al calificar. En tarjetas que no son nuevas, los botones NO SHALL mostrar el intervalo previsto. Una tarjeta es nueva mientras tiene menos de 3 repeticiones de repaso.

#### Scenario: Tarjeta nueva muestra el intervalo

- **WHEN** el usuario revela la respuesta de una tarjeta con 0 repeticiones de repaso
- **THEN** cada botón de calificación muestra cuándo volvería la tarjeta si se elige

#### Scenario: Tarjeta madura no muestra el intervalo

- **WHEN** el usuario revela la respuesta de una tarjeta con 3 o más repeticiones de repaso
- **THEN** los botones de calificación no muestran intervalo previsto

#### Scenario: El previsto coincide con lo que pasa al calificar

- **WHEN** una tarjeta nueva muestra que con "Bien" vuelve en N días y el usuario elige "Bien"
- **THEN** la tarjeta queda agendada para dentro de N días

### Requirement: Una tecla mantenida no repite el atajo

Los atajos de teclado del repaso SHALL actuar una sola vez por pulsación. La repetición automática que genera una tecla mantenida NO SHALL revelar ni calificar otra vez.

#### Scenario: Mantener pulsada la tecla 3

- **WHEN** la respuesta está revelada y el usuario mantiene pulsada la tecla 3
- **THEN** se califica una sola tarjeta como Bien y la siguiente no se califica sola

#### Scenario: Mantener pulsado Espacio

- **WHEN** la respuesta no está revelada y el usuario mantiene pulsado Espacio
- **THEN** la respuesta se revela una vez y ninguna tecla repetida la califica
