# Spec Delta

## ADDED Requirements

### Requirement: El código se muestra tal como se escribió

Un bloque de código en el cuerpo de una nota SHALL mostrar cada carácter tal como se escribió: las secuencias de símbolos (por ejemplo `<=`, `!=`, `=>`, `->`) NO SHALL fusionarse en un símbolo tipográfico distinto. Copiar el bloque SHALL dar el mismo texto que se ve.

#### Scenario: Comparación menor o igual

- **WHEN** una nota contiene un bloque de código con `while (lo <= hi)`
- **THEN** el bloque muestra `<=` como dos caracteres y no como `≤`

### Requirement: Interlineado propio del código

Las líneas de un bloque de código SHALL mostrarse con un interlineado propio de código, independiente del tamaño de letra y del interlineado del texto de la nota que lo rodea, sin espacios en blanco adicionales entre líneas consecutivas.

#### Scenario: Bloque dentro de una nota con letra grande

- **WHEN** una nota cuyo texto usa letra grande contiene un bloque de código de 7 líneas
- **THEN** las 7 líneas se ven consecutivas, con el interlineado del código y sin un renglón vacío visual entre cada una
