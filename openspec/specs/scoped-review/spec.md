# scoped-review Specification

## Purpose
Define cómo se acota la cola de repaso: la cola global barajada entre todas las
materias se preserva como vía por defecto (interleaving), y se agrega poder
limitarla a una o varias materias elegidas —siempre barajando entre ellas— y
guardar esa elección de materias como una mezcla reutilizable.

## Requirements

### Requirement: Cola global barajada por defecto

Sin materias especificadas, la cola de repaso SHALL devolver todas las tarjetas
**aprobadas** que estén vencidas, barajadas entre materias. Esta es la vía
recomendada (intercalado, LHTL ficha 7). Las tarjetas que siguen en práctica NO
SHALL aparecer en la cola, porque su fase es la práctica y no la retención.

#### Scenario: Pedir la cola sin filtro

- **WHEN** se pide la cola de repaso sin especificar materias
- **THEN** la cola incluye las tarjetas aprobadas y vencidas de todas las materias
- **AND** el orden está barajado entre materias (no agrupado por materia)

#### Scenario: Tarjeta en práctica excluida de la cola

- **WHEN** una tarjeta en práctica tiene su próximo repaso ya vencido
- **THEN** esa tarjeta no aparece en la cola de repaso

#### Scenario: Tema recién aprobado entra a la cola

- **WHEN** se aprueba un tema y alguna de sus tarjetas queda vencida
- **THEN** esas tarjetas aparecen en la cola de repaso

### Requirement: Filtrar la cola por materias

La cola de repaso SHALL aceptar una o varias materias y, cuando se especifican,
devolver únicamente tarjetas **aprobadas** y vencidas de esas materias. El
resultado SHALL seguir barajado entre las materias elegidas (no agrupado en
bloques por materia), para que elegir un subconjunto siga siendo intercalado y no
práctica en bloque.

#### Scenario: Filtrar por una sola materia

- **WHEN** se pide la cola especificando una materia
- **THEN** la cola incluye solo tarjetas aprobadas y vencidas de esa materia

#### Scenario: Filtrar por varias materias

- **WHEN** se pide la cola especificando tres materias
- **THEN** la cola incluye tarjetas aprobadas y vencidas de esas tres materias
- **AND** el orden está barajado entre ellas, no agrupado por materia

#### Scenario: Materia sin vencidas dentro del filtro

- **WHEN** se filtra por materias y alguna de ellas no tiene tarjetas aprobadas y
  vencidas
- **THEN** la cola simplemente no incluye tarjetas de esa materia (sin error)

#### Scenario: Materia con todas sus tarjetas en práctica

- **WHEN** se filtra por una materia cuyas tarjetas están todas en práctica
- **THEN** la cola no incluye tarjetas de esa materia (sin error)

### Requirement: Conteo de repasos respeta el filtro

El conteo de repasos pendientes SHALL aceptar el mismo filtro de materias que la
cola y contar solo las tarjetas **aprobadas** y vencidas de las materias
especificadas; sin filtro, SHALL contar todas las aprobadas y vencidas. El conteo
y la cola SHALL coincidir siempre: lo que se cuenta es lo que se entrega.

#### Scenario: Conteo filtrado

- **WHEN** se pide el conteo especificando dos materias
- **THEN** el número devuelto es la cantidad de tarjetas aprobadas y vencidas de
  esas dos materias, no de todas

#### Scenario: El conteo no incluye las tarjetas en práctica

- **WHEN** una materia tiene 5 tarjetas aprobadas y vencidas, y 12 en práctica
  también vencidas
- **THEN** el conteo de esa materia es 5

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

### Requirement: El contador global del tablero coincide con la cola

El número de repasos pendientes que muestra el tablero (en sus estadísticas y en la acción de repasar todo) SHALL contar solo las tarjetas **aprobadas** y vencidas, con el mismo criterio que la cola de repaso sin filtro. Las tarjetas en práctica NO SHALL sumarse aunque su agenda esté vencida.

#### Scenario: Tarjeta en práctica con agenda vencida

- **WHEN** hay 4 tarjetas aprobadas vencidas y 1 tarjeta en práctica con agenda vencida
- **THEN** el tablero muestra 4 repasos pendientes
- **AND** la cola de repaso sin filtro entrega esas mismas 4 tarjetas

#### Scenario: Suma de las materias

- **WHEN** cada materia del tablero muestra sus tarjetas para repasar hoy
- **THEN** el total de repasos pendientes del tablero es igual a la suma de esas cantidades

### Requirement: Guardar una mezcla de temas

El sistema SHALL permitir guardar con nombre una mezcla de TEMAS, que pueden venir de materias distintas, además de las mezclas de materias. Al usarla, la cola de repaso espaciado SHALL filtrarse solo por esos temas. Una mezcla es de materias o de temas, no de ambos.

#### Scenario: Crear una mezcla de temas de dos materias

- **WHEN** el usuario guarda la mezcla "Concurrencia" con 2 temas de "C#" y 1 de "Sistemas operativos"
- **THEN** la mezcla queda disponible
- **AND** al usarla, la cola trae solo las tarjetas vencidas y aprobadas de esos 3 temas

#### Scenario: Mezcla vacía

- **WHEN** el usuario intenta guardar una mezcla sin temas ni materias
- **THEN** el sistema la rechaza con un motivo

#### Scenario: Tema borrado de una mezcla

- **WHEN** se borra un tema que formaba parte de una mezcla de temas
- **THEN** la mezcla deja de incluirlo y sigue funcionando con los temas restantes

### Requirement: Listar mezclas de temas

Al listar las mezclas, cada mezcla de temas SHALL mostrar su nombre y sus temas con la materia de cada uno. Borrarla NO SHALL afectar los temas, sus tarjetas ni su agenda.

#### Scenario: Ver una mezcla de temas

- **WHEN** el usuario abre sus mezclas
- **THEN** la mezcla "Concurrencia" muestra cada tema con el nombre de su materia
