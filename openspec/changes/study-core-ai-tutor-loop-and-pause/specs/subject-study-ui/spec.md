# Spec Delta

## MODIFIED Requirements

### Requirement: Orden del hub por urgencia

El hub SHALL ordenar las materias usando `reviewUrgency` como criterio, de más a
menos urgente (vencido antes que aTiempo antes que opcional). Una materia
"opcional" que tenga tarjetas para repasar hoy SHALL ordenarse como aTiempo, no
al final. Una materia en pausa SHALL ordenarse después de todas las activas. La
urgencia SHALL usarse solo para ordenar: NO SHALL mostrarse como alerta ni badge
de color que sugiera obligación. Una materia "opcional" SHALL permanecer visible
en la lista, nunca oculta.

#### Scenario: Materias ordenadas por urgencia

- **WHEN** el hub lista materias con urgencias vencido, aTiempo y opcional
- **THEN** las de urgencia vencido aparecen antes que las aTiempo, y estas antes
  que las opcionales

#### Scenario: Materia dominada con tarjetas para hoy

- **WHEN** una materia es "opcional" (todos sus temas dominados) pero tiene
  tarjetas para repasar hoy
- **THEN** aparece junto a las aTiempo, antes de las opcionales sin tarjetas para
  hoy

#### Scenario: Materia en pausa al final

- **WHEN** el hub lista una materia en pausa y otras activas
- **THEN** la materia en pausa aparece después de todas las activas

#### Scenario: La urgencia no se muestra como alerta

- **WHEN** una materia tiene urgencia vencido
- **THEN** la tarjeta no la presenta como alerta/badge de obligación (la urgencia
  solo afecta el orden)

#### Scenario: Materia opcional sigue visible

- **WHEN** una materia tiene urgencia opcional (todos sus temas dominados)
- **THEN** sigue apareciendo en la lista del hub, no se oculta

## ADDED Requirements

### Requirement: Fila del tema con acciones separadas

En la página de la materia, cada fila de tema SHALL mostrar sus acciones (estado de aprobación, "Devolver a la práctica", "Renombrar", "Borrar") con espacio entre ellas. En pantallas angostas las acciones SHALL bajar de línea en lugar de pegarse. "Borrar" SHALL quedar separado del resto. "Renombrar" SHALL verse en reposo con el mismo estilo que las demás acciones de su nivel.

#### Scenario: Acciones con espacio

- **WHEN** el usuario ve un tema aprobado en la página de la materia
- **THEN** sus acciones no se tocan entre sí y "Borrar" está apartado de las demás

#### Scenario: Pantalla angosta

- **WHEN** el ancho de la pantalla no alcanza para todas las acciones en una línea
- **THEN** las acciones bajan de línea sin superponerse

### Requirement: Pausar y retomar desde la página de la materia

La página de la materia SHALL ofrecer "Pausar materia" cuando está activa, y "Retomar" cuando está en pausa. Mientras está en pausa, SHALL mostrar el motivo guardado, si hay uno.

#### Scenario: Pausar desde la página

- **WHEN** el usuario pulsa "Pausar materia"
- **THEN** se abre la pregunta "¿por qué la pausas?" con la fecha de fin opcional

#### Scenario: Ver el motivo

- **WHEN** el usuario abre una materia pausada con motivo
- **THEN** la página muestra el motivo y el botón "Retomar"
