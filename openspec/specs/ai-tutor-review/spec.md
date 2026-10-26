# ai-tutor-review Specification

## Purpose

El lazo con la IA externa, con Claude como TUTOR y no como autor. Chunker arma lo que se copia: el recurso, las tarjetas con su marcador y un prompt de tutor. Las preguntas y respuestas siguen siendo del usuario, con sus palabras. También registra qué tarjetas piden revisión.

## Requirements

### Requirement: El prompt de tutor no escribe las tarjetas por el usuario

Todo prompt de "Revisar con IA" SHALL indicar a la IA su papel de tutor:

- validar cada tarjeta contra el recurso;
- si está bien, seguir sin aclarar de más;
- si está mal, explicar por qué y pedir al usuario que la reformule, hasta que quede bien;
- no reescribir la respuesta por su cuenta.

El prompt SHALL pedir que el resultado final se entregue en el formato del importador, con el marcador de cada tarjeta.

#### Scenario: El prompt describe el protocolo de tutor

- **WHEN** el usuario copia cualquier "Revisar con IA"
- **THEN** el texto copiado pide a la IA validar contra el recurso, explicar y pedir reformular, y no redactar las respuestas en lugar del usuario
- **AND** pide devolver las tarjetas finales en el formato `---`/`===` con su línea `^marcador`

### Requirement: Revisar con IA desde la nota

La nota SHALL ofrecer "Revisar con IA". La acción copia el Recurso de la nota, todas sus tarjetas con su marcador y el prompt de tutor de nota. Además del protocolo general, este prompt SHALL pedir sugerir las preguntas que faltan, de una en una y preguntando "¿estás de acuerdo?". El usuario las responde, y la IA cierra con un resumen que el usuario aprueba antes del texto final.

#### Scenario: Copiar la revisión de una nota

- **WHEN** el usuario pulsa "Revisar con IA" en una nota con Recurso y 4 tarjetas
- **THEN** el portapapeles recibe el Recurso, las 4 tarjetas, cada una con su `^marcador`, y el prompt de nota
- **AND** el prompt pide sugerir las preguntas faltantes de una en una, que responde el usuario

#### Scenario: Nota sin Recurso

- **WHEN** el usuario pulsa "Revisar con IA" en una nota sin Recurso
- **THEN** la UI avisa que sin Recurso la IA no puede validar contra la fuente y ofrece copiar igual

#### Scenario: Importar el resultado en la nota

- **WHEN** el usuario pega el resultado en "Actualizar preguntas" de esa nota
- **THEN** las tarjetas con marcador se actualizan y las nuevas se crean en esa nota

### Requirement: Marcar una tarjeta para revisar

En la práctica y en el repaso espaciado, el usuario SHALL poder marcar una tarjeta como "revisar". En el repaso la opción aparece después de revelar la respuesta y no cambia la calificación ni la agenda. La marca SHALL guardarse con su fecha y quedar abierta mientras la tarjeta no se edite después de marcarla. Editar la tarjeta la cierra, sin un botón de "resolver".

#### Scenario: Marcar en el repaso espaciado

- **WHEN** el usuario revela una tarjeta en el repaso, la califica "Bien" y la marca "revisar"
- **THEN** la tarjeta queda marcada para revisar
- **AND** su próxima fecha de repaso es la que corresponde a "Bien"

#### Scenario: Editar cierra la marca

- **WHEN** una tarjeta marcada para revisar se edita, a mano o por el importador
- **THEN** deja de estar marcada para revisar

#### Scenario: Desmarcar

- **WHEN** el usuario quita la marca de una tarjeta marcada
- **THEN** deja de estar marcada para revisar

### Requirement: Revisar con IA desde la práctica y el repaso

La práctica y el repaso espaciado SHALL ofrecer "Revisar con IA" sobre una selección de tarjetas. Al cerrar una práctica, la selección empieza con sus tarjetas falladas y las marcadas, y el usuario puede sumar o quitar. Se copian esas tarjetas con su marcador y SOLO los recursos de sus notas. El prompt pide aclarar y mejorar. Si la IA parte una tarjeta, la nueva SHALL venir como `^nueva-de <marcador>`. NO pide buscar preguntas faltantes.

#### Scenario: Selección inicial al cerrar la práctica

- **WHEN** una práctica de 10 tarjetas cierra con 3 falladas y 1 marcada para revisar
- **THEN** "Revisar con IA" ofrece esas 4 seleccionadas y permite sumar o quitar otras

#### Scenario: Solo los recursos de las notas implicadas

- **WHEN** las tarjetas seleccionadas vienen de 2 notas de una práctica que toca 5 notas
- **THEN** el texto copiado incluye solo los recursos de esas 2 notas

#### Scenario: El prompt de práctica no pide preguntas nuevas

- **WHEN** el usuario copia "Revisar con IA" desde la práctica
- **THEN** el prompt pide aclarar y mejorar las tarjetas, partirlas con `^nueva-de` si hace falta, y no pide sugerir preguntas faltantes

### Requirement: Autoreporte a las 3 fallas

Una tarjeta con 3 o más resultados "fallé" en la práctica, contados desde su última edición (o desde su creación si nunca se editó), SHALL aparecer en el panel de tarjetas reportadas con el motivo "falló 3 veces". Al editarla, el conteo vuelve a cero y sale del panel si no tiene otro reporte abierto.

#### Scenario: Tercera falla

- **WHEN** una tarjeta acumula su tercer "fallé" desde su última edición
- **THEN** aparece en el panel de reportadas con el motivo "falló 3 veces"

#### Scenario: Fallas anteriores a la edición no cuentan

- **WHEN** una tarjeta falló 3 veces, se editó, y después falló 1 vez
- **THEN** no aparece en el panel por fallas

### Requirement: El panel de reportadas ofrece revisar con IA

El panel de tarjetas reportadas SHALL ofrecer "Revisar con IA" sobre las tarjetas reportadas, con el prompt de práctica. Ya no hace falta una pantalla propia para partir una tarjeta.

#### Scenario: Revisar las reportadas

- **WHEN** el panel tiene 3 tarjetas reportadas y el usuario pulsa "Revisar con IA"
- **THEN** se copian las 3 tarjetas con su marcador, los recursos de sus notas y el prompt de práctica
