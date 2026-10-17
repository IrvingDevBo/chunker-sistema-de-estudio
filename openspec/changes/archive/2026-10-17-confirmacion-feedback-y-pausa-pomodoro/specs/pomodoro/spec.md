# Spec Delta

## ADDED Requirements

### Requirement: Pausar un ciclo en curso

El sistema SHALL permitir pausar un pomodoro en curso, deteniendo su cronómetro y
permitiendo retomar el mismo bloque donde quedó, sin contar el tiempo de la pausa como foco.

#### Scenario: Pausar y retomar dentro del límite

- **WHEN** el usuario pausa un pomodoro en curso y vuelve a la pantalla de estudio dentro
  del límite de pausa
- **THEN** el sistema retoma el mismo bloque en la fase en la que estaba
- **AND** el tiempo transcurrido durante la pausa no se cuenta como tiempo de foco

### Requirement: Límite de pausa

El sistema SHALL interrumpir automáticamente un pomodoro que queda pausado más tiempo que
un límite configurado (del orden de 5 a 10 minutos), dejándolo pendiente de cierre en lugar
de reanudar el cronómetro.

#### Scenario: La pausa supera el límite

- **WHEN** un pomodoro queda pausado más tiempo que el límite de pausa
- **THEN** el sistema marca el bloque como pendiente de cierre
- **AND** al volver a estudiar lleva a resolver ese pendiente, no a un cronómetro en marcha

### Requirement: Terminar un ciclo dejándolo pendiente de cierre

El sistema SHALL ofrecer terminar un pomodoro en curso sin descartarlo, dejándolo pendiente
de cierre en lugar de perder el tiempo de foco ya hecho. Esta salida es distinta de cancelar.

#### Scenario: Terminar por emergencia

- **WHEN** el usuario termina un pomodoro en curso con la salida de emergencia
- **THEN** el bloque queda registrado como pendiente de cierre
- **AND** no se pierde el tiempo de foco ya hecho

### Requirement: Resolución obligatoria de un pomodoro pendiente de cierre

El sistema SHALL exigir resolver un pomodoro pendiente de cierre: el usuario crea la nota
del bloque, o lo cierra sin nota, y en ese caso el bloque queda marcado como incompleto.

#### Scenario: Cerrar creando la nota

- **WHEN** el usuario resuelve un pendiente de cierre creando la nota del bloque
- **THEN** el bloque queda cerrado con su nota

#### Scenario: Cerrar sin nota

- **WHEN** el usuario resuelve un pendiente de cierre eligiendo cerrar sin nota
- **THEN** el bloque queda marcado como incompleto

### Requirement: No iniciar un pomodoro con otro pendiente de cierre

El sistema SHALL impedir iniciar un nuevo pomodoro mientras exista uno pendiente de cierre
sin resolver, y SHALL llevar al usuario a resolver el pendiente.

#### Scenario: Intento de empezar con un pendiente

- **WHEN** existe un pomodoro pendiente de cierre y el usuario intenta empezar otro
- **THEN** el sistema no lo deja empezar
- **AND** lo lleva a resolver el pendiente de cierre

### Requirement: El pendiente de cierre persiste en el servidor

El sistema SHALL persistir en el servidor el estado de un pomodoro pendiente de cierre, de
modo que reaparezca al volver a entrar aunque sea en otro dispositivo o tras una caída del
servidor. El pendiente NO SHALL depender del estado guardado en el navegador.

#### Scenario: Reaparece al reloguear

- **WHEN** un usuario con un pomodoro pendiente de cierre cierra sesión y vuelve a entrar
- **THEN** el sistema le muestra el pendiente de cierre para resolverlo

#### Scenario: Reaparece tras reconectar con el servidor

- **WHEN** el servidor se reinicia o se recupera la conexión y el usuario tenía un pomodoro
  pendiente de cierre
- **THEN** el sistema le muestra el pendiente de cierre para resolverlo
