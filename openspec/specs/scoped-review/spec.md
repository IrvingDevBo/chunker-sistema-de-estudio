# scoped-review Specification

## Purpose
Define cómo se acota la cola de repaso: la cola global barajada entre todas las
materias se preserva como vía por defecto (interleaving), y se agrega poder
limitarla a una o varias materias elegidas —siempre barajando entre ellas— y
guardar esa elección de materias como una mezcla reutilizable.

## Requirements

### Requirement: Cola global barajada por defecto

Sin materias especificadas, la cola de repaso SHALL seguir devolviendo todas las
tarjetas vencidas barajadas entre materias, con el mismo comportamiento previo a
este change. Esta es la vía recomendada (intercalado, LHTL ficha 7).

#### Scenario: Pedir la cola sin filtro

- **WHEN** se pide la cola de repaso sin especificar materias
- **THEN** la cola incluye tarjetas vencidas de todas las materias
- **AND** el orden está barajado entre materias (no agrupado por materia)

### Requirement: Filtrar la cola por materias

La cola de repaso SHALL aceptar una o varias materias y, cuando se especifican,
devolver únicamente tarjetas vencidas de esas materias. El resultado SHALL seguir
barajado entre las materias elegidas (no agrupado en bloques por materia), para
que elegir un subconjunto siga siendo intercalado y no práctica en bloque.

#### Scenario: Filtrar por una sola materia

- **WHEN** se pide la cola especificando una materia
- **THEN** la cola incluye solo tarjetas vencidas de esa materia

#### Scenario: Filtrar por varias materias

- **WHEN** se pide la cola especificando tres materias
- **THEN** la cola incluye tarjetas vencidas de esas tres materias
- **AND** el orden está barajado entre ellas, no agrupado por materia

#### Scenario: Materia sin vencidas dentro del filtro

- **WHEN** se filtra por materias y alguna de ellas no tiene tarjetas vencidas
- **THEN** la cola simplemente no incluye tarjetas de esa materia (sin error)

### Requirement: Conteo de repasos respeta el filtro

El conteo de repasos pendientes SHALL aceptar el mismo filtro de materias que la
cola y contar solo las tarjetas vencidas de las materias especificadas; sin
filtro, SHALL contar todas las vencidas como antes.

#### Scenario: Conteo filtrado

- **WHEN** se pide el conteo especificando dos materias
- **THEN** el número devuelto es la cantidad de tarjetas vencidas de esas dos
  materias, no de todas

### Requirement: Guardar una mezcla de materias

El sistema SHALL permitir guardar un conjunto de materias con un nombre como
"mezcla" reutilizable, para rearmar esa selección sin volver a elegir materia por
materia. La mezcla guarda la ELECCIÓN de materias, no el progreso de un repaso.

#### Scenario: Crear una mezcla

- **WHEN** el usuario guarda una mezcla llamada "Programación" con cuatro materias
- **THEN** la mezcla queda disponible para listarla y usarla después
- **AND** al usarla, la cola se filtra por esas cuatro materias

#### Scenario: El progreso no se guarda en la mezcla

- **WHEN** el usuario repasa parte de una cola filtrada por una mezcla y la deja
  a la mitad
- **THEN** las tarjetas no repasadas siguen vencidas y reaparecen al volver a
  pedir la cola (el "continuar" lo cubre el repaso espaciado, no la mezcla)

### Requirement: Administrar las mezclas guardadas

El sistema SHALL permitir listar las mezclas guardadas y borrar una mezcla. Borrar
una mezcla NO SHALL afectar las tarjetas, su agenda ni las materias que incluía.

#### Scenario: Listar mezclas

- **WHEN** el usuario pide sus mezclas guardadas
- **THEN** recibe cada mezcla con su nombre y las materias que incluye

#### Scenario: Borrar una mezcla

- **WHEN** el usuario borra una mezcla guardada
- **THEN** la mezcla deja de estar disponible
- **AND** las materias que incluía y sus tarjetas quedan intactas
