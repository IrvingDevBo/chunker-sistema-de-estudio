# Spec Delta

## ADDED Requirements

### Requirement: Un ciclo con el descanso vencido se completa al volver

Si al abrir la app hay un ciclo guardado en la fase de descanso cuyo descanso ya debió terminar, el sistema SHALL completar ese ciclo en el servidor sin pedir nada al usuario, y SHALL avisarle con un mensaje breve que el bloque se guardó como completo. El foco y la nota de ese ciclo cuentan como un bloque completo.

#### Scenario: Cerrar la app durante el descanso

- **WHEN** el usuario empieza el descanso, cierra el navegador y vuelve después de que el descanso terminó
- **THEN** el ciclo queda completado en el servidor
- **AND** el usuario ve que su bloque se guardó como completo

#### Scenario: El descanso todavía no termina

- **WHEN** el usuario vuelve antes de que termine el descanso
- **THEN** el descanso continúa con el tiempo que le queda

### Requirement: "Atrás" del navegador pausa el pomodoro

Durante el foco de un pomodoro, usar "Atrás" del navegador SHALL pausar el bloque, como el botón "Pausar", y mostrar la pantalla de pausa. NO SHALL cancelarlo, interrumpirlo ni sacar al usuario del ciclo.

#### Scenario: Atrás durante el foco

- **WHEN** el usuario está en el foco y pulsa "Atrás" del navegador
- **THEN** el bloque queda en pausa y se muestra la pantalla de pausa
- **AND** el tiempo de foco hecho se conserva

### Requirement: La pestaña indica que hay un foco en marcha

Mientras corre el foco, la pestaña del navegador SHALL mostrar un ícono distinto y el título "Foco · Chunker". En pausa SHALL mostrar un ícono atenuado y el título "En pausa · Chunker". El título NO SHALL mostrar el tiempo y el ícono NO SHALL parpadear. Fuera del ciclo, la pestaña vuelve a su ícono y título normales.

#### Scenario: Foco en marcha

- **WHEN** el foco está corriendo
- **THEN** el título de la pestaña es "Foco · Chunker" y el ícono es el de foco

#### Scenario: En pausa

- **WHEN** el usuario pausa el bloque
- **THEN** el título de la pestaña es "En pausa · Chunker" y el ícono es el atenuado

#### Scenario: Sin tiempo en el título

- **WHEN** el foco lleva 12 minutos
- **THEN** el título de la pestaña no muestra minutos ni segundos

#### Scenario: Al terminar

- **WHEN** el ciclo termina o se cancela
- **THEN** la pestaña vuelve al título y al ícono normales

### Requirement: El registro de sesiones distingue los bloques interrumpidos

El registro de sesiones de una materia SHALL mostrar también las sesiones incompletas que tengan texto, con la etiqueta "interrumpido". Las sesiones incompletas siguen sin contar como bloque logrado en rachas ni métricas.

#### Scenario: Bloque interrumpido con texto

- **WHEN** una sesión quedó incompleta con texto en el registro
- **THEN** aparece en el registro de sesiones con la etiqueta "interrumpido"

#### Scenario: Bloque completo

- **WHEN** una sesión completa tiene texto en el registro
- **THEN** aparece sin la etiqueta "interrumpido"

### Requirement: Resolver un pendiente deja limpio el estado local

Cuando el usuario resuelve un pomodoro pendiente (cerrándolo sin nota, creando la nota o cerrándolo con la bitácora), el sistema SHALL borrar el estado guardado del ciclo en el navegador si corresponde a esa sesión. NO SHALL volver a mostrar la pantalla de pausa ni la de foco de una sesión ya cerrada.

#### Scenario: Cerrar sin nota tras una pausa larga

- **WHEN** el usuario pausó el bloque, volvió después del límite de pausa y elige "Cerrar sin nota"
- **THEN** el estado guardado del ciclo se borra
- **AND** al abrir `/estudiar` ve el formulario para empezar, no la pantalla de pausa

#### Scenario: Crear la nota desde un pendiente

- **WHEN** el usuario resuelve el pendiente creando la nota
- **THEN** el estado guardado del ciclo se borra
- **AND** no vuelve a ver la pantalla de pausa de esa sesión

#### Scenario: El estado guardado es de otra sesión

- **WHEN** el estado guardado pertenece a una sesión distinta de la que se resolvió
- **THEN** el estado guardado no se borra
