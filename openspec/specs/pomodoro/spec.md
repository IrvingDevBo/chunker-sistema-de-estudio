# pomodoro Specification

## Purpose

Define el ciclo de estudio de Chunker (foco, notas, descanso sin pantalla y cierre) y
qué pasa con su estado guardado en el navegador al volver a la página de estudio: se
restaura solo si es válido, y se descarta en otro caso, sin dejar la pantalla vacía.

## Requirements

### Requirement: Restaurar un ciclo guardado válido

Al entrar a la página de estudio, si el navegador tiene un ciclo guardado con la forma
actual y una fase reconocida, el sistema SHALL restaurar ese ciclo en la fase en la que
estaba, sin pedir configurarlo de nuevo.

#### Scenario: Ciclo de foco guardado con la forma actual

- **WHEN** el usuario entra a `/estudiar` y el estado guardado tiene `phase` igual a
  `foco` y los campos del ciclo con los nombres actuales
- **THEN** la página muestra la fase de foco de ese ciclo
- **AND** no muestra el formulario de setup

### Requirement: Descartar un estado guardado con forma no reconocida

Si el estado guardado no tiene la forma actual (fase desconocida, o nombres de campos de
una versión anterior) o no se puede leer, el sistema SHALL borrarlo y mostrar el
formulario de setup. El sistema NO SHALL migrar ese estado.

#### Scenario: Ciclo guardado con los nombres de una versión anterior

- **WHEN** el estado guardado usa nombres en español (por ejemplo `fase`,
  `subjectNombre`, `focoMin`) y no tiene `phase`
- **THEN** el sistema borra el estado guardado
- **AND** muestra el formulario de setup en `/estudiar`

#### Scenario: Estado guardado con una fase desconocida

- **WHEN** el estado guardado tiene `phase` con un valor que no es una fase del ciclo
- **THEN** el sistema borra el estado guardado
- **AND** muestra el formulario de setup en `/estudiar`

#### Scenario: Estado guardado que no es JSON válido

- **WHEN** el valor guardado no se puede leer como JSON
- **THEN** el sistema borra el estado guardado
- **AND** muestra el formulario de setup en `/estudiar`

### Requirement: La pantalla de estudio nunca queda vacía

Si la página de estudio no reconoce la fase del ciclo que tiene en memoria, el sistema
SHALL mostrar el formulario de setup en lugar de una pantalla sin contenido.

#### Scenario: Fase no reconocida en memoria

- **WHEN** la página de estudio tiene un ciclo en memoria cuya `phase` no corresponde a
  ninguna fase renderizable
- **THEN** la página muestra el formulario de setup
- **AND** no queda ningún contenedor vacío visible

### Requirement: La preferencia de modo guardada se valida al leerla

Al preparar un ciclo, el sistema SHALL usar la modalidad guardada del navegador solo si
es una modalidad conocida; si el valor guardado no es una modalidad conocida, SHALL caer
a la modalidad por defecto en lugar de usar el valor guardado tal cual.

#### Scenario: Preferencia de modo con un valor no reconocido

- **WHEN** la preferencia de modo guardada tiene un valor que no es una modalidad conocida
- **THEN** el formulario de preparación usa la modalidad por defecto
- **AND** no arrastra el valor no reconocido a la sesión que se crea

### Requirement: Un estado descartado no afecta la sesión del backend

Descartar el estado guardado en el navegador SHALL NOT modificar ni completar la sesión
registrada en el backend con ese ciclo.

#### Scenario: Descarte de un ciclo cuya sesión ya existe en el backend

- **WHEN** el sistema descarta un estado guardado que referencia una sesión en el backend
- **THEN** la sesión en el backend queda como estaba
- **AND** el sistema no envía ninguna petición de completar o cancelar esa sesión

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

### Requirement: Cancelar el foco cierra el pomodoro en el servidor

Cancelar el foco de un pomodoro en curso SHALL marcarlo como cancelado en el servidor antes de limpiar el estado local. Un pomodoro cancelado NO SHALL contar como completado ni como pendiente de cierre, y NO SHALL impedir empezar uno nuevo. Si el servidor no responde, la UI SHALL avisar y conservar el estado local para reintentar.

#### Scenario: Cancelar y volver a estudiar

- **WHEN** el usuario cancela el foco y vuelve a `/estudiar`
- **THEN** no aparece "pomodoro en curso en otro dispositivo" y puede empezar uno nuevo

#### Scenario: El cancelado no suma

- **WHEN** el usuario cancela un pomodoro
- **THEN** no cuenta en "pomodoros de hoy" ni queda pendiente de cierre

#### Scenario: Cancelar un pomodoro ya cerrado

- **WHEN** se pide cancelar un pomodoro ya completado o ya cancelado
- **THEN** el servidor rechaza el pedido y el pomodoro conserva su estado

#### Scenario: Falla de red al cancelar

- **WHEN** el servidor no responde al cancelar
- **THEN** la UI avisa que no se pudo cancelar y no borra el estado local

### Requirement: La salida de emergencia no se confunde con terminar el foco

En la pantalla de foco, la salida de emergencia que deja el bloque pendiente de cierre SHALL llamarse "Interrumpir", y ningún otro control de esa pantalla SHALL compartir con ella la palabra "Terminar". Mantiene su estilo discreto y su confirmación antes de actuar.

#### Scenario: Foco en cronómetro

- **WHEN** el usuario está en el foco en modo cronómetro
- **THEN** ve "Terminar foco" como salida normal y "Interrumpir" como salida de emergencia
- **AND** solo un control contiene la palabra "Terminar"

#### Scenario: Interrumpir pide confirmación

- **WHEN** el usuario pulsa "Interrumpir"
- **THEN** se le pide confirmar antes de dejar el bloque pendiente de cierre
