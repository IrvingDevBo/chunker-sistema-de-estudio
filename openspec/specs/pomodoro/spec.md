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
